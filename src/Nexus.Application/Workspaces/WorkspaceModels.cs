using System.Diagnostics.CodeAnalysis;
using Nexus.Domain.Workspaces;

namespace Nexus.Application.Workspaces;

public enum WorkspaceError
{
    /// <summary>Also returned when the caller is not a member, so existence is never revealed.</summary>
    NotFound,
    Forbidden,
    InvalidName,
    InvalidRole,
    InvalidPhone,
    UserNotFound,
    AlreadyMember,
    OwnerProtected,
    QuotaExceeded,
}

[SuppressMessage(
    "Design",
    "CA1000:Do not declare static members on generic types",
    Justification = "Ok/Fail are result factories; call sites read as WorkspaceResult<T>.Ok(...).")]
public sealed record WorkspaceResult<T>(T? Value, WorkspaceError? Error)
{
    public static WorkspaceResult<T> Ok(T value) => new(value, null);

    public static WorkspaceResult<T> Fail(WorkspaceError error) => new(default, error);
}

public sealed record WorkspaceSummary(Guid Id, string Name, WorkspaceRole Role, DateTimeOffset CreatedAtUtc);

/// <summary>PhoneNumber is null unless the caller may manage members.</summary>
public sealed record MemberSummary(Guid UserId, string? PhoneNumber, WorkspaceRole Role, DateTimeOffset JoinedAtUtc);
