using FluentValidation;

namespace SampleCrudApi.Application.Commands.UpdateProduct;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id is required.")
            .Must(id => id != Guid.Empty).WithMessage("Id must not be an empty Guid.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required.")
            .Must(s => !string.IsNullOrWhiteSpace(s)).WithMessage("Name must not be whitespace.")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.")
            .When(x => x.Description is not null);

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("StockQuantity must be zero or greater.");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required.")
            .Must(s => !string.IsNullOrWhiteSpace(s)).WithMessage("Category must not be whitespace.")
            .MaximumLength(100).WithMessage("Category must not exceed 100 characters.");
    }
}
