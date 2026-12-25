using GitCandy.Data.Domain;
using Microsoft.EntityFrameworkCore;

namespace GitCandy.Data.Permissions;

/// <summary>
/// 基于 EF Core 领域表的仓库权限查询。
/// </summary>
public sealed class GitCandyRepositoryPermissionQuery(GitCandyDbContext dbContext)
    : IGitCandyRepositoryPermissionQuery
{
    private readonly GitCandyDbContext _dbContext = dbContext;

    /// <inheritdoc />
    public Task<bool> CanReadRepositoryAsync(
        string repositoryName,
        string? userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        return CanAccessRepositoryAsync(repositoryName, null, userId, isAdministrator, requiresWrite: false, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> CanReadRepositoryAsync(
        long repositoryId,
        string? userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        return CanAccessRepositoryAsync(null, repositoryId, userId, isAdministrator, requiresWrite: false, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> CanWriteRepositoryAsync(
        string repositoryName,
        string? userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        return CanAccessRepositoryAsync(repositoryName, null, userId, isAdministrator, requiresWrite: true, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> CanWriteRepositoryAsync(
        long repositoryId,
        string? userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        return CanAccessRepositoryAsync(null, repositoryId, userId, isAdministrator, requiresWrite: true, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsRepositoryOwnerAsync(
        string repositoryName,
        string? userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        if (isAdministrator)
        {
            long[] repositoryIds = await ResolveRepositoryIdsAsync(
                repositoryName,
                null,
                cancellationToken);
            return repositoryIds.Length > 0;
        }

        long[] ids = await ResolveRepositoryIdsAsync(repositoryName, null, cancellationToken);
        return ids.Length > 0
            && await _dbContext.UserRepositoryRoles.AsNoTracking()
                .AnyAsync(
                    role => ids.Contains(role.RepositoryId)
                        && role.UserId == userId
                        && role.IsOwner,
                    cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsRepositoryOwnerAsync(
        long repositoryId,
        string? userId,
        bool isAdministrator,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        if (isAdministrator)
        {
            return await _dbContext.Repositories.AsNoTracking()
                .AnyAsync(repository => repository.Id == repositoryId, cancellationToken);
        }

        return await _dbContext.UserRepositoryRoles.AsNoTracking().AnyAsync(
            role => role.RepositoryId == repositoryId && role.UserId == userId && role.IsOwner,
            cancellationToken);
    }

    private async Task<bool> CanAccessRepositoryAsync(
        string? repositoryName,
        long? repositoryId,
        string? userId,
        bool isAdministrator,
        bool requiresWrite,
        CancellationToken cancellationToken)
    {
        long[] repositoryIds = await ResolveRepositoryIdsAsync(
            repositoryName,
            repositoryId,
            cancellationToken);
        if (repositoryIds.Length == 0)
        {
            return false;
        }

        var repositories = _dbContext.Repositories.AsNoTracking()
            .Where(repository => repositoryIds.Contains(repository.Id));

        if (requiresWrite && await _dbContext.RepositoryMirrors.AsNoTracking()
            .AnyAsync(
                mirror => repositoryIds.Contains(mirror.RepositoryId)
                    && mirror.Direction == GitCandy.Remotes.RemoteMirrorDirection.Pull
                    && mirror.IsEnabled,
                cancellationToken))
        {
            return false;
        }

        if (isAdministrator && !string.IsNullOrWhiteSpace(userId))
        {
            return await repositories.AnyAsync(cancellationToken);
        }

        if (requiresWrite)
        {
            if (await repositories.AnyAsync(
                repository => !repository.IsPrivate
                    && repository.AllowAnonymousRead
                    && repository.AllowAnonymousWrite,
                cancellationToken))
            {
                return true;
            }
        }
        else if (await repositories.AnyAsync(
            repository => !repository.IsPrivate && repository.AllowAnonymousRead,
            cancellationToken))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var directRoleExists = await _dbContext.UserRepositoryRoles.AsNoTracking()
            .AnyAsync(
                role => repositoryIds.Contains(role.RepositoryId)
                    && role.UserId == userId
                    && role.AllowRead
                    && (!requiresWrite || role.AllowWrite),
                cancellationToken);

        if (directRoleExists)
        {
            return true;
        }

        long[] teamIds = await _dbContext.UserTeamRoles.AsNoTracking()
            .Where(role => role.UserId == userId)
            .Select(role => role.TeamId)
            .ToArrayAsync(cancellationToken);
        return teamIds.Length > 0
            && await _dbContext.TeamRepositoryRoles.AsNoTracking()
                .AnyAsync(
                    role => repositoryIds.Contains(role.RepositoryId)
                        && teamIds.Contains(role.TeamId)
                        && role.AllowRead
                        && (!requiresWrite || role.AllowWrite),
                    cancellationToken);
    }

    private async Task<long[]> ResolveRepositoryIdsAsync(
        string? repositoryName,
        long? repositoryId,
        CancellationToken cancellationToken)
    {
        if (repositoryId is not null)
        {
            return await _dbContext.Repositories.AsNoTracking()
                .Where(repository => repository.Id == repositoryId.Value)
                .Select(repository => repository.Id)
                .ToArrayAsync(cancellationToken);
        }

        var normalizedName = GitCandyNameNormalizer.NormalizeRepositoryName(repositoryName!);
        long[] legacyRepositoryIds = await _dbContext.LegacyRepositoryRoutes.AsNoTracking()
            .Where(route => route.NormalizedProject == normalizedName)
            .Select(route => route.RepositoryId)
            .ToArrayAsync(cancellationToken);
        if (legacyRepositoryIds.Length > 0)
        {
            return legacyRepositoryIds.Distinct().ToArray();
        }

        return await _dbContext.Repositories.AsNoTracking()
            .Where(repository => repository.NormalizedName == normalizedName)
            .Select(repository => repository.Id)
            .ToArrayAsync(cancellationToken);
    }
}
