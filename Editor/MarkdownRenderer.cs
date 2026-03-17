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
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor;

namespace XavierArpa.MarkDownViewer
{
    internal sealed class MarkdownRenderer
    {
        #region Types

        enum BlockType
        {
            Paragraph,
            H1, H2, H3, H4, H5, H6,
            CodeBlock,
            UnorderedList,
            OrderedList,
            Blockquote,
            HorizontalRule,
            Table
        }

        struct LinkInfo
        {
            public string Text;
            public string Url;
        }

        struct Block
        {
            public BlockType Type;
            public string Content;
            public List<LinkInfo> Links;
        }
        #endregion

        #region Fields

        private readonly List<Block> blocks = new();

        private GUIStyle h1Style;
        private GUIStyle h2Style;
        private GUIStyle h3Style;
        private GUIStyle h4Style;
        private GUIStyle paragraphStyle;
        private GUIStyle codeBlockStyle;
        private GUIStyle codeLineStyle;
        private GUIStyle blockquoteStyle;
        private GUIStyle listItemStyle;
        private GUIStyle linkStyle;
        private GUIStyle tableHeaderStyle;
        private GUIStyle tableCellStyle;
        private bool stylesReady;

        private readonly List<string[][]> tables = new();
        private List<LinkInfo> pendingLinks;

        private static readonly Regex BadgeLinkRegex = new(@"\[!\[([^\]]*)\]\(((?:[^()]|\([^()]*\))+)\)\]\(((?:[^()]|\([^()]*\))+)\)");
        private static readonly Regex ImageRegex = new(@"!\[([^\]]*)\]\(((?:[^()]|\([^()]*\))+)\)");
        private static readonly Regex LinkRegex = new(@"\[([^\]]+)\]\(((?:[^()]|\([^()]*\))+)\)");

        private static readonly Color CodeBlockBg = new(0.12f, 0.12f, 0.12f, 0.6f);
        private static readonly Color TableHeaderBg = new(0.18f, 0.18f, 0.18f, 0.8f);
        private static readonly Color TableRowAltBg = new(0.15f, 0.15f, 0.15f, 0.4f);
        private static readonly Color TableBorderColor = new(0.3f, 0.3f, 0.3f, 0.6f);
        private static readonly Color HrColor = new(0.35f, 0.35f, 0.35f, 1f);
        private static readonly Color BlockquoteBorder = new(0.4f, 0.4f, 0.4f, 1f);
        private static readonly Color HeaderUnderline = new(0.3f, 0.3f, 0.3f, 0.6f);
        #endregion

        #region Parse

        public void Parse(string markdown)
        {
            blocks.Clear();
            tables.Clear();
            if (string.IsNullOrEmpty(markdown))
            {
                return;
            }

            string[] lines = markdown.Replace("\r\n", "\n").Split('\n');
            bool inCodeBlock = false;
            var codeLines = new List<string>();
            var paragraphLines = new List<string>();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                if (line.TrimStart().StartsWith("```"))
                {
                    if (inCodeBlock)
                    {
                        blocks.Add(new Block { Type = BlockType.CodeBlock, Content = string.Join("\n", codeLines) });
                        codeLines.Clear();
                        inCodeBlock = false;
                    }
                    else
                    {
                        FlushParagraph(paragraphLines);
                        inCodeBlock = true;
                    }
                    continue;
                }

                if (inCodeBlock)
                {
                    codeLines.Add(line);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    FlushParagraph(paragraphLines);
                    continue;
                }

                string trimmed = line.Trim();

                if (paragraphLines.Count > 0 && IsSetextHeading(trimmed))
                {
                    BlockType hType = trimmed[0] == '=' ? BlockType.H1 : BlockType.H2;
                    string content = string.Join(" ", paragraphLines).Trim();
                    paragraphLines.Clear();
                    blocks.Add(CreateFormattedBlock(hType, content));
                    continue;
                }

                if (trimmed.StartsWith("#"))
                {
                    int level = 0;
                    while (level < trimmed.Length && trimmed[level] == '#')
                    {
                        level++;
                    }

                    if (level <= 6 && level < trimmed.Length && trimmed[level] == ' ')
                    {
                        FlushParagraph(paragraphLines);
                        string content = trimmed.Substring(level).Trim();
                        blocks.Add(CreateFormattedBlock(BlockType.H1 + (level - 1), content));
                        continue;
                    }
                }

                if (IsTableRow(trimmed))
                {
                    FlushParagraph(paragraphLines);
                    var tableRows = new List<string> { trimmed };
                    while (i + 1 < lines.Length && IsTableRow(lines[i + 1].Trim()))
                    {
                        i++;
                        tableRows.Add(lines[i].Trim());
                    }
                    FlushTable(tableRows);
                    continue;
                }

                if (IsHorizontalRule(trimmed))
                {
                    FlushParagraph(paragraphLines);
                    blocks.Add(new Block { Type = BlockType.HorizontalRule });
                    continue;
                }

                if (trimmed.StartsWith(">"))
                {
                    FlushParagraph(paragraphLines);
                    string content = trimmed.Length > 1 ? trimmed.Substring(1).TrimStart() : "";
                    blocks.Add(CreateFormattedBlock(BlockType.Blockquote, content));
                    continue;
                }

                if ((trimmed.StartsWith("- ") || trimmed.StartsWith("* ") || trimmed.StartsWith("+ ")) && trimmed.Length > 2)
                {
                    FlushParagraph(paragraphLines);
                    string content = trimmed.Substring(2);
                    blocks.Add(CreateFormattedBlock(BlockType.UnorderedList, content));
                    continue;
                }

                var match = Regex.Match(trimmed, @"^(\d+)\.\s+(.+)$");
                if (match.Success)
                {
                    FlushParagraph(paragraphLines);
                    pendingLinks = new List<LinkInfo>();
                    string formatted = match.Groups[1].Value + ". " + FormatInline(match.Groups[2].Value);
                    blocks.Add(new Block { Type = BlockType.OrderedList, Content = formatted, Links = pendingLinks });
                    pendingLinks = null;
                    continue;
                }

                paragraphLines.Add(line);
            }

            FlushParagraph(paragraphLines);

            if (inCodeBlock && codeLines.Count > 0)
            {
                blocks.Add(new Block { Type = BlockType.CodeBlock, Content = string.Join("\n", codeLines) });
            }
        }

        private Block CreateFormattedBlock(BlockType type, string rawContent)
        {
            pendingLinks = new List<LinkInfo>();
            string formatted = FormatInline(rawContent);
            var block = new Block { Type = type, Content = formatted, Links = pendingLinks };
            pendingLinks = null;
            return block;
        }

        private void FlushParagraph(List<string> lines)
        {
            if (lines.Count == 0)
            {
                return;
            }

            blocks.Add(CreateFormattedBlock(BlockType.Paragraph, string.Join(" ", lines)));
            lines.Clear();
        }

        private static bool IsHorizontalRule(string line)
        {
            if (line.Length < 3)
            {
                return false;
            }

            char first = '\0';
            int count = 0;

            foreach (char c in line)
            {
                if (c == ' ')
                {
                    continue;
                }

                if (c != '-' && c != '*' && c != '_')
                {
                    return false;
                }

                if (first == '\0')
                {
                    first = c;
                }
                else if (c != first)
                {
                    return false;
                }

                count++;
            }

            return count >= 3;
        }

        private static bool IsSetextHeading(string line)
        {
            if (line.Length < 2)
            {
                return false;
            }

            char ch = line[0];
            if (ch != '=' && ch != '-')
            {
                return false;
            }

            foreach (char c in line)
            {
                if (c != ch && c != ' ')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsTableRow(string line)
        {
            return line.Length >= 3 && line[0] == '|' && line[line.Length - 1] == '|';
        }

        private static bool IsTableSeparator(string line)
        {
            foreach (char c in line)
            {
                if (c != '|' && c != '-' && c != ':' && c != ' ')
                {
                    return false;
                }
            }
            return line.Contains("-");
        }

        private static string[] ParseTableCells(string row)
        {
            string inner = row.Substring(1, row.Length - 2);
            string[] cells = inner.Split('|');
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = cells[i].Trim();
            }
            return cells;
        }

        private void FlushTable(List<string> rows)
        {
            if (rows.Count < 2)
            {
                return;
            }

            var dataRows = new List<string[]>();

            foreach (string row in rows)
            {
                if (IsTableSeparator(row))
                {
                    continue;
                }
                string[] cells = ParseTableCells(row);
                dataRows.Add(cells);
            }

            if (dataRows.Count == 0)
            {
                return;
            }

            var allLinks = new List<LinkInfo>();
            for (int r = 0; r < dataRows.Count; r++)
            {
                for (int c = 0; c < dataRows[r].Length; c++)
                {
                    pendingLinks = new List<LinkInfo>();
                    dataRows[r][c] = FormatInline(dataRows[r][c]);
                    allLinks.AddRange(pendingLinks);
                }
            }
            pendingLinks = null;

            int tableIndex = tables.Count;
            tables.Add(dataRows.ToArray());
            blocks.Add(new Block { Type = BlockType.Table, Content = tableIndex.ToString(), Links = allLinks });
        }

        private string FormatInline(string text)
        {
            text = Regex.Replace(text, @"`([^`]+)`", "<color=#d7ba7d>$1</color>");
            text = BadgeLinkRegex.Replace(text, m =>
            {
                pendingLinks?.Add(new LinkInfo { Text = m.Groups[1].Value, Url = m.Groups[3].Value });
                return "<color=#4493f8>" + m.Groups[1].Value + "</color>";
            });
            text = ImageRegex.Replace(text, "[$1]");
            text = LinkRegex.Replace(text, m =>
            {
                pendingLinks?.Add(new LinkInfo { Text = m.Groups[1].Value, Url = m.Groups[2].Value });
                return "<color=#4493f8>" + m.Groups[1].Value + "</color>";
            });
            text = Regex.Replace(text, @"\*\*\*(.+?)\*\*\*", "<b><i>$1</i></b>");
            text = Regex.Replace(text, @"\*\*(.+?)\*\*", "<b>$1</b>");
            text = Regex.Replace(text, @"__(.+?)__", "<b>$1</b>");
            text = Regex.Replace(text, @"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", "<i>$1</i>");
            text = Regex.Replace(text, @"~~(.+?)~~", "$1");
            return text;
        }
        #endregion

        #region Draw

        public void Draw()
        {
            EnsureStyles();

            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                switch (block.Type)
                {
                    case BlockType.H1:
                        GUILayout.Space(14);
                        GUILayout.Label(block.Content, h1Style);
                        DrawLine(HeaderUnderline);
                        GUILayout.Space(6);
                        break;
                    case BlockType.H2:
                        GUILayout.Space(12);
                        GUILayout.Label(block.Content, h2Style);
                        DrawLine(HeaderUnderline);
                        GUILayout.Space(5);
                        break;
                    case BlockType.H3:
                        GUILayout.Space(10);
                        GUILayout.Label(block.Content, h3Style);
                        GUILayout.Space(4);
                        break;
                    case BlockType.H4:
                    case BlockType.H5:
                    case BlockType.H6:
                        GUILayout.Space(6);
                        GUILayout.Label(block.Content, h4Style);
                        GUILayout.Space(3);
                        break;
                    case BlockType.Paragraph:
                        GUILayout.Label(block.Content, paragraphStyle);
                        GUILayout.Space(6);
                        break;
                    case BlockType.CodeBlock:
                        DrawCodeBlock(block.Content);
                        break;
                    case BlockType.UnorderedList:
                        GUILayout.Label("  \u2022  " + block.Content, listItemStyle);
                        break;
                    case BlockType.OrderedList:
                        GUILayout.Label("     " + block.Content, listItemStyle);
                        break;
                    case BlockType.Blockquote:
                        DrawBlockquote(block.Content);
                        break;
                    case BlockType.Table:
                        if (int.TryParse(block.Content, out int tableIdx) && tableIdx < tables.Count)
                        {
                            DrawTable(tables[tableIdx]);
                        }
                        break;
                    case BlockType.HorizontalRule:
                        DrawHorizontalRule();
                        break;
                }
                DrawBlockLinks(block.Links);
            }

            GUILayout.Space(20);
        }

        private static void DrawLine(Color color)
        {
            Rect rect = GUILayoutUtility.GetRect(0, 1, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, color);
            }
        }

        private void DrawBlockLinks(List<LinkInfo> links)
        {
            if (links == null || links.Count == 0)
            {
                return;
            }

            foreach (var link in links)
            {
                var content = new GUIContent("  \u2197 " + link.Text, link.Url);
                Rect rect = GUILayoutUtility.GetRect(content, linkStyle, GUILayout.ExpandWidth(false));
                EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);

                if (Event.current.type == EventType.Repaint)
                {
                    linkStyle.Draw(rect, content, rect.Contains(Event.current.mousePosition), false, false, false);
                }
                else if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                {
                    Event.current.Use();
                    Application.OpenURL(link.Url);
                }
            }
        }

        private void DrawCodeBlock(string content)
        {
            GUILayout.Space(4);

            Rect bgRect = EditorGUILayout.BeginVertical(codeBlockStyle);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(bgRect, CodeBlockBg);
            }

            string[] lines = content.Split('\n');
            foreach (string line in lines)
            {
                GUILayout.Label(line, codeLineStyle);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(4);
        }

        private void DrawBlockquote(string content)
        {
            GUILayout.Space(2);
            Rect rect = EditorGUILayout.BeginVertical();
            GUILayout.Label(content, blockquoteStyle);
            EditorGUILayout.EndVertical();

            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(new Rect(rect.x + 4, rect.y, 3, rect.height), BlockquoteBorder);
            }

            GUILayout.Space(2);
        }

        private void DrawTable(string[][] rows)
        {
            if (rows.Length == 0)
            {
                return;
            }

            GUILayout.Space(6);

            int colCount = rows[0].Length;
            float totalWidth = EditorGUIUtility.currentViewWidth - 30;
            float colWidth = totalWidth / colCount;

            for (int r = 0; r < rows.Length; r++)
            {
                Rect rowRect = EditorGUILayout.BeginHorizontal();

                if (Event.current.type == EventType.Repaint)
                {
                    if (r == 0)
                    {
                        EditorGUI.DrawRect(rowRect, TableHeaderBg);
                    }
                    else if (r % 2 == 0)
                    {
                        EditorGUI.DrawRect(rowRect, TableRowAltBg);
                    }
                }

                GUIStyle style = r == 0 ? tableHeaderStyle : tableCellStyle;

                for (int c = 0; c < colCount; c++)
                {
                    string text = c < rows[r].Length ? rows[r][c] : "";
                    GUILayout.Label(text, style, GUILayout.Width(colWidth), GUILayout.Height(22));
                }

                EditorGUILayout.EndHorizontal();

                if (r == 0)
                {
                    Rect lineRect = GUILayoutUtility.GetRect(0, 1, GUILayout.ExpandWidth(true));
                    if (Event.current.type == EventType.Repaint)
                    {
                        EditorGUI.DrawRect(lineRect, TableBorderColor);
                    }
                }
            }

            GUILayout.Space(6);
        }

        private static void DrawHorizontalRule()
        {
            GUILayout.Space(8);
            Rect rect = GUILayoutUtility.GetRect(0, 1, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, HrColor);
            }
            GUILayout.Space(8);
        }
        #endregion

        #region Styles

        private void EnsureStyles()
        {
            if (stylesReady)
            {
                return;
            }

            stylesReady = true;

            h1Style = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 26, wordWrap = true, richText = true,
                margin = new RectOffset(4, 4, 0, 0)
            };
            h2Style = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 22, wordWrap = true, richText = true,
                margin = new RectOffset(4, 4, 0, 0)
            };
            h3Style = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 18, wordWrap = true, richText = true,
                margin = new RectOffset(4, 4, 0, 0)
            };
            h4Style = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14, wordWrap = true, richText = true,
                margin = new RectOffset(4, 4, 0, 0)
            };

            paragraphStyle = new GUIStyle(EditorStyles.label)
            {
                wordWrap = true, richText = true, fontSize = 12,
                margin = new RectOffset(4, 4, 2, 2)
            };

            codeBlockStyle = new GUIStyle
            {
                padding = new RectOffset(10, 10, 8, 8),
                margin = new RectOffset(4, 4, 2, 2)
            };

            Font monoFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Monaco", "Courier New" }, 11);

            codeLineStyle = new GUIStyle(EditorStyles.label)
            {
                richText = false,
                wordWrap = false,
                fontSize = 11,
                font = monoFont,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 1, 1)
            };

            blockquoteStyle = new GUIStyle(EditorStyles.label)
            {
                wordWrap = true,
                richText = true,
                fontSize = 12,
                fontStyle = FontStyle.Italic,
                padding = new RectOffset(16, 4, 2, 2),
                margin = new RectOffset(4, 4, 0, 0)
            };

            listItemStyle = new GUIStyle(EditorStyles.label)
            {
                wordWrap = true,
                richText = true,
                fontSize = 12,
                margin = new RectOffset(8, 4, 1, 1)
            };

            linkStyle = new GUIStyle(EditorStyles.label)
            {
                richText = false,
                fontSize = 10,
                normal = { textColor = new Color(0.27f, 0.58f, 0.97f) },
                hover = { textColor = new Color(0.45f, 0.72f, 1f) },
                padding = new RectOffset(8, 4, 1, 1),
                margin = new RectOffset(4, 4, 0, 2)
            };

            tableHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                richText = true,
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(6, 6, 2, 2),
                margin = new RectOffset(0, 0, 0, 0)
            };

            tableCellStyle = new GUIStyle(EditorStyles.label)
            {
                richText = true,
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(6, 6, 2, 2),
                margin = new RectOffset(0, 0, 0, 0)
            };
        }
        #endregion
    }
}
