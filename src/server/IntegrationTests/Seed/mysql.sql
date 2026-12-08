-- Clinical test data for the MySQL and MariaDB integration tests.
-- Applied by setup.sh with the mysql / mariadb client inside each container. Safe to re-run.

DROP TABLE IF EXISTS leaf_it_types;
DROP TABLE IF EXISTS leaf_it_params;
DROP TABLE IF EXISTS leaf_it_person;

-- One row of values and one row of NULLs for each column type a site might use.
CREATE TABLE leaf_it_types (
    id            INT NOT NULL PRIMARY KEY,
    c_varchar     VARCHAR(50) NULL,
    c_text        TEXT NULL,
    c_char        CHAR(5) NULL,
    c_int         INT NULL,
    c_bigint      BIGINT NULL,
    c_smallint    SMALLINT NULL,
    c_mediumint   MEDIUMINT NULL,
    c_tinyint     TINYINT NULL,
    c_int_flag    INT NULL,
    c_boolean     BOOLEAN NULL,
    c_bit         BIT(1) NULL,
    c_decimal     DECIMAL(18,3) NULL,
    c_double      DOUBLE NULL,
    c_float       FLOAT NULL,
    c_date        DATE NULL,
    c_datetime    DATETIME NULL,
    c_datetime6   DATETIME(6) NULL,
    c_timestamp   TIMESTAMP NULL,
    c_guid_string CHAR(36) NULL,
    c_binary16    BINARY(16) NULL
) DEFAULT CHARSET = utf8mb4;

INSERT INTO leaf_it_types VALUES (
    1, 'abc', CONCAT('Zo', CHAR(0xC3AB USING utf8mb4)), 'ab', 42, 9000000000, 7, 300, 100, 1, TRUE, b'1',
    12.345, 1.5, 2.25, '2001-02-03', '2001-02-03 04:05:06', '2001-02-03 04:05:06.789', '2001-02-03 04:05:06',
    '6f9619ff-8b86-d011-b42d-00c04fc964ff', UNHEX('6F9619FF8B86D011B42D00C04FC964FF')
);
INSERT INTO leaf_it_types (id) VALUES (2);

-- One row that each parameter probe should match exactly.
CREATE TABLE leaf_it_params (
    p_guid     CHAR(36) NOT NULL,
    p_bool     BOOLEAN NOT NULL,
    p_datetime DATETIME NOT NULL,
    p_date     DATE NOT NULL,
    p_string   VARCHAR(50) NOT NULL,
    p_int      INT NOT NULL,
    p_decimal  DECIMAL(18,3) NOT NULL,
    p_double   DOUBLE NOT NULL
) DEFAULT CHARSET = utf8mb4;

INSERT INTO leaf_it_params VALUES (
    '6f9619ff-8b86-d011-b42d-00c04fc964ff', TRUE, '2001-02-03 04:05:06', '2001-02-03', 'abc', 42, 12.345, 1.5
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
    birth_date     DATETIME NULL,
    death_date     DATETIME NULL,
    name           VARCHAR(100) NULL,
    mrn            VARCHAR(50) NULL
) DEFAULT CHARSET = utf8mb4;

INSERT INTO leaf_it_person VALUES
    ('P1', '98101', 'WA', 'Not Hispanic', 'female', 'English', 'Married', 'White', 'None', TRUE, FALSE, FALSE, '1970-01-15 00:00:00', NULL, 'Alice Example', 'MRN001'),
    ('P2', '98102', 'WA', 'Hispanic', 'male', 'Spanish', 'Single', 'Other', NULL, FALSE, TRUE, TRUE, '1950-06-30 00:00:00', '2020-03-04 05:06:07', 'Bob Example', 'MRN002'),
    ('P3', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    ('P4', '98104', 'WA', 'Not Hispanic', 'female', 'English', 'Single', 'Asian', NULL, FALSE, FALSE, FALSE, '1990-12-31 00:00:00', NULL, 'Not In Cohort', 'MRN004');
