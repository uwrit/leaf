-- Clinical test data for the SQL Server integration tests.
-- Applied by setup.sh with sqlcmd inside the container. Safe to re-run.

IF DB_ID('leaf_it') IS NULL CREATE DATABASE leaf_it;
GO
USE leaf_it;
GO

DROP TABLE IF EXISTS dbo.leaf_it_types;
DROP TABLE IF EXISTS dbo.leaf_it_params;
DROP TABLE IF EXISTS dbo.leaf_it_person;
GO

-- One row of values and one row of NULLs for each column type a site might use.
CREATE TABLE dbo.leaf_it_types (
    id               INT NOT NULL PRIMARY KEY,
    c_varchar        VARCHAR(50) NULL,
    c_nvarchar       NVARCHAR(50) NULL,
    c_char           CHAR(5) NULL,
    c_int            INT NULL,
    c_bigint         BIGINT NULL,
    c_smallint       SMALLINT NULL,
    c_tinyint        TINYINT NULL,
    c_int_flag       INT NULL,
    c_decimal        DECIMAL(18,3) NULL,
    c_float          FLOAT NULL,
    c_real           REAL NULL,
    c_bit            BIT NULL,
    c_date           DATE NULL,
    c_datetime       DATETIME NULL,
    c_datetime2      DATETIME2 NULL,
    c_datetimeoffset DATETIMEOFFSET NULL,
    c_guid           UNIQUEIDENTIFIER NULL,
    c_guid_string    CHAR(36) NULL
);

INSERT INTO dbo.leaf_it_types VALUES (
    1, 'abc', N'Zo' + NCHAR(235), 'ab', 42, 9000000000, 7, 200, 1, 12.345, 1.5, 2.25, 1,
    '2001-02-03', '2001-02-03T04:05:06', '2001-02-03T04:05:06.789', '2001-02-03T04:05:06+00:00',
    '6f9619ff-8b86-d011-b42d-00c04fc964ff', '6f9619ff-8b86-d011-b42d-00c04fc964ff'
);
INSERT INTO dbo.leaf_it_types (id) VALUES (2);

-- One row that each parameter probe should match exactly.
CREATE TABLE dbo.leaf_it_params (
    p_guid     UNIQUEIDENTIFIER NOT NULL,
    p_bool     BIT NOT NULL,
    p_datetime DATETIME NOT NULL,
    p_date     DATE NOT NULL,
    p_string   NVARCHAR(50) NOT NULL,
    p_int      INT NOT NULL,
    p_decimal  DECIMAL(18,3) NOT NULL,
    p_double   FLOAT NOT NULL
);

INSERT INTO dbo.leaf_it_params VALUES (
    '6f9619ff-8b86-d011-b42d-00c04fc964ff', 1, '2001-02-03T04:05:06', '2001-02-03', N'abc', 42, 12.345, 1.5
);

-- Source rows for the demographics query. P4 is not in the test cohort.
CREATE TABLE dbo.leaf_it_person (
    person_id      NVARCHAR(50) NOT NULL PRIMARY KEY,
    postal_code    NVARCHAR(10) NULL,
    state          NVARCHAR(50) NULL,
    ethnicity      NVARCHAR(50) NULL,
    gender         NVARCHAR(50) NULL,
    language       NVARCHAR(50) NULL,
    marital_status NVARCHAR(50) NULL,
    race           NVARCHAR(50) NULL,
    religion       NVARCHAR(50) NULL,
    is_married     BIT NULL,
    is_hispanic    BIT NULL,
    is_deceased    BIT NULL,
    birth_date     DATETIME NULL,
    death_date     DATETIME NULL,
    name           NVARCHAR(100) NULL,
    mrn            NVARCHAR(50) NULL
);

INSERT INTO dbo.leaf_it_person VALUES
    ('P1', '98101', 'WA', 'Not Hispanic', 'female', 'English', 'Married', 'White', 'None', 1, 0, 0, '1970-01-15T00:00:00', NULL, 'Alice Example', 'MRN001'),
    ('P2', '98102', 'WA', 'Hispanic', 'male', 'Spanish', 'Single', 'Other', NULL, 0, 1, 1, '1950-06-30T00:00:00', '2020-03-04T05:06:07', 'Bob Example', 'MRN002'),
    ('P3', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    ('P4', '98104', 'WA', 'Not Hispanic', 'female', 'English', 'Single', 'Asian', NULL, 0, 0, 0, '1990-12-31T00:00:00', NULL, 'Not In Cohort', 'MRN004');
GO
