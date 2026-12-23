using System;
using System.Collections.Generic;
using System.Linq;

namespace LivePosition.Core
{
    public sealed class MapRatings
    {
        public double Stars;
        public Dictionary<string, double?> ModifierValues = new Dictionary<string, double?>();
        public Dictionary<string, double?> SpeedRatings = new Dictionary<string, double?>();
    }

    public sealed class PpCurve
    {
        private struct Sample { public double Accuracy, Pp; }

        private static readonly double[] ShapeAccuracy = { 0, .5, .6, .7, .8, .85, .9, .93, .95, .96, .97, .98, .99, 1 };
        private static readonly double[] ShapePp = { .2, .35, .387, .463, .58, .641, .717, .824, .938, 1.015, 1.163, 1.47, 2.44, 5 };
        private static readonly HashSet<string> NoEffect = new HashSet<string> { "PM", "SA", "IF", "BE", "CS" };

        private readonly MapRatings _ratings;
        private readonly Dictionary<string, string> _groups = new Dictionary<string, string>();
        private readonly Dictionary<string, List<Sample>> _samples = new Dictionary<string, List<Sample>>();
        private readonly List<Sample> _converted = new List<Sample>();

        public PpCurve(MapRatings ratings) => _ratings = ratings;

        public void Learn(IEnumerable<ScoreEntry> entries)
        {
            foreach (var entry in entries)
            {
                if (entry.Pp <= 0 || entry.Accuracy <= 0) continue;
                string group = Group(entry.Modifiers);
                if (!_samples.TryGetValue(group, out var list)) _samples[group] = list = new List<Sample>();
                Add(list, entry.Accuracy, entry.Pp);
                double factor = Factor(group);
                if (group.Length > 0 && factor > 0) Add(_converted, entry.Accuracy, entry.Pp / factor);
            }
        }

        private static void Add(List<Sample> list, double accuracy, double pp) =>
            list.Insert(FirstFrom(list, accuracy), new Sample { Accuracy = accuracy, Pp = pp });

        public double Estimate(double accuracy, string modifiers)
        {
            if (accuracy <= 0 || Split(modifiers).Contains("NF")) return 0;
            accuracy = Math.Min(1, accuracy);
            string group = Group(modifiers);
            _samples.TryGetValue(group, out var same);
            if (group.Length > 0) return Fit(same, accuracy, Plain, Factor(group));

            int next = same == null ? 0 : FirstFrom(same, accuracy);
            bool surrounded = next > 0 && next < same.Count;
            return surrounded ? Plain(accuracy) : Fit(same, accuracy, Converted, 1);
        }

        private double Plain(double accuracy) => Fit(_samples.TryGetValue("", out var normal) ? normal : _converted, accuracy, Usual, Typical);
        private double Converted(double accuracy) => Fit(_converted, accuracy, Usual, Typical);
        private double Typical => _ratings != null && _ratings.Stars > 0 ? _ratings.Stars * 52 : 500;

        private static double Fit(List<Sample> list, double accuracy, Func<double, double> guess, double factorIfUnknown)
        {
            double value = guess(accuracy);
            if (list == null || list.Count == 0) return value * factorIfUnknown;

            int next = FirstFrom(list, accuracy);
            if (next == list.Count) return Math.Max(list[next - 1].Pp, value * Ratio(list[next - 1], guess));
            if (next == 0) return Math.Min(list[0].Pp, value * Ratio(list[0], guess));

            Sample below = list[next - 1], above = list[next];
            double part = (accuracy - below.Accuracy) / (above.Accuracy - below.Accuracy);
            double low = Ratio(below, guess), high = Ratio(above, guess);
            value *= low + (high - low) * part;
            return Math.Max(Math.Min(below.Pp, above.Pp), Math.Min(Math.Max(below.Pp, above.Pp), value));
        }

        private static double Ratio(Sample sample, Func<double, double> guess) => sample.Pp / guess(sample.Accuracy);

        private static double Usual(double accuracy)
        {
            int i = 1;
            while (ShapeAccuracy[i] < accuracy && i < ShapeAccuracy.Length - 1) i++;
            double part = (accuracy - ShapeAccuracy[i - 1]) / (ShapeAccuracy[i] - ShapeAccuracy[i - 1]);
            return ShapePp[i - 1] + (ShapePp[i] - ShapePp[i - 1]) * part;
        }

        private static int FirstFrom(List<Sample> list, double accuracy)
        {
            int low = 0, high = list.Count;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (list[middle].Accuracy < accuracy) low = middle + 1; else high = middle;
            }
            return low;
        }

        private static string[] Split(string modifiers) => (modifiers ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        public string Group(string modifiers)
        {
            modifiers = modifiers ?? "";
            if (!_groups.TryGetValue(modifiers, out string group))
                _groups[modifiers] = group = string.Join(",", Split(modifiers).Where(ChangesPp).Distinct().OrderBy(m => m, StringComparer.Ordinal));
            return group;
        }

        private bool ChangesPp(string modifier) =>
            _ratings == null ? !NoEffect.Contains(modifier) : SpeedStars(modifier) > 0 || Value(modifier) != 0;

        private double Factor(string group)
        {
            if (_ratings == null) return 1;
            double speed = 1, rating = 1;
            foreach (string modifier in Split(group))
            {
                double stars = SpeedStars(modifier);
                if (stars > 0 && _ratings.Stars > 0) speed = stars / _ratings.Stars;
                else rating += Value(modifier);
            }
            return speed * Math.Pow(Math.Max(0, rating), 1.3);
        }

        private double SpeedStars(string modifier) => Read(_ratings.SpeedRatings, modifier.ToLowerInvariant() + "Stars");
        private double Value(string modifier) => Read(_ratings.ModifierValues, modifier.ToLowerInvariant());
        private static double Read(Dictionary<string, double?> values, string name) =>
            values != null && values.TryGetValue(name, out var value) ? value ?? 0 : 0;
    }
}
