using System.Collections.Generic;
using UnityEngine;

namespace LastOrders
{
    /// <summary>
    /// Places a few background decorations in each room of the pub, kept deliberately sparse:
    ///   - at most 1 big piece + 2 small pieces per room, all different
    ///   - at least 5 tiles between any two decorations
    ///   - never the same decoration within 14 rows of itself
    ///   - never next to a customer or the start
    /// Only decorations you have drawn (Resources/Sprites/Decor/NAME.png) are used.
    /// Decorations are drawn faded so they never compete with the gameplay.
    /// </summary>
    public static class DecorPlacer
    {
        public const float Fade = 0.55f;
        const int MinDistance = 5;
        const int SameKindRows = 14;

        public struct Kind
        {
            public string Name;
            public int W, H;
            public bool StandsOnFloor;
            public Kind(string name, int w, int h, bool floor) { Name = name; W = w; H = h; StandsOnFloor = floor; }
        }

        // Room 0 = The Snug, 1 = The Lounge, 2 = The Main Bar.
        public static readonly Kind[][] Big =
        {
            new[] { new Kind("fireplace", 3, 3, true), new Kind("booth", 3, 2, true) },
            new[] { new Kind("stained_glass", 2, 2, false) },
            new[] { new Kind("back_bar", 4, 3, true) },
        };

        public static readonly Kind[][] Small =
        {
            new[] { new Kind("stained_glass", 2, 2, false), new Kind("clock", 1, 1, false), new Kind("lamp", 1, 1, false) },
            new[] { new Kind("irish_flag", 2, 1, false), new Kind("bodhran", 1, 1, false), new Kind("fiddle", 1, 1, false), new Kind("lamp", 1, 1, false) },
            new[] { new Kind("harp", 1, 1, false), new Kind("clock", 1, 1, false), new Kind("lamp", 1, 1, false) },
        };

        struct Placed { public int X, Y, W, H; public string Name; }

        public static void Place(LevelData d, GameAssets a, Transform parent)
        {
            if (a.Decor.Count == 0) return;

            var used = new HashSet<Vector2Int>();
            var placed = new List<Placed>();
            int seed = 0;
            foreach (char ch in d.Name) seed = seed * 31 + ch;
            float zoneHeight = d.Height / 3f;

            for (int zone = 0; zone < 3; zone++)
            {
                int y0 = Mathf.FloorToInt(zone * zoneHeight) + 1;
                int y1 = Mathf.FloorToInt((zone + 1) * zoneHeight) - 1;

                // Candidate cells in a fixed pseudo-random order, so each level always looks the same.
                var cells = new List<Vector3>();
                for (int y = y0; y < y1; y++)
                    for (int x = 1; x < d.Width - 1; x++)
                        cells.Add(new Vector3(x, y, Hash(x * 7 + zone, y * 3 + seed)));
                cells.Sort((p, q) => p.z.CompareTo(q.z));

                // One big piece.
                foreach (Kind k in Big[zone])
                {
                    if (!a.Decor.ContainsKey(k.Name)) continue;
                    if (TryPlace(d, a, parent, k, cells, y1, used, placed)) break;
                }

                // Two small pieces, different from each other and from anything already in this room.
                int count = 0;
                foreach (Kind k in Small[zone])
                {
                    if (count >= 2) break;
                    if (!a.Decor.ContainsKey(k.Name)) continue;
                    bool inRoom = false;
                    foreach (Placed p in placed) if (p.Name == k.Name && d.Zone(p.Y) == zone) inRoom = true;
                    if (inRoom) continue;
                    if (TryPlace(d, a, parent, k, cells, y1, used, placed)) count++;
                }
            }
        }

        static bool TryPlace(LevelData d, GameAssets a, Transform parent, Kind k, List<Vector3> cells, int yMax,
            HashSet<Vector2Int> used, List<Placed> placed)
        {
            foreach (Vector3 c in cells)
            {
                int x = (int)c.x, y = (int)c.y;
                if (y + k.H > yMax + 1) continue;

                bool onFloor = true;
                for (int i = 0; i < k.W; i++) if (!d.Solid(x + i, y - 1)) onFloor = false;
                if (k.StandsOnFloor && !onFloor) continue;
                if (!k.StandsOnFloor && (d.Solid(x, y - 1) || d.Solid(x, y - 2))) continue; // hang wall items higher up

                if (!Clear(d, x, y, k.W, k.H, used)) continue;
                if (!FarEnough(x, y, k, placed)) continue;

                for (int i = 0; i < k.W; i++)
                    for (int j = 0; j < k.H; j++)
                        used.Add(new Vector2Int(x + i, y + j));
                placed.Add(new Placed { X = x, Y = y, W = k.W, H = k.H, Name = k.Name });

                var go = new GameObject("Decor - " + k.Name);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(x + k.W / 2f, y + k.H / 2f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                GameAssets.FitTo(sr, a.Decor[k.Name], k.W, k.H);
                sr.sortingOrder = 1;
                sr.color = new Color(1f, 1f, 1f, Fade);
                return true;
            }
            return false;
        }

        static bool Clear(LevelData d, int x, int y, int w, int h, HashSet<Vector2Int> used)
        {
            for (int i = -1; i <= w; i++)
            {
                for (int j = -1; j <= h; j++)
                {
                    char c = d.Get(x + i, y + j);
                    if ((c >= '1' && c <= '9') || c == 'S') return false;
                    bool inside = i >= 0 && i < w && j >= 0 && j < h;
                    if (inside && (c != '.' || used.Contains(new Vector2Int(x + i, y + j)))) return false;
                }
            }
            return true;
        }

        static bool FarEnough(int x, int y, Kind k, List<Placed> placed)
        {
            foreach (Placed p in placed)
            {
                float dx = Mathf.Abs(x + k.W / 2f - (p.X + p.W / 2f));
                float dy = Mathf.Abs(y + k.H / 2f - (p.Y + p.H / 2f));
                if (Mathf.Max(dx, dy) < MinDistance) return false;
                if (p.Name == k.Name && dy < SameKindRows) return false;
            }
            return true;
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                return ((uint)(h ^ (int)((uint)h >> 16))) / 4294967296f;
            }
        }
    }
}
