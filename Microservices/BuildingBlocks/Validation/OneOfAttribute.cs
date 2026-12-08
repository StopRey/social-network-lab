using System.ComponentModel.DataAnnotations;

namespace BuildingBlocks.Validation;

/// <summary>Checks that a string is one of the allowed values, e.g. [OneOf("Member", "Moderator")].</summary>
[AttributeUsage(AttributeTargets.Property)]
public class OneOfAttribute : ValidationAttribute
{
    private readonly string[] _allowed;

    public OneOfAttribute(params string[] allowed)
        : base("{0} must be one of: {1}.")
    {
        _allowed = allowed;
    }

    public override bool IsValid(object? value)
        => value is not string s || string.IsNullOrEmpty(s) || _allowed.Contains(s);

    public override string FormatErrorMessage(string name)
        => string.Format(ErrorMessageString, name, string.Join(", ", _allowed));
}
