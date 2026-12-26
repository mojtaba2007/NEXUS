using Nexus.Application.Abstractions;

namespace Nexus.Api.Observability;

internal sealed class HttpCorrelationContext(IHttpContextAccessor accessor) : ICorrelationContext
{
    public string CorrelationId =>
        accessor.HttpContext?.Items[CorrelationIdMiddleware.ItemKey] as string
        ?? Guid.NewGuid().ToString("N");
}
