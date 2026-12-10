// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using MySql.Data.MySqlClient;
using Services.Startup;
using Xunit;

namespace Tests
{
    public class MySqlConnectionStringTests
    {
        const string Base = "Server=db;Port=3306;Database=clin;Uid=leaf;Pwd=pw";

        [Theory]
        [InlineData("SslMode=None", "None", "Disabled", MySqlSslMode.Disabled)]
        [InlineData("sslmode=none", "none", "Disabled", MySqlSslMode.Disabled)]
        [InlineData("Ssl Mode = None ", "None", "Disabled", MySqlSslMode.Disabled)]
        [InlineData("Ssl-Mode=None", "None", "Disabled", MySqlSslMode.Disabled)]
        [InlineData("SslMode=Prefered", "Prefered", "Preferred", MySqlSslMode.Preferred)]
        public void Old_SslMode_Names_Get_The_Current_Name(string sslMode, string oldName, string newName, MySqlSslMode expected)
        {
            var (cs, oldSslMode, newSslMode) = MySqlConnectionString.WithCurrentSslModeNames($"{Base};{sslMode}");

            Assert.Equal(oldName, oldSslMode);
            Assert.Equal(newName, newSslMode);
            var parsed = new MySqlConnectionStringBuilder(cs);
            Assert.Equal(expected, parsed.SslMode);
            Assert.Equal("db", parsed.Server);
            Assert.Equal(3306u, parsed.Port);
            Assert.Equal("clin", parsed.Database);
            Assert.Equal("leaf", parsed.UserID);
            Assert.Equal("pw", parsed.Password);
        }

        [Theory]
        [InlineData(Base)]
        [InlineData(Base + ";SslMode=Disabled")]
        [InlineData(Base + ";SslMode=Preferred")]
        [InlineData(Base + ";SslMode=Required")]
        [InlineData(Base + ";SslMode=VerifyFull;Treat Tiny As Boolean=false")]
        [InlineData("")]
        [InlineData(null)]
        public void Other_Connection_Strings_Are_Unchanged(string connectionString)
        {
            var (cs, oldSslMode, newSslMode) = MySqlConnectionString.WithCurrentSslModeNames(connectionString);

            Assert.Equal(connectionString, cs);
            Assert.Null(oldSslMode);
            Assert.Null(newSslMode);
        }

        [Fact]
        public void Passwords_With_Special_Characters_Survive()
        {
            var password = "p;w='x\"y";
            var original = new MySqlConnectionStringBuilder { Server = "db", UserID = "leaf", Password = password }.ConnectionString;

            var (cs, _, newSslMode) = MySqlConnectionString.WithCurrentSslModeNames($"{original};SslMode=None");

            Assert.Equal("Disabled", newSslMode);
            var parsed = new MySqlConnectionStringBuilder(cs);
            Assert.Equal(password, parsed.Password);
            Assert.Equal(MySqlSslMode.Disabled, parsed.SslMode);
        }

        [Fact]
        public void Warning_Names_Both_Settings_And_Not_The_Connection_String()
        {
            var warning = MySqlConnectionString.RenamedSslModeWarning("clinical database (LEAF_CLIN_DB)", "None", "Disabled");

            Assert.Contains("clinical database (LEAF_CLIN_DB)", warning);
            Assert.Contains("SslMode=None", warning);
            Assert.Contains("SslMode=Disabled", warning);
        }
    }
}
