using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SocialNetwork.Validation;

/// <summary>
/// Checks that a string is one of the values of a static string[] field,
/// e.g. [OneOf(typeof(DomainOptions), nameof(DomainOptions.Categories))].
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class OneOfAttribute : ValidationAttribute
{
    private readonly string[] _allowed;

    public OneOfAttribute(Type type, string fieldName)
        : base("Choose {0} from the list.")
    {
        var field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.Static)
            ?? throw new ArgumentException($"{type.Name}.{fieldName} not found");
        _allowed = (string[])field.GetValue(null)!;
    }

    public override bool IsValid(object? value)
        => value is not string s || string.IsNullOrEmpty(s) || _allowed.Contains(s);

    public override string FormatErrorMessage(string name)
        => string.Format(ErrorMessageString, name.ToLowerInvariant());
}
