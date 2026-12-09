using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Alexhalo.Worktrees
{
    public static class WorktreeList
    {
        const string BranchPrefix = "branch refs/heads/";

        public static List<Worktree> Read()
        {
            string project = Path.GetDirectoryName(NativePath.Final(Application.dataPath));
            List<Worktree> rows = Parse(Shell.Run("git", "worktree list --porcelain", project));
            Worktree current = rows.Where(row => IsWithin(project, row.Root)).OrderByDescending(row => row.Root.Length).FirstOrDefault();
            string inside = current == null ? "" : project.Substring(current.Root.Length).TrimStart(Path.DirectorySeparatorChar);
            if (current != null) current.IsCurrent = true;
            foreach (Worktree row in rows) row.Project = Path.Combine(row.Root, inside);
            AddCommits(rows, project);
            Labs.Match(rows);
            return rows;
        }

        public static void LogRows()
        {
            List<Worktree> rows = Read();
            foreach (Worktree row in rows)
                Debug.Log($"[Worktrees] {row.Name} | {row.Branch ?? "detached"} | {row.When}: {row.Subject} | lab {row.State}: {row.Lab ?? "-"}{(row.IsMain ? " | main" : "")}{(row.IsCurrent ? " | this project" : "")}");
            Debug.Log($"[Worktrees] a new lab copies its Library from {Labs.LibrarySource(rows) ?? "nowhere, Unity imports from scratch"}");
        }

        static List<Worktree> Parse(string porcelain)
        {
            var rows = new List<Worktree>();
            Worktree last = null;
            foreach (string line in porcelain.Split('\n').Select(line => line.TrimEnd('\r')))
            {
                if (line.StartsWith("worktree ", StringComparison.Ordinal))
                {
                    string root = NativePath.Final(line.Substring("worktree ".Length));
                    rows.Add(last = new Worktree { Root = root, Name = Path.GetFileName(root), IsMain = rows.Count == 0 });
                }
                else if (last != null && line.StartsWith("HEAD ", StringComparison.Ordinal)) last.Head = line.Substring("HEAD ".Length);
                else if (last != null && line.StartsWith(BranchPrefix, StringComparison.Ordinal)) last.Branch = line.Substring(BranchPrefix.Length);
            }
            rows.RemoveAll(row => row.Root == null);
            return rows;
        }

        static void AddCommits(List<Worktree> rows, string directory)
        {
            string[] heads = rows.Select(row => row.Head).Where(head => head != null && head.Trim('0').Length > 0).Distinct().ToArray();
            if (heads.Length == 0) return;
            var commits = new Dictionary<string, string[]>();
            foreach (string line in Shell.Run("git", "log --no-walk --format=%H%x1f%cr%x1f%s " + string.Join(" ", heads), directory).Split('\n'))
            {
                string[] fields = line.TrimEnd('\r').Split('\x1f');
                if (fields.Length == 3) commits[fields[0]] = fields;
            }
            foreach (Worktree row in rows)
            {
                if (row.Head == null || !commits.TryGetValue(row.Head, out string[] commit)) continue;
                row.When = commit[1];
                row.Subject = commit[2];
            }
        }

        static bool IsWithin(string path, string root) =>
            path.Equals(root, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
