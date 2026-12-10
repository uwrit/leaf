// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.Data;
using System.Linq;
using Services.Compiler;
using Xunit;

namespace Tests
{
    /// <summary>
    /// Npgsql 10 and later return DateOnly and TimeOnly for PostgreSQL date and time columns
    /// read without a type. Leaf's reader returns DateTime and TimeSpan for them, as before.
    /// </summary>
    public class WrappedDbDataReaderTests
    {
        static WrappedDbDataReader FirstRow()
        {
            var table = new DataTable();
            table.Columns.Add("d", typeof(DateOnly));
            table.Columns.Add("t", typeof(TimeOnly));
            table.Columns.Add("dt", typeof(DateTime)).DateTimeMode = DataSetDateTime.Utc;
            table.Columns.Add("s", typeof(string));
            table.Columns.Add("empty", typeof(DateOnly));
            table.Rows.Add(new DateOnly(2001, 2, 3), new TimeOnly(4, 5, 6), new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc), "abc", DBNull.Value);

            var reader = new WrappedDbDataReader(null, table.CreateDataReader());
            Assert.True(reader.Read());
            return reader;
        }

        [Fact]
        public void DateOnly_And_TimeOnly_Read_As_DateTime_And_TimeSpan()
        {
            var reader = FirstRow();

            var date = Assert.IsType<DateTime>(reader.GetNullableObject(0));
            Assert.Equal(new DateTime(2001, 2, 3), date);
            Assert.Equal(DateTimeKind.Unspecified, date.Kind);
            Assert.Equal(new TimeSpan(4, 5, 6), Assert.IsType<TimeSpan>(reader.GetNullableObject(1)));

            Assert.Equal(new DateTime(2001, 2, 3), Assert.IsType<DateTime>(reader[0]));
            Assert.Equal(new DateTime(2001, 2, 3), Assert.IsType<DateTime>(reader["d"]));
            Assert.Equal(new TimeSpan(4, 5, 6), Assert.IsType<TimeSpan>(reader["t"]));
        }

        [Fact]
        public void Other_Values_Are_Unchanged()
        {
            var reader = FirstRow();

            var dateTime = Assert.IsType<DateTime>(reader["dt"]);
            Assert.Equal(new DateTime(2001, 2, 3, 4, 5, 6), dateTime);
            Assert.Equal(DateTimeKind.Utc, dateTime.Kind);
            Assert.Equal("abc", reader.GetNullableObject(3));
            Assert.Null(reader.GetNullableObject(4));
            Assert.Equal(DBNull.Value, reader["empty"]);
        }

        [Fact]
        public void Column_Schema_Reports_DateTime_And_TimeSpan()
        {
            var types = FirstRow().GetColumnSchema().Select(c => c.DataType);

            Assert.Equal(new[] { typeof(DateTime), typeof(TimeSpan), typeof(DateTime), typeof(string), typeof(DateTime) }, types);
        }
    }
}
