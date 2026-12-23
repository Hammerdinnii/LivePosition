using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BeatSaberMarkupLanguage;
using HMUI;
using LivePosition.Core;
using TMPro;
using UnityEngine;

namespace LivePosition.UI
{
    internal sealed class PanelView
    {
        public struct Info
        {
            public string Service;
            public BoardScope Scope;
            public int Total;
            public bool HasScore;
            public bool Approximate;
            public int Rank;
            public int Score;
            public float Accuracy;
            public int MapMax;
            public string LiveName;
        }

        private sealed class RowView
        {
            public TextMeshProUGUI Rank, Name, Score;
            public GameObject Line;
        }

        private sealed class Section
        {
            public TextMeshProUGUI Header, Message;
            public RowView[] Rows;
        }

        private const float Width = 100f, RowHeight = 6.4f, HeaderHeight = 7f, SectionGap = 5f, Padding = 2f;
        private const float RankWidth = 15f, ScoreWidth = 19f, ColumnGap = 3f;
        private const int LongestName = 20;

        private static readonly NumberFormatInfo Numbers = new NumberFormatInfo { NumberGroupSeparator = " " };

        internal static Material NoGlow;

        private readonly PluginConfig _config;
        private readonly Section[] _sections;
        private readonly StringBuilder _text = new StringBuilder(128);
        private readonly string _accuracyHex;

        public Vector2 Size { get; }

        public PanelView(RectTransform parent, int sections, PluginConfig config)
        {
            _config = config;
            _accuracyHex = ColorUtility.ToHtmlStringRGB(config.AccuracyColor);
            float header = config.ShowHeader ? HeaderHeight : 0f;
            float sectionHeight = header + config.Rows * RowHeight;
            Size = new Vector2(Width + Padding * 2f, sections * sectionHeight + (sections - 1) * SectionGap + Padding * 2f);

            if (config.Background > 0)
                CreateImage(parent, "Background", Vector2.zero, Size, new Color(0f, 0f, 0f, config.Background / 100f));

            _sections = new Section[sections];
            float top = Size.y / 2f - Padding;
            for (int s = 0; s < sections; s++, top -= sectionHeight + SectionGap)
                _sections[s] = CreateSection(parent, top, header);
        }

        private Section CreateSection(RectTransform parent, float top, float header)
        {
            var section = new Section { Rows = new RowView[_config.Rows] };
            if (_config.ShowHeader)
                section.Header = CreateText(parent, -Width / 2f, top - header / 2f, Width, TextAlignmentOptions.Center, 4.2f);
            section.Message = CreateText(parent, -Width / 2f, top - header - RowHeight / 2f, Width, TextAlignmentOptions.Center, 4.6f);

            for (int i = 0; i < section.Rows.Length; i++)
            {
                float y = top - header - (i + 0.5f) * RowHeight;
                var row = new RowView
                {
                    Rank = CreateText(parent, -Width / 2f, y, RankWidth, TextAlignmentOptions.Right, 4.8f),
                    Name = CreateText(parent, -Width / 2f + RankWidth + ColumnGap, y, Width - RankWidth - ScoreWidth - ColumnGap * 2f, TextAlignmentOptions.Left, 4.8f),
                    Score = CreateText(parent, Width / 2f - ScoreWidth, y, ScoreWidth, TextAlignmentOptions.Right, 4.8f)
                };
                if (_config.ShowLines && i > 0)
                    row.Line = CreateImage(parent, "Line", new Vector2(0f, y + RowHeight / 2f), new Vector2(Width, 0.15f), new Color(1f, 1f, 1f, 0.2f));
                section.Rows[i] = row;
            }
            return section;
        }

        private TextMeshProUGUI CreateText(RectTransform parent, float left, float y, float width, TextAlignmentOptions align, float size)
        {
            var text = BeatSaberUI.CreateText(parent, "", new Vector2(left + width / 2f, y), new Vector2(width, RowHeight));
            text.alignment = align;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMin = 2.5f;
            text.fontSizeMax = size;
            text.fontStyle = _config.Italic ? FontStyles.Italic : FontStyles.Normal;
            text.color = _config.TextColor;
            text.raycastTarget = false;
            text.gameObject.layer = 5;
            return text;
        }

        private static GameObject CreateImage(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(ImageView)) { layer = 5 };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<ImageView>();
            if (NoGlow != null) image.material = NoGlow;
            image.color = color;
            image.raycastTarget = false;
            return go;
        }

        public void SetMessage(int index, string message)
        {
            var section = _sections[index];
            if (section.Header != null) section.Header.text = "";
            section.Message.text = message;
            foreach (var row in section.Rows) Clear(row);
        }

        public void SetRows(int index, List<BoardRow> rows, Info info)
        {
            var section = _sections[index];
            section.Message.text = "";
            if (section.Header != null) section.Header.text = HeaderText(info);

            for (int i = 0; i < section.Rows.Length; i++)
            {
                var view = section.Rows[i];
                if (i >= rows.Count)
                {
                    Clear(view);
                    continue;
                }

                var row = rows[i];
                var color = row.IsLive ? _config.MyColor : _config.TextColor;
                view.Rank.color = view.Name.color = view.Score.color = color;
                if (view.Line != null) view.Line.SetActive(true);

                if (row.IsLive)
                {
                    view.Rank.text = info.HasScore ? (info.Approximate ? "~" : "") + Number(row.Rank) : "-";
                    view.Name.text = NameText(info.LiveName, _config.ShowAccuracy && info.HasScore ? info.Accuracy : -1f, 0f, null, false);
                    view.Score.text = Number(info.Score);
                }
                else
                {
                    float accuracy = _config.ShowAccuracy && info.MapMax > 0 ? (float)row.Entry.Score / info.MapMax : -1f;
                    view.Rank.text = Number(row.Rank);
                    view.Name.text = NameText(row.Entry.Name, accuracy, _config.ShowPp ? row.Entry.Pp : 0f,
                        _config.ShowModifiers ? row.Entry.Modifiers : null, row.IsMyBest);
                    view.Score.text = Number(row.Entry.Score);
                }
            }
        }

        private string HeaderText(Info info)
        {
            _text.Clear().Append(info.Service);
            if (info.Scope != BoardScope.Global) _text.Append(' ').Append(info.Scope);
            if (info.HasScore)
                _text.Append("  -  ").Append(info.Approximate ? "~" : "").Append('#').Append(Number(info.Rank))
                     .Append(" of ").Append(Number(Mathf.Max(info.Total, info.Rank)));
            else
                _text.Append("  -  ").Append(Number(info.Total)).Append(" scores");
            return _text.ToString();
        }

        private string NameText(string name, float accuracy, float pp, string modifiers, bool myBest)
        {
            if (name.Length > LongestName) name = name.Substring(0, LongestName - 2) + "..";
            _text.Clear().Append("<noparse>").Append(name.Replace("</noparse>", "")).Append("</noparse>");
            if (accuracy >= 0f)
                _text.Append(" - (<color=#").Append(_accuracyHex).Append('>')
                     .Append((accuracy * 100f).ToString("0.00", CultureInfo.InvariantCulture)).Append("%</color>)");
            if (pp > 0f) _text.Append(" - ").Append(pp.ToString("0", CultureInfo.InvariantCulture)).Append("pp");
            if (!string.IsNullOrEmpty(modifiers)) _text.Append(" - <color=#888888>[").Append(modifiers).Append("]</color>");
            if (myBest) _text.Append(" <color=#888888>(your best)</color>");
            return _text.ToString();
        }

        private static string Number(int value) => value.ToString("#,0", Numbers);

        private static void Clear(RowView row)
        {
            row.Rank.text = row.Name.text = row.Score.text = "";
            if (row.Line != null) row.Line.SetActive(false);
        }
    }
}
