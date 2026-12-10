// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System.Linq;
using Oracle.ManagedDataAccess.Client;
using Services.Startup;
using Xunit;

namespace Tests
{
    public class OracleConnectionStringTests
    {
        const string Base = "Data Source=//db:1521/CLIN;User Id=leaf;Password=pw";

        static OracleConnectionStringBuilder Parse(string cs) => new OracleConnectionStringBuilder(cs);

        [Theory]
        [InlineData("Unicode=true")]
        [InlineData("unicode=False")]
        [InlineData("Omit Oracle Connection Name=true")]
        [InlineData("Integrated Security=false")]
        [InlineData("Integrated Security=no")]
        public void Keywords_The_Driver_Rejects_Are_Removed(string option)
        {
            var (cs, changes) = OracleConnectionString.WithManagedDriverKeywords($"{Base};{option}");

            Assert.Single(changes);
            Assert.StartsWith("removed ", changes[0]);
            var parsed = Parse(cs);
            Assert.Equal("//db:1521/CLIN", parsed.DataSource);
            Assert.Equal("leaf", parsed.UserID);
            Assert.Equal("pw", parsed.Password);
        }

        [Fact]
        public void Load_Balance_Timeout_Becomes_Connection_Lifetime()
        {
            var (cs, changes) = OracleConnectionString.WithManagedDriverKeywords($"{Base};Load Balance Timeout=30");

            Assert.Equal(30, Parse(cs).ConnectionLifeTime);
            Assert.Equal("replaced Load Balance Timeout=30 with Connection Lifetime=30, its other name", Assert.Single(changes));
        }

        [Fact]
        public void An_Existing_Connection_Lifetime_Wins()
        {
            var (cs, _) = OracleConnectionString.WithManagedDriverKeywords($"{Base};Connection Lifetime=60;Load Balance Timeout=30");

            Assert.Equal(60, Parse(cs).ConnectionLifeTime);
        }

        [Fact]
        public void Integrated_Security_True_Is_Kept_And_Reported()
        {
            var original = "Data Source=//db:1521/CLIN;Integrated Security=true";
            var (cs, changes) = OracleConnectionString.WithManagedDriverKeywords(original);

            Assert.Equal(original, cs);
            Assert.Contains("User Id=/", Assert.Single(changes));
        }

        [Fact]
        public void Several_Old_Keywords_Are_All_Handled()
        {
            var (cs, changes) = OracleConnectionString.WithManagedDriverKeywords(
                $"{Base};Unicode=true;Load Balance Timeout=30;Omit Oracle Connection Name=true;Pooling=true");

            Assert.Equal(3, changes.Count);
            var parsed = Parse(cs);
            Assert.Equal(30, parsed.ConnectionLifeTime);
            Assert.True(parsed.Pooling);
        }

        [Theory]
        [InlineData(Base)]
        [InlineData(Base + ";Pooling=false;Min Pool Size=1;Max Pool Size=5")]
        [InlineData("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=db)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=CLIN)));User Id=leaf;Password=pw")]
        [InlineData("")]
        [InlineData(null)]
        public void Other_Connection_Strings_Are_Unchanged(string connectionString)
        {
            var (cs, changes) = OracleConnectionString.WithManagedDriverKeywords(connectionString);

            Assert.Equal(connectionString, cs);
            Assert.Empty(changes);
        }

        [Fact]
        public void Passwords_With_Special_Characters_Survive()
        {
            var password = "p;w='x\"y";
            var original = new OracleConnectionStringBuilder { DataSource = "//db:1521/CLIN", UserID = "leaf", Password = password }.ConnectionString;

            var (cs, _) = OracleConnectionString.WithManagedDriverKeywords($"{original};Unicode=true");

            Assert.Equal(password, Parse(cs).Password);
        }

        [Fact]
        public void Warning_Names_The_Setting_And_Each_Change()
        {
            var warning = OracleConnectionString.ChangesWarning("clinical database (LEAF_CLIN_DB)", new[] { "removed Unicode=true (x)", "removed Enlist=y (z)" });

            Assert.Contains("clinical database (LEAF_CLIN_DB)", warning);
            Assert.Contains("removed Unicode=true (x); removed Enlist=y (z)", warning);
        }
    }
}
