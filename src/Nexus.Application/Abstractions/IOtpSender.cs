namespace Nexus.Application.Abstractions;

public interface IOtpSender
{
    Task SendAsync(string phoneNumber, string code, CancellationToken cancellationToken);
}
