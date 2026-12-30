using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace TheNoseKnows
{
    /// <summary>
    /// Compares Defs as the objects they are. A Def's own hash is that of its name, worked out on every
    /// lookup, and the sets of listed Defs are asked many times in every scan.
    /// </summary>
    internal sealed class ByReference<T> : IEqualityComparer<T> where T : class
    {
        public static readonly ByReference<T> Instance = new ByReference<T>();

        public bool Equals(T x, T y) => ReferenceEquals(x, y);

        public int GetHashCode(T item) => RuntimeHelpers.GetHashCode(item);
    }
}
