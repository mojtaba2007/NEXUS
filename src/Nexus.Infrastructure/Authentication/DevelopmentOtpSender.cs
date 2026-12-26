using Nexus.Application.Abstractions;

namespace Nexus.Infrastructure.Authentication;

/// <summary>
/// DEVELOPMENT ONLY. Prints the code to the console so a developer can log in without an SMS panel.
/// It deliberately bypasses ILogger/Serilog so the code can never reach structured logs (ADR-0019).
/// It is registered only when the host environment is Development.
/// </summary>
internal sealed class DevelopmentOtpSender : IOtpSender
{
    public Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken)
    {
        Console.WriteLine($"[DEV ONLY - not a real SMS] OTP for {phoneNumber}: {code}");
        return Task.CompletedTask;
    }
}
