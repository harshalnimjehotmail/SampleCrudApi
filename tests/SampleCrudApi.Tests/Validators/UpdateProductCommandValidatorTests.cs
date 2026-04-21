using FluentValidation.TestHelper;
using SampleCrudApi.Application.Commands.UpdateProduct;
using Xunit;

namespace SampleCrudApi.Tests.Validators;

public sealed class UpdateProductCommandValidatorTests
{
    private readonly UpdateProductCommandValidator _validator = new();

    private static UpdateProductCommand Valid() =>
        new(Guid.NewGuid(), "Widget", null, 9.99m, 0, "Electronics");

    [Fact]
    public async Task Id_EmptyGuid_ShouldFail()
    {
        var cmd = Valid() with { Id = Guid.Empty };
        var result = await _validator.TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Name_EmptyOrWhitespace_ShouldFail(string name)
    {
        var cmd = Valid() with { Name = name };
        var result = await _validator.TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public async Task Name_Exceeds200Chars_ShouldFail()
    {
        var cmd = Valid() with { Name = new string('A', 201) };
        var result = await _validator.TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Price_ZeroOrNegative_ShouldFail(decimal price)
    {
        var cmd = Valid() with { Price = price };
        var result = await _validator.TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.Price);
    }

    [Fact]
    public async Task StockQuantity_Negative_ShouldFail()
    {
        var cmd = Valid() with { StockQuantity = -1 };
        var result = await _validator.TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.StockQuantity);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Category_EmptyOrWhitespace_ShouldFail(string category)
    {
        var cmd = Valid() with { Category = category };
        var result = await _validator.TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.Category);
    }

    [Fact]
    public async Task ValidCommand_ShouldPassAllRules()
    {
        var result = await _validator.TestValidateAsync(Valid());
        result.ShouldNotHaveAnyValidationErrors();
    }
}
