namespace Nexus.Application.Abstractions;

/// <summary>Identifier that ties together the log lines, audit rows and response of one operation.</summary>
public interface ICorrelationContext
{
    string CorrelationId { get; }
}
