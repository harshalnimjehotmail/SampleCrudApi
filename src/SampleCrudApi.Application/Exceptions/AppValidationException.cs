using FluentValidation.Results;

namespace SampleCrudApi.Application.Exceptions;

/// <summary>
/// Application-owned validation exception — decouples the application layer
/// from the FluentValidation library type.
/// </summary>
public sealed class AppValidationException : Exception
{
    public IReadOnlyList<ValidationFailure> Errors { get; }

    public AppValidationException(IEnumerable<ValidationFailure> errors)
        : base("One or more validation failures occurred.")
    {
        Errors = [.. errors];
    }
}
