using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace LivePosition.Core
{
    public sealed class BeatLeaderSource : IScoreSource
    {
        private const string Api = "https://api.beatleader.com";
        private static readonly string[] DifficultyNames = { "Easy", "Normal", "Hard", "Expert", "ExpertPlus" };

        private readonly string _playerId;
        private MapRatings _ratings;
        private bool _ratingsLoaded;

        public BeatLeaderSource(BoardScope scope, string playerId)
        {
            _playerId = playerId;
            Scope = string.IsNullOrEmpty(playerId) ? BoardScope.Global : scope;
        }

        public string DisplayName => "BeatLeader";
        public int PageSize => 15;
        public BoardScope Scope { get; }

        public async Task<ScorePage> GetPageAsync(MapKey map, int page, CancellationToken token)
        {
            string scope = Scope.ToString().ToLowerInvariant();
            string player = Scope == BoardScope.Global ? "0" : Uri.EscapeDataString(_playerId);
            string url = $"{Api}/v3/scores/{map.Hash}/{DifficultyNames[map.Difficulty]}/{Uri.EscapeDataString(map.Mode)}"
                       + $"/modifiers/{scope}/page?page={page}&count={PageSize}&player={player}";
            var dto = await Http.GetAsync<PageDto>(url, token).ConfigureAwait(false);
            var scores = dto?.data ?? Array.Empty<ScoreDto>();
            bool ranked = scores.Any(s => s.pp > 0);
            if (ranked && !_ratingsLoaded)
            {
                _ratings = await GetRatingsAsync(map, token).ConfigureAwait(false);
                _ratingsLoaded = true;
            }
            return new ScorePage
            {
                Total = dto?.metadata?.total ?? 0,
                AllowsPositiveModifiers = scores.Length == 0 ? (bool?)null : !ranked,
                SortedByPp = ranked,
                Ratings = _ratings,
                Entries = scores.Select(s => new ScoreEntry
                {
                    PlayerId = s.playerId,
                    Name = s.player?.name ?? "?",
                    Score = s.modifiedScore,
                    Accuracy = s.accuracy,
                    Pp = s.pp,
                    Modifiers = s.modifiers ?? ""
                }).ToArray()
            };
        }

        private static async Task<MapRatings> GetRatingsAsync(MapKey map, CancellationToken token)
        {
            try
            {
                var dto = await Http.GetAsync<BoardsDto>($"{Api}/leaderboards/hash/{map.Hash}", token).ConfigureAwait(false);
                var found = dto?.leaderboards?.Select(b => b.difficulty)
                    .FirstOrDefault(d => d != null && d.difficultyName == DifficultyNames[map.Difficulty] && d.modeName == map.Mode);
                return found == null ? null : new MapRatings { Stars = found.stars, ModifierValues = found.modifierValues, SpeedRatings = found.modifiersRating };
            }
            catch (Exception e) when (!(e is RateLimitedException) && !token.IsCancellationRequested)
            {
                return null;
            }
        }

#pragma warning disable 0649
        private sealed class BoardsDto { public BoardDto[] leaderboards; }
        private sealed class BoardDto { public DifficultyDto difficulty; }
        private sealed class DifficultyDto { public string difficultyName, modeName; public double stars; public Dictionary<string, double?> modifierValues, modifiersRating; }
        private sealed class PageDto { public ScoreDto[] data; public MetaDto metadata; }
        private sealed class MetaDto { public int total; }
        private sealed class ScoreDto { public string playerId; public int modifiedScore; public double accuracy; public float pp; public string modifiers; public PlayerDto player; }
        private sealed class PlayerDto { public string name; }
#pragma warning restore 0649
    }
}
