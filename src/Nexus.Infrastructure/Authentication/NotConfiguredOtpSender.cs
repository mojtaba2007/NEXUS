using Nexus.Application.Abstractions;

namespace Nexus.Infrastructure.Authentication;

/// <summary>Used outside Development until an SMS provider is chosen (ADR-0007). Never pretends to send.</summary>
internal sealed class NotConfiguredOtpSender : IOtpSender
{
    public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("No SMS provider is configured (see ADR-0007).");
}
