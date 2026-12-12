namespace EGX.Vision.Application.Common.Interfaces;

public sealed record IdentityOperationResult(
    bool Succeeded,
    IReadOnlyList<string> Errors,
    bool IsPasswordPolicyFailure = false)
{
    public static IdentityOperationResult Success()
    {
        return new IdentityOperationResult(
            true,
            []);
    }

    public static IdentityOperationResult Failure(IEnumerable<string> errors)
    {
        return new IdentityOperationResult(
            false,
            errors.ToArray());
    }

    public static IdentityOperationResult PasswordPolicyFailure(IEnumerable<string> errors)
    {
        return new IdentityOperationResult(false, errors.ToArray(), IsPasswordPolicyFailure: true);
    }
}
