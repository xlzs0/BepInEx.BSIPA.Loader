#nullable enable
using System;
using System.IO;
using System.Collections.Generic;
using Version = Hive.Versioning.Version;

namespace IPA.Utilities
{
    /// <summary>
    /// A class providing static utility functions that in any other language would just *exist*.
    /// </summary>
    public static class Utils
    {
        /// <summary>
        /// Gets a path relative to the provided folder.
        /// </summary>
        /// <param name="file">the file to relativize</param>
        /// <param name="folder">the source folder</param>
        /// <returns>a path to get from <paramref name="folder"/> to <paramref name="file"/></returns>
        public static string GetRelativePath(string file, string folder)
        {
            if (file is null)
                throw new ArgumentNullException(nameof(file));
            if (folder is null)
                throw new ArgumentNullException(nameof(folder));

            var pathUri = new Uri(file);
            // Folders must end in a slash
            if (!folder.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                folder += Path.DirectorySeparatorChar;
            }
            var folderUri = new Uri(folder);
            return Uri.UnescapeDataString(folderUri.MakeRelativeUri(pathUri).ToString().Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>
        /// Whether you can safely use <see cref="DateTime.Now"/> without Mono throwing a fit.
        /// </summary>
        /// <value><see langword="true"/> if you can use <see cref="DateTime.Now"/> safely, <see langword="false"/> otherwise</value>
        public static bool CanUseDateTimeNowSafely { get; private set; } = true;
        private static bool DateTimeSafetyUnknown = true;

        /// <summary>
        /// Returns <see cref="DateTime.Now"/> if supported, otherwise <see cref="DateTime.UtcNow"/>.
        /// </summary>
        /// <returns>the current <see cref="DateTime"/> if supported, otherwise some indeterminant increasing value.</returns>
        public static DateTime CurrentTime()
        {
            if (DateTimeSafetyUnknown)
            {
                var time = DateTime.MinValue;
                try
                {
                    time = DateTime.Now;
                }
                catch (TimeZoneNotFoundException)
                { // Mono did a fucky wucky and we need to avoid this call
                    CanUseDateTimeNowSafely = false;
                }
                DateTimeSafetyUnknown = false;
                return time;
            }
            else
            {
                if (CanUseDateTimeNowSafely) return DateTime.Now;
                else return DateTime.UtcNow; // return MinValue as a fallback
            }
        }

        /// <summary>
        /// Compares a pair of <see cref="Version"/>s ignoring both the prerelease and build fields.
        /// </summary>
        /// <param name="l">the left value</param>
        /// <param name="r">the right value</param>
        /// <returns>&lt; 0 if l is less than r, 0 if they are equal in the numeric portion, or &gt; 0 if l is greater than r</returns>
        public static int VersionCompareNoPrerelease(Version l, Version r)
        {
            if (l is null) throw new ArgumentNullException(nameof(l));
            if (r is null) throw new ArgumentNullException(nameof(r));

            var cmpVal = l.Major.CompareTo(r.Major);
            if (cmpVal != 0) return cmpVal;
            cmpVal = l.Minor.CompareTo(r.Minor);
            if (cmpVal != 0) return cmpVal;
            cmpVal = l.Patch.CompareTo(r.Patch);
            return cmpVal;
        }

        /// <summary>
        /// An object used to manage scope guards.
        /// </summary>
        /// <example>
        /// <code>
        /// using var _ = new Utils.ScopeGuardObject(() => RunOnScopeExit(value));
        /// </code>
        /// </example>
        /// <seealso cref="ScopeGuard(Action)"/>
        public readonly struct ScopeGuardObject(Action action) : IDisposable
        {
            /// <summary>
            /// Creates a new scope guard that will invoke <paramref name="action"/> when disposed.
            /// </summary>
            /// <param name="action">the action to run on dispose</param>
            readonly void IDisposable.Dispose()
                => action?.Invoke();
        }

        /// <summary>
        /// Creates a scope guard for a given <see cref="Action"/>.
        /// </summary>
        /// <param name="action">the <see cref="Action"/> to run on dispose</param>
        /// <returns>a <see cref="ScopeGuardObject"/> that will run <paramref name="action"/> on disposal</returns>
        /// <example>
        /// <code>
        /// using var _ = Utils.ScopeGuard(() => RunOnScopeExit(value));
        /// </code>
        /// </example>
        public static ScopeGuardObject ScopeGuard(Action action)
            => new(action);

        /// <summary>
        /// Deconstructs a <see cref="KeyValuePair{TKey, TValue}"/> as its key and value.
        /// </summary>
        /// <typeparam name="TKey">The type of the key.</typeparam>
        /// <typeparam name="TValue">The type of the value.</typeparam>
        /// <param name="kvp">The <see cref="KeyValuePair{TKey, TValue}"/> to deconstruct.</param>
        /// <param name="key">The key in <paramref name="kvp"/>.</param>
        /// <param name="value">The value in <paramref name="kvp"/>.</param>
        public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> kvp, out TKey key, out TValue value)
            => (key, value) = (kvp.Key, kvp.Value);
    }
}
