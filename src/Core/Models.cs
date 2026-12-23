using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LivePosition.Core
{
    public enum BoardScope { Global, Country, Friends }

    public sealed class MapKey
    {
        public string Hash;
        public int Difficulty;
        public string Mode;

        private const string CustomPrefix = "custom_level_";

        public static MapKey FromLevelId(string levelId, int difficulty, string mode)
        {
            if (string.IsNullOrEmpty(levelId) || !levelId.StartsWith(CustomPrefix, StringComparison.Ordinal)) return null;
            string rest = levelId.Substring(CustomPrefix.Length);
            if (rest.Length != 40) return null;
            foreach (char c in rest)
                if (!Uri.IsHexDigit(c)) return null;
            return new MapKey { Hash = rest.ToUpperInvariant(), Difficulty = difficulty, Mode = mode };
        }
    }

    public sealed class ScoreEntry
    {
        public string PlayerId;
        public string Name;
        public int Score;
        public double Accuracy;
        public float Pp;
        public string Modifiers;
    }

    public sealed class ScorePage
    {
        public int Total;
        public ScoreEntry[] Entries = Array.Empty<ScoreEntry>();
        public bool? AllowsPositiveModifiers;
        public bool SortedByPp;
        public MapRatings Ratings;
    }

    public struct LivePlay
    {
        public int Score;
        public double Accuracy;
        public string Modifiers;

        public static implicit operator LivePlay(int score) => new LivePlay { Score = score };
    }

    public sealed class BoardNotFoundException : Exception { }

    public sealed class RateLimitedException : Exception
    {
        public double RetryAfterSeconds;
    }

    public interface IScoreSource
    {
        string DisplayName { get; }
        int PageSize { get; }
        BoardScope Scope { get; }
        Task<ScorePage> GetPageAsync(MapKey map, int page, CancellationToken token);
    }

    public enum BoardStatus { Loading, Ready, NotFound, Offline }

    public struct Placement
    {
        public int Low;
        public int High;
        public int Estimate;
        public bool Exact => Low == High;
        public int Rank => Estimate + 1;
    }

    public struct BoardRow
    {
        public int Rank;
        public bool IsLive;
        public bool IsMyBest;
        public ScoreEntry Entry;
    }
}
