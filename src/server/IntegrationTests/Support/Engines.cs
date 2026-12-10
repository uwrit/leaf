// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using Microsoft.Extensions.Options;
using Model.Cohort;
using Model.Compiler;
using Model.Compiler.SqlBuilder;
using Model.Options;
using Services.Cohort;
using Services.Compiler;
using Services.Compiler.SqlBuilder;
using Services.Startup;

namespace IntegrationTests.Support
{
    /// <summary>
    /// The services Leaf registers for each clinical database engine
    /// (see StartupExtensions.Services.cs), plus engine-specific test SQL.
    /// </summary>
    public sealed class EngineProfile
    {
        public string Name { get; init; }
        public string EnvVar { get; init; }
        public Func<ISqlProviderQueryExecutor> Executor { get; init; }
        public Func<ISqlDialect> Dialect { get; init; }
        public Func<ICachedCohortFetcher, ISqlDialect, IOptions<CompilerOptions>, ICachedCohortPreparer> Preparer { get; init; }

        /// <summary>What Leaf's startup does to this engine's connection string before using it.</summary>
        public Func<string, string> PrepareConnectionString { get; init; } = cs => cs;

        /// <summary>Suffix that makes a bare SELECT valid (Oracle needs FROM DUAL).</summary>
        public string FromDual { get; init; } = "";

        public override string ToString() => Name;
    }

    public static class Engines
    {
        public static readonly EngineProfile SqlServer = new()
        {
            Name = "SqlServer",
            EnvVar = Db.SqlServer,
            Executor = () => new SqlServerQueryExecutor(),
            Dialect = () => new TSqlDialect(),
            Preparer = (f, d, o) => new SqlServerCachedCohortPreparer(f, d, o),
            PrepareConnectionString = cs => SqlServerConnectionString.WithLegacyEncryptionDefaults(cs).ConnectionString,
        };

        public static readonly EngineProfile PostgreSql = new()
        {
            Name = "PostgreSql",
            EnvVar = Db.PostgreSql,
            Executor = () => new PostgreSqlQueryExecutor(),
            Dialect = () => new PostgreSqlDialect(),
            Preparer = (f, d, o) => new PostgreSqlCachedCohortPreparer(f, d, o),
        };

        public static readonly EngineProfile MySql = new()
        {
            Name = "MySql",
            EnvVar = Db.MySql,
            Executor = () => new MySqlQueryExecutor(),
            Dialect = () => new MySqlDialect(),
            Preparer = (f, d, o) => new MySqlCachedCohortPreparer(f, d, o),
            PrepareConnectionString = cs => MySqlConnectionString.WithCurrentSslModeNames(cs).ConnectionString,
        };

        public static readonly EngineProfile MariaDb = new()
        {
            Name = "MariaDb",
            EnvVar = Db.MariaDb,
            Executor = () => new MariaDbQueryExecutor(),
            Dialect = () => new MariaDbDialect(),
            Preparer = (f, d, o) => new MariaDbCachedCohortPreparer(f, d, o),
            PrepareConnectionString = cs => MySqlConnectionString.WithCurrentSslModeNames(cs).ConnectionString,
        };

        public static readonly EngineProfile Oracle = new()
        {
            Name = "Oracle",
            EnvVar = Db.Oracle,
            Executor = () => new OracleQueryExecutor(),
            Dialect = () => new PlSqlDialect(),
            Preparer = (f, d, o) => new OracleCachedCohortPreparer(f, d, o),
            PrepareConnectionString = cs => OracleConnectionString.WithManagedDriverKeywords(cs).ConnectionString,
            FromDual = " FROM DUAL",
        };
    }
}
