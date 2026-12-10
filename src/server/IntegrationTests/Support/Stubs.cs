// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Model.Authorization;
using Model.Cohort;
using Model.Compiler;
using Model.Options;

namespace IntegrationTests.Support
{
    /// <summary>
    /// The cohort the clinical tests query against: P1 and P3 exported, P2 not exported,
    /// P4 (present in the person table) not in the cohort.
    /// </summary>
    public static class TestCohort
    {
        public static readonly Guid QueryId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        public static readonly Guid Pepper = Guid.Parse("99999999-8888-7777-6666-555555555555");

        public static readonly CachedCohortRecord[] Records =
        {
            new CachedCohortRecord { QueryId = QueryId, PersonId = "P1", Exported = true,  Salt = Guid.Parse("a1a1a1a1-0000-0000-0000-000000000001") },
            new CachedCohortRecord { QueryId = QueryId, PersonId = "P2", Exported = false, Salt = Guid.Parse("a2a2a2a2-0000-0000-0000-000000000002") },
            new CachedCohortRecord { QueryId = QueryId, PersonId = "P3", Exported = true,  Salt = Guid.Parse("a3a3a3a3-0000-0000-0000-000000000003") },
        };
    }

    public sealed class FakeCohortFetcher : ICachedCohortFetcher
    {
        public Task<IEnumerable<CachedCohortRecord>> FetchCohortAsync(Guid queryId, bool exportedOnly)
        {
            var records = TestCohort.Records.Where(r => r.QueryId == queryId && (!exportedOnly || r.Exported));
            return Task.FromResult(records);
        }
    }

    /// <summary>Supplies the same context parameters PanelSqlCompiler adds to every query.</summary>
    public sealed class ContextParametersOnly : IPanelSqlCompiler
    {
        public string BuildPanelSql(Panel panel) => throw new NotSupportedException();
        public ISqlStatement BuildCteSql(IEnumerable<Panel> panels) => throw new NotSupportedException();

        public IEnumerable<QueryParameter> BuildContextQueryParameters() => new[]
        {
            new QueryParameter("IsIdentified", true),
            new QueryParameter("IsResearch", true),
            new QueryParameter("IsQI", false),
        };
    }

    /// <summary>
    /// An institutional user. Identified unless a test sets Identified = false, so results come
    /// back un-anonymized by default.
    /// </summary>
    public sealed class IdentifiedUser : IUserContext
    {
        public string[] Groups => Array.Empty<string>();
        public string[] Roles => Array.Empty<string>();
        public string Issuer => "integration-tests";
        public string Identity => "tester@integration-tests";
        public string UUID => "tester@integration-tests";
        public bool IsInstitutional => true;
        public bool IsAdmin => false;
        public bool IsQuarantined => false;
        public Guid IdNonce => Guid.Empty;
        public Guid? SessionNonce { get; init; }
        public bool Identified { get; init; } = true;
        public SessionType SessionType => SessionType.Research;
        public AuthenticationMechanism AuthenticationMechanism => AuthenticationMechanism.Unsecured;
        public bool IsInRole(string role) => false;
    }

    /// <summary>Keeps log messages so a test can show why Leaf rejected a result.</summary>
    public sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = new();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            Messages.Add($"{logLevel}: {formatter(state, exception)}");
        }
    }
}
