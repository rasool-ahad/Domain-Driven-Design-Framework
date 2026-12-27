using DDD.Core.Domain.Abstractions.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;

namespace DDD.Core.Domain.Models.Entities;

public abstract class Entity<TPrimaryKey> : IEntity<TPrimaryKey>, IEquatable<Entity<TPrimaryKey>>
        where TPrimaryKey : struct
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public TPrimaryKey Id { get; protected set; }

    protected Entity()
    {
    }

    protected Entity(TPrimaryKey id)
    {
        if (Equals(id, default(TPrimaryKey)))
            throw new ArgumentException("The Id cannot be the default value.", nameof(id));

        Id = id;
    }

    #region Equality Check

    public bool IsTransient() => EqualityComparer<TPrimaryKey>.Default.Equals(Id, default);

    public bool Equals(Entity<TPrimaryKey>? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (GetUnproxiedType(this) != GetUnproxiedType(other)) return false;
        if (IsTransient() || other.IsTransient()) return false;
        return Id.Equals(other.Id);
    }

    public override bool Equals(object? obj) => obj is Entity<TPrimaryKey> other && Equals(other);

    public override int GetHashCode() => IsTransient()
        ? RuntimeHelpers.GetHashCode(this)
        : HashCode.Combine(GetUnproxiedType(this), Id);

    public static bool operator ==(Entity<TPrimaryKey>? left, Entity<TPrimaryKey>? right) =>
        ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    public static bool operator !=(Entity<TPrimaryKey>? left, Entity<TPrimaryKey>? right) =>
        !(left == right);

    private static Type GetUnproxiedType(object entity)
    {
        var type = entity.GetType();
        return type.Namespace == "Castle.Proxies" && type.Name.EndsWith("Proxy", StringComparison.Ordinal)
            ? type.BaseType ?? type
            : type;
    }

    #endregion
}
