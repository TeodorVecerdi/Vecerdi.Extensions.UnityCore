// The BCL has both since .NET 5, and a type's own static members win over extension members, so there they would
// never be called.
#if !NET5_0_OR_GREATER
// ReSharper disable once CheckNamespace

namespace System;

/// <summary>
/// Provides Enum polyfills that mirror the modern .NET API surface.
/// </summary>
public static class EnumExtensions {
    extension(Enum) {
        /// <summary>Retrieves an array of the values of the constants in a specified enumeration type.</summary>
        /// <typeparam name="TEnum">The enumeration type.</typeparam>
        /// <returns>An array that contains the values of the constants in <typeparamref name="TEnum"/>.</returns>
        /// <remarks>
        /// The runtime's implementation reads the values as the underlying type and copies into a
        /// <typeparamref name="TEnum"/> array, because its internal accessor hands back the underlying-typed
        /// array. The public API has no such indirection: <see cref="Enum.GetValues(Type)"/> already returns
        /// an array whose runtime type is <typeparamref name="TEnum"/>[], so the cast is enough and the copy
        /// would be pure overhead.
        /// </remarks>
        public static TEnum[] GetValues<TEnum>() where TEnum : struct, Enum {
            return (TEnum[])Enum.GetValues(typeof(TEnum));
        }

        /// <summary>Retrieves an array of the names of the constants in a specified enumeration type.</summary>
        /// <typeparam name="TEnum">The enumeration type.</typeparam>
        /// <returns>An array that contains the names of the constants in <typeparamref name="TEnum"/>.</returns>
        /// <remarks>
        /// The runtime's implementation dispatches on the underlying type to reach a cached names array and
        /// then clones it, because handing out the cache would let a caller mutate it. Forwarding to
        /// <see cref="Enum.GetNames(Type)"/> inherits that defensive copy — it returns a fresh array on every
        /// call — so neither the dispatch nor a second clone buys anything here.
        /// </remarks>
        public static string[] GetNames<TEnum>() where TEnum : struct, Enum {
            return Enum.GetNames(typeof(TEnum));
        }
    }
}
#endif
