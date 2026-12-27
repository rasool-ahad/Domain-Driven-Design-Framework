using DDD.Core.Domain.Abstractions.Audits;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace DDD.Infra.Data.Sql.EntityFramework.Commands.Extensions;

public static class AuditChangeTrackerExtensions
{
    public static void ApplyAuditConcepts<TUserKey>(this ChangeTracker changeTracker, TUserKey? auditUserId = null)
        where TUserKey : struct
    {
        var entries = changeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    SetProperty(entry, nameof(ICreationAudited<TUserKey, object>.CreatedOnUtc), DateTimeOffset.UtcNow);
                    if (auditUserId.HasValue)
                        SetProperty(entry, nameof(ICreationAudited<TUserKey, object>.CreatorUserId), auditUserId.Value);
                    break;

                case EntityState.Modified:
                    SetProperty(entry, nameof(IModificationAudited<TUserKey, object>.UpdatedOnUtc), DateTimeOffset.UtcNow);
                    if (auditUserId.HasValue)
                        SetProperty(entry, nameof(IModificationAudited<TUserKey, object>.LastModifierUserId), auditUserId.Value);
                    if (entry.Entity is ISoftDelete { IsDeleted: true })
                        SetDeletionAudit(entry, auditUserId);
                    break;

                case EntityState.Deleted when entry.Entity is ISoftDelete:
                    entry.State = EntityState.Modified;
                    SetProperty(entry, nameof(ISoftDelete.IsDeleted), true);
                    SetDeletionAudit(entry, auditUserId);
                    break;
            }
        }
    }

    private static void SetDeletionAudit<TUserKey>(EntityEntry entry, TUserKey? auditUserId)
        where TUserKey : struct
    {
        SetProperty(entry, nameof(IDeletionAudited<TUserKey, object>.DeletedOnUtc), DateTimeOffset.UtcNow);
        if (auditUserId.HasValue)
            SetProperty(entry, nameof(IDeletionAudited<TUserKey, object>.DeleterUserId), auditUserId.Value);
    }

    private static void SetProperty(EntityEntry entry, string name, object value)
    {
        var property = entry.Metadata.FindProperty(name);
        var targetType = property is null ? null : Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        if (targetType is not null && targetType.IsAssignableFrom(value.GetType()))
            entry.Property(name).CurrentValue = value;
    }
}
