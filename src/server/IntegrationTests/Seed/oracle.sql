-- Clinical test data for the Oracle integration tests.
-- Applied by setup.sh with sqlplus inside the container, as the LEAF user in FREEPDB1. Safe to re-run.

WHENEVER SQLERROR EXIT SQL.SQLCODE
SET FEEDBACK OFF

DROP TABLE IF EXISTS leaf_it_types PURGE;
DROP TABLE IF EXISTS leaf_it_params PURGE;
DROP TABLE IF EXISTS leaf_it_person PURGE;

-- One row of values and one row of NULLs for each column type a site might use.
CREATE TABLE leaf_it_types (
    id              NUMBER(10) NOT NULL PRIMARY KEY,
    c_varchar2      VARCHAR2(50) NULL,
    c_nvarchar2     NVARCHAR2(50) NULL,
    c_char          CHAR(5) NULL,
    c_number_int    NUMBER(10) NULL,
    c_number_bigint NUMBER(19) NULL,
    c_number_flag   NUMBER(1) NULL,
    c_number_dec    NUMBER(18,3) NULL,
    c_binary_double BINARY_DOUBLE NULL,
    c_float         FLOAT NULL,
    c_date          DATE NULL,
    c_timestamp     TIMESTAMP NULL,
    c_timestamp_tz  TIMESTAMP WITH TIME ZONE NULL,
    c_raw16         RAW(16) NULL,
    c_guid_string   CHAR(36) NULL
);

INSERT INTO leaf_it_types VALUES (
    1, 'abc', UNISTR('Zo\00EB'), 'ab', 42, 9000000000, 1, 12.345, 1.5, 2.25,
    TO_DATE('2001-02-03 04:05:06', 'YYYY-MM-DD HH24:MI:SS'), TIMESTAMP '2001-02-03 04:05:06.789', TIMESTAMP '2001-02-03 04:05:06 +00:00',
    HEXTORAW('6F9619FF8B86D011B42D00C04FC964FF'), '6f9619ff-8b86-d011-b42d-00c04fc964ff'
);
INSERT INTO leaf_it_types (id) VALUES (2);

-- One row that each parameter probe should match exactly.
CREATE TABLE leaf_it_params (
    p_guid     CHAR(36) NOT NULL,
    p_bool     NUMBER(1) NOT NULL,
    p_datetime DATE NOT NULL,
    p_date     DATE NOT NULL,
    p_string   NVARCHAR2(50) NOT NULL,
    p_int      NUMBER(10) NOT NULL,
    p_decimal  NUMBER(18,3) NOT NULL,
    p_double   BINARY_DOUBLE NOT NULL
);

INSERT INTO leaf_it_params VALUES (
    '6f9619ff-8b86-d011-b42d-00c04fc964ff', 1, TO_DATE('2001-02-03 04:05:06', 'YYYY-MM-DD HH24:MI:SS'),
    DATE '2001-02-03', 'abc', 42, 12.345, 1.5
);

-- Source rows for the demographics query. P4 is not in the test cohort.
CREATE TABLE leaf_it_person (
    person_id      VARCHAR2(50) NOT NULL PRIMARY KEY,
    postal_code    VARCHAR2(10) NULL,
    state          VARCHAR2(50) NULL,
    ethnicity      VARCHAR2(50) NULL,
    gender         VARCHAR2(50) NULL,
    language       VARCHAR2(50) NULL,
    marital_status VARCHAR2(50) NULL,
    race           VARCHAR2(50) NULL,
    religion       VARCHAR2(50) NULL,
    is_married     NUMBER(1) NULL,
    is_hispanic    NUMBER(1) NULL,
    is_deceased    NUMBER(1) NULL,
    birth_date     DATE NULL,
    death_date     DATE NULL,
    name           VARCHAR2(100) NULL,
    mrn            VARCHAR2(50) NULL
);

INSERT INTO leaf_it_person VALUES ('P1', '98101', 'WA', 'Not Hispanic', 'female', 'English', 'Married', 'White', 'None', 1, 0, 0, DATE '1970-01-15', NULL, 'Alice Example', 'MRN001');
INSERT INTO leaf_it_person VALUES ('P2', '98102', 'WA', 'Hispanic', 'male', 'Spanish', 'Single', 'Other', NULL, 0, 1, 1, DATE '1950-06-30', TO_DATE('2020-03-04 05:06:07', 'YYYY-MM-DD HH24:MI:SS'), 'Bob Example', 'MRN002');
INSERT INTO leaf_it_person (person_id) VALUES ('P3');
INSERT INTO leaf_it_person VALUES ('P4', '98104', 'WA', 'Not Hispanic', 'female', 'English', 'Single', 'Asian', NULL, 0, 0, 0, DATE '1990-12-31', NULL, 'Not In Cohort', 'MRN004');

COMMIT;
EXIT
