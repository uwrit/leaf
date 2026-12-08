// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace IntegrationTests.Support
{
    /// <summary>
    /// Culture- and time-zone-independent text for values and errors, so snapshots
    /// are identical on every machine.
    /// </summary>
    public static class Format
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // Some drivers format values with the current culture (MySql.Data's GetString on a
        // date, for one), so pin it; otherwise snapshots would depend on the machine.
        [ModuleInitializer]
        internal static void UseInvariantCulture()
        {
            CultureInfo.DefaultThreadCurrentCulture = Inv;
            CultureInfo.DefaultThreadCurrentUICulture = Inv;
            CultureInfo.CurrentCulture = Inv;
            CultureInfo.CurrentUICulture = Inv;
        }

        public static string Value(object value)
        {
            return value switch
            {
                null => "null",
                DBNull => "DBNull",
                string s => $"\"{Escape(s)}\"",
                DateTime d => $"{d.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", Inv).TrimEnd('.')} ({d.Kind})",
                DateTimeOffset d => d.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF zzz", Inv),
                TimeSpan t => t.ToString("c", Inv),
                double d => d.ToString("R", Inv),
                float f => f.ToString("R", Inv),
                byte[] bytes => "0x" + Convert.ToHexString(bytes),
                IFormattable f => f.ToString(null, Inv),
                _ => value.ToString()
            };
        }

        // Keep snapshots plain ASCII: escape anything outside printable ASCII as \uXXXX.
        static string Escape(string s)
        {
            var output = new StringBuilder(s.Length);
            foreach (var c in s)
            {
                if (c >= ' ' && c <= '~' && c != '\\')
                {
                    output.Append(c);
                }
                else
                {
                    output.Append($"\\u{(int)c:X4}");
                }
            }
            return output.ToString();
        }

        public static string Typed(object value)
        {
            if (value == null || value is DBNull) return Value(value);
            return $"{value.GetType().Name} {Value(value)}";
        }

        /// <summary>
        /// Exception type and the first sentence of its message (later sentences can carry
        /// OS-specific hints). Messages from the database server stay stable across driver
        /// versions; a change here is worth a look.
        /// </summary>
        public static string Error(Exception ex)
        {
            ex = Unwrap(ex);
            var message = (ex.Message ?? "").Split('\n').First().Trim();
            var sentenceEnd = message.IndexOf(". ", StringComparison.Ordinal);
            if (sentenceEnd >= 0)
            {
                message = message[..(sentenceEnd + 1)];
            }
            return $"error {ex.GetType().Name}: {Escape(message)}";
        }

        /// <summary>Exception type only, for compact tables.</summary>
        public static string ErrorType(Exception ex) => $"!{Unwrap(ex).GetType().Name}";

        static Exception Unwrap(Exception ex)
        {
            while (ex is AggregateException agg && agg.InnerExceptions.Count == 1)
            {
                ex = agg.InnerException;
            }
            while (ex is TypeInitializationException && ex.InnerException != null)
            {
                ex = ex.InnerException;
            }
            return ex;
        }
    }
}
