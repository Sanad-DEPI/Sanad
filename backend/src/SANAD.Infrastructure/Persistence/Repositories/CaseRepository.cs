using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Cases;
using SANAD.Domain.Constants;
using SANAD.Domain.Entities;
using SANAD.Domain.Exceptions;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class CaseRepository(AppDbContext context) : ICaseRepository
{
    public async Task<Case?> GetByIdAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(includeDetails);
        return await query.FirstOrDefaultAsync(caseEntity => caseEntity.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Case>> GetByFamilyIdAsync(Guid familyId, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(includeDetails);
        return await query
            .Where(caseEntity => caseEntity.FamilyId == familyId)
            .OrderByDescending(caseEntity => caseEntity.SubmittedAt ?? DateTime.MinValue)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Case>> GetAllAsync(int page, int pageSize, bool includeDetails = true, CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(includeDetails);
        return await query
            .OrderByDescending(caseEntity => caseEntity.SubmittedAt ?? DateTime.MinValue)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Case>> GetByStatusesAsync(
        IReadOnlyCollection<string> statuses,
        int page,
        int pageSize,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(includeDetails);
        return await query
            .Where(caseEntity => statuses.Contains(caseEntity.Status))
            .OrderBy(caseEntity => caseEntity.SubmittedAt ?? DateTime.MaxValue)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasOpenCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default, Guid? excludedCaseId = null)
    {
        return await context.Cases.AnyAsync(
            caseEntity => caseEntity.FamilyId == familyId &&
                          CaseStatus.Active.Contains(caseEntity.Status) &&
                          caseEntity.Id != excludedCaseId,
            cancellationToken);
    }

    public async Task<Case?> GetOpenCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default)
    {
        return await BuildQuery(includeDetails: true)
            .FirstOrDefaultAsync(
                caseEntity => caseEntity.FamilyId == familyId && CaseStatus.Active.Contains(caseEntity.Status),
                cancellationToken);
    }

    public async Task<Case?> GetPausedCaseForFamilyAsync(Guid familyId, CancellationToken cancellationToken = default)
    {
        return await BuildQuery(includeDetails: true)
            .FirstOrDefaultAsync(
                caseEntity => caseEntity.FamilyId == familyId && caseEntity.Status == CaseStatus.Paused,
                cancellationToken);
    }

    public async Task AddAsync(Case caseEntity, CancellationToken cancellationToken = default)
    {
        await context.Cases.AddAsync(caseEntity, cancellationToken);
    }

    public async Task AddApprovalAsync(CaseApproval approval, CancellationToken cancellationToken = default)
    {
        await context.CaseApprovals.AddAsync(approval, cancellationToken);
    }

    public async Task AddStatusHistoryAsync(CaseStatusHistory history, CancellationToken cancellationToken = default)
    {
        await context.CaseStatusHistories.AddAsync(history, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsActiveCaseConflict(exception))
        {
            throw new ActiveCaseExistsException();
        }
    }

    // SQL Server duplicate-key errors against the filtered active-case index.
    private static bool IsActiveCaseConflict(DbUpdateException exception) =>
        exception.InnerException is Microsoft.Data.SqlClient.SqlException sql &&
        sql.Number is 2601 or 2627 &&
        sql.Message.Contains("IX_Cases_FamilyId_ActiveUnique", StringComparison.Ordinal);

    private IQueryable<Case> BuildQuery(bool includeDetails)
    {
        IQueryable<Case> query = context.Cases;
        if (!includeDetails)
        {
            return query;
        }

        return query
            .Include(caseEntity => caseEntity.Survey)
            .Include(caseEntity => caseEntity.Approvals)
            .Include(caseEntity => caseEntity.StatusHistory);
    }
}
