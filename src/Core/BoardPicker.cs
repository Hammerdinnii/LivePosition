using System;

namespace LivePosition.Core
{
    public enum BoardChoice { MatchSidePanel, ScoreSaber, BeatLeader, Both }

    public static class BoardPicker
    {
        public static BoardChoice FromSidePanel(string selected, bool hasScoreSaber, bool hasBeatLeader, BoardChoice previous)
        {
            if (string.IsNullOrEmpty(selected))
                return hasBeatLeader && !hasScoreSaber ? BoardChoice.BeatLeader : BoardChoice.ScoreSaber;
            if (selected.IndexOf("BeatLeader", StringComparison.OrdinalIgnoreCase) >= 0) return BoardChoice.BeatLeader;
            if (selected.IndexOf("ScoreSaber", StringComparison.OrdinalIgnoreCase) >= 0) return BoardChoice.ScoreSaber;
            return previous;
        }
    }
}
