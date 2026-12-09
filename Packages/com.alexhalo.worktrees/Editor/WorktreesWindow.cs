using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace Alexhalo.Worktrees
{
    public class WorktreesWindow : EditorWindow
    {
        List<Worktree> _rows = new List<Worktree>();
        string _error;
        Vector2 _scroll;

        [MenuItem("Tools/Worktrees")]
        static void OpenWindow() => GetWindow<WorktreesWindow>("Worktrees");

        void OnEnable()
        {
            Labs.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => Labs.Changed -= Refresh;

        void Refresh()
        {
            try
            {
                _rows = WorktreeList.Read();
                _error = null;
            }
            catch (Exception e)
            {
                _rows = new List<Worktree>();
                _error = e.Message;
            }
            Repaint();
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"{_rows.Count} worktrees", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("Refresh", "Reads the worktrees from git again."), EditorStyles.toolbarButton))
                    EditorApplication.delayCall += Refresh;
            }
            if (_error != null) EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (Labs.Error != null) EditorGUILayout.HelpBox(Labs.Error, MessageType.Warning);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (Worktree row in _rows) DrawRow(row);
            EditorGUILayout.EndScrollView();
        }

        void DrawRow(Worktree row)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(row.Name, EditorStyles.boldLabel);
                    GUILayout.Label(row.Branch ?? "detached", EditorStyles.miniLabel);
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(new GUIContent(Status(row), row.Lab), EditorStyles.miniBoldLabel);
                }
                GUILayout.Label($"{row.When}: {row.Subject}", EditorStyles.wordWrappedMiniLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    if (!row.IsMain && !row.IsCurrent) DrawOpenButton(row);
                    if (GUILayout.Button(new GUIContent("Show in Explorer", row.Root)))
                        Process.Start("explorer.exe", $"\"{row.Root}\"")?.Dispose();
                }
            }
        }

        void DrawOpenButton(Worktree row)
        {
            using (new EditorGUI.DisabledScope(row.State == LabState.Open || row.State == LabState.Preparing))
            {
                if (!GUILayout.Button(new GUIContent("Open in Unity", "Opens this worktree in its own Unity Editor, making its lab first if it has none."))) return;
                List<Worktree> rows = _rows;
                EditorApplication.delayCall += () => Labs.Open(row, rows);
            }
        }

        static string Status(Worktree row)
        {
            if (row.IsCurrent) return "this project";
            if (row.IsMain) return "main checkout";
            switch (row.State)
            {
                case LabState.Preparing: return "preparing lab";
                case LabState.Open: return "lab open";
                case LabState.Ready: return "lab ready";
                default: return "no lab";
            }
        }
    }
}
