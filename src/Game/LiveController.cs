using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HMUI;
using LivePosition.Core;
using LivePosition.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

namespace LivePosition.Game
{
    internal class LiveController : IInitializable, ITickable, IDisposable
    {
        private const float RedrawInterval = 0.2f, BannerInterval = 0.5f;
        private const int BannerTries = 12;

        [InjectOptional] private readonly IScoreController _score = null;
        [InjectOptional] private readonly GameplayCoreSceneSetupData _setup = null;
        [InjectOptional] private readonly IGameEnergyCounter _energy = null;

        private readonly List<RankTracker> _trackers = new List<RankTracker>();
        private readonly List<BoardRow> _rows = new List<BoardRow>();
        private int[] _drawnVersion;
        private int?[] _drawnScore;
        private GameObject _root;
        private PanelView _view;
        private int _mapMax;
        private float _nextRedraw;
        private float _nextBannerCheck;
        private int _bannerChecks = BannerTries;
        private string _liveName;
        private string _artist;
        private string _modifiers = "", _modifiersFailed = "NF";
        private bool _disposed;

        public async void Initialize()
        {
            try
            {
                if (_score == null || _setup == null)
                {
                    Plugin.Log.Info("Not shown: this game mode does not share its score.");
                    return;
                }
                if (_setup.playerSpecificSettings != null && _setup.playerSpecificSettings.noTextsAndHuds)
                {
                    Plugin.Log.Info("Not shown: No Text And HUDs is on.");
                    return;
                }

                var map = _setup.difficultyBeatmap;
                var key = MapKey.FromLevelId(map.level.levelID, (int)map.difficulty,
                    map.parentDifficultyBeatmapSet.beatmapCharacteristic.serializedName);
                if (key == null)
                {
                    Plugin.Log.Info("Not shown: built-in and work-in-progress songs have no online leaderboard.");
                    return;
                }

                var beatmap = _setup.transformedBeatmapData;
                if (beatmap != null) _mapMax = ScoreModel.ComputeMaxMultipliedScoreForBeatmap(beatmap);

                var board = SidePanel.Resolve(PluginConfig.Instance.Leaderboard);
                Plugin.Log.Info("Leaderboard for this song: " + board);

                bool replay = ReplayWatcher.TryGetPlayer(out var replayId, out var replayName, out var replayModifiers);
                _modifiers = ReplayWatcher.ShortNames(replayModifiers ?? _setup.gameplayModifiers);
                _modifiersFailed = _modifiers + ",NF";
                _artist = map.level.songAuthorName;

                await Task.WhenAny(PlayerIdentity.LoadAsync(), Task.Delay(1500));
                if (_disposed) return;

                var config = PluginConfig.Instance;
                if (board != BoardChoice.BeatLeader)
                    _trackers.Add(new RankTracker(new ScoreSaberSource(config.Scope, PlayerIdentity.Id), key));
                if (board != BoardChoice.ScoreSaber)
                    _trackers.Add(new RankTracker(new BeatLeaderSource(config.Scope, PlayerIdentity.Id), key));
                if (replay)
                {
                    _liveName = string.IsNullOrEmpty(replayName) ? "Replay" : replayName;
                    foreach (var tracker in _trackers) tracker.ShowReplayOf(replayId, replayName);
                    Plugin.Log.Info("Showing the replay of " + _liveName);
                }
                if (!string.IsNullOrEmpty(replayName)) _bannerChecks = 0;
                _drawnVersion = new int[_trackers.Count];
                _drawnScore = new int?[_trackers.Count];
                CreatePanel(config);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("Could not start the live leaderboard: " + e);
                Dispose();
            }
        }

        private void CreatePanel(PluginConfig config)
        {
            _root = new GameObject("LivePosition", typeof(Canvas), typeof(CanvasScaler), typeof(CurvedCanvasSettings)) { layer = 5 };
            if (_score is MonoBehaviour owner) SceneManager.MoveGameObjectToScene(_root, owner.gameObject.scene);

            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
            canvas.sortingOrder = 4;
            var scaler = _root.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3.44f;
            scaler.referencePixelsPerUnit = 10f;
            _root.GetComponent<CurvedCanvasSettings>().SetRadius(0f);

            _view = new PanelView((RectTransform)_root.transform, _trackers.Count, config);
            ((RectTransform)_root.transform).sizeDelta = _view.Size;
            _root.transform.SetPositionAndRotation(config.GetPosition(), config.GetRotation());
            _root.transform.localScale = config.GetScale();

            for (int i = 0; i < _trackers.Count; i++)
            {
                _drawnVersion[i] = -1;
                _view.SetMessage(i, "Loading " + _trackers[i].Source.DisplayName + "...");
            }
        }

        public void Tick()
        {
            if (_view == null) return;
            try
            {
                var config = PluginConfig.Instance;
                float now = Time.unscaledTime;
                if (_bannerChecks > 0 && now >= _nextBannerCheck) CheckBanner(now);
                bool redraw = now >= _nextRedraw;
                if (redraw) _nextRedraw = now + RedrawInterval;

                for (int i = 0; i < _trackers.Count; i++)
                {
                    var tracker = _trackers[i];
                    int? score = LiveScore.Get(config.Compare, _score.multipliedScore, _score.modifiedScore,
                        _score.immediateMaxPossibleMultipliedScore, _mapMax, tracker.AllowsPositiveModifiers);
                    LivePlay? play = score == null ? (LivePlay?)null : new LivePlay
                    {
                        Score = score.Value,
                        Accuracy = LiveScore.Accuracy(config.Compare, _score.multipliedScore, _score.immediateMaxPossibleMultipliedScore, _mapMax),
                        Modifiers = _energy != null && _energy.noFail && _energy.energy <= 0f ? _modifiersFailed : _modifiers
                    };
                    tracker.Update(play ?? default, config.Rows, config.TopRows, now);
                    if (!redraw || (_drawnVersion[i] == tracker.Version && _drawnScore[i] == score)) continue;
                    _drawnVersion[i] = tracker.Version;
                    _drawnScore[i] = score;
                    Draw(i, tracker, play, config);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.Error("Live leaderboard stopped: " + e);
                Dispose();
            }
        }

        private void CheckBanner(float now)
        {
            _bannerChecks--;
            _nextBannerCheck = now + BannerInterval;
            string name = ReplayWatcher.ReadBanner(_artist);
            if (name == null) return;
            _bannerChecks = 0;
            _liveName = name;
            foreach (var tracker in _trackers) tracker.ShowReplayOf(null, name);
            Plugin.Log.Info("Showing the replay of " + name);
        }

        private void Draw(int section, RankTracker tracker, LivePlay? play, PluginConfig config)
        {
            string name = tracker.Source.DisplayName;
            switch (tracker.Status)
            {
                case BoardStatus.Loading: _view.SetMessage(section, "Loading " + name + "..."); return;
                case BoardStatus.NotFound: _view.SetMessage(section, "This map is not on " + name); return;
                case BoardStatus.Offline: _view.SetMessage(section, name + " is not answering, retrying..."); return;
            }

            int maxSoFar = _score.immediateMaxPossibleMultipliedScore;
            var place = tracker.Locate(play ?? default);
            tracker.BuildRows(play, config.Rows, config.TopRows, PlayerIdentity.Id, _rows);
            _view.SetRows(section, _rows, new PanelView.Info
            {
                Service = name,
                Scope = tracker.Source.Scope,
                Total = tracker.Total,
                HasScore = play != null,
                Approximate = !place.Exact,
                Rank = tracker.RankOf(place),
                Score = play?.Score ?? 0,
                Accuracy = maxSoFar > 0 ? (float)_score.multipliedScore / maxSoFar : 1f,
                MapMax = _mapMax,
                LiveName = _liveName ?? PlayerIdentity.Name
            });
        }

        public void Dispose()
        {
            _disposed = true;
            foreach (var tracker in _trackers) tracker.Dispose();
            _trackers.Clear();
            _view = null;
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
        }
    }
}
