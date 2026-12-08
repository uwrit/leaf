// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using Xunit;

namespace IntegrationTests.Support
{
    /// <summary>
    /// Connection strings come from LEAF_IT_* environment variables (setup.sh writes them).
    /// A test whose variable is missing is skipped, unless LEAF_IT_REQUIRE_ALL=1 (as in CI),
    /// in which case it fails so a misconfigured run can't pass by skipping everything.
    /// </summary>
    public static class Db
    {
        public const string SqlServer = "LEAF_IT_SQLSERVER";
        public const string LeafDb = "LEAF_IT_LEAFDB";
        public const string PostgreSql = "LEAF_IT_POSTGRESQL";
        public const string MySql = "LEAF_IT_MYSQL";
        public const string MariaDb = "LEAF_IT_MARIADB";
        public const string Oracle = "LEAF_IT_ORACLE";

        public const int TimeoutSeconds = 60;

        public static string ConnectionString(string envVar)
        {
            var value = Environment.GetEnvironmentVariable(envVar);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
            if (Environment.GetEnvironmentVariable("LEAF_IT_REQUIRE_ALL") == "1")
            {
                throw new InvalidOperationException($"{envVar} is not set and LEAF_IT_REQUIRE_ALL=1");
            }
            Skip.If(true, $"{envVar} is not set; run src/server/IntegrationTests/setup.sh");
            return null;
        }
    }
}
