namespace EGX.Vision.Application.Common.Interfaces;

public sealed record RegisterResult
{
    private RegisterResult(
        bool succeeded,
        Guid userId,
        IReadOnlyList<string> errors,
        bool duplicateEmail = false)
    {
        Succeeded = succeeded;
        UserId = userId;
        Errors = errors;
        DuplicateEmail = duplicateEmail;
    }

    public bool Succeeded { get; }

    public Guid UserId { get; }

    public IReadOnlyList<string> Errors { get; }

    public bool DuplicateEmail { get; }

    public static RegisterResult Success(Guid userId)
    {
        return new RegisterResult(
            true,
            userId,
            []);
    }

    public static RegisterResult Failure(IEnumerable<string> errors)
    {
        return new RegisterResult(
            false,
            Guid.Empty,
            errors.ToArray());
    }

    public static RegisterResult AlreadyRegistered()
    {
        return new RegisterResult(false, Guid.Empty, [], duplicateEmail: true);
    }
}
