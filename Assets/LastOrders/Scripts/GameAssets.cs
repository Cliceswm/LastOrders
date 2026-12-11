using System;
using UnityEngine;

namespace LastOrders
{
    /// <summary>
    /// Loads the student-made art, fonts and audio from Assets/LastOrders/Resources.
    /// If a file is missing, a plain grey-box placeholder is used so the game still runs,
    /// and a warning in the Console says which file to add.
    /// </summary>
    public class GameAssets
    {
        public Sprite Pint, BarTop, Wall, Puddle, Water, Star, Dot;
        public Sprite Stone, Wainscot, Bubble, MenuBackground;
        public Sprite[] Customers = new Sprite[3];
        public Sprite[] ServedCustomers = new Sprite[3];
        /// <summary>Room wallpapers. Null = use the wall sprite tinted with ZoneTints.</summary>
        public Sprite[] ZoneWalls = new Sprite[3];
        public static readonly Color[] ZoneTints =
        {
            new Color(1f, 0.62f, 0.58f),   // The Snug: warm red
            new Color(0.62f, 0.9f, 0.7f),  // The Lounge: green
            Color.white                    // The Main Bar: plain wood
        };
        /// <summary>Optional decoration sprites from Resources/Sprites/Decor, by file name.</summary>
        public readonly System.Collections.Generic.Dictionary<string, Sprite> Decor =
            new System.Collections.Generic.Dictionary<string, Sprite>();
        public Font TitleFont, BodyFont;
        public AudioClip Music, Launch, Land, Splash, Serve, Win, Click;
        public string Credits;

        public static GameAssets Load()
        {
            var a = new GameAssets();
            a.Pint = LoadSprite("pint", PlaceholderPint);
            a.BarTop = LoadSprite("bar_top", () => Block(Palette.Wood, Palette.Oak));
            a.Wall = LoadSprite("wall", () => Block(Palette.WallBase, Palette.WallHighlight));
            a.Puddle = LoadSprite("puddle", PlaceholderPuddle);
            a.Water = LoadSprite("water", () => Block(Palette.Blue, Color.Lerp(Palette.Blue, Color.white, 0.35f)));
            a.Customers[0] = LoadSprite("customer_1", () => PlaceholderCustomer(Palette.Red));
            a.Customers[1] = LoadSprite("customer_2", () => PlaceholderCustomer(Palette.Green));
            a.Customers[2] = LoadSprite("customer_3", () => PlaceholderCustomer(Palette.Gold));
            for (int i = 0; i < 3; i++)
            {
                Sprite served = Optional("customer_" + (i + 1) + "_served");
                a.ServedCustomers[i] = served != null ? served : a.Customers[i];
            }
            a.Star = LoadSprite("star", PlaceholderStar);

            // Optional art: the game works without these and uses tinted versions of the wall instead.
            a.Stone = Optional("stone");
            a.Wainscot = Optional("wainscot");
            a.Bubble = Optional("bubble");
            a.MenuBackground = Optional("menu_background");
            string[] zoneFiles = { "wall_snug", "wall_lounge", "wall_bar" };
            for (int i = 0; i < 3; i++) a.ZoneWalls[i] = Optional(zoneFiles[i]);
            foreach (Sprite s in Resources.LoadAll<Sprite>("Sprites/Decor"))
                if (s != null && !a.Decor.ContainsKey(s.name)) a.Decor[s.name] = s;
            a.Dot = MakeSprite(4, 4, (x, y) => Color.white);

            a.TitleFont = LoadFont("PressStart2P-Regular", "PressStart2P");
            a.BodyFont = LoadFont("PixelifySans-Regular", "PixelifySans-VariableFont_wght", "PixelifySans");
            Font builtin = BuiltinFont();
            if (a.TitleFont == null) a.TitleFont = a.BodyFont != null ? a.BodyFont : builtin;
            if (a.BodyFont == null) a.BodyFont = a.TitleFont != null ? a.TitleFont : builtin;

            a.Music = Resources.Load<AudioClip>("Audio/music");
            a.Launch = Resources.Load<AudioClip>("Audio/launch");
            a.Land = Resources.Load<AudioClip>("Audio/land");
            a.Splash = Resources.Load<AudioClip>("Audio/splash");
            a.Serve = Resources.Load<AudioClip>("Audio/serve");
            a.Win = Resources.Load<AudioClip>("Audio/win");
            a.Click = Resources.Load<AudioClip>("Audio/click");

            var credits = Resources.Load<TextAsset>("Text/credits");
            a.Credits = credits != null ? credits.text : "Game, art and design by the student.";
            return a;
        }

        /// <summary>Puts a sprite on a renderer and scales it to exactly 1 x 1 world unit (one tile).</summary>
        public static void Fit(SpriteRenderer sr, Sprite sprite, float size = 1f)
        {
            sr.sprite = sprite;
            if (sprite == null) return;
            Vector3 b = sprite.bounds.size;
            float k = size / Mathf.Max(0.0001f, Mathf.Max(b.x, b.y));
            sr.transform.localScale = new Vector3(k, k, 1f);
        }

        static Sprite LoadSprite(string name, Func<Sprite> fallback)
        {
            string path = "Sprites/" + name;
            Sprite s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                Sprite[] all = Resources.LoadAll<Sprite>(path);
                if (all != null && all.Length > 0) s = all[0];
            }
            if (s == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(path);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
                }
            }
            if (s == null)
            {
                Debug.LogWarning("[Last Orders] Missing sprite 'Assets/LastOrders/Resources/" + path + ".png' - using a placeholder.");
                s = fallback();
            }
            return s;
        }

        /// <summary>Loads a sprite if the file exists, otherwise returns null (no warning).</summary>
        static Sprite Optional(string name)
        {
            string path = "Sprites/" + name;
            Sprite s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                Sprite[] all = Resources.LoadAll<Sprite>(path);
                if (all != null && all.Length > 0) s = all[0];
            }
            return s;
        }

        /// <summary>Scales a sprite to fill exactly width x height world units (tiles).</summary>
        public static void FitTo(SpriteRenderer sr, Sprite sprite, float width, float height)
        {
            sr.sprite = sprite;
            if (sprite == null) return;
            Vector3 b = sprite.bounds.size;
            sr.transform.localScale = new Vector3(width / Mathf.Max(0.0001f, b.x), height / Mathf.Max(0.0001f, b.y), 1f);
        }

        static Font LoadFont(params string[] names)
        {
            foreach (string n in names)
            {
                Font f = Resources.Load<Font>("Fonts/" + n);
                if (f != null) return f;
            }
            return null;
        }

        static Font BuiltinFont()
        {
            foreach (string n in new[] { "LegacyRuntime.ttf", "Arial.ttf" })
            {
                try
                {
                    Font f = Resources.GetBuiltinResource<Font>(n);
                    if (f != null) return f;
                }
                catch (Exception) { }
            }
            return null;
        }

        // ---------- Grey-box placeholders (replace with your Piskel PNGs) ----------

        static Sprite MakeSprite(int w, int h, Func<int, int, Color> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, pixel(x, y));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
        }

        static Sprite Block(Color main, Color top)
        {
            return MakeSprite(16, 16, (x, y) => y >= 14 ? top : main);
        }

        static Sprite PlaceholderPint()
        {
            Color clear = new Color(0, 0, 0, 0);
            return MakeSprite(16, 16, (x, y) =>
            {
                if (x < 4 || x > 11 || y < 1 || y > 14) return clear;
                if (y >= 12) return Palette.Cream;
                return Palette.Stout + new Color(0.06f, 0.04f, 0.03f, 0f);
            });
        }

        static Sprite PlaceholderPuddle()
        {
            Color clear = new Color(0, 0, 0, 0);
            return MakeSprite(16, 16, (x, y) => (y >= 13 && x >= 1 && x <= 14) ? Palette.Blue : clear);
        }

        static Sprite PlaceholderCustomer(Color shirt)
        {
            Color clear = new Color(0, 0, 0, 0);
            Color skin = new Color(0.93f, 0.76f, 0.6f);
            return MakeSprite(16, 16, (x, y) =>
            {
                if (y >= 10 && y <= 14 && x >= 5 && x <= 10) return skin;
                if (y <= 9 && x >= 3 && x <= 12) return shirt;
                return clear;
            });
        }

        static Sprite PlaceholderStar()
        {
            Color clear = new Color(0, 0, 0, 0);
            // Five-point star tested with a polygon point check.
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? 7.5f : 3.2f;
                pts[i] = new Vector2(8f + Mathf.Cos(ang) * r, 8f + Mathf.Sin(ang) * r);
            }
            return MakeSprite(16, 16, (x, y) => Inside(pts, new Vector2(x + 0.5f, y + 0.5f)) ? Color.white : clear);
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }
    }
}
