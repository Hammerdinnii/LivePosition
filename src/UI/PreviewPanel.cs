using System;
using System.Collections.Generic;
using BeatSaberMarkupLanguage.FloatingScreen;
using LivePosition.Core;
using LivePosition.Game;
using UnityEngine;

namespace LivePosition.UI
{
    internal sealed class PreviewPanel : IDisposable
    {
        private readonly PluginConfig _config;
        private readonly Action _moved;
        private readonly FloatingScreen _screen;
        private GameObject _content;
        private BoardChoice _shown;

        public PreviewPanel(PluginConfig config, Action moved)
        {
            _config = config;
            _moved = moved;
            _screen = FloatingScreen.CreateFloatingScreen(new Vector2(100f, 50f), true, _config.GetPosition(), _config.GetRotation());
            _screen.gameObject.name = "LivePositionPreview";
            _screen.HandleReleased += OnReleased;
            Rebuild();
            Place();
        }

        public void Rebuild()
        {
            if (_content != null) UnityEngine.Object.Destroy(_content);
            _content = new GameObject("Content", typeof(RectTransform)) { layer = 5 };
            var rect = (RectTransform)_content.transform;
            rect.SetParent(_screen.transform, false);

            _shown = SidePanel.Resolve(_config.Leaderboard);
            bool both = _shown == BoardChoice.Both;
            var view = new PanelView(rect, both ? 2 : 1, _config);
            rect.sizeDelta = view.Size;
            _screen.ScreenSize = view.Size;

            if (_shown != BoardChoice.BeatLeader) Fill(view, 0, "ScoreSaber");
            if (_shown != BoardChoice.ScoreSaber) Fill(view, both ? 1 : 0, "BeatLeader");
        }

        public void FollowSidePanel()
        {
            if (SidePanel.Resolve(_config.Leaderboard) != _shown) Rebuild();
        }

        public void Place()
        {
            _screen.ScreenPosition = _config.GetPosition();
            _screen.ScreenRotation = _config.GetRotation();
            _screen.transform.localScale = _config.GetScale();
        }

        private void OnReleased(object sender, FloatingScreenHandleEventArgs args)
        {
            var position = _screen.ScreenPosition;
            var angles = _screen.ScreenRotation.eulerAngles;
            _config.X = Round(position.x, 100f);
            _config.Y = Round(position.y, 100f);
            _config.Z = Round(position.z, 100f);
            _config.Tilt = Round(Mathf.DeltaAngle(0f, angles.x), 1f);
            _config.Turn = Round(Mathf.DeltaAngle(0f, angles.y), 1f);
            Place();
            _moved();
        }

        private static float Round(float value, float steps) => Mathf.Round(value * steps) / steps;

        private void Fill(PanelView view, int section, string service)
        {
            const int mapMax = 1000000, live = 893000, rank = 42;
            var rows = new List<BoardRow>();
            int pins = Mathf.Min(_config.TopRows, _config.Rows - 1);
            int around = _config.Rows - 1 - pins;
            int below = around / 2, above = around - below;
            for (int i = 1; i <= pins; i++) rows.Add(Example(i, 990000 - i * 4000));
            for (int i = above; i >= 1; i--) rows.Add(Example(rank - i, live + i * 1100));
            rows.Add(new BoardRow { IsLive = true, Rank = rank });
            for (int i = 1; i <= below; i++) rows.Add(Example(rank + i, live - i * 1100));

            view.SetRows(section, rows, new PanelView.Info
            {
                Service = service,
                Scope = _config.Scope == BoardScope.Friends && service == "ScoreSaber" ? BoardScope.Global : _config.Scope,
                Total = 1234,
                HasScore = true,
                Rank = rank,
                Score = live,
                Accuracy = (float)live / mapMax,
                MapMax = mapMax,
                LiveName = PlayerIdentity.Name
            });
        }

        private static BoardRow Example(int rank, int score) => new BoardRow
        {
            Rank = rank,
            Entry = new ScoreEntry { Name = "Player " + rank, Score = score, Pp = score / 2500f, Modifiers = rank % 3 == 0 ? "FS" : "" }
        };

        public void Dispose()
        {
            if (_screen == null) return;
            _screen.HandleReleased -= OnReleased;
            if (_screen.screenMover != null) UnityEngine.Object.Destroy(_screen.screenMover);
            UnityEngine.Object.Destroy(_screen.gameObject);
        }
    }
}
