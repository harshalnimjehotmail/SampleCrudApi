using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Infrastructure.Services;

internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
