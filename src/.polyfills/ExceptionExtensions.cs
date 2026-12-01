#if !NET8_0_OR_GREATER
namespace System;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

/// <summary>Supplies standard throw helpers missing from older frameworks.</summary>
[Microsoft.CodeAnalysis.Embedded]
internal static class ExceptionExtensions
{
#if !NET6_0_OR_GREATER
  extension(ArgumentNullException)
  {
    /// <summary>Throws if an argument is null, preserving its source expression.</summary>
    /// <param name="argument">The argument to validate.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfNull([NotNull] object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
    {
      if (argument is null)
      {
        throw new ArgumentNullException(paramName);
      }
    }
  }
#endif

  extension(ArgumentException)
  {
#if !NET7_0_OR_GREATER
    /// <summary>Throws if a string argument is null or empty.</summary>
    /// <param name="argument">The string to validate.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfNullOrEmpty([NotNull] string? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
    {
      ArgumentNullException.ThrowIfNull(argument, paramName);
      if (argument.Length == 0)
      {
        throw new ArgumentException("The value cannot be an empty string.", paramName);
      }
    }
#endif

    /// <summary>Throws if a string argument is null, empty or whitespace.</summary>
    /// <param name="argument">The string to validate.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfNullOrWhiteSpace([NotNull] string? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
    {
      ArgumentNullException.ThrowIfNull(argument, paramName);
      if (string.IsNullOrWhiteSpace(argument))
      {
        throw new ArgumentException("The value cannot be an empty string or composed entirely of whitespace.", paramName);
      }
    }
  }

  extension(ArgumentOutOfRangeException)
  {
    /// <summary>Throws if a numeric value is zero.</summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The number to validate.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    /// <remarks>Before generic math, accepts comparable value types with a numeric default of zero.</remarks>
    public static void ThrowIfZero<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
#if NET7_0_OR_GREATER
      where T : Numerics.INumberBase<T>
#else
      where T : struct, IComparable<T>
#endif
    {
#if NET7_0_OR_GREATER
      var isZero = T.IsZero(value);
#else
      var isZero = EqualityComparer<T>.Default.Equals(value, default);
#endif
      if (isZero)
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The value must be nonzero.");
      }
    }

    /// <summary>Throws if a numeric value is negative, including signed floating-point zero.</summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The number to validate.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    /// <remarks>Before generic math, decimal negative zero is not treated as negative.</remarks>
    public static void ThrowIfNegative<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
#if NET7_0_OR_GREATER
      where T : Numerics.INumberBase<T>
#else
      where T : struct, IComparable<T>
#endif
    {
      if (IsNegative(value))
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The value must be nonnegative.");
      }
    }

    /// <summary>Throws if a numeric value is negative or zero.</summary>
    /// <typeparam name="T">The numeric type.</typeparam>
    /// <param name="value">The number to validate.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfNegativeOrZero<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
#if NET7_0_OR_GREATER
      where T : Numerics.INumberBase<T>
#else
      where T : struct, IComparable<T>
#endif
    {
#if NET7_0_OR_GREATER
      var isZero = T.IsZero(value);
#else
      var isZero = EqualityComparer<T>.Default.Equals(value, default);
#endif
      if (isZero || IsNegative(value))
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The value must be positive.");
      }
    }

    /// <summary>Throws if two values are equal.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="other">The value to compare against.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfEqual<T>(T value, T other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
      if (EqualityComparer<T>.Default.Equals(value, other))
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The values must not be equal.");
      }
    }

    /// <summary>Throws if two values are not equal.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="other">The value to compare against.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfNotEqual<T>(T value, T other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
      if (!EqualityComparer<T>.Default.Equals(value, other))
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The values must be equal.");
      }
    }

    /// <summary>Throws if a value exceeds its upper bound.</summary>
    /// <typeparam name="T">The comparable type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="other">The upper bound.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfGreaterThan<T>(T value, T other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
      where T : IComparable<T>
    {
      if (value.CompareTo(other) > 0)
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The value must not exceed its upper bound.");
      }
    }

    /// <summary>Throws if a value meets or exceeds its exclusive upper bound.</summary>
    /// <typeparam name="T">The comparable type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="other">The exclusive upper bound.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfGreaterThanOrEqual<T>(T value, T other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
      where T : IComparable<T>
    {
      if (value.CompareTo(other) >= 0)
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The value must be less than its upper bound.");
      }
    }

    /// <summary>Throws if a value is below its lower bound.</summary>
    /// <typeparam name="T">The comparable type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="other">The lower bound.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfLessThan<T>(T value, T other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
      where T : IComparable<T>
    {
      if (value.CompareTo(other) < 0)
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The value must not be below its lower bound.");
      }
    }

    /// <summary>Throws if a value meets or is below its exclusive lower bound.</summary>
    /// <typeparam name="T">The comparable type.</typeparam>
    /// <param name="value">The value to validate.</param>
    /// <param name="other">The exclusive lower bound.</param>
    /// <param name="paramName">The parameter name used in an exception.</param>
    public static void ThrowIfLessThanOrEqual<T>(T value, T other, [CallerArgumentExpression(nameof(value))] string? paramName = null)
      where T : IComparable<T>
    {
      if (value.CompareTo(other) <= 0)
      {
        throw new ArgumentOutOfRangeException(paramName, value, "The value must exceed its lower bound.");
      }
    }
  }

  /// <summary>Checks numeric sign without treating every NaN as a negative comparable value.</summary>
  /// <typeparam name="T">The numeric type.</typeparam>
  /// <param name="value">The number to inspect.</param>
  /// <returns>Whether the number has a negative sign.</returns>
  private static bool IsNegative<T>(T value)
#if NET7_0_OR_GREATER
    where T : Numerics.INumberBase<T>
    => T.IsNegative(value);
#else
    where T : struct, IComparable<T>
    => value switch
    {
      double number => BitConverter.DoubleToInt64Bits(number) < 0,
      float number => BitConverter.DoubleToInt64Bits(number) < 0,
      _ => value.CompareTo(default) < 0,
    };
#endif
}
#endif
