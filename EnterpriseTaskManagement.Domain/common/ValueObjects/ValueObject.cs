
namespace EnterpriseTaskManagement.Domain.Common.ValueObjects;

/// <summary>
/// Base class for all Value Objects.
/// Value Objects are compared by their values rather than identity.
/// </summary>
public abstract class ValueObject : IEquatable<ValueObject>
{
    /// <summary>
    /// Returns all atomic values that participate in equality.
    /// Derived classes must override this method.
    /// </summary>
    /// <returns>Collection of equality components.</returns>
    protected abstract IEnumerable<object?> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj is not ValueObject other)
            return false;

        return Equals(other);
    }

    public bool Equals(ValueObject? other)
    {
        if (other is null)
            return false;

        if (GetType() != other.GetType())
            return false;

        return GetEqualityComponents()
            .SequenceEqual(other.GetEqualityComponents());
    }

    public override int GetHashCode()
    {
        return GetEqualityComponents()
            .Aggregate(
                0,
                (current, obj) =>
                {
                    unchecked
                    {
                        return (current * 397) ^ (obj?.GetHashCode() ?? 0);
                    }
                });
    }

    public static bool operator ==(ValueObject? left, ValueObject? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(ValueObject? left, ValueObject? right)
    {
        return !Equals(left, right);
    }
}