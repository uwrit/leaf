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

namespace IntegrationTests.Support
{
    /// <summary>
    /// Compares test output with a committed text file in Snapshots/. The snapshots record
    /// what each database driver does today, so a driver upgrade that changes behavior
    /// shows up as a reviewable diff.
    ///
    /// On a mismatch the actual output is written next to the snapshot as *.received.txt.
    /// Set LEAF_IT_UPDATE_SNAPSHOTS=1 to accept the new output instead.
    /// </summary>
    public static class Snapshot
    {
        static readonly Lazy<string> directory = new(() =>
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "IntegrationTests.csproj")))
            {
                dir = dir.Parent;
            }
            if (dir == null)
            {
                throw new InvalidOperationException("Could not find the IntegrationTests project directory");
            }
            return Path.Combine(dir.FullName, "Snapshots");
        });

        public static void Match(string name, string actual)
        {
            actual = actual.Replace("\r\n", "\n");
            var expectedPath = Path.Combine(directory.Value, $"{name}.txt");
            var receivedPath = Path.Combine(directory.Value, $"{name}.received.txt");

            if (Environment.GetEnvironmentVariable("LEAF_IT_UPDATE_SNAPSHOTS") == "1")
            {
                Directory.CreateDirectory(directory.Value);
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

            Directory.CreateDirectory(directory.Value);
            File.WriteAllText(receivedPath, actual);

            if (expected == null)
            {
                throw new XunitException($"No snapshot {name}.txt yet. Output written to {receivedPath}. " +
                                         "Review it, then rerun with LEAF_IT_UPDATE_SNAPSHOTS=1 to accept it.");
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
            var removed = a.Except(b).ToArray();
            var added = b.Except(a).ToArray();
            foreach (var line in removed) output.AppendLine($"- {line}");
            foreach (var line in added) output.AppendLine($"+ {line}");
            return output.ToString();
        }
    }
}
