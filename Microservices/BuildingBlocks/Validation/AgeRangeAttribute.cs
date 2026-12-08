using System.ComponentModel.DataAnnotations;

namespace BuildingBlocks.Validation;

/// <summary>Checks that a date of birth gives an age between Min and Max years.</summary>
[AttributeUsage(AttributeTargets.Property)]
public class AgeRangeAttribute : ValidationAttribute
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
        if (value is not DateOnly birthDate)
        {
            return true; // [Required] handles empty values
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (birthDate > today)
        {
            return false;
        }

        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age))
        {
            age--;
        }

        return age >= Min && age <= Max;
    }

    public override string FormatErrorMessage(string name) => string.Format(ErrorMessageString, name, Min, Max);
}
