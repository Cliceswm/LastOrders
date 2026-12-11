using UnityEngine;

namespace LastOrders
{
    /// <summary>Colour palette from the CA1 visual identity (section 3.1).</summary>
    public static class Palette
    {
        public static readonly Color Stout = Hex("1A0F0A");
        public static readonly Color Wood = Hex("8A5A2B");
        public static readonly Color Oak = Hex("A8743A");
        public static readonly Color Cream = Hex("F3E6C4");
        public static readonly Color Green = Hex("1F5C3A");
        public static readonly Color Gold = Hex("D9A441");
        public static readonly Color Red = Hex("B8352B");
        public static readonly Color Blue = Hex("4A86B8");
        public static readonly Color WallBase = Hex("2D1D15");
        public static readonly Color WallHighlight = Hex("3A2418");
        public static readonly Color PanelColor = Hex("3A2417");

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + hex, out c);
            return c;
        }
    }
}
