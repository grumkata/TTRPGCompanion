namespace App.Core.Formulas;

/// <summary>
/// Base type for anything that goes wrong parsing or evaluating a formula string.
/// </summary>
public class FormulaException : Exception
{
    public FormulaException(string message) : base(message)
    {
    }
}

/// <summary>
/// The formula's syntax is invalid — e.g. a trailing operator, an unmatched
/// parenthesis, or a character that isn't part of the grammar at all.
/// </summary>
public sealed class FormulaParseException : FormulaException
{
    public FormulaParseException(string message) : base(message)
    {
    }
}

/// <summary>
/// The formula parsed fine but couldn't be evaluated — e.g. it references a
/// variable that wasn't supplied, or a die with fewer than 1 side. Kept
/// separate from <see cref="FormulaParseException"/> so callers can tell
/// "this formula is broken" apart from "this formula needed a value I didn't
/// have," which usually call for different handling.
/// </summary>
public sealed class FormulaEvaluationException : FormulaException
{
    public FormulaEvaluationException(string message) : base(message)
    {
    }
}
