using DDD.Core.Domain.Models.Entities;
using DDD.Core.Domain.Models.ValueObjects;
using DDD.Core.Domain.ToolKits.Entities;
using DDD.Infra.Data.Sql.EntityFramework.Commands;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DDD.Framework.Tests;

public class DomainAndAuditTests
{
    [Fact]
    public void EntityEqualityUsesTypeAndPersistedIdentity()
    {
        var first = new TestAggregate();
        var second = new TestAggregate();
        Assert.NotEqual(first, second);

        first.SetId(12);
        second.SetId(12);
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.False(first.Equals(new OtherAggregate(12)));
    }

    [Fact]
    public void AggregateRejectsNullDomainEvents()
    {
        var aggregate = new TestAggregate();
        Assert.Throws<ArgumentNullException>(() => aggregate.AddDomainEvent(null!));
        Assert.Throws<ArgumentNullException>(() => aggregate.RemoveDomainEvent(null!));
    }

    [Fact]
    public void AggregateSupportsGuidPrimaryKey()
    {
        var id = Guid.NewGuid();
        Assert.Equal(new GuidAggregate(id), new GuidAggregate(id));
    }

    [Fact]
    public void EmptyValueObjectComponentsCanBeHashed()
    {
        var first = new EmptyValueObject();
        var second = new EmptyValueObject();
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public async Task SaveChangesAppliesAuditAndSoftDelete()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new TestDbContext(options);
        var entity = new AuditedAggregate();
        db.Aggregates.Add(entity);

        await db.SaveChangesWithAuditAsync<int>(7);
        Assert.Equal(7, entity.CreatorUserId);
        Assert.NotEqual(default, entity.CreatedOnUtc);

        entity.Name = "Updated";
        await db.SaveChangesAsync();
        Assert.NotNull(entity.UpdatedOnUtc);

        db.Aggregates.Remove(entity);
        await db.SaveChangesWithAuditAsync<int>(9);
        Assert.True(entity.IsDeleted);
        Assert.Equal(9, entity.DeleterUserId);
        Assert.NotNull(entity.DeletedOnUtc);
        Assert.Equal(1, await db.Aggregates.CountAsync());
    }

    private sealed class TestAggregate : AggregateRoot
    {
        public void SetId(long id) => Id = id;
    }

    private sealed class OtherAggregate : AggregateRoot
    {
        public OtherAggregate(long id) => Id = id;
    }

    private sealed class GuidAggregate : AggregateRoot<Guid>
    {
        public GuidAggregate(Guid id) => Id = id;
    }

    private sealed class EmptyValueObject : BaseValueObject<EmptyValueObject>
    {
        protected override IEnumerable<object> GetEqualityComponents() => [];
    }

    private sealed class TestUser
    {
        public int Id { get; set; }
    }

    private sealed class AuditedAggregate : FullAuditedAggregateRoot<int, TestUser, int>
    {
        public string Name { get; set; } = "Created";
    }

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options) : BaseCommandDbContext(options)
    {
        public DbSet<AuditedAggregate> Aggregates => Set<AuditedAggregate>();
    }
}
