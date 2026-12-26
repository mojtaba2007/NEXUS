using System.Security.Claims;
using Nexus.Application.Workspaces;
using Nexus.Domain.Workspaces;

namespace Nexus.Api.Endpoints;

public sealed record CreateWorkspaceRequest(string? Name);

public sealed record AddMemberRequest(string? PhoneNumber, WorkspaceRole Role);

public sealed record ChangeRoleRequest(WorkspaceRole Role);

internal static class WorkspaceEndpoints
{
    public static IEndpointRouteBuilder MapWorkspaceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/workspaces").RequireAuthorization();

        group.MapPost("/", CreateAsync);
        group.MapGet("/", ListAsync);
        group.MapGet("/{workspaceId:guid}", GetAsync);
        group.MapGet("/{workspaceId:guid}/entitlements", GetEntitlementsAsync);
        group.MapGet("/{workspaceId:guid}/members", ListMembersAsync);
        group.MapPost("/{workspaceId:guid}/members", AddMemberAsync);
        group.MapPut("/{workspaceId:guid}/members/{userId:guid}", ChangeRoleAsync);
        group.MapDelete("/{workspaceId:guid}/members/{userId:guid}", RemoveMemberAsync);
        return group;
    }

    private static async Task<IResult> CreateAsync(
        CreateWorkspaceRequest request, ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken)
    {
        if (CurrentUserId(principal) is not { } userId)
        {
            return Results.Unauthorized();
        }

        var result = await service.CreateAsync(userId, request.Name, cancellationToken);
        return result.Error is { } error
            ? ToProblem(error)
            : Results.Created($"/api/workspaces/{result.Value!.Id}", result.Value);
    }

    private static async Task<IResult> ListAsync(
        ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken) =>
        CurrentUserId(principal) is { } userId
            ? Results.Ok(await service.ListAsync(userId, cancellationToken))
            : Results.Unauthorized();

    private static async Task<IResult> GetAsync(
        Guid workspaceId, ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken) =>
        CurrentUserId(principal) is { } userId
            ? ToResult(await service.GetAsync(userId, workspaceId, cancellationToken))
            : Results.Unauthorized();

    private static async Task<IResult> GetEntitlementsAsync(
        Guid workspaceId, ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken) =>
        CurrentUserId(principal) is { } userId
            ? ToResult(await service.GetEntitlementsAsync(userId, workspaceId, cancellationToken))
            : Results.Unauthorized();

    private static async Task<IResult> ListMembersAsync(
        Guid workspaceId, ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken) =>
        CurrentUserId(principal) is { } userId
            ? ToResult(await service.ListMembersAsync(userId, workspaceId, cancellationToken))
            : Results.Unauthorized();

    private static async Task<IResult> AddMemberAsync(
        Guid workspaceId, AddMemberRequest request, ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken) =>
        CurrentUserId(principal) is { } userId
            ? ToResult(await service.AddMemberAsync(userId, workspaceId, request.PhoneNumber, request.Role, cancellationToken))
            : Results.Unauthorized();

    private static async Task<IResult> ChangeRoleAsync(
        Guid workspaceId, Guid userId, ChangeRoleRequest request, ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken) =>
        CurrentUserId(principal) is { } actorId
            ? ToResult(await service.ChangeRoleAsync(actorId, workspaceId, userId, request.Role, cancellationToken))
            : Results.Unauthorized();

    private static async Task<IResult> RemoveMemberAsync(
        Guid workspaceId, Guid userId, ClaimsPrincipal principal, WorkspaceService service, CancellationToken cancellationToken)
    {
        if (CurrentUserId(principal) is not { } actorId)
        {
            return Results.Unauthorized();
        }

        return await service.RemoveMemberAsync(actorId, workspaceId, userId, cancellationToken) is { } error
            ? ToProblem(error)
            : Results.NoContent();
    }

    private static Guid? CurrentUserId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst("sub")?.Value, out var id) ? id : null;

    private static IResult ToResult<T>(WorkspaceResult<T> result) =>
        result.Error is { } error ? ToProblem(error) : Results.Ok(result.Value);

    private static IResult ToProblem(WorkspaceError error) => error switch
    {
        WorkspaceError.NotFound => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found."),
        WorkspaceError.UserNotFound => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No registered user has this phone number."),
        WorkspaceError.Forbidden => Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "You do not have permission for this action."),
        WorkspaceError.AlreadyMember => Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "The user is already a member."),
        WorkspaceError.QuotaExceeded => Results.Problem(
            statusCode: StatusCodes.Status403Forbidden,
            title: "Your plan does not allow more members.",
            extensions: new Dictionary<string, object?> { ["reason"] = "quota_exceeded" }),
        WorkspaceError.OwnerProtected => Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "The owner cannot be changed or removed."),
        WorkspaceError.InvalidName => Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Workspace name is required (up to 100 characters)."),
        WorkspaceError.InvalidRole => Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Role is invalid. Owner cannot be assigned."),
        WorkspaceError.InvalidPhone => Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Phone number is invalid."),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
    };
}
