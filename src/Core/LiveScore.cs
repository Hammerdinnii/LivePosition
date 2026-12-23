using System;

namespace LivePosition.Core
{
    public enum CompareMode { PointsSoFar, OnPace }

    public static class LiveScore
    {
        public static int? Get(CompareMode mode, int raw, int modified, int maxSoFar, int mapMax, bool allowPositive)
        {
            if (maxSoFar <= 0) return null;
            double multiplier = raw > 0 ? (double)modified / raw : 1;
            if (!allowPositive) multiplier = Math.Min(1, multiplier);
            if (mode == CompareMode.PointsSoFar || mapMax <= 0) return (int)Math.Round(raw * multiplier);
            return (int)Math.Round((double)raw / maxSoFar * mapMax * multiplier);
        }

        public static double Accuracy(CompareMode mode, int raw, int maxSoFar, int mapMax)
        {
            int max = mode == CompareMode.PointsSoFar && mapMax > 0 ? mapMax : maxSoFar;
            return max > 0 ? Math.Min(1, (double)raw / max) : 0;
        }
    }
}
