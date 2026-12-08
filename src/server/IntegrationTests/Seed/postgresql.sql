-- Clinical test data for the PostgreSQL integration tests.
-- Applied by setup.sh with psql inside the container. Safe to re-run.

DROP TABLE IF EXISTS leaf_it_types;
DROP TABLE IF EXISTS leaf_it_params;
DROP TABLE IF EXISTS leaf_it_person;

-- One row of values and one row of NULLs for each column type a site might use.
CREATE TABLE leaf_it_types (
    id            INTEGER NOT NULL PRIMARY KEY,
    c_varchar     VARCHAR(50) NULL,
    c_text        TEXT NULL,
    c_char        CHAR(5) NULL,
    c_int         INTEGER NULL,
    c_bigint      BIGINT NULL,
    c_smallint    SMALLINT NULL,
    c_int_flag    INTEGER NULL,
    c_numeric     NUMERIC(18,3) NULL,
    c_double      DOUBLE PRECISION NULL,
    c_real        REAL NULL,
    c_boolean     BOOLEAN NULL,
    c_date        DATE NULL,
    c_timestamp   TIMESTAMP NULL,
    c_timestamptz TIMESTAMPTZ NULL,
    c_uuid        UUID NULL,
    c_guid_string CHAR(36) NULL
);

INSERT INTO leaf_it_types VALUES (
    1, 'abc', 'Zo' || chr(235), 'ab', 42, 9000000000, 7, 1, 12.345, 1.5, 2.25, TRUE,
    DATE '2001-02-03', TIMESTAMP '2001-02-03 04:05:06.789', TIMESTAMPTZ '2001-02-03 04:05:06+00',
    '6f9619ff-8b86-d011-b42d-00c04fc964ff', '6f9619ff-8b86-d011-b42d-00c04fc964ff'
);
INSERT INTO leaf_it_types (id) VALUES (2);

-- One row that each parameter probe should match exactly.
CREATE TABLE leaf_it_params (
    p_guid     UUID NOT NULL,
    p_bool     BOOLEAN NOT NULL,
    p_datetime TIMESTAMP NOT NULL,
    p_date     DATE NOT NULL,
    p_string   VARCHAR(50) NOT NULL,
    p_int      INTEGER NOT NULL,
    p_decimal  NUMERIC(18,3) NOT NULL,
    p_double   DOUBLE PRECISION NOT NULL
);

INSERT INTO leaf_it_params VALUES (
    '6f9619ff-8b86-d011-b42d-00c04fc964ff', TRUE, TIMESTAMP '2001-02-03 04:05:06', DATE '2001-02-03', 'abc', 42, 12.345, 1.5
);

-- Source rows for the demographics query. P4 is not in the test cohort.
CREATE TABLE leaf_it_person (
    person_id      VARCHAR(50) NOT NULL PRIMARY KEY,
    postal_code    VARCHAR(10) NULL,
    state          VARCHAR(50) NULL,
    ethnicity      VARCHAR(50) NULL,
    gender         VARCHAR(50) NULL,
    language       VARCHAR(50) NULL,
    marital_status VARCHAR(50) NULL,
    race           VARCHAR(50) NULL,
    religion       VARCHAR(50) NULL,
    is_married     BOOLEAN NULL,
    is_hispanic    BOOLEAN NULL,
    is_deceased    BOOLEAN NULL,
    birth_date     TIMESTAMP NULL,
    death_date     TIMESTAMP NULL,
    name           VARCHAR(100) NULL,
    mrn            VARCHAR(50) NULL
);

INSERT INTO leaf_it_person VALUES
    ('P1', '98101', 'WA', 'Not Hispanic', 'female', 'English', 'Married', 'White', 'None', TRUE, FALSE, FALSE, TIMESTAMP '1970-01-15 00:00:00', NULL, 'Alice Example', 'MRN001'),
    ('P2', '98102', 'WA', 'Hispanic', 'male', 'Spanish', 'Single', 'Other', NULL, FALSE, TRUE, TRUE, TIMESTAMP '1950-06-30 00:00:00', TIMESTAMP '2020-03-04 05:06:07', 'Bob Example', 'MRN002'),
    ('P3', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    ('P4', '98104', 'WA', 'Not Hispanic', 'female', 'English', 'Single', 'Asian', NULL, FALSE, FALSE, FALSE, TIMESTAMP '1990-12-31 00:00:00', NULL, 'Not In Cohort', 'MRN004');
