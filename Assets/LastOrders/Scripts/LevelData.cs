using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastOrders
{
    /// <summary>
    /// One pub level ("order"), read from a text file in Assets/LastOrders/Resources/Levels.
    ///
    /// File format:
    ///   name: The Snug
    ///   par: 8
    ///   map:
    ///   XXXXXXXX      (the grid, top row first)
    ///
    /// Map key:
    ///   X  pub wall (solid)          #  bar top (solid)
    ///   ~  puddle (solid, slippery)  W  water on the floor (sends the pint back)
    ///   S  start                     1-9 customers (checkpoints, highest number = goal)
    ///   .  open space                -  outside the pub (nothing drawn)
    /// </summary>
    public class LevelData
    {
        public string Name;
        public int Par = 10;
        public int Width, Height;
        char[,] cells; // [x, y], y = 0 is the bottom row

        public char Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return 'X';
            return cells[x, y];
        }

        public static bool IsSolid(char c) { return c == 'X' || c == '#' || c == '~'; }

        public bool Solid(int x, int y) { return IsSolid(Get(x, y)); }

        /// <summary>Room of the pub at this height: 0 = The Snug, 1 = The Lounge, 2 = The Main Bar.</summary>
        public int Zone(float y)
        {
            return Mathf.Clamp(Mathf.FloorToInt(y / (Height / 3f)), 0, 2);
        }

        public static readonly string[] ZoneNames = { "The Snug", "The Lounge", "The Main Bar" };

        public static List<LevelData> LoadAll()
        {
            return Resources.LoadAll<TextAsset>("Levels")
                .OrderBy(t => t.name, StringComparer.Ordinal)
                .Select(t => Parse(t.text, t.name))
                .Where(l => l != null)
                .ToList();
        }

        public static LevelData Parse(string text, string fallbackName)
        {
            var d = new LevelData { Name = fallbackName };
            var rows = new List<string>();
            bool inMap = false;

            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                if (!inMap)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("//")) continue;
                    if (line.Equals("map:", StringComparison.OrdinalIgnoreCase)) { inMap = true; continue; }
                    int colon = line.IndexOf(':');
                    if (colon <= 0) continue;
                    string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                    string val = line.Substring(colon + 1).Trim();
                    if (key == "name") d.Name = val;
                    else if (key == "par") int.TryParse(val, out d.Par);
                }
                else
                {
                    string row = raw.TrimEnd();
                    if (row.Length > 0) rows.Add(row);
                }
            }

            if (rows.Count == 0)
            {
                Debug.LogError("[Last Orders] Level '" + fallbackName + "' has no map: section.");
                return null;
            }

            d.Width = rows.Max(r => r.Length);
            d.Height = rows.Count;
            d.cells = new char[d.Width, d.Height];
            for (int i = 0; i < rows.Count; i++)
            {
                int y = d.Height - 1 - i;
                for (int x = 0; x < d.Width; x++)
                    d.cells[x, y] = x < rows[i].Length ? rows[i][x] : '-';
            }
            return d;
        }
    }
}
