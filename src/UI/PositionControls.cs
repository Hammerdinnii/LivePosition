using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Parser;
using UnityEngine;

namespace LivePosition.UI
{
    internal abstract class PositionControls
    {
        protected readonly PluginConfig Config = PluginConfig.Instance;

        [UIParams] protected BSMLParserParams Parser = null;

        protected abstract void Moved();

        public void Refresh() => Parser?.EmitEvent("refresh");

        [UIValue("x")] protected float X { get => Config.X; set { Config.X = Round(value); Moved(); } }
        [UIValue("y")] protected float Y { get => Config.Y; set { Config.Y = Round(value); Moved(); } }
        [UIValue("z")] protected float Z { get => Config.Z; set { Config.Z = Round(value); Moved(); } }
        [UIValue("turn")] protected float Turn { get => Config.Turn; set { Config.Turn = Round(value); Moved(); } }
        [UIValue("tilt")] protected float Tilt { get => Config.Tilt; set { Config.Tilt = Round(value); Moved(); } }
        [UIValue("size")] protected int Size { get => Config.Size; set { Config.Size = value; Moved(); } }

        [UIAction("percent")] protected string Percent(int value) => value + "%";
        [UIAction("degrees")] protected string Degrees(float value) => value.ToString("0") + " deg";
        [UIAction("meters")] protected string Meters(float value) => value.ToString("0.0") + " m";

        [UIAction("reset-position")]
        protected void ResetPosition()
        {
            Config.ResetPosition();
            Moved();
            Refresh();
        }

        private static float Round(float value) => Mathf.Round(value * 100f) / 100f;
    }
}
