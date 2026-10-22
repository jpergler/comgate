using Microsoft.Extensions.Options;

namespace Jiper.Comgate;

internal sealed class ComgateOptionsValidator : IValidateOptions<ComgateOptions>
{
    public ValidateOptionsResult Validate(string? name, ComgateOptions options)
    {
        List<string> failures = GetFailures(options);
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    public static void ThrowIfInvalid(ComgateOptions options)
    {
        List<string> failures = GetFailures(options);
        if (failures.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", failures), nameof(options));
        }
    }

    private static List<string> GetFailures(ComgateOptions options)
    {
        List<string> failures = [];
        if (string.IsNullOrWhiteSpace(options.Merchant))
        {
            failures.Add($"{nameof(ComgateOptions)}.{nameof(ComgateOptions.Merchant)} is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Secret))
        {
            failures.Add($"{nameof(ComgateOptions)}.{nameof(ComgateOptions.Secret)} is required.");
        }

        if (options.TestMode is null)
        {
            failures.Add(
                $"{nameof(ComgateOptions)}.{nameof(ComgateOptions.TestMode)} must be set explicitly to true or false; "
                + "a missing value would create production Payments.");
        }

        return failures;
    }
}