using System.Diagnostics;
using System.Runtime.CompilerServices;
using JetBrains.Annotations;
using UnityEngine;
using NotNullAttribute = System.Diagnostics.CodeAnalysis.NotNullAttribute;
using DoesNotReturnAttribute = System.Diagnostics.CodeAnalysis.DoesNotReturnAttribute;
using DoesNotReturnIfAttribute = System.Diagnostics.CodeAnalysis.DoesNotReturnIfAttribute;

// The BCL has all of these since .NET 8, and a type's own static members win over extension members, so there they
// would never be called. That includes the overloads it lacks: ThrowIfNull(object) also takes a T, and a boxed IntPtr,
// which is never null.
#if !NET8_0_OR_GREATER
// ReSharper disable once CheckNamespace
namespace System;

/// <summary>
/// Provides polyfill extension members for exception throw helper methods that exist in newer .NET versions.
/// These extensions enable the same API surface as modern .NET while maintaining compatibility.
/// </summary>
public static class ThrowHelpers {
#region ArgumentNullException

    extension(ArgumentNullException) {
        /// <summary>
        /// Throws an <see cref="ArgumentNullException"/> if <paramref name="argument"/> is <see langword="null"/>.
        /// </summary>
        /// <param name="argument">The reference type argument to validate as non-null.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="argument"/> corresponds.</param>
        /// <exception cref="ArgumentNullException"><paramref name="argument"/> is <see langword="null"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        [ContractAnnotation("argument:null => halt")]
        public static void ThrowIfNull(
            [NotNull, NoEnumeration] object? argument,
            [CallerArgumentExpression(nameof(argument))] string? paramName = null
        ) {
            if (argument is null) {
                Throw(paramName);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentNullException"/> if <paramref name="argument"/> is <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">The type of the reference argument.</typeparam>
        /// <param name="argument">The reference type argument to validate as non-null.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="argument"/> corresponds.</param>
        /// <exception cref="ArgumentNullException"><paramref name="argument"/> is <see langword="null"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        [ContractAnnotation("argument:null => halt")]
        public static void ThrowIfNull<T>(
            [NotNull, NoEnumeration] T? argument,
            [CallerArgumentExpression(nameof(argument))] string? paramName = null
        ) where T : class {
            if (argument is null) {
                Throw(paramName);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentNullException"/> if <paramref name="argument"/> is <see langword="null"/>.
        /// </summary>
        /// <param name="argument">The <see cref="IntPtr"/> argument to validate as non-null.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="argument"/> corresponds.</param>
        /// <exception cref="ArgumentNullException"><paramref name="argument"/> is <see cref="IntPtr.Zero"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNull(
            IntPtr argument,
            [CallerArgumentExpression(nameof(argument))] string? paramName = null
        ) {
            if (argument == IntPtr.Zero) {
                Throw(paramName);
            }
        }

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void Throw(string? paramName) => throw new ArgumentNullException(paramName);
    }

#endregion

#region ArgumentException

    extension(ArgumentException) {
        /// <summary>
        /// Throws an <see cref="ArgumentException"/> if <paramref name="argument"/> is <see langword="null"/> or empty.
        /// </summary>
        /// <param name="argument">The string argument to validate.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="argument"/> corresponds.</param>
        /// <exception cref="ArgumentNullException"><paramref name="argument"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="argument"/> is empty.</exception>
        [StackTraceHidden, HideInCallstack]
        [ContractAnnotation("argument:null => halt")]
        public static void ThrowIfNullOrEmpty(
            [NotNull] string? argument,
            [CallerArgumentExpression(nameof(argument))] string? paramName = null
        ) {
            if (string.IsNullOrEmpty(argument)) {
                ThrowNullOrEmpty(argument, paramName);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentException"/> if <paramref name="argument"/> is <see langword="null"/>, empty, or consists only of white-space characters.
        /// </summary>
        /// <param name="argument">The string argument to validate.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="argument"/> corresponds.</param>
        /// <exception cref="ArgumentNullException"><paramref name="argument"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="argument"/> is empty or consists only of white-space characters.</exception>
        [StackTraceHidden, HideInCallstack]
        [ContractAnnotation("argument:null => halt")]
        public static void ThrowIfNullOrWhiteSpace(
            [NotNull] string? argument,
            [CallerArgumentExpression(nameof(argument))] string? paramName = null
        ) {
            if (string.IsNullOrWhiteSpace(argument)) {
                ThrowNullOrWhiteSpace(argument, paramName);
            }
        }

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowNullOrEmpty(string? argument, string? paramName) {
            ArgumentNullException.ThrowIfNull(argument, paramName);
            throw new ArgumentException("The value cannot be an empty string.", paramName);
        }

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowNullOrWhiteSpace(string? argument, string? paramName) {
            ArgumentNullException.ThrowIfNull(argument, paramName);
            throw new ArgumentException("The value cannot be an empty string or composed entirely of whitespace.", paramName);
        }
    }

#endregion

#region ArgumentOutOfRangeException

    extension(ArgumentOutOfRangeException) {
        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfZero(
            int value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value == 0) {
                ThrowZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfZero(
            long value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value == 0) {
                ThrowZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfZero(
            float value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value == 0) {
                ThrowZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfZero(
            double value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value == 0) {
                ThrowZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative.
        /// </summary>
        /// <param name="value">The argument to validate as non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegative(
            int value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value < 0) {
                ThrowNegative(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative.
        /// </summary>
        /// <param name="value">The argument to validate as non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegative(
            long value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value < 0) {
                ThrowNegative(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative.
        /// </summary>
        /// <param name="value">The argument to validate as non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegative(
            float value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value < 0) {
                ThrowNegative(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative.
        /// </summary>
        /// <param name="value">The argument to validate as non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegative(
            double value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value < 0) {
                ThrowNegative(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative or zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero and non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative or zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegativeOrZero(
            int value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value <= 0) {
                ThrowNegativeOrZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative or zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero and non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative or zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegativeOrZero(
            long value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value <= 0) {
                ThrowNegativeOrZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative or zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero and non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative or zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegativeOrZero(
            float value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value <= 0) {
                ThrowNegativeOrZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is negative or zero.
        /// </summary>
        /// <param name="value">The argument to validate as non-zero and non-negative.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative or zero.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNegativeOrZero(
            double value,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) {
            if (value <= 0) {
                ThrowNegativeOrZero(paramName, value);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is equal to <paramref name="other"/>.
        /// </summary>
        /// <typeparam name="T">The type of the arguments.</typeparam>
        /// <param name="value">The argument to validate as not equal to <paramref name="other"/>.</param>
        /// <param name="other">The value to compare against.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is equal to <paramref name="other"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfEqual<T>(
            T value,
            T other,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) where T : IEquatable<T> {
            if (value.Equals(other)) {
                ThrowEqual(paramName, value, other);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is not equal to <paramref name="other"/>.
        /// </summary>
        /// <typeparam name="T">The type of the arguments.</typeparam>
        /// <param name="value">The argument to validate as equal to <paramref name="other"/>.</param>
        /// <param name="other">The value to compare against.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not equal to <paramref name="other"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfNotEqual<T>(
            T value,
            T other,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) where T : IEquatable<T> {
            if (!value.Equals(other)) {
                ThrowNotEqual(paramName, value, other);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is greater than <paramref name="other"/>.
        /// </summary>
        /// <typeparam name="T">The type of the arguments.</typeparam>
        /// <param name="value">The argument to validate as less than or equal to <paramref name="other"/>.</param>
        /// <param name="other">The value to compare against.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is greater than <paramref name="other"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfGreaterThan<T>(
            T value,
            T other,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) where T : IComparable<T> {
            if (value.CompareTo(other) > 0) {
                ThrowGreater(paramName, value, other);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is greater than or equal to <paramref name="other"/>.
        /// </summary>
        /// <typeparam name="T">The type of the arguments.</typeparam>
        /// <param name="value">The argument to validate as less than <paramref name="other"/>.</param>
        /// <param name="other">The value to compare against.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is greater than or equal to <paramref name="other"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfGreaterThanOrEqual<T>(
            T value,
            T other,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) where T : IComparable<T> {
            if (value.CompareTo(other) >= 0) {
                ThrowGreaterEqual(paramName, value, other);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is less than <paramref name="other"/>.
        /// </summary>
        /// <typeparam name="T">The type of the arguments.</typeparam>
        /// <param name="value">The argument to validate as greater than or equal to <paramref name="other"/>.</param>
        /// <param name="other">The value to compare against.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is less than <paramref name="other"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfLessThan<T>(
            T value,
            T other,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) where T : IComparable<T> {
            if (value.CompareTo(other) < 0) {
                ThrowLess(paramName, value, other);
            }
        }

        /// <summary>
        /// Throws an <see cref="ArgumentOutOfRangeException"/> if <paramref name="value"/> is less than or equal to <paramref name="other"/>.
        /// </summary>
        /// <typeparam name="T">The type of the arguments.</typeparam>
        /// <param name="value">The argument to validate as greater than <paramref name="other"/>.</param>
        /// <param name="other">The value to compare against.</param>
        /// <param name="paramName">The name of the parameter with which <paramref name="value"/> corresponds.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is less than or equal to <paramref name="other"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIfLessThanOrEqual<T>(
            T value,
            T other,
            [CallerArgumentExpression(nameof(value))] string? paramName = null
        ) where T : IComparable<T> {
            if (value.CompareTo(other) <= 0) {
                ThrowLessEqual(paramName, value, other);
            }
        }

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowZero<T>(string? paramName, T value) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be a non-zero value.");

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowNegative<T>(string? paramName, T value) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be a non-negative value.");

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowNegativeOrZero<T>(string? paramName, T value) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be a non-negative and non-zero value.");

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowEqual<T>(string? paramName, T value, T other) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must not be equal to '{other}'.");

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowNotEqual<T>(string? paramName, T value, T other) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be equal to '{other}'.");

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowGreater<T>(string? paramName, T value, T other) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be less than or equal to '{other}'.");

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowGreaterEqual<T>(string? paramName, T value, T other) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be less than '{other}'.");

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowLess<T>(string? paramName, T value, T other) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be greater than or equal to '{other}'.");

        [DoesNotReturn]
        [StackTraceHidden, HideInCallstack]
        private static void ThrowLessEqual<T>(string? paramName, T value, T other) =>
            throw new ArgumentOutOfRangeException(paramName, value, $"{paramName} ('{value}') must be greater than '{other}'.");
    }

#endregion

#region ObjectDisposedException

    extension(ObjectDisposedException) {
        /// <summary>
        /// Throws an <see cref="ObjectDisposedException"/> if the specified <paramref name="condition"/> is <see langword="true"/>.
        /// </summary>
        /// <param name="condition">The condition to evaluate.</param>
        /// <param name="instance">The object whose type's full name should be included in the exception message.</param>
        /// <exception cref="ObjectDisposedException"><paramref name="condition"/> is <see langword="true"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIf(
            [DoesNotReturnIf(true)] bool condition,
            object instance
        ) {
            if (condition) {
                ThrowObjectDisposed(instance);
            }
        }

        /// <summary>
        /// Throws an <see cref="ObjectDisposedException"/> if the specified <paramref name="condition"/> is <see langword="true"/>.
        /// </summary>
        /// <param name="condition">The condition to evaluate.</param>
        /// <param name="type">The type whose full name should be included in the exception message.</param>
        /// <exception cref="ObjectDisposedException"><paramref name="condition"/> is <see langword="true"/>.</exception>
        [StackTraceHidden, HideInCallstack]
        public static void ThrowIf(
            [DoesNotReturnIf(true)] bool condition,
            Type type
        ) {
            if (condition) {
                ThrowObjectDisposed(type);
            }
        }

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowObjectDisposed(object instance) =>
            throw new ObjectDisposedException(instance.GetType().FullName);

        [StackTraceHidden, HideInCallstack]
        [DoesNotReturn]
        private static void ThrowObjectDisposed(Type type) =>
            throw new ObjectDisposedException(type.FullName);
    }

#endregion
}
#endif
