using Microsoft.Extensions.Options;

namespace EGX.Vision.Persistence.Identity;

public sealed class BootstrapAdminOptionsValidator : IValidateOptions<BootstrapAdminOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        BootstrapAdminOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Email)
            || !System.Net.Mail.MailAddress.TryCreate(options.Email, out _))
        {
            failures.Add("BootstrapAdmin:Email must be a valid email address.");
        }

        if (string.IsNullOrWhiteSpace(options.Password))
        {
            failures.Add("BootstrapAdmin:Password is required.");
        }

        if (string.IsNullOrWhiteSpace(options.FullName))
        {
            failures.Add("BootstrapAdmin:FullName must not be empty.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
