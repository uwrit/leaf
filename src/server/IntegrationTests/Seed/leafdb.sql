-- Test data in LeafDB for the integration tests, applied by setup.sh after
-- src/db/build/LeafDB.sql and LeafDB.Init.sql. Safe to re-run.
-- IDs match IntegrationTests/Support (TestCohort, LeafDbTests).

USE LeafDB;
GO
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON; -- sqlcmd defaults it OFF; LeafDB has filtered indexes

DECLARE @queryId UNIQUEIDENTIFIER = '11111111-2222-3333-4444-555555555555';
DECLARE @rootId  UNIQUEIDENTIFIER = 'c0ffee00-0000-0000-0000-000000000001';
DECLARE @childId UNIQUEIDENTIFIER = 'c0ffee00-0000-0000-0000-000000000002';

-- A saved query and its cached cohort, for the shared-server cohort preparer:
-- P1 and P3 exported, P2 not exported (same as TestCohort.Records).
DELETE FROM app.Cohort WHERE QueryId = @queryId;
DELETE FROM app.Query WHERE Id = @queryId;

INSERT INTO app.Query (Id, Pepper, Owner, Created, Updated, Ver, Definition)
VALUES (@queryId, '99999999-8888-7777-6666-555555555555', 'tester@integration-tests',
        '2001-02-03T04:05:06', '2001-02-03T04:05:06', 1, '{}');

INSERT INTO app.Cohort (QueryId, PersonId, Exported, Salt) VALUES
    (@queryId, 'P1', 1, 'a1a1a1a1-0000-0000-0000-000000000001'),
    (@queryId, 'P2', 0, 'a2a2a2a2-0000-0000-0000-000000000002'),
    (@queryId, 'P3', 1, 'a3a3a3a3-0000-0000-0000-000000000003');

-- A root concept with one child, for the concept tree reader.
DELETE FROM app.Concept WHERE Id IN (@rootId, @childId);
DELETE FROM app.ConceptSqlSet WHERE SqlSetFrom = 'dbo.leaf_it_person';

INSERT INTO app.ConceptSqlSet (IsEncounterBased, IsEventBased, SqlSetFrom, SqlFieldDate, Created, CreatedBy, Updated, UpdatedBy)
VALUES (0, 0, 'dbo.leaf_it_person', NULL, '2001-02-03T04:05:06', 'integration-tests', '2001-02-03T04:05:06', 'integration-tests');

DECLARE @sqlSetId INT = SCOPE_IDENTITY();

INSERT INTO app.Concept (Id, ParentId, RootId, ExternalId, UniversalId, IsPatientCountAutoCalculated, IsNumeric, IsParent, IsRoot,
                         IsSpecializable, SqlSetId, SqlSetWhere, UiDisplayName, UiDisplayText, UiDisplayPatientCount, UiDisplayRowOrder, AddDateTime)
VALUES
    (@rootId, NULL, @rootId, 'it-root', 'urn:leaf:concept:it:root', 0, 0, 1, 1,
     0, @sqlSetId, NULL, 'Integration Test Root', 'Had an integration test root', 4, 1, '2001-02-03T04:05:06'),
    (@childId, @rootId, @rootId, 'it-child', 'urn:leaf:concept:it:child', 0, 0, 0, 0,
     0, @sqlSetId, '@.gender = ''female''', 'Female (test)', 'Are female', 2, 1, '2001-02-03T04:05:06');
GO
