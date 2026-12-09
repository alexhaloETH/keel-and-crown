using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace Alexhalo.Worktrees
{
    public static class Labs
    {
        internal class Copy
        {
            public readonly Worktree Row;
            public readonly string Lab;
            public readonly Process Robocopy;
            public readonly StringBuilder Output = new StringBuilder();

            public Copy(Worktree row, string lab, string library)
            {
                Row = row;
                Lab = lab;
                string arguments = $"\"{library.TrimEnd('\\', '/')}\" \"{Path.Combine(lab, "Library")}\" /E /MT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP";
                Robocopy = Process.Start(new ProcessStartInfo("robocopy", arguments)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                });
                Robocopy.OutputDataReceived += (_, line) => { lock (Output) Output.AppendLine(line.Data); };
                Robocopy.BeginOutputReadLine();
            }
        }

        static readonly List<Copy> _copies = new List<Copy>();

        public static event Action Changed;
        public static string Error { get; private set; }
        public static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        public static string Prefix(IEnumerable<Worktree> rows) =>
            new string(rows.First(row => row.IsMain).Name.Where(char.IsLetterOrDigit).ToArray()) + "Lab";

        public static bool IsPreparing(Worktree row) => _copies.Any(copy => copy.Row.Root == row.Root);

        public static bool IsOpen(string project)
        {
            string lockfile = Path.Combine(project, "Temp", "UnityLockfile");
            if (!File.Exists(lockfile)) return false;
            try
            {
                using (File.Open(lockfile, FileMode.Open, FileAccess.Read, FileShare.None)) return false;
            }
            catch (IOException)
            {
                return true;
            }
        }

        public static void Match(List<Worktree> rows)
        {
            var labs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string lab in Directory.GetDirectories(Home, Prefix(rows) + "-*"))
            {
                string assets = NativePath.Final(Path.Combine(lab, "Assets"));
                if (assets != null && (!labs.ContainsKey(assets) || IsOpen(lab))) labs[assets] = lab;
            }
            foreach (Worktree row in rows)
            {
                string assets = NativePath.Final(Path.Combine(row.Project, "Assets"));
                if (assets == null || !labs.TryGetValue(assets, out string lab)) continue;
                row.Lab = lab;
                row.LabOpen = IsOpen(lab);
            }
        }

        public static void Open(Worktree row, List<Worktree> rows)
        {
            Error = null;
            try
            {
                if (row.Lab != null) Launch(row.Lab);
                else Create(row, rows);
                Changed?.Invoke();
            }
            catch (Exception e)
            {
                Fail(e.Message);
            }
        }

        static void Create(Worktree row, List<Worktree> rows)
        {
            string lab = Path.Combine(Home, Prefix(rows) + "-" + row.Name);
            if (Directory.Exists(Path.Combine(lab, "Assets"))) throw new IOException($"{lab} already holds another project's Assets.");
            Directory.CreateDirectory(lab);
            string library = LibrarySource(rows);
            if (library == null)
            {
                Link(lab, row.Project);
                Launch(lab);
                return;
            }
            _copies.Add(new Copy(row, lab, library));
            EditorApplication.LockReloadAssemblies();
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            foreach (Copy copy in _copies.Where(copy => copy.Robocopy.HasExited).ToList())
            {
                copy.Robocopy.WaitForExit();
                _copies.Remove(copy);
                EditorApplication.UnlockReloadAssemblies();
                try
                {
                    if (copy.Robocopy.ExitCode >= 8) throw new IOException($"Copying the Library into {copy.Lab} failed, robocopy exit code {copy.Robocopy.ExitCode}.\n{copy.Output}");
                    Link(copy.Lab, copy.Row.Project);
                    Launch(copy.Lab);
                    Changed?.Invoke();
                }
                catch (Exception e)
                {
                    Fail(e.Message);
                }
                finally
                {
                    copy.Robocopy.Dispose();
                }
            }
            if (_copies.Count == 0) EditorApplication.update -= Poll;
        }

        internal static void Link(string lab, string project)
        {
            foreach (string folder in new[] { "Packages", "ProjectSettings", "Assets" })
            {
                string link = Path.Combine(lab, folder);
                if (!Directory.Exists(link)) Shell.Run("cmd.exe", $"/c mklink /J \"{link}\" \"{Path.Combine(project, folder)}\"", lab);
            }
        }

        static void Launch(string lab) =>
            Process.Start(new ProcessStartInfo(EditorApplication.applicationPath, $"-projectPath \"{lab}\"") { UseShellExecute = false })?.Dispose();

        static void Fail(string message)
        {
            Error = message;
            Debug.LogError(message);
            Changed?.Invoke();
        }

        internal static string LibrarySource(List<Worktree> rows)
        {
            IEnumerable<string> labs = new[] { Path.Combine(Home, Prefix(rows)) }.Concat(rows.Where(row => row.Lab != null).Select(row => row.Lab));
            string seed = labs.FirstOrDefault(lab => Directory.Exists(Path.Combine(lab, "Library")) && !IsOpen(lab));
            return seed == null ? null : Path.Combine(seed, "Library");
        }
    }
}
