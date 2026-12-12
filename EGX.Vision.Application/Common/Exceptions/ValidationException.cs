using FluentValidation.Results;

namespace EGX.Vision.Application.Common.Exceptions;

public sealed class ValidationException : Exception
{
    public ValidationException(IEnumerable<ValidationFailure> errors)
        : base("Request validation failed.")
    {
        Errors = errors.ToArray();
    }

    public IReadOnlyList<ValidationFailure> Errors { get; }
}
