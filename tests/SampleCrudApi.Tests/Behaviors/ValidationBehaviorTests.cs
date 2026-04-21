using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Moq;
using SampleCrudApi.Application.Behaviors;
using SampleCrudApi.Application.Exceptions;
using Xunit;

namespace SampleCrudApi.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    public sealed record TestRequest(string Value) : IRequest<string>;

    [Fact]
    public async Task Handle_NoValidators_CallsNext()
    {
        // Arrange
        var behavior = new ValidationBehavior<TestRequest, string>([]);
        var nextCalled = false;
        RequestHandlerDelegate<string> next = () =>
        {
            nextCalled = true;
            return Task.FromResult("ok");
        };

        // Act
        var result = await behavior.Handle(new TestRequest("test"), next, CancellationToken.None);

        // Assert
        nextCalled.Should().BeTrue();
        result.Should().Be("ok");
    }

    [Fact]
    public async Task Handle_ValidRequest_CallsNext()
    {
        // Arrange
        var validatorMock = new Mock<IValidator<TestRequest>>();
        validatorMock.Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult());

        var behavior = new ValidationBehavior<TestRequest, string>([validatorMock.Object]);
        var nextCalled = false;
        RequestHandlerDelegate<string> next = () =>
        {
            nextCalled = true;
            return Task.FromResult("ok");
        };

        // Act
        await behavior.Handle(new TestRequest("test"), next, CancellationToken.None);

        // Assert
        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_InvalidRequest_ThrowsAppValidationExceptionWithErrors()
    {
        // Arrange
        var failures = new List<ValidationFailure>
        {
            new("Value", "Value is required."),
            new("Value", "Value is too short.")
        };
        var validatorMock = new Mock<IValidator<TestRequest>>();
        validatorMock.Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult(failures));

        var behavior = new ValidationBehavior<TestRequest, string>([validatorMock.Object]);

        // Act
        Func<Task> act = async () => await behavior.Handle(
            new TestRequest(""),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        // Assert
        var ex = await act.Should().ThrowAsync<AppValidationException>();
        ex.Which.Errors.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_MultipleValidatorsWithFailures_AggregatesAllErrors()
    {
        // Arrange
        var failure1 = new ValidationFailure("Value", "Error from validator 1");
        var failure2 = new ValidationFailure("Value", "Error from validator 2");

        var v1 = new Mock<IValidator<TestRequest>>();
        v1.Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult([failure1]));

        var v2 = new Mock<IValidator<TestRequest>>();
        v2.Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult([failure2]));

        var behavior = new ValidationBehavior<TestRequest, string>([v1.Object, v2.Object]);

        // Act
        Func<Task> act = async () => await behavior.Handle(
            new TestRequest(""),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        // Assert
        var ex = await act.Should().ThrowAsync<AppValidationException>();
        ex.Which.Errors.Should().HaveCount(2);
    }
}
