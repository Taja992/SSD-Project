using System.ComponentModel.DataAnnotations;

namespace Vms.Api.Core.Application.Validators;

/// <summary>
/// T-ER-10: rejects Unicode bidirectional control characters (U+202A-202E,
/// U+2066-2069). They change how text is DISPLAYED without changing what it
/// is, so a reporter can make an Analyst misread a file name or a path.
/// A real report never needs them. Rejecting beats stripping: stripping would
/// silently change what the reporter wrote.
/// </summary>
public class NoBidiControlsAttribute : ValidationAttribute
{
    public static bool ContainsBidiControl(string text) =>
        text.Any(c => c is >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069');

    protected override ValidationResult? IsValid(object? value, ValidationContext ctx) =>
        value is string text && ContainsBidiControl(text)
            // Name the field, so the error lands under the right input.
            ? new ValidationResult(
                "Must not contain bidirectional control characters.",
                ctx.MemberName is null ? null : [ctx.MemberName])
            : ValidationResult.Success;
}
