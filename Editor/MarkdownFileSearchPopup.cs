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
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace XavierArpa.MarkDownViewer
{
    internal sealed class MarkdownFileSearchPopup : EditorWindow
    {
        #region Fields

        private const float PopupWidth = 450f;

        private const float PopupHeight = 300f;

        private const float ItemHeight = 22f;

        private const string SearchControlName = "MDFileSearchFilter";

        private string[] names;

        private string[] paths;

        private Action<int> onSelected;

        private string filter = "";

        private Vector2 scroll;

        private int keyboardIndex = -1;

        private bool focusSearch = true;

        private readonly List<int> filteredIndices = new();

        private GUIStyle nameStyle;

        private GUIStyle pathStyle;
        #endregion

        #region Main

        public static void Show(Rect activatorRect, string[] names, string[] paths, int currentIndex, Action<int> onSelected)
        {
            var popup = CreateInstance<MarkdownFileSearchPopup>();
            popup.names = names;
            popup.paths = paths;
            popup.onSelected = onSelected;
            popup.keyboardIndex = -1;
            popup.ShowAsDropDown(GUIUtility.GUIToScreenRect(activatorRect), new Vector2(PopupWidth, PopupHeight));
        }

        void OnEnable()
        {
            wantsMouseMove = true;
        }

        void OnGUI()
        {
            InitStyles();
            DrawSearchBar();
            BuildFilteredList();
            HandleKeyboard();
            DrawList();
        }
        #endregion

        #region Methods

        private void InitStyles()
        {
            if (nameStyle != null)
            {
                return;
            }

            nameStyle = new GUIStyle(EditorStyles.label)
            {
                richText = false,
                fontSize = 12
            };

            pathStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = 9,
                normal = { textColor = new Color(0.5f, 0.5f, 0.5f) },
                hover = { textColor = new Color(0.5f, 0.5f, 0.5f) }
            };
        }

        private void HandleKeyboard()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown)
            {
                return;
            }

            switch (e.keyCode)
            {
                case KeyCode.Escape:
                    e.Use();
                    Close();
                    break;
                case KeyCode.UpArrow:
                    e.Use();
                    keyboardIndex = Mathf.Max(0, keyboardIndex - 1);
                    Repaint();
                    break;
                case KeyCode.DownArrow:
                    e.Use();
                    keyboardIndex = Mathf.Min(filteredIndices.Count - 1, keyboardIndex + 1);
                    Repaint();
                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    e.Use();
                    if (keyboardIndex >= 0 && keyboardIndex < filteredIndices.Count)
                    {
                        SelectItem(filteredIndices[keyboardIndex]);
                    }
                    break;
            }
        }

        private void DrawSearchBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUI.SetNextControlName(SearchControlName);

            EditorGUI.BeginChangeCheck();
            filter = EditorGUILayout.TextField(filter, EditorStyles.toolbarSearchField);
            if (EditorGUI.EndChangeCheck())
            {
                keyboardIndex = -1;
            }

            if (GUILayout.Button(GUIContent.none, string.IsNullOrEmpty(filter)
                ? EditorStyles.toolbarSearchField
                : GUI.skin.FindStyle("ToolbarSearchCancelButton") ?? EditorStyles.toolbarButton,
                GUILayout.Width(14f)))
            {
                filter = "";
                keyboardIndex = -1;
                GUI.FocusControl(null);
            }

            EditorGUILayout.EndHorizontal();

            if (focusSearch)
            {
                EditorGUI.FocusTextInControl(SearchControlName);
                focusSearch = false;
            }
        }

        private void BuildFilteredList()
        {
            filteredIndices.Clear();

            bool hasFilter = !string.IsNullOrEmpty(filter);

            for (int i = 0; i < names.Length; i++)
            {
                if (hasFilter)
                {
                    bool matchesName = names[i].IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool matchesPath = paths[i].IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!matchesName && !matchesPath)
                    {
                        continue;
                    }
                }

                filteredIndices.Add(i);
            }
        }

        private void DrawList()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);

            if (filteredIndices.Count == 0)
            {
                EditorGUILayout.LabelField("No se encontraron resultados.", EditorStyles.centeredGreyMiniLabel);
            }
            else
            {
                for (int fi = 0; fi < filteredIndices.Count; fi++)
                {
                    DrawItem(filteredIndices[fi], fi);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawItem(int originalIndex, int filteredIndex)
        {
            var rect = GUILayoutUtility.GetRect(GUIContent.none, EditorStyles.label,
                GUILayout.ExpandWidth(true), GUILayout.Height(ItemHeight));

            bool isHovered = rect.Contains(Event.current.mousePosition);
            bool isKeyboardSelected = filteredIndex == keyboardIndex;

            if (isHovered || isKeyboardSelected)
            {
                EditorGUI.DrawRect(rect, new Color(0.24f, 0.48f, 0.9f, 0.4f));
                Repaint();
            }

            var nameRect = new Rect(rect.x + 6, rect.y, rect.width * 0.45f, rect.height);
            EditorGUI.LabelField(nameRect, names[originalIndex], nameStyle);

            var pathRect = new Rect(rect.x + rect.width * 0.45f, rect.y, rect.width * 0.55f - 6, rect.height);
            EditorGUI.LabelField(pathRect, "(" + paths[originalIndex] + ")", pathStyle);

            if (Event.current.type == EventType.MouseDown && isHovered)
            {
                Event.current.Use();
                SelectItem(originalIndex);
            }
        }

        private void SelectItem(int index)
        {
            onSelected?.Invoke(index);
            Close();
            GUIUtility.ExitGUI();
        }
        #endregion
    }
}
