using App.Core.Formulas;

namespace App.Core.Tests.Formulas;

public class FormulaEvaluatorTests
{
    private readonly FormulaEvaluator _evaluator = new();

    [Theory]
    [InlineData("2 + 3", 5)]
    [InlineData("2 + 3 * 4", 14)]              // precedence: * before +
    [InlineData("(2 + 3) * 4", 20)]            // parentheses override precedence
    [InlineData("10 / 4", 2.5)]
    [InlineData("-5 + 3", -2)]                 // unary minus
    [InlineData("-(2 + 3)", -5)]               // unary minus on a parenthesized group
    [InlineData("2 * (3 + 4) - 1", 13)]
    [InlineData("  2   +   5  ", 7)]           // whitespace is ignored
    [InlineData("1.5 + 1", 2.5)]               // decimal literals
    public void Evaluates_arithmetic_expressions(string formula, double expected)
    {
        double result = _evaluator.Evaluate(formula);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Rolls_dice_notation_using_the_supplied_random_source()
    {
        var evaluator = new FormulaEvaluator(new FixedRandomSource(4));

        Assert.Equal(8, evaluator.Evaluate("2d6"));      // two dice, fixed at 4 each
        Assert.Equal(4, evaluator.Evaluate("d20"));      // bare dice implies a count of 1
        Assert.Equal(7, evaluator.Evaluate("1d4 + 3"));
        Assert.Equal(12, evaluator.Evaluate("2d6 + 1d4"));
    }

    [Fact]
    public void Real_random_source_stays_within_the_dice_range()
    {
        var evaluator = new FormulaEvaluator();

        for (int i = 0; i < 500; i++)
        {
            double roll = evaluator.Evaluate("3d6");
            Assert.InRange(roll, 3, 18);
        }
    }

    [Fact]
    public void Resolves_named_variables_from_the_supplied_context()
    {
        var variables = new Dictionary<string, double> { ["str"] = 5, ["dex"] = 3 };

        Assert.Equal(7, _evaluator.Evaluate("str + 2", variables));
        Assert.Equal(15, _evaluator.Evaluate("str * dex", variables));
    }

    [Fact]
    public void Variable_lookup_is_case_insensitive_even_if_the_caller_used_a_case_sensitive_dictionary()
    {
        var variables = new Dictionary<string, double>(StringComparer.Ordinal) { ["str"] = 5 };

        Assert.Equal(6, _evaluator.Evaluate("STR + 1", variables));
    }

    [Fact]
    public void Combines_dice_and_variables_in_one_formula()
    {
        var evaluator = new FormulaEvaluator(new FixedRandomSource(4));
        var variables = new Dictionary<string, double> { ["str"] = 5 };

        Assert.Equal(9, evaluator.Evaluate("1d4 + str", variables));
    }

    [Fact]
    public void Throws_evaluation_exception_for_an_unknown_variable()
    {
        Assert.Throws<FormulaEvaluationException>(() => _evaluator.Evaluate("xyz + 1"));
    }

    [Fact]
    public void Throws_evaluation_exception_for_division_by_zero()
    {
        Assert.Throws<FormulaEvaluationException>(() => _evaluator.Evaluate("5 / 0"));
    }

    [Theory]
    [InlineData("2 +")]               // trailing operator
    [InlineData("(2 + 3")]            // unmatched opening parenthesis
    [InlineData("")]                  // empty formula
    [InlineData("2 + @")]             // character outside the grammar
    [InlineData("2 + 3 4")]           // trailing content after a complete expression
    public void Throws_parse_exception_for_invalid_syntax(string formula)
    {
        Assert.Throws<FormulaParseException>(() => _evaluator.Evaluate(formula));
    }

    /// <summary>A dice source that always returns the same fixed value, for deterministic assertions.</summary>
    private sealed class FixedRandomSource : IRandomSource
    {
        private readonly int _value;
        public FixedRandomSource(int value) => _value = value;
        public int Roll(int sides) => _value;
    }
}
