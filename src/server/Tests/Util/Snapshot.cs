// Copyright (c) 2026, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.IO;
using System.Linq;
using System.Text;
using Xunit.Sdk;

namespace Tests.Util
{
    /// <summary>
    /// Compares test output with a committed text file in Snapshots/, the same way the integration
    /// tests do, so a library change that alters behavior shows up as a reviewable diff.
    ///
    /// On a mismatch the actual output is written next to the snapshot as *.received.txt.
    /// Set LEAF_TEST_UPDATE_SNAPSHOTS=1 to accept the new output instead.
    /// </summary>
    public static class Snapshot
    {
        static readonly Lazy<string> project = new(() =>
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Tests.csproj")))
            {
                dir = dir.Parent;
            }
            if (dir == null)
            {
                throw new InvalidOperationException("Could not find the Tests project directory");
            }
            return dir.FullName;
        });

        /// <summary>
        /// Path of a file in the Tests project, such as a fixture.
        /// </summary>
        public static string ProjectFile(params string[] parts) => Path.Combine(new[] { project.Value }.Concat(parts).ToArray());

        public static void Match(string name, string actual)
        {
            var directory = ProjectFile("Snapshots");
            actual = actual.Replace("\r\n", "\n");
            var expectedPath = Path.Combine(directory, $"{name}.txt");
            var receivedPath = Path.Combine(directory, $"{name}.received.txt");

            if (Environment.GetEnvironmentVariable("LEAF_TEST_UPDATE_SNAPSHOTS") == "1")
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(expectedPath, actual);
                File.Delete(receivedPath);
                return;
            }

            var expected = File.Exists(expectedPath)
                ? File.ReadAllText(expectedPath).Replace("\r\n", "\n")
                : null;

            if (expected == actual)
            {
                File.Delete(receivedPath);
                return;
            }

            Directory.CreateDirectory(directory);
            File.WriteAllText(receivedPath, actual);

            if (expected == null)
            {
                throw new XunitException($"No snapshot {name}.txt yet. Output written to {receivedPath}. " +
                                         "Review it, then rerun with LEAF_TEST_UPDATE_SNAPSHOTS=1 to accept it.");
            }
            throw new XunitException($"{name} differs from its snapshot. Output written to {receivedPath}.\n" +
                                     Diff(expected, actual));
        }

        // Simple line diff that lists changed, added and removed lines; enough to see what moved.
        static string Diff(string expected, string actual)
        {
            var a = expected.Split('\n');
            var b = actual.Split('\n');
            var output = new StringBuilder();
            foreach (var line in a.Except(b)) output.AppendLine($"- {line}");
            foreach (var line in b.Except(a)) output.AppendLine($"+ {line}");
            return output.ToString();
        }
    }
}
