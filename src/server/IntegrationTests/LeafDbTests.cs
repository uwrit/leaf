// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IntegrationTests.Support;
using Microsoft.Extensions.Options;
using Model.Cohort;
using Model.Compiler;
using Model.Network;
using Model.Options;
using Services.Admin.Network;
using Services.Authentication;
using Services.Cohort;
using Services.Network;
using Services.Search;
using Services.Startup;
using Xunit;

namespace IntegrationTests
{
    /// <summary>
    /// Runs Leaf's app database services (Dapper over the SQL Server driver: stored procedures,
    /// multiple result sets and table-valued parameters) against a LeafDB built from
    /// src/db/build, plus Seed/leafdb.sql. Results are recorded in Snapshots/LeafDb.*.txt.
    /// </summary>
    public sealed class LeafDb
    {
        static readonly Guid RootId = Guid.Parse("c0ffee00-0000-0000-0000-000000000001");
        static readonly Guid ChildId = Guid.Parse("c0ffee00-0000-0000-0000-000000000002");

        static IOptions<AppDbOptions> AppDb() => Options.Create(new AppDbOptions
        {
            ConnectionString = SqlServerConnectionString.WithLegacyEncryptionDefaults(Db.ConnectionString(Db.LeafDb)).ConnectionString,
            DefaultTimeout = Db.TimeoutSeconds
        });

        [Fact]
        public async Task ServerState()
        {
            var state = await new ServerStateService(AppDb()).GetServerState();

            var output = new StringBuilder();
            output.AppendLine("# app.sp_GetServerStateAndNotifications (multiple result sets)");
            output.AppendLine($"isUp {state.IsUp}");
            output.AppendLine($"downtime message {Format.Value(state.DowntimeMessage)}");
            output.AppendLine($"notifications {state.Notifications.Count()}");
            output.AppendLine($"db version {state.Db.Version}");

            Snapshot.Match("LeafDb.ServerState", output.ToString());
        }

        [Fact]
        public async Task NetworkEndpoints()
        {
            var appDb = AppDb();
            var reader = new NetworkEndpointReader(appDb);
            var updater = new AdminNetworkEndpointUpdater(appDb, new IdentifiedUser());
            var output = new StringBuilder();

            output.AppendLine("# network.sp_GetIdentity");
            output.AppendLine(Describe(await reader.GetIdentityAsync()));

            output.AppendLine("# adm.sp_CreateEndpoint");
            var created = await updater.CreateEndpointAsync(new NetworkEndpoint
            {
                Name = "Integration Test Partner",
                Address = new Uri("https://leaf.partner.example.org/"),
                Issuer = "urn:leaf:iss:partner.example.org",
                KeyId = "IT-KEY-1",
                Certificate = new byte[] { 0x30, 0x82, 0x01, 0x0A, 0xFF, 0x00, 0x7F },
                IsInterrogator = true,
                IsResponder = false
            });
            output.AppendLine(Describe(created));

            try
            {
                output.AppendLine("# adm.sp_UpdateEndpoint");
                created.Name = "Integration Test Partner (renamed)";
                created.IsResponder = true;
                output.AppendLine(Describe(await updater.UpdateEndpointAsync(created)));

                output.AppendLine("# network.sp_GetEndpoints");
                var all = await reader.GetEndpointsAsync();
                output.AppendLine(Describe(all.Single(e => e.Id == created.Id)));

                output.AppendLine("# network.sp_GetIdentityEndpoints (multiple result sets)");
                var withIdentity = await reader.GetEndpointsWithIdentityAsync();
                output.AppendLine(Describe(withIdentity.Identity));
                output.AppendLine(Describe(withIdentity.Endpoints.Single(e => e.Id == created.Id)));
            }
            finally
            {
                output.AppendLine("# adm.sp_DeleteEndpoint");
                output.AppendLine(Describe(await updater.DeleteEndpointAsync(created.Id)));
            }

            output.AppendLine($"remaining with that id: {(await reader.GetEndpointsAsync()).Count(e => e.Id == created.Id)}");

            Snapshot.Match("LeafDb.NetworkEndpoints", output.ToString());
        }

        [Fact]
        public async Task ConceptTree()
        {
            var reader = new ConceptTreeReader(AppDb(), new IdentifiedUser());
            var output = new StringBuilder();

            // Each call also sends the user's groups as an auth.GroupMembership table-valued parameter.
            output.AppendLine("# app.sp_GetRootConcepts");
            foreach (var c in (await reader.GetRootsAsync()).Where(c => c.Id == RootId))
            {
                output.AppendLine(Describe(c));
            }

            output.AppendLine("# app.sp_GetChildConceptsByParentId");
            foreach (var c in await reader.GetChildrenAsync(RootId))
            {
                output.AppendLine(Describe(c));
            }

            output.AppendLine("# app.sp_GetConceptById");
            output.AppendLine(Describe(await reader.GetAsync(ChildId)));

            output.AppendLine("# app.sp_GetConceptsByIds (app.ResourceIdTable parameter)");
            foreach (var c in (await reader.GetAsync(new HashSet<Guid> { RootId, ChildId })).OrderBy(c => c.Id))
            {
                output.AppendLine(Describe(c));
            }

            output.AppendLine("# app.sp_GetConceptsByUIds (app.ResourceUniversalIdTable parameter)");
            foreach (var c in (await reader.GetAsync(new HashSet<string> { "urn:leaf:concept:it:child" })).OrderBy(c => c.Id))
            {
                output.AppendLine(Describe(c));
            }

            output.AppendLine("# app.sp_GetParentConceptsByChildIds (app.ResourceIdTable parameter)");
            foreach (var c in (await reader.GetWithParentsAsync(new HashSet<Guid> { ChildId })).OrderBy(c => c.Id))
            {
                output.AppendLine(Describe(c));
            }

            Snapshot.Match("LeafDb.ConceptTree", output.ToString());
        }

        /// <summary>
        /// Caching a cohort the way every count query does: app.sp_CreateCachedUnsavedQuery, then
        /// SqlBulkCopy into app.Cohort. Then reading it back with CachedCohortFetcher (which feeds
        /// the cached cohort preparers) and deleting it.
        /// </summary>
        [Fact]
        public async Task CohortCache()
        {
            var appDb = AppDb();
            var user = new IdentifiedUser { SessionNonce = Guid.Parse("5e55105e-0000-0000-0000-000000000001") };
            var cache = new CohortCacheService(
                appDb,
                Options.Create(new CohortOptions { RowLimit = 1000, ExportLimit = 1000 }),
                Options.Create(new DeidentificationOptions()),
                new CapturingLogger<PatientCohortService>());
            var fetcher = new CachedCohortFetcher(appDb, user);
            var output = new StringBuilder();

            output.AppendLine("# app.sp_CreateCachedUnsavedQuery + SqlBulkCopy into app.Cohort");
            var cohort = new PatientCohort { PatientIds = new HashSet<string> { "P1", "P2", "P3" } };
            var result = await cache.CreateUnsavedQueryAsync(cohort, user);
            output.AppendLine($"cached {result.Cached}, query id set {result.QueryId != Guid.Empty}");

            output.AppendLine("# app.sp_GetCohortById (auth.GroupMembership parameter)");
            foreach (var r in (await fetcher.FetchCohortAsync(result.QueryId, exportedOnly: false)).OrderBy(r => r.PersonId))
            {
                output.AppendLine($"{r.PersonId}: exported {r.Exported}, salt set {r.Salt != Guid.Empty}, query id matches {r.QueryId == result.QueryId}");
            }
            output.AppendLine($"exported only: {(await fetcher.FetchCohortAsync(result.QueryId, exportedOnly: true)).Count()}");

            // Leaf replaces a session's unsaved query each time it runs one: the create procedure
            // deletes the previous query and cohort for the same nonce.
            output.AppendLine("# second query in the same session replaces the first");
            var next = await cache.CreateUnsavedQueryAsync(new PatientCohort { PatientIds = new HashSet<string> { "P4" } }, user);
            output.AppendLine($"new query id {next.QueryId != result.QueryId}");
            try
            {
                var rows = (await fetcher.FetchCohortAsync(result.QueryId, exportedOnly: false)).Count();
                output.AppendLine($"first query rows: {rows}");
            }
            catch (Exception ex)
            {
                // The procedure refuses a query id it can't find; the id changes on every run.
                output.AppendLine($"first query: {Format.Error(ex).Replace(result.QueryId.ToString().ToUpperInvariant(), "<first query id>")}");
            }
            output.AppendLine($"second query rows: {string.Join(",", (await fetcher.FetchCohortAsync(next.QueryId, exportedOnly: false)).Select(r => r.PersonId))}");

            Snapshot.Match("LeafDb.CohortCache", output.ToString());
        }

        static string Describe(NetworkIdentity i) =>
            i == null ? "null" :
            $"identity {Format.Value(i.Name)} ({Format.Value(i.Abbreviation)}), patients {Format.Value(i.TotalPatients)}, " +
            $"lat {Format.Value(i.Latitude)}, lng {Format.Value(i.Longitude)}, colors {Format.Value(i.PrimaryColor)} {Format.Value(i.SecondaryColor)}";

        // Ids and timestamps change on every run, so only their shape is recorded.
        static string Describe(NetworkEndpoint e) =>
            e == null ? "null" :
            $"endpoint id>0 {e.Id > 0}, {Format.Value(e.Name)}, {e.Address}, {Format.Value(e.Issuer)}, {Format.Value(e.KeyId)}, " +
            $"cert {Format.Value(e.Certificate)}, interrogator {e.IsInterrogator}, responder {e.IsResponder}, " +
            $"created kind {e.Created.Kind}, updated>=created {e.Updated >= e.Created}";

        static string Describe(Concept c) =>
            c == null ? "null" :
            $"concept {c.Id} {c.UniversalId?.ToString()} parent {Format.Value(c.ParentId)} root {c.RootId}, " +
            $"{Format.Value(c.UiDisplayName)} / {Format.Value(c.UiDisplayText)}, count {Format.Value(c.UiDisplayPatientCount)}, " +
            $"isParent {c.IsParent}, numeric {c.IsNumeric}, encounter {c.IsEncounterBased}, event {c.IsEventBased}, " +
            $"from {Format.Value(c.SqlSetFrom)}, where {Format.Value(c.SqlSetWhere)}, specialization groups {c.SpecializationGroups?.Count ?? 0}";
    }
}
