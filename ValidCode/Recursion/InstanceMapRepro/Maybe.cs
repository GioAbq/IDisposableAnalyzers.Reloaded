namespace ValidCode.Recursion.InstanceMapRepro;

using System;
using System.Collections.Generic;

/// <summary>
/// Similar to Nullable{T} but for any type.
/// </summary>
public readonly struct Maybe<T> : IEquatable<Maybe<T>>
{
    private readonly T value;

    private Maybe(bool hasValue, T value)
    {
        HasValue = hasValue;
        this.value = value;
    }

#pragma warning disable CA1000 // Do not declare static members on generic types
    /// <summary>
    /// The default instance when value is missing.
    /// </summary>
    public static Maybe<T> None { get; } = new Maybe<T>(hasValue: false, value: default!);
#pragma warning restore CA1000 // Do not declare static members on generic types

    public bool HasValue { get; }

    public T Value
    {
        get
        {
            if (!HasValue)
            {
                throw new InvalidOperationException("Check HasValue before calling. This instance has no value.");
            }

            return value;
        }
    }

    /// <summary>
    /// Compare <paramref name="left"/> and <paramref name="right"/> for equality.
    /// </summary>
    public static bool operator ==(Maybe<T> left, Maybe<T> right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Compare <paramref name="left"/> and <paramref name="right"/> for inequality.
    /// </summary>
    public static bool operator !=(Maybe<T> left, Maybe<T> right)
    {
        return !left.Equals(right);
    }

#pragma warning disable CA1000 // Do not declare static members on generic types
    /// <summary>
    /// Create an instance with a value.
    /// </summary>
    public static Maybe<T> Some(T value) => new(hasValue: true, value: value);
#pragma warning restore CA1000 // Do not declare static members on generic types

    /// <inheritdoc />
    public bool Equals(Maybe<T> other)
    {
        if (HasValue != other.HasValue)
        {
            return false;
        }

        return !HasValue || EqualityComparer<T>.Default.Equals(value, other.value);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj)
    {
        return obj is Maybe<T> maybe &&
               Equals(maybe);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return HasValue
            ? EqualityComparer<T>.Default.GetHashCode(value!)
            : 0;
    }

    /// <summary>
    /// Get the value if HasValue is true and default(T) if not.
    /// </summary>
    public T GetValueOrDefault() => HasValue ? value : default!;

    /// <summary>
    /// Get the value if HasValue is true and <paramref name="defaultValue"/> if not.
    /// </summary>
    public T GetValueOrDefault(T defaultValue) => HasValue ? value : defaultValue;

    /// <inheritdoc/>
    public override string ToString()
    {
        return HasValue
            ? $"Some {Value?.ToString() ?? "null"}"
            : "None";
    }
}
