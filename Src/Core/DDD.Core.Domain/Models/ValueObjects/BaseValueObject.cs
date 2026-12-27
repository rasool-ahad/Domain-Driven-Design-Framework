namespace DDD.Core.Domain.Models.ValueObjects;

public abstract class BaseValueObject<TValueObject> : IEquatable<TValueObject>
        where TValueObject : BaseValueObject<TValueObject>
{
    public bool Equals(TValueObject? other) => other is not null && Equals((object)other);

    public override bool Equals(object? obj)
    {
        if (obj is TValueObject otherObject)
        {
            return GetEqualityComponents().SequenceEqual(otherObject.GetEqualityComponents());
        }
        return false;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var component in GetEqualityComponents())
            hash.Add(component);
        return hash.ToHashCode();
    }

    protected abstract IEnumerable<object> GetEqualityComponents();

    protected static void CheckRule(IBusinessRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        rule.IsBroken();
    }

    public static bool operator ==(BaseValueObject<TValueObject>? right, BaseValueObject<TValueObject>? left)
    {
        if (ReferenceEquals(right, left))
            return true;
        if (right is null || left is null)
            return false;
        return right.Equals((object)left);
    }
    public static bool operator !=(BaseValueObject<TValueObject>? right, BaseValueObject<TValueObject>? left) => !(right == left);

}
