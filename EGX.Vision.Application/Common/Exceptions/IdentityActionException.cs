namespace EGX.Vision.Application.Common.Exceptions;

public sealed class IdentityActionException : Exception
{
    public IdentityActionException(
        string title,
        IReadOnlyList<string> errors)
        : base(title)
    {
        Title = title;
        Errors = errors;
    }

    public string Title
    {
        get;
    }

    public IReadOnlyList<string> Errors
    {
        get;
    }
}
