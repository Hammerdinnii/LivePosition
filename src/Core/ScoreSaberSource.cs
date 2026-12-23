using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace LivePosition.Core
{
    public sealed class ScoreSaberSource : IScoreSource
    {
        private const string Api = "https://scoresaber.com/api";
        private static readonly int[] DifficultyIds = { 1, 3, 5, 7, 9 };

        private readonly string _playerId;
        private string _country;
        private bool? _positiveModifiers;
        private bool _infoLoaded;

        public ScoreSaberSource(BoardScope scope, string playerId)
        {
            _playerId = playerId;
            Scope = scope == BoardScope.Country && !string.IsNullOrEmpty(playerId) ? BoardScope.Country : BoardScope.Global;
        }

        public string DisplayName => "ScoreSaber";
        public int PageSize => 12;
        public BoardScope Scope { get; private set; }

        public async Task<ScorePage> GetPageAsync(MapKey map, int page, CancellationToken token)
        {
            string board = $"{Api}/leaderboard/by-hash/{map.Hash}";
            string query = $"?difficulty={DifficultyIds[map.Difficulty]}&gameMode=Solo{Uri.EscapeDataString(map.Mode)}";

            if (Scope == BoardScope.Country && _country == null)
            {
                try
                {
                    var player = await Http.GetAsync<PlayerDto>($"{Api}/player/{Uri.EscapeDataString(_playerId)}/basic", token).ConfigureAwait(false);
                    _country = player?.country;
                }
                catch (BoardNotFoundException) { }
                if (string.IsNullOrEmpty(_country)) Scope = BoardScope.Global;
            }

            if (!_infoLoaded)
            {
                var info = await Http.GetAsync<InfoDto>($"{board}/info{query}", token).ConfigureAwait(false);
                _positiveModifiers = info?.positiveModifiers;
                _infoLoaded = true;
            }

            string filter = Scope == BoardScope.Country ? $"&countries={Uri.EscapeDataString(_country)}" : "";
            var dto = await Http.GetAsync<PageDto>($"{board}/scores{query}{filter}&page={page}", token).ConfigureAwait(false);
            return new ScorePage
            {
                Total = dto?.metadata?.total ?? 0,
                AllowsPositiveModifiers = _positiveModifiers,
                Entries = (dto?.scores ?? Array.Empty<ScoreDto>()).Select(s => new ScoreEntry
                {
                    PlayerId = s.leaderboardPlayerInfo?.id,
                    Name = s.leaderboardPlayerInfo?.name ?? "?",
                    Score = s.modifiedScore,
                    Pp = s.pp,
                    Modifiers = s.modifiers ?? ""
                }).ToArray()
            };
        }

#pragma warning disable 0649
        private sealed class PlayerDto { public string country; }
        private sealed class InfoDto { public bool? positiveModifiers; }
        private sealed class PageDto { public ScoreDto[] scores; public MetaDto metadata; }
        private sealed class MetaDto { public int total; }
        private sealed class ScoreDto { public PlayerInfoDto leaderboardPlayerInfo; public int modifiedScore; public float pp; public string modifiers; }
        private sealed class PlayerInfoDto { public string id; public string name; }
#pragma warning restore 0649
    }
}
