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
    /// Keeps Oracle connection strings written for System.Data.OracleClient, Leaf's previous Oracle
    /// driver, working with Oracle's managed driver, which rejects some of the old keywords.
    /// </summary>
    public static class OracleConnectionString
    {
        /// <summary>
        /// Removes or renames keywords the managed driver doesn't accept, where its behavior stays
        /// the same. Integrated Security=true has no direct equivalent, so it is left in place
        /// (the driver then refuses it) and reported.
        /// </summary>
        /// <returns>The connection string to use, and a description of each change or problem (empty if none).</returns>
        public static (string ConnectionString, IReadOnlyList<string> Changes) WithManagedDriverKeywords(string connectionString)
        {
            var changes = new List<string>();
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return (connectionString, changes);
            }

            var parsed = new DbConnectionStringBuilder { ConnectionString = connectionString };
            var changed = false;
            foreach (var key in parsed.Keys.Cast<string>().ToList())
            {
                var value = parsed[key]?.ToString()?.Trim();
                switch (Normalize(key))
                {
                    case "unicode":
                        parsed.Remove(key);
                        changed = true;
                        changes.Add($"removed Unicode={value} (the driver always uses Unicode)");
                        break;
                    case "omitoracleconnectionname":
                        parsed.Remove(key);
                        changed = true;
                        changes.Add($"removed Omit Oracle Connection Name={value} (it only applied to distributed transactions, which Leaf doesn't use)");
                        break;
                    case "loadbalancetimeout":
                        parsed.Remove(key);
                        if (!parsed.Keys.Cast<string>().Any(k => Normalize(k) == "connectionlifetime"))
                        {
                            parsed["Connection Lifetime"] = value;
                        }
                        changed = true;
                        changes.Add($"replaced Load Balance Timeout={value} with Connection Lifetime={value}, its other name");
                        break;
                    case "integratedsecurity" when IsFalse(value):
                        parsed.Remove(key);
                        changed = true;
                        changes.Add($"removed Integrated Security={value}, the default");
                        break;
                    case "integratedsecurity":
                        changes.Add($"Integrated Security={value} isn't supported; to sign in as the operating system user, use User Id=/ and no password instead");
                        break;
                }
            }

            return (changed ? parsed.ConnectionString : connectionString, changes);
        }

        static string Normalize(string key) =>
            new string(key.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();

        static bool IsFalse(string value) =>
            string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "no", StringComparison.OrdinalIgnoreCase);

        public static string ChangesWarning(string name, IEnumerable<string> changes) =>
            $"The {name} connection string has settings that Leaf's Oracle driver (Oracle.ManagedDataAccess) doesn't accept: " +
            string.Join("; ", changes) + ". Update the connection string to match.";
    }
}
