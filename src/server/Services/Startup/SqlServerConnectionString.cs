// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System.Data.Common;

namespace Services.Startup
{
    /// <summary>
    /// Keeps existing SQL Server connection strings connecting the way they did before Leaf
    /// moved from System.Data.SqlClient to Microsoft.Data.SqlClient.
    ///
    /// System.Data.SqlClient defaulted to Encrypt=False and validated the server's certificate
    /// only when Encrypt=True. Microsoft.Data.SqlClient defaults to Encrypt=True, and validates
    /// the certificate whenever the connection is encrypted, including when the server forces
    /// encryption. Many SQL Servers use a self-signed certificate, so a connection string that
    /// sets neither option could stop connecting after an upgrade.
    /// </summary>
    public static class SqlServerConnectionString
    {
        public const string LegacyDefaults = "Encrypt=False;TrustServerCertificate=True";

        /// <summary>
        /// If the connection string doesn't set Encrypt, adds System.Data.SqlClient's old behavior:
        /// Encrypt=False, plus TrustServerCertificate=True unless the string sets it. A connection
        /// string that sets Encrypt is returned unchanged.
        /// </summary>
        /// <returns>The connection string to use, and whether the old defaults were added.</returns>
        public static (string ConnectionString, bool AddedLegacyDefaults) WithLegacyEncryptionDefaults(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return (connectionString, false);
            }

            var parsed = new DbConnectionStringBuilder { ConnectionString = connectionString };
            if (parsed.ContainsKey("Encrypt"))
            {
                return (connectionString, false);
            }

            var trustSet = parsed.ContainsKey("TrustServerCertificate") || parsed.ContainsKey("Trust Server Certificate");
            var defaults = trustSet ? "Encrypt=False" : LegacyDefaults;

            return ($"{connectionString.TrimEnd(';', ' ')};{defaults}", true);
        }

        public static string LegacyDefaultsWarning(string name) =>
            $"The {name} connection string doesn't set Encrypt, so Leaf is using the defaults of its previous " +
            $"SQL Server driver ({LegacyDefaults}): only the login is encrypted unless the server requires " +
            "encryption, and the server's certificate isn't validated. To encrypt every connection, add Encrypt=True " +
            "to the connection string (with TrustServerCertificate=True only if the server's certificate isn't trusted).";
    }
}
