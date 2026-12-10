// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using IntegrationTests.Support;
using Microsoft.Extensions.Options;
using Model.Cohort;
using Model.Compiler;
using Model.Compiler.PanelSqlCompiler;
using Model.Options;
using Newtonsoft.Json;
using Services.Cohort;
using Xunit;

namespace IntegrationTests
{
    /// <summary>
    /// Runs Leaf's clinical database code (query executor, data reader, cached cohort
    /// preparer, demographics compiler and executor) against a real database, and records
    /// the results in Snapshots/. Each engine gets a subclass at the bottom of this file.
    /// Seed data: Seed/*.sql.
    /// </summary>
    public abstract class ClinicalDbTests
    {
        protected abstract EngineProfile Engine { get; }

        protected string ConnectionString => Engine.PrepareConnectionString(Db.ConnectionString(Engine.EnvVar));

        /// <summary>
        /// What the driver reports for each column type, and what each ILeafDbDataReader
        /// getter Leaf uses returns for it (! marks an exception).
        /// </summary>
        [Fact]
        public async Task ColumnTypes()
        {
            var connStr = ConnectionString;
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: SELECT * FROM leaf_it_types (row 1 has values, row 2 is all NULL)");
            output.AppendLine("# column | DataTypeName | .NET DataType | Leaf type");
            output.AppendLine("#   row: GetNullableObject | GetNullableString | GetNullableInt | GetNullableDateTime | GetNullableCoercibleBoolean | GetNullableCoercibleGuid");

            try
            {
                var reader = await Engine.Executor().ExecuteReaderAsync(
                    connStr, "SELECT * FROM leaf_it_types ORDER BY id", Db.TimeoutSeconds, CancellationToken.None);
                try
                {
                    var columns = reader.GetColumnSchema().ToArray();
                    var cells = columns.Select(_ => new StringBuilder()).ToArray();

                    while (reader.Read())
                    {
                        var id = Format.Value(reader.GetNullableObject(0));
                        for (var i = 1; i < columns.Length; i++)
                        {
                            cells[i].AppendLine(
                                $"  {id}: {TryText(() => Format.Typed(reader.GetNullableObject(i)))}" +
                                $" | str {Try(() => reader.GetNullableString(i))}" +
                                $" | int {Try(() => reader.GetNullableInt(i))}" +
                                $" | date {Try(() => reader.GetNullableDateTime(i))}" +
                                $" | bool {Try(() => reader.GetNullableCoercibleBoolean(i))}" +
                                $" | guid {Try(() => reader.GetNullableCoercibleGuid(i))}");
                        }
                    }

                    for (var i = 1; i < columns.Length; i++)
                    {
                        var c = columns[i];
                        output.AppendLine($"{c.ColumnName} | {c.DataTypeName} | {c.DataType?.FullName} | {Model.Schema.SqlFieldType.LeafDataType(c)}");
                        output.Append(cells[i]);
                    }
                }
                finally
                {
                    await reader.CloseAsync();
                }
            }
            catch (Exception ex)
            {
                output.AppendLine(Format.Error(ex));
            }

            Snapshot.Match($"{Engine.Name}.ColumnTypes", output.ToString());
        }

        static readonly (string Label, string Column, object Value)[] ParameterProbes =
        {
            ("Guid", "p_guid", Guid.Parse("6f9619ff-8b86-d011-b42d-00c04fc964ff")),
            ("Boolean", "p_bool", true),
            ("DateTime", "p_datetime", new DateTime(2001, 2, 3, 4, 5, 6)),
            ("DateTime, date column", "p_date", new DateTime(2001, 2, 3)),
            ("String", "p_string", "abc"),
            ("Int32", "p_int", 42),
            ("Decimal", "p_decimal", 12.345m),
            ("Double", "p_double", 1.5),
        };

        /// <summary>
        /// How each .NET parameter type Leaf may send is bound: whether it matches the seeded
        /// row of the same type, and what the server echoes back. Leaf sends Guid (query id),
        /// Boolean (IsIdentified/IsResearch/IsQI) and DateTime (dataset date bounds).
        /// </summary>
        [Fact]
        public async Task Parameters()
        {
            var connStr = ConnectionString;
            var param = Engine.Dialect().ToSqlParamName("v");
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: parameters named as ISqlDialect.ToSqlParamName does ({param})");

            foreach (var (label, column, value) in ParameterProbes)
            {
                output.AppendLine($"{label} {Format.Value(value)}");
                var parameters = new[] { new QueryParameter("v", value) };

                var filter = $"SELECT COUNT(*) AS n FROM leaf_it_params WHERE {column} = {param}";
                output.AppendLine($"  rows where {column} = {param}: {await Scalar(connStr, filter, parameters)}");

                var echo = $"SELECT {param} AS v{Engine.FromDual}";
                output.AppendLine($"  echo: {await Scalar(connStr, echo, parameters)}");
            }

            Snapshot.Match($"{Engine.Name}.Parameters", output.ToString());
        }

        static readonly DateIncrementType[] DateIncrements =
        {
            DateIncrementType.Minute, DateIncrementType.Hour, DateIncrementType.Day,
            DateIncrementType.Week, DateIncrementType.Month, DateIncrementType.Year,
        };

        /// <summary>
        /// ISqlDialect.DateAdd for each increment, applied to P1's birth_date (1970-01-15).
        /// Leaf uses it for date ranges relative to today ("in the last 30 days") and for the
        /// time allowed between sequential panels ("within 2 weeks of").
        /// </summary>
        [Fact]
        public async Task DateAdd()
        {
            var connStr = ConnectionString;
            var dialect = Engine.Dialect();
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: ISqlDialect.DateAdd(increment, n, birth_date) for P1, born 1970-01-15 00:00:00");

            foreach (var increment in DateIncrements)
            {
                foreach (var n in new[] { 1, -100 })
                {
                    var expression = dialect.DateAdd(increment, n, "birth_date");
                    var sql = $"SELECT {expression} AS v FROM leaf_it_person WHERE person_id = 'P1'";
                    output.AppendLine($"{increment} {n}: {expression}");
                    output.AppendLine($"  {await Scalar(connStr, sql, Array.Empty<QueryParameter>())}");
                }
            }

            Snapshot.Match($"{Engine.Name}.DateAdd", output.ToString());
        }

        /// <summary>
        /// The two GetNullableCoercibleBoolean overloads on each column type. DemographicsExecutor
        /// reads the married, Hispanic and deceased flags with the int? overload (the column is
        /// optional), so it should read a column exactly as the int overload does.
        /// </summary>
        [Fact]
        public async Task CoercibleBoolean()
        {
            var connStr = ConnectionString;
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: SELECT * FROM leaf_it_types (row 1 has values, row 2 is all NULL)");
            output.AppendLine("#   row: GetNullableCoercibleBoolean(int) | GetNullableCoercibleBoolean(int?)");

            try
            {
                var reader = await Engine.Executor().ExecuteReaderAsync(
                    connStr, "SELECT * FROM leaf_it_types ORDER BY id", Db.TimeoutSeconds, CancellationToken.None);
                try
                {
                    var columns = reader.GetColumnSchema().ToArray();
                    var cells = columns.Select(_ => new StringBuilder()).ToArray();

                    while (reader.Read())
                    {
                        var id = Format.Value(reader.GetNullableObject(0));
                        for (var i = 1; i < columns.Length; i++)
                        {
                            int? index = i;
                            cells[i].AppendLine(
                                $"  {id}: int {Try(() => reader.GetNullableCoercibleBoolean(i))}" +
                                $" | int? {Try(() => reader.GetNullableCoercibleBoolean(index))}");
                        }
                    }

                    for (var i = 1; i < columns.Length; i++)
                    {
                        output.AppendLine(columns[i].ColumnName);
                        output.Append(cells[i]);
                    }
                }
                finally
                {
                    await reader.CloseAsync();
                }
            }
            catch (Exception ex)
            {
                output.AppendLine(Format.Error(ex));
            }

            Snapshot.Match($"{Engine.Name}.CoercibleBoolean", output.ToString());
        }

        // The demographics query a site might configure, against Seed/*.sql's leaf_it_person.
        const string PersonQuery =
            "SELECT person_id AS personId, postal_code AS addressPostalCode, state AS addressState, " +
            "ethnicity, gender, language, marital_status AS maritalStatus, race, religion, " +
            "is_married AS marriedBoolean, is_hispanic AS hispanicBoolean, is_deceased AS deceasedBoolean, " +
            "birth_date AS birthDate, death_date AS deceasedDateTime, name, mrn " +
            "FROM leaf_it_person";

        /// <summary>
        /// The full demographics path for a cached cohort: the engine's cohort preparer builds a
        /// temp table, DemographicSqlCompiler builds the query, and DemographicsExecutor runs it,
        /// validates the result schema and reads every row.
        /// </summary>
        [Fact]
        public async Task Demographics()
        {
            var connStr = ConnectionString;
            var preparer = Engine.Preparer(new FakeCohortFetcher(), Engine.Dialect(), CompilerOptions());
            var output = await RunDemographics(connStr, preparer);
            Snapshot.Match($"{Engine.Name}.Demographics", output);
        }

        // A dynamic dataset a site might configure: a timestamp column, a date column (the same
        // seeded date on every row), PHI that Leaf masks when de-identifying, and a field that isn't PHI.
        const string DynamicDatasetSql =
            "SELECT p.person_id AS personId, p.state AS state, p.name AS name, " +
            "p.birth_date AS birthDate, t.c_date AS visitDate " +
            "FROM leaf_it_person p CROSS JOIN leaf_it_types t WHERE t.id = 1";

        static readonly DynamicDatasetQuerySchemaFieldRecord[] DynamicDatasetFields =
        {
            // The admin dataset editor requires personId to be PHI and masked.
            new() { Name = "personId", Type = "String", Required = true, Phi = true, Mask = true },
            new() { Name = "state", Type = "String" },
            new() { Name = "name", Type = "String", Phi = true, Mask = true },
            new() { Name = "birthDate", Type = "DateTime", Phi = true, Mask = true },
            new() { Name = "visitDate", Type = "DateTime", Phi = true, Mask = true },
        };

        /// <summary>
        /// A dynamic dataset through DatasetSqlCompiler and DatasetExecutor, identified and
        /// de-identified, serialized the way the API sends it. Dynamic datasets keep each value
        /// as the .NET type the driver returns, and de-identification shifts DateTime values.
        /// </summary>
        [Fact]
        public async Task DynamicDataset()
        {
            var connStr = ConnectionString;
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: dynamic dataset for the exported cohort members (P1, P3), as the API serializes it");

            foreach (var identified in new[] { true, false })
            {
                output.AppendLine(identified ? "## identified" : "## de-identified (dates shifted by up to 365 days, PHI strings masked)");
                var log = new CapturingLogger<DatasetExecutor>();
                try
                {
                    var preparer = Engine.Preparer(new FakeCohortFetcher(), Engine.Dialect(), CompilerOptions());
                    var compiler = new DatasetSqlCompiler(new ContextParametersOnly(), Engine.Dialect(), preparer, CompilerOptions());
                    var context = new DatasetCompilerContext
                    {
                        QueryContext = new QueryContext { QueryId = TestCohort.QueryId, Pepper = TestCohort.Pepper },
                        DatasetQuery = new DynamicDatasetQuery
                        {
                            Id = Guid.Parse("d1d1d1d1-0000-0000-0000-000000000001"),
                            Shape = Shape.Dynamic,
                            SqlStatement = DynamicDatasetSql,
                            Schema = new DynamicDatasetQuerySchema { Fields = DynamicDatasetFields },
                        },
                    };
                    var execution = await compiler.BuildDatasetSql(context);

                    var deidentification = new DeidentificationOptions();
                    deidentification.Patient.Enabled = true;
                    deidentification.Patient.DateShifting.WithIncrement("DAY");
                    deidentification.Patient.DateShifting.LowerBound = -365;
                    deidentification.Patient.DateShifting.UpperBound = 365;

                    var executor = new DatasetExecutor(
                        new IdentifiedUser { Identified = identified },
                        Engine.Executor(),
                        log,
                        Options.Create(new ClinDbOptions { ConnectionString = connStr, DefaultTimeout = Db.TimeoutSeconds }),
                        Options.Create(deidentification));
                    var dataset = await executor.ExecuteDatasetAsync(execution, CancellationToken.None);

                    var rows = dataset.Results.OrderBy(r => r.Key).SelectMany(r => r.Value).ToArray();
                    var types = rows.Cast<IDictionary<string, object>>().First()
                        .Where(kv => kv.Value != null)
                        .Select(kv => $"{kv.Key} {kv.Value.GetType().Name}");
                    output.AppendLine($"types: {string.Join(", ", types)}");
                    foreach (var row in rows)
                    {
                        // Startup.cs serializes API responses with these settings.
                        output.AppendLine(JsonConvert.SerializeObject(row, new JsonSerializerSettings
                        {
                            NullValueHandling = NullValueHandling.Ignore,
                            DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                        }));
                    }
                }
                catch (Exception ex)
                {
                    output.AppendLine(Format.Error(ex));
                }

                foreach (var message in log.Messages)
                {
                    output.AppendLine($"log {message}");
                }
            }

            Snapshot.Match($"{Engine.Name}.DynamicDataset", output.ToString());
        }

        protected static IOptions<CompilerOptions> CompilerOptions() =>
            Options.Create(new CompilerOptions { AppDb = "LeafDB", FieldPersonId = "personId" });

        protected async Task<string> RunDemographics(string connStr, ICachedCohortPreparer preparer)
        {
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: demographics for cohort P1 (exported), P2, P3 (exported, all NULL); P4 not in cohort");
            var log = new CapturingLogger<DemographicsExecutor>();

            try
            {
                var compiler = new DemographicSqlCompiler(new ContextParametersOnly(), preparer);
                var context = new DemographicCompilerContext
                {
                    QueryContext = new QueryContext { QueryId = TestCohort.QueryId, Pepper = TestCohort.Pepper },
                    DemographicQuery = new DemographicQuery { SqlStatement = PersonQuery }
                };
                var execution = await compiler.BuildDemographicSql(context, restrictPhi: false);

                var executor = new DemographicsExecutor(
                    new IdentifiedUser(),
                    Engine.Executor(),
                    log,
                    Options.Create(new ClinDbOptions { ConnectionString = connStr, DefaultTimeout = Db.TimeoutSeconds }),
                    Options.Create(new DeidentificationOptions()));
                var result = await executor.ExecuteDemographicsAsync(execution, CancellationToken.None);

                output.AppendLine($"exported: {string.Join(", ", result.Exported.Select(p => p.PersonId).OrderBy(p => p))}");
                foreach (var p in result.Cohort.OrderBy(p => p.PersonId))
                {
                    output.AppendLine(
                        $"{p.PersonId}: postal {Format.Value(p.AddressPostalCode)}, state {Format.Value(p.AddressState)}, " +
                        $"ethnicity {Format.Value(p.Ethnicity)}, gender {Format.Value(p.Gender)}, language {Format.Value(p.Language)}, " +
                        $"marital {Format.Value(p.MaritalStatus)}, race {Format.Value(p.Race)}, religion {Format.Value(p.Religion)}, " +
                        $"married {Format.Value(p.IsMarried)}, hispanic {Format.Value(p.IsHispanic)}, deceased {Format.Value(p.IsDeceased)}, " +
                        $"birth {Format.Value(p.BirthDate)}, death {Format.Value(p.DeceasedDateTime)}, " +
                        $"name {Format.Value(p.Name)}, mrn {Format.Value(p.Mrn)}");
                }
            }
            catch (Exception ex)
            {
                output.AppendLine(Format.Error(ex));
            }

            foreach (var message in log.Messages)
            {
                output.AppendLine($"log {message}");
            }
            return output.ToString();
        }

        protected async Task<string> Scalar(string connStr, string sql, QueryParameter[] parameters)
        {
            try
            {
                var reader = await Engine.Executor().ExecuteReaderAsync(connStr, sql, Db.TimeoutSeconds, CancellationToken.None, parameters);
                try
                {
                    return reader.Read() ? Format.Typed(reader.GetNullableObject(0)) : "no rows";
                }
                finally
                {
                    await reader.CloseAsync();
                }
            }
            catch (Exception ex)
            {
                return Format.Error(ex);
            }
        }

        static string Try<T>(Func<T> read) => TryText(() => Format.Value(read()));

        static string TryText(Func<string> read)
        {
            try
            {
                return read();
            }
            catch (Exception ex)
            {
                return Format.ErrorType(ex);
            }
        }
    }

    public sealed class SqlServerClinical : ClinicalDbTests
    {
        protected override EngineProfile Engine => Engines.SqlServer;

        /// <summary>
        /// Demographics with CompilerOptions.SharedDbServer: the cohort is read straight from
        /// LeafDB.app.Cohort (seeded by Seed/leafdb.sql) instead of a temp table.
        /// </summary>
        [Fact]
        public async Task DemographicsSharedServer()
        {
            var connStr = ConnectionString;
            Db.ConnectionString(Db.LeafDb); // needs LeafDB on the same server
            var preparer = new SharedSqlServerCachedCohortPreparer(new FakeCohortFetcher(), Engine.Dialect(), CompilerOptions());
            var output = await RunDemographics(connStr, preparer);
            Snapshot.Match($"{Engine.Name}.DemographicsSharedServer", output);
        }

        /// <summary>
        /// How SQL Server connection strings with different encryption settings connect: as
        /// configured, with the defaults Leaf adds at startup, and with Encrypt=True. The test
        /// server uses a self-signed certificate, as many sites do.
        /// </summary>
        [Fact]
        public async Task Encryption()
        {
            var configured = Db.ConnectionString(Engine.EnvVar);
            var variants = new (string Label, string ConnectionString)[]
            {
                ("as configured (no Encrypt setting)", configured),
                ("with Leaf's startup defaults", Engine.PrepareConnectionString(configured)),
                ("Encrypt=True", $"{configured};Encrypt=True"),
                ("Encrypt=True;TrustServerCertificate=True", $"{configured};Encrypt=True;TrustServerCertificate=True"),
            };

            var output = new StringBuilder();
            output.AppendLine("# SqlServer: connecting with each encryption setting (self-signed server certificate)");
            foreach (var (label, connStr) in variants)
            {
                output.AppendLine($"{label}: {await Scalar(connStr, "SELECT encrypt_option FROM sys.dm_exec_connections WHERE session_id = @@SPID", Array.Empty<QueryParameter>())}");
            }

            Snapshot.Match($"{Engine.Name}.Encryption", output.ToString());
        }
    }

    public sealed class PostgreSqlClinical : ClinicalDbTests
    {
        protected override EngineProfile Engine => Engines.PostgreSql;

        static readonly string[] ConnectionStringOptions =
        {
            "SSL Mode=Disable",
            "SSL Mode=Prefer",
            "SSL Mode=Require",
            "SSL Mode=Require;Trust Server Certificate=true",
            "SSL Mode=VerifyCA",
            "SSL Mode=VerifyFull",
            // Obsolete in later Npgsql versions; a site's connection string may still set them.
            "Server Compatibility Mode=NoTypeLoading",
            "Internal Command Timeout=60",
        };

        /// <summary>
        /// How PostgreSQL connection strings with each SSL setting connect, and whether keywords
        /// that later Npgsql versions made obsolete still work. The test server uses a
        /// self-signed certificate, as many sites do. Each line shows whether the connection
        /// uses SSL.
        /// </summary>
        [Fact]
        public async Task ConnectionOptions()
        {
            var configured = ConnectionString;
            const string sql = "SELECT ssl FROM pg_stat_ssl WHERE pid = pg_backend_pid()";
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: connecting with each option (self-signed server certificate): uses SSL?");
            output.AppendLine($"as configured (no SSL Mode): {await Scalar(configured, sql, Array.Empty<QueryParameter>())}");
            foreach (var option in ConnectionStringOptions)
            {
                output.AppendLine($"{option}: {await Scalar($"{configured};{option}", sql, Array.Empty<QueryParameter>())}");
            }

            Snapshot.Match($"{Engine.Name}.ConnectionOptions", output.ToString());
        }
    }

    /// <summary>Tests for the engines Leaf reaches through the MySQL driver.</summary>
    public abstract class MySqlDriverClinical : ClinicalDbTests
    {
        static readonly string[] ConnectionStringOptions =
        {
            "SslMode=None",
            "SslMode=Disabled",
            "SslMode=Preferred",
            "SslMode=Prefered", // the driver's own misspelling, accepted by older versions
            "SslMode=Required",
            "SslMode=VerifyCA",
            "SslMode=VerifyFull",
            "SslMode=None;AllowPublicKeyRetrieval=true",
            // Options a site's connection string may set.
            "OldGetStringBehavior=true",
            "Convert Zero Datetime=true",
            "Allow Zero Datetime=true",
            "Treat Tiny As Boolean=false",
        };

        /// <summary>
        /// How connection strings with each SslMode and other common options connect, after
        /// Leaf's startup prepares them. The test servers use self-signed certificates, as many
        /// sites do. Each line shows the TLS version in use. The first connection is the
        /// configured one, so MySQL has cached the sign-in before the unencrypted ones.
        /// </summary>
        [Fact]
        public async Task ConnectionOptions()
        {
            var configured = Db.ConnectionString(Engine.EnvVar);
            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: connecting with each option (self-signed server certificate): TLS version");
            output.AppendLine($"as configured (no SslMode): {await TlsVersion(Engine.PrepareConnectionString(configured))}");
            foreach (var option in ConnectionStringOptions)
            {
                output.AppendLine($"{option}: {await TlsVersion(Engine.PrepareConnectionString($"{configured};{option}"))}");
            }

            Snapshot.Match($"{Engine.Name}.ConnectionOptions", output.ToString());
        }

        async Task<string> TlsVersion(string connStr)
        {
            try
            {
                var reader = await Engine.Executor().ExecuteReaderAsync(
                    connStr, "SHOW SESSION STATUS LIKE 'Ssl_version'", Db.TimeoutSeconds, CancellationToken.None);
                try
                {
                    if (!reader.Read()) return "no rows";
                    var version = reader.GetNullableObject(1)?.ToString();
                    return string.IsNullOrEmpty(version) ? "no TLS" : version;
                }
                finally
                {
                    await reader.CloseAsync();
                }
            }
            catch (Exception ex)
            {
                return Format.Error(ex);
            }
        }
    }

    public sealed class MySqlClinical : MySqlDriverClinical
    {
        protected override EngineProfile Engine => Engines.MySql;
    }

    public sealed class MariaDbClinical : MySqlDriverClinical
    {
        protected override EngineProfile Engine => Engines.MariaDb;
    }

    public sealed class OracleClinical : ClinicalDbTests
    {
        protected override EngineProfile Engine => Engines.Oracle;

        // Every keyword System.Data.OracleClient, Leaf's previous Oracle driver, documented, plus
        // other ways of writing the server address.
        static readonly string[] ConnectionStringOptions =
        {
            "Unicode=true",
            "Unicode=false",
            "Integrated Security=false",
            "Integrated Security=true",
            "Persist Security Info=false",
            "Pooling=false",
            "Min Pool Size=1;Max Pool Size=5",
            "Load Balance Timeout=30",
            "Omit Oracle Connection Name=true",
            "Enlist=false",
        };

        /// <summary>
        /// How connection strings with each option connect, after Leaf's startup prepares them.
        /// Each line shows the user the session signed in as.
        /// </summary>
        [Fact]
        public async Task ConnectionOptions()
        {
            var configured = Db.ConnectionString(Engine.EnvVar);
            var parsed = new DbConnectionStringBuilder { ConnectionString = configured };
            var address = Regex.Match(parsed["Data Source"].ToString(), @"^//(?<host>[^:/]+):(?<port>\d+)/(?<service>.+)$");
            string WithDataSource(string dataSource)
            {
                var copy = new DbConnectionStringBuilder { ConnectionString = configured };
                copy["Data Source"] = dataSource;
                return copy.ConnectionString;
            }
            var (host, port, service) = (address.Groups["host"].Value, address.Groups["port"].Value, address.Groups["service"].Value);

            var output = new StringBuilder();
            output.AppendLine($"# {Engine.Name}: connecting with each option: session user");
            output.AppendLine($"as configured (Data Source=//host:port/service): {await SessionUser(Engine.PrepareConnectionString(configured))}");
            output.AppendLine($"Data Source=host:port/service: {await SessionUser(Engine.PrepareConnectionString(WithDataSource($"{host}:{port}/{service}")))}");
            output.AppendLine($"Data Source=(DESCRIPTION=...): {await SessionUser(Engine.PrepareConnectionString(WithDataSource($"(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={host})(PORT={port}))(CONNECT_DATA=(SERVICE_NAME={service})))")))}");
            output.AppendLine($"Data Source=an alias not in tnsnames.ora: {await SessionUser(Engine.PrepareConnectionString(WithDataSource("LEAF_IT_NO_SUCH_ALIAS")))}");
            foreach (var option in ConnectionStringOptions)
            {
                output.AppendLine($"{option}: {await SessionUser(Engine.PrepareConnectionString($"{configured};{option}"))}");
            }

            Snapshot.Match($"{Engine.Name}.ConnectionOptions", output.ToString());
        }

        async Task<string> SessionUser(string connStr)
        {
            try
            {
                var reader = await Engine.Executor().ExecuteReaderAsync(
                    connStr, "SELECT SYS_CONTEXT('USERENV', 'SESSION_USER') FROM DUAL", Db.TimeoutSeconds, CancellationToken.None);
                try
                {
                    return reader.Read() ? reader.GetNullableObject(0)?.ToString() ?? "null" : "no rows";
                }
                finally
                {
                    await reader.CloseAsync();
                }
            }
            catch (Exception ex)
            {
                return Format.Error(ex);
            }
        }
    }
}
