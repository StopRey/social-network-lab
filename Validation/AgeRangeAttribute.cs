using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SocialNetwork.Validation;

/// <summary>
/// Checks that a date of birth gives an age between Min and Max years.
/// Works on the server and, through data-val-* attributes, in the browser.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class AgeRangeAttribute : ValidationAttribute, IClientModelValidator
{
    public AgeRangeAttribute(int min, int max)
        : base("Age must be between {1} and {2} years.")
    {
        Min = min;
        Max = max;
    }

    public int Min { get; }

    public int Max { get; }

    public override bool IsValid(object? value)
    {
        DateTime birthDate;
        switch (value)
        {
            case DateTime dateTime:
                birthDate = dateTime;
                break;
            case DateOnly date: // used by the REST API DTOs
                birthDate = date.ToDateTime(TimeOnly.MinValue);
                break;
            default:
                return true; // [Required] handles empty values
        }

        var today = DateTime.Today;
        if (birthDate.Date > today)
        {
            return false;
        }

        var age = today.Year - birthDate.Year;
        if (birthDate.Date > today.AddYears(-age))
        {
            age--;
        }

        return age >= Min && age <= Max;
    }

    public override string FormatErrorMessage(string name)
        => string.Format(ErrorMessageString, name, Min, Max);

    public void AddValidation(ClientModelValidationContext context)
    {
        var name = context.ModelMetadata.GetDisplayName();
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-agerange", FormatErrorMessage(name));
        context.Attributes.TryAdd("data-val-agerange-min", Min.ToString());
        context.Attributes.TryAdd("data-val-agerange-max", Max.ToString());
    }
}
