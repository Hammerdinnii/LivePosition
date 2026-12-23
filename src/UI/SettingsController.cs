using System;
using System.Collections.Generic;
using System.Linq;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.GameplaySetup;
using LivePosition.Core;
using LivePosition.Game;
using UnityEngine;
using Zenject;

namespace LivePosition.UI
{
    internal class SettingsController : PositionControls, IInitializable, ITickable, IDisposable
    {
        private const string TabName = "LivePosition";
        private static readonly string[] BoardNames = { "Match side panel", "ScoreSaber", "BeatLeader", "Both" };
        private static readonly string[] ScopeNames = { "Global", "My country", "Friends (BeatLeader)" };
        private static readonly string[] CompareNames = { "Points so far", "On pace for" };
        private static SettingsController _active;

        [Inject] private readonly DiContainer _container = null;
        private PreviewPanel _preview;
        private PositionPage _page;
        private bool _previewWasOn;

        public void Initialize()
        {
            _active = this;
            _page = new PositionPage(PageMoved, PageOpened, PageClosed);
            PlayerIdentity.Connect(_container);
            _ = PlayerIdentity.LoadAsync();
            SidePanel.Connect(_container);
            try { PanelView.NoGlow = Utilities.ImageResources.NoGlowMat; }
            catch (Exception e) { Plugin.Log.Warn("Lines and background may glow: " + e.Message); }
            GameVersion.MenuStarted();
            GameVersion.Tabs.AddTab(TabName, "LivePosition.UI.settings.bsml", this, MenuType.All);
        }

        public void Tick() => _preview?.FollowSidePanel();

        public void Dispose()
        {
            _preview?.Dispose();
            _preview = null;
            _page?.Dispose();
            if (_active == this) _active = null;
            GameVersion.RemoveTab(TabName);
        }

        internal static void OpenPositionPage()
        {
            if (_active == null) Plugin.Log.Warn("The menu is not ready yet");
            else _active._page.Open();
        }

        private void PageOpened()
        {
            _previewWasOn = Preview;
            try { Preview = true; }
            catch (Exception e) { Plugin.Log.Error("Could not show the example panel: " + e); }
        }

        private void PageClosed()
        {
            Preview = _previewWasOn;
            Refresh();
        }

        private void PageMoved()
        {
            Moved();
            Refresh();
        }

        internal static void HidePreview()
        {
            if (_active?._preview == null) return;
            try
            {
                _active._preview.Dispose();
                _active._preview = null;
                _active.Refresh();
            }
            catch (Exception e)
            {
                Plugin.Log.Warn("Could not close the preview: " + e);
            }
        }

        private void PreviewDragged()
        {
            Refresh();
            _page.Refresh();
        }

        private void Restyle() => _preview?.Rebuild();
        protected override void Moved() => _preview?.Place();

        [UIValue("board-choices")] private List<object> BoardChoices => BoardNames.Cast<object>().ToList();
        [UIValue("scope-choices")] private List<object> ScopeChoices => ScopeNames.Cast<object>().ToList();
        [UIValue("compare-choices")] private List<object> CompareChoices => CompareNames.Cast<object>().ToList();

        [UIValue("preview")]
        private bool Preview
        {
            get => _preview != null;
            set
            {
                if (value == (_preview != null)) return;
                if (value) _preview = new PreviewPanel(Config, PreviewDragged);
                else { _preview.Dispose(); _preview = null; }
            }
        }

        [UIValue("enabled")] private bool Enabled { get => Config.Enabled; set => Config.Enabled = value; }
        [UIValue("board")] private string Board { get => BoardNames[(int)Config.Leaderboard]; set { Config.Leaderboard = (BoardChoice)Array.IndexOf(BoardNames, value); Restyle(); } }
        [UIValue("scope")] private string Scope { get => ScopeNames[(int)Config.Scope]; set { Config.Scope = (BoardScope)Array.IndexOf(ScopeNames, value); Restyle(); } }
        [UIValue("compare")] private string Compare { get => CompareNames[(int)Config.Compare]; set => Config.Compare = (CompareMode)Array.IndexOf(CompareNames, value); }

        [UIValue("rows")] private int Rows { get => Config.Rows; set { Config.Rows = value; Restyle(); } }
        [UIValue("top-rows")] private int TopRows { get => Config.TopRows; set { Config.TopRows = value; Restyle(); } }
        [UIValue("header")] private bool Header { get => Config.ShowHeader; set { Config.ShowHeader = value; Restyle(); } }
        [UIValue("accuracy")] private bool Accuracy { get => Config.ShowAccuracy; set { Config.ShowAccuracy = value; Restyle(); } }
        [UIValue("pp")] private bool Pp { get => Config.ShowPp; set { Config.ShowPp = value; Restyle(); } }
        [UIValue("modifiers")] private bool Modifiers { get => Config.ShowModifiers; set { Config.ShowModifiers = value; Restyle(); } }
        [UIValue("lines")] private bool Lines { get => Config.ShowLines; set { Config.ShowLines = value; Restyle(); } }
        [UIValue("italic")] private bool Italic { get => Config.Italic; set { Config.Italic = value; Restyle(); } }
        [UIValue("background")] private int Background { get => Config.Background; set { Config.Background = value; Restyle(); } }

        [UIValue("my-color")] private Color MyColor { get => Config.MyColor; set { Config.MyColor = value; Restyle(); } }
        [UIValue("text-color")] private Color TextColor { get => Config.TextColor; set { Config.TextColor = value; Restyle(); } }
        [UIValue("accuracy-color")] private Color AccuracyColor { get => Config.AccuracyColor; set { Config.AccuracyColor = value; Restyle(); } }
    }
}
