using System.Globalization;

namespace App.Core.Formulas;

/// <summary>
/// Evaluates the formula strings shared across damage formulas, dice rolls,
/// and character templates (design doc §4.4). This first pass covers:
///
///   - arithmetic: + - * /, with standard precedence, parentheses, unary minus
///   - dice notation: "2d6", "d20" (bare dice implies a count of 1)
///   - named variables, resolved case-insensitively from a supplied context
///
/// Comparison operators (for creation-rule prerequisites like "str >= 3")
/// are intentionally not included yet — planned as a follow-up addition
/// rather than bundled into this pass.
/// </summary>
public sealed class FormulaEvaluator
{
    private static readonly IReadOnlyDictionary<string, double> EmptyVariables =
        new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

    private readonly IRandomSource _randomSource;

    public FormulaEvaluator(IRandomSource? randomSource = null)
    {
        _randomSource = randomSource ?? new SystemRandomSource();
    }

    /// <summary>
    /// Evaluates <paramref name="formula"/>, resolving any named references
    /// against <paramref name="variables"/> (case-insensitive). Throws
    /// <see cref="FormulaParseException"/> for invalid syntax and
    /// <see cref="FormulaEvaluationException"/> for problems that only show
    /// up once evaluation is attempted, such as a missing variable.
    /// </summary>
    public double Evaluate(string formula, IReadOnlyDictionary<string, double>? variables = null)
    {
        if (string.IsNullOrWhiteSpace(formula))
            throw new FormulaParseException("Formula is empty.");

        // Copy into a case-insensitive dictionary regardless of what comparer the
        // caller's dictionary used, so "STR" and "str" always resolve the same way
        // no matter how the variables were constructed upstream.
        IReadOnlyDictionary<string, double> normalizedVariables = variables is null
            ? EmptyVariables
            : new Dictionary<string, double>(variables, StringComparer.OrdinalIgnoreCase);

        List<Token> tokens = Tokenize(formula);
        var parser = new Parser(tokens, normalizedVariables, _randomSource, formula);
        double result = parser.ParseExpression();
        parser.ExpectEnd();
        return result;
    }

    // ---------------------------------------------------------------------
    // Tokenizing
    // ---------------------------------------------------------------------

    private enum TokenType { Number, Dice, Identifier, Plus, Minus, Star, Slash, LParen, RParen, End }

    private readonly record struct Token(
        TokenType Type,
        double NumberValue = 0,
        int DiceCount = 0,
        int DiceSides = 0,
        string Name = "");

    private static List<Token> Tokenize(string formula)
    {
        var tokens = new List<Token>();
        int i = 0;
        int length = formula.Length;

        while (i < length)
        {
            char c = formula[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (char.IsDigit(c))
            {
                int start = i;
                while (i < length && char.IsDigit(formula[i])) i++;

                // Dice notation: a leading count immediately followed by 'd'/'D' + sides,
                // e.g. "2d6". Must be distinguished from a plain number like "20".
                if (i < length && (formula[i] == 'd' || formula[i] == 'D')
                                && i + 1 < length && char.IsDigit(formula[i + 1]))
                {
                    int count = int.Parse(formula[start..i], CultureInfo.InvariantCulture);
                    i++; // consume 'd'/'D'
                    int sidesStart = i;
                    while (i < length && char.IsDigit(formula[i])) i++;
                    int sides = int.Parse(formula[sidesStart..i], CultureInfo.InvariantCulture);
                    tokens.Add(new Token(TokenType.Dice, DiceCount: count, DiceSides: sides));
                    continue;
                }

                if (i < length && formula[i] == '.')
                {
                    i++;
                    while (i < length && char.IsDigit(formula[i])) i++;
                }

                double value = double.Parse(formula[start..i], CultureInfo.InvariantCulture);
                tokens.Add(new Token(TokenType.Number, NumberValue: value));
                continue;
            }

            // Bare dice with an implicit count of 1, e.g. "d20".
            if ((c == 'd' || c == 'D') && i + 1 < length && char.IsDigit(formula[i + 1]))
            {
                i++; // consume 'd'/'D'
                int sidesStart = i;
                while (i < length && char.IsDigit(formula[i])) i++;
                int sides = int.Parse(formula[sidesStart..i], CultureInfo.InvariantCulture);
                tokens.Add(new Token(TokenType.Dice, DiceCount: 1, DiceSides: sides));
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                while (i < length && (char.IsLetterOrDigit(formula[i]) || formula[i] == '_')) i++;
                tokens.Add(new Token(TokenType.Identifier, Name: formula[start..i]));
                continue;
            }

            switch (c)
            {
                case '+': tokens.Add(new Token(TokenType.Plus)); i++; continue;
                case '-': tokens.Add(new Token(TokenType.Minus)); i++; continue;
                case '*': tokens.Add(new Token(TokenType.Star)); i++; continue;
                case '/': tokens.Add(new Token(TokenType.Slash)); i++; continue;
                case '(': tokens.Add(new Token(TokenType.LParen)); i++; continue;
                case ')': tokens.Add(new Token(TokenType.RParen)); i++; continue;
                default:
                    throw new FormulaParseException(
                        $"Unexpected character '{c}' at position {i} in formula \"{formula}\".");
            }
        }

        tokens.Add(new Token(TokenType.End));
        return tokens;
    }

    // ---------------------------------------------------------------------
    // Recursive-descent parsing, evaluated directly as it descends (no
    // separate AST yet — the formula is short-lived enough per call that
    // re-parsing on every Evaluate() is not worth the extra complexity yet).
    //
    //   expression := term (('+' | '-') term)*
    //   term       := unary (('*' | '/') unary)*
    //   unary      := '-' unary | primary
    //   primary    := number | dice | identifier | '(' expression ')'
    // ---------------------------------------------------------------------

    private sealed class Parser
    {
        private readonly List<Token> _tokens;
        private readonly IReadOnlyDictionary<string, double> _variables;
        private readonly IRandomSource _randomSource;
        private readonly string _sourceFormula;
        private int _position;

        public Parser(
            List<Token> tokens,
            IReadOnlyDictionary<string, double> variables,
            IRandomSource randomSource,
            string sourceFormula)
        {
            _tokens = tokens;
            _variables = variables;
            _randomSource = randomSource;
            _sourceFormula = sourceFormula;
        }

        private Token Current => _tokens[_position];

        public void ExpectEnd()
        {
            if (Current.Type != TokenType.End)
                throw new FormulaParseException(
                    $"Unexpected trailing content in formula \"{_sourceFormula}\".");
        }

        public double ParseExpression()
        {
            double value = ParseTerm();
            while (Current.Type is TokenType.Plus or TokenType.Minus)
            {
                TokenType op = Current.Type;
                _position++;
                double rhs = ParseTerm();
                value = op == TokenType.Plus ? value + rhs : value - rhs;
            }
            return value;
        }

        private double ParseTerm()
        {
            double value = ParseUnary();
            while (Current.Type is TokenType.Star or TokenType.Slash)
            {
                TokenType op = Current.Type;
                _position++;
                double rhs = ParseUnary();
                if (op == TokenType.Star)
                {
                    value *= rhs;
                }
                else
                {
                    if (rhs == 0)
                        throw new FormulaEvaluationException(
                            $"Division by zero in formula \"{_sourceFormula}\".");
                    value /= rhs;
                }
            }
            return value;
        }

        private double ParseUnary()
        {
            if (Current.Type == TokenType.Minus)
            {
                _position++;
                return -ParseUnary();
            }
            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            switch (Current.Type)
            {
                case TokenType.Number:
                {
                    double value = Current.NumberValue;
                    _position++;
                    return value;
                }
                case TokenType.Dice:
                {
                    int count = Current.DiceCount;
                    int sides = Current.DiceSides;
                    _position++;
                    if (sides < 1)
                        throw new FormulaEvaluationException(
                            $"A die must have at least 1 side (got d{sides}) in formula \"{_sourceFormula}\".");
                    double total = 0;
                    for (int roll = 0; roll < count; roll++)
                        total += _randomSource.Roll(sides);
                    return total;
                }
                case TokenType.Identifier:
                {
                    string name = Current.Name;
                    _position++;
                    if (!_variables.TryGetValue(name, out double value))
                        throw new FormulaEvaluationException(
                            $"Unknown variable '{name}' in formula \"{_sourceFormula}\".");
                    return value;
                }
                case TokenType.LParen:
                {
                    _position++;
                    double value = ParseExpression();
                    if (Current.Type != TokenType.RParen)
                        throw new FormulaParseException(
                            $"Missing closing parenthesis in formula \"{_sourceFormula}\".");
                    _position++;
                    return value;
                }
                default:
                    throw new FormulaParseException(
                        $"Unexpected token in formula \"{_sourceFormula}\".");
            }
        }
    }
}
