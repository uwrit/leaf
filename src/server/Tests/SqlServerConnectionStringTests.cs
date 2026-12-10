// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using Services.Startup;
using Xunit;

namespace Tests
{
    public class SqlServerConnectionStringTests
    {
        [Fact]
        public void No_Encryption_Settings_Gets_Previous_Driver_Defaults()
        {
            var (cs, added) = SqlServerConnectionString.WithLegacyEncryptionDefaults("Server=db;Database=LeafDB;User Id=leaf;Password=pw");

            Assert.True(added);
            Assert.Equal("Server=db;Database=LeafDB;User Id=leaf;Password=pw;Encrypt=False;TrustServerCertificate=True", cs);
        }

        [Fact]
        public void Trailing_Semicolon_Is_Not_Doubled()
        {
            var (cs, _) = SqlServerConnectionString.WithLegacyEncryptionDefaults("Server=db;Database=LeafDB; ");

            Assert.Equal("Server=db;Database=LeafDB;Encrypt=False;TrustServerCertificate=True", cs);
        }

        [Theory]
        [InlineData("Server=db;Encrypt=True")]
        [InlineData("Server=db;encrypt=false")]
        [InlineData("Server=db;Encrypt=Strict;TrustServerCertificate=False")]
        [InlineData("Server=db; ENCRYPT = yes")]
        public void Explicit_Encrypt_Is_Left_Alone(string original)
        {
            var (cs, added) = SqlServerConnectionString.WithLegacyEncryptionDefaults(original);

            Assert.False(added);
            Assert.Equal(original, cs);
        }

        [Theory]
        [InlineData("Server=db;TrustServerCertificate=False")]
        [InlineData("Server=db;Trust Server Certificate=True")]
        public void Explicit_TrustServerCertificate_Is_Kept(string original)
        {
            var (cs, added) = SqlServerConnectionString.WithLegacyEncryptionDefaults(original);

            Assert.True(added);
            Assert.Equal($"{original};Encrypt=False", cs);
        }

        [Fact]
        public void Encrypt_Inside_A_Quoted_Value_Is_Not_A_Setting()
        {
            var (cs, added) = SqlServerConnectionString.WithLegacyEncryptionDefaults("Server=db;Password='x;Encrypt=True'");

            Assert.True(added);
            Assert.EndsWith(";Encrypt=False;TrustServerCertificate=True", cs);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Missing_Connection_String_Is_Unchanged(string original)
        {
            var (cs, added) = SqlServerConnectionString.WithLegacyEncryptionDefaults(original);

            Assert.False(added);
            Assert.Equal(original, cs);
        }
    }
}
