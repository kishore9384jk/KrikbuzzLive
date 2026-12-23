using System.ComponentModel.DataAnnotations;

namespace Krikbuzz.Live.Application.Validators;

public sealed class StrongPasswordAttribute : ValidationAttribute
{
    public StrongPasswordAttribute() : base("Password needs 10-128 characters with upper case, lower case, a digit and a symbol.") { }

    public override bool IsValid(object? value) =>
        value is string p && p.Length is >= 10 and <= 128
        && p.Any(char.IsUpper) && p.Any(char.IsLower) && p.Any(char.IsDigit)
        && p.Any(c => !char.IsLetterOrDigit(c));
}
