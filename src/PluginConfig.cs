using System.Runtime.CompilerServices;
using IPA.Config.Stores;
using IPA.Config.Stores.Attributes;
using IPA.Config.Stores.Converters;
using LivePosition.Core;
using UnityEngine;

[assembly: InternalsVisibleTo(GeneratedStore.AssemblyVisibilityTarget)]

namespace LivePosition
{
    public class PluginConfig
    {
        internal static PluginConfig Instance { get; set; }

        public virtual bool Enabled { get; set; } = true;
        [UseConverter(typeof(EnumConverter<BoardChoice>))]
        public virtual BoardChoice Leaderboard { get; set; } = BoardChoice.MatchSidePanel;
        [UseConverter(typeof(EnumConverter<BoardScope>))]
        public virtual BoardScope Scope { get; set; } = BoardScope.Global;
        [UseConverter(typeof(EnumConverter<CompareMode>))]
        public virtual CompareMode Compare { get; set; } = CompareMode.PointsSoFar;

        public virtual int Rows { get; set; } = 7;
        public virtual int TopRows { get; set; } = 3;
        public virtual bool ShowHeader { get; set; } = true;
        public virtual bool ShowAccuracy { get; set; } = true;
        public virtual bool ShowPp { get; set; } = false;
        public virtual bool ShowModifiers { get; set; } = true;
        public virtual bool ShowLines { get; set; } = true;
        public virtual bool Italic { get; set; } = true;
        public virtual int Background { get; set; } = 0;

        [UseConverter(typeof(HexColorConverter))]
        public virtual Color MyColor { get; set; } = new Color(0.13f, 0.67f, 0.95f);
        [UseConverter(typeof(HexColorConverter))]
        public virtual Color TextColor { get; set; } = Color.white;
        [UseConverter(typeof(HexColorConverter))]
        public virtual Color AccuracyColor { get; set; } = new Color(1f, 0.84f, 0.2f);

        public virtual float X { get; set; } = DefaultX;
        public virtual float Y { get; set; } = DefaultY;
        public virtual float Z { get; set; } = DefaultZ;
        public virtual float Turn { get; set; } = DefaultTurn;
        public virtual float Tilt { get; set; } = 0f;
        public virtual int Size { get; set; } = 100;

        private const float DefaultX = -5.4f, DefaultY = 2.2f, DefaultZ = 7f, DefaultTurn = -38f;

        internal Vector3 GetPosition() => new Vector3(X, Y, Z);
        internal Quaternion GetRotation() => Quaternion.Euler(Tilt, Turn, 0f);
        internal Vector3 GetScale() => Vector3.one * (0.036f * Size / 100f);

        internal void ResetPosition()
        {
            X = DefaultX;
            Y = DefaultY;
            Z = DefaultZ;
            Turn = DefaultTurn;
            Tilt = 0f;
            Size = 100;
        }
    }
}
