/*
Copyright (c) 2026 Xavier Arpa López Thomas Peter ('xavierarpa')

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace XavierArpa.MarkDownViewer
{
    public sealed class MarkdownViewerWindow : EditorWindow
    {
        #region Fields

        private const string PrefKeyFolder = "MarkDownViewer_FolderPath";

        private const string PrefKeyFile = "MarkDownViewer_FilePath";

        private DefaultAsset folder;

        private string folderPath;

        private string[] fileNames;

        private string[] filePaths;

        private int selectedIndex = -1;

        private string markdownContent;

        private Vector2 contentScroll;

        private MarkdownRenderer renderer;
        #endregion

        #region Main

        [MenuItem("Window/Markdown Viewer")]
        static void Open()
        {
            GetWindow<MarkdownViewerWindow>("Markdown Viewer");
        }

        void OnEnable()
        {
            renderer = new MarkdownRenderer();

            string savedFolder = EditorPrefs.GetString(PrefKeyFolder, "");
            if (string.IsNullOrEmpty(savedFolder))
            {
                return;
            }

            folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(savedFolder);
            if (folder == null)
            {
                return;
            }

            folderPath = savedFolder;
            ScanFolder();

            string savedFile = EditorPrefs.GetString(PrefKeyFile, "");
            if (string.IsNullOrEmpty(savedFile))
            {
                return;
            }

            for (int i = 0; i < filePaths.Length; i++)
            {
                if (filePaths[i] == savedFile)
                {
                    SelectFile(i);
                    break;
                }
            }
        }

        void OnGUI()
        {
            DrawToolbar();

            if (selectedIndex >= 0 && markdownContent != null)
            {
                DrawContent();
            }
            else
            {
                EditorGUILayout.HelpBox("Selecciona una carpeta y elige un archivo .md para visualizar.", MessageType.Info);
            }
        }
        #endregion

        #region Toolbar

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            EditorGUILayout.LabelField("Folder:", GUILayout.Width(42));
            EditorGUI.BeginChangeCheck();
            folder = (DefaultAsset)EditorGUILayout.ObjectField(folder, typeof(DefaultAsset), false, GUILayout.Width(200));
            if (EditorGUI.EndChangeCheck())
            {
                OnFolderChanged();
            }

            GUILayout.Space(4);

            GUI.enabled = filePaths != null && filePaths.Length > 0;
            string label = selectedIndex >= 0 && fileNames != null && selectedIndex < fileNames.Length
                ? fileNames[selectedIndex]
                : "Select file...";
            if (GUILayout.Button(label, EditorStyles.toolbarDropDown, GUILayout.MinWidth(150)))
            {
                Rect rect = GUILayoutUtility.GetLastRect();
                MarkdownFileSearchPopup.Show(rect, fileNames, filePaths, selectedIndex, SelectFile);
            }
            GUI.enabled = true;

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("\u21BB", EditorStyles.toolbarButton, GUILayout.Width(24)))
            {
                RefreshFiles();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void OnFolderChanged()
        {
            if (folder != null)
            {
                string path = AssetDatabase.GetAssetPath(folder);
                if (AssetDatabase.IsValidFolder(path))
                {
                    folderPath = path;
                    EditorPrefs.SetString(PrefKeyFolder, folderPath);
                    ScanFolder();
                }
                else
                {
                    folder = null;
                    folderPath = null;
                    ClearFiles();
                }
            }
            else
            {
                folderPath = null;
                EditorPrefs.DeleteKey(PrefKeyFolder);
                ClearFiles();
            }
        }

        private void RefreshFiles()
        {
            if (string.IsNullOrEmpty(folderPath))
            {
                return;
            }

            string prevPath = selectedIndex >= 0 && filePaths != null ? filePaths[selectedIndex] : null;
            ScanFolder();

            if (prevPath == null)
            {
                return;
            }

            for (int i = 0; i < filePaths.Length; i++)
            {
                if (filePaths[i] == prevPath)
                {
                    SelectFile(i);
                    return;
                }
            }
        }
        #endregion

        #region Files

        private void ScanFolder()
        {
            selectedIndex = -1;
            markdownContent = null;

            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                ClearFiles();
                return;
            }

            string[] files = Directory.GetFiles(folderPath, "*.md", SearchOption.AllDirectories);
            var names = new List<string>(files.Length);
            var paths = new List<string>(files.Length);

            foreach (string file in files)
            {
                string normalized = file.Replace("\\", "/");
                names.Add(Path.GetFileNameWithoutExtension(file));
                paths.Add(normalized);
            }

            fileNames = names.ToArray();
            filePaths = paths.ToArray();
        }

        private void ClearFiles()
        {
            fileNames = null;
            filePaths = null;
            selectedIndex = -1;
            markdownContent = null;
            EditorPrefs.DeleteKey(PrefKeyFile);
        }

        private void SelectFile(int index)
        {
            selectedIndex = index;
            if (index >= 0 && filePaths != null && index < filePaths.Length && File.Exists(filePaths[index]))
            {
                markdownContent = File.ReadAllText(filePaths[index]);
                renderer.Parse(markdownContent);
                EditorPrefs.SetString(PrefKeyFile, filePaths[index]);
                contentScroll = Vector2.zero;
            }
        }
        #endregion

        #region Content

        private void DrawContent()
        {
            contentScroll = EditorGUILayout.BeginScrollView(contentScroll);
            GUILayout.Space(8);
            renderer.Draw();
            EditorGUILayout.EndScrollView();
        }
        #endregion
    }
}
