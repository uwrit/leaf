// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;

namespace Services.Startup
{
    /// <summary>
    /// Keeps MySQL and MariaDB connection strings that set SslMode working after Leaf moved from
    /// MySql.Data 8.0.28 to 26.10. The newer driver rejects SslMode=None, which it now calls
    /// Disabled, and the misspelled SslMode=Prefered, now Preferred. 8.0.28 rejected Disabled,
    /// so no value that turns TLS off worked with both.
    /// </summary>
    public static class MySqlConnectionString
    {
        static readonly Dictionary<string, string> RenamedSslModes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["None"] = "Disabled",
            ["Prefered"] = "Preferred",
        };

        /// <summary>
        /// If the connection string sets SslMode to a name the driver no longer accepts, replaces
        /// it with the current name for the same setting. Any other connection string is
        /// returned unchanged.
        /// </summary>
        /// <returns>The connection string to use, and the SslMode it replaced and used instead (both null if unchanged).</returns>
        public static (string ConnectionString, string OldSslMode, string NewSslMode) WithCurrentSslModeNames(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return (connectionString, null, null);
            }

            var parsed = new DbConnectionStringBuilder { ConnectionString = connectionString };
            var key = parsed.Keys.Cast<string>().LastOrDefault(IsSslMode);
            var value = key == null ? null : parsed[key]?.ToString()?.Trim();
            if (value == null || !RenamedSslModes.TryGetValue(value, out var renamed))
            {
                return (connectionString, null, null);
            }

            parsed[key] = renamed;
            return (parsed.ConnectionString, value, renamed);
        }

        // MySql.Data accepts "SslMode", "Ssl Mode" and "Ssl-Mode", in any case.
        static bool IsSslMode(string key) =>
            string.Equals(new string(key.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()), "sslmode", StringComparison.OrdinalIgnoreCase);

        public static string RenamedSslModeWarning(string name, string oldSslMode, string newSslMode) =>
            $"The {name} connection string sets SslMode={oldSslMode}, which Leaf's MySQL driver no longer accepts, " +
            $"so Leaf is using SslMode={newSslMode}, which means the same. Change the connection string to SslMode={newSslMode}.";
    }
}
