using Microsoft.EntityFrameworkCore;
using SANAD.Application.Features.Documents;
using SANAD.Domain.Entities;

namespace SANAD.Infrastructure.Persistence.Repositories;

public sealed class DocumentRepository(AppDbContext context) : IDocumentRepository
{
    private DbSet<Document> Documents => context.Set<Document>();

    public async Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await Documents.FirstOrDefaultAsync(document => document.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Document>> ListByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        await Documents
            .AsNoTracking()
            .Where(document => document.CaseId == caseId)
            .OrderBy(document => document.UploadedAt)
            .ToListAsync(cancellationToken);

    public async Task<int> CountCurrentByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        await Documents.CountAsync(
            document => document.CaseId == caseId &&
                        !Documents.Any(replacement => replacement.ReplacesDocumentId == document.Id),
            cancellationToken);

    public async Task<bool> IsFamilyMemberInCaseAsync(
        Guid caseId,
        Guid familyMemberId,
        CancellationToken cancellationToken = default) =>
        await context.Set<Case>().AnyAsync(
            caseEntity => caseEntity.Id == caseId &&
                          context.Set<FamilyMember>().Any(member =>
                              member.Id == familyMemberId &&
                              member.FamilyId == caseEntity.FamilyId),
            cancellationToken);

    public async Task AddAsync(Document document, CancellationToken cancellationToken = default)
    {
        Documents.Add(document);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Document document, CancellationToken cancellationToken = default)
    {
        // GetByIdAsync returns a tracked entity, so SaveChanges persists the changes.
        await context.SaveChangesAsync(cancellationToken);
    }
}