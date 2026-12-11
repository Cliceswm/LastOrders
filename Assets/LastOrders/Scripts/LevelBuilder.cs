using System.Collections.Generic;
using UnityEngine;

namespace LastOrders
{
    /// <summary>A level that has been built in the scene.</summary>
    public class Level
    {
        public GameObject Root;
        public LevelData Data;
        public Vector2 Start;
        public int Width, Height;
        public readonly List<Customer> Customers = new List<Customer>();
        public readonly Dictionary<Vector2Int, Customer> CustomerAt = new Dictionary<Vector2Int, Customer>();
    }

    /// <summary>
    /// Turns a LevelData text map into tiles, customers and decorations.
    /// Collision is done by the Pint directly against the grid (see Pint.cs), so no colliders are needed.
    /// </summary>
    public static class LevelBuilder
    {
        static readonly Color StoneTint = new Color(0.55f, 0.52f, 0.5f, 1f);
        static readonly Color WainscotTint = new Color(0.55f, 0.45f, 0.4f, 1f);

        public static Level Build(LevelData d, GameAssets a)
        {
            var level = new Level { Data = d, Width = d.Width, Height = d.Height };
            level.Root = new GameObject("Level - " + d.Name);
            Transform tiles = Child(level.Root.transform, "Tiles");
            Transform people = Child(level.Root.transform, "Customers");
            Transform decor = Child(level.Root.transform, "Decor");

            bool foundStart = false;
            var customerCells = new List<KeyValuePair<int, Vector2Int>>();

            for (int y = 0; y < d.Height; y++)
            {
                for (int x = 0; x < d.Width; x++)
                {
                    char c = d.Get(x, y);
                    Vector2 centre = new Vector2(x + 0.5f, y + 0.5f);
                    switch (c)
                    {
                        case '-':
                            break; // outside the pub
                        case 'X':
                            if (a.Stone != null) Tile(tiles, a.Stone, centre, 1, Color.white);
                            else Tile(tiles, a.Wall, centre, 1, StoneTint);
                            break;
                        case '#':
                            Tile(tiles, a.BarTop, centre, 1, Color.white);
                            break;
                        case '~':
                            Tile(tiles, a.BarTop, centre, 1, Color.white);
                            Tile(tiles, a.Puddle, centre, 2, Color.white);
                            break;
                        case 'W':
                            Background(tiles, a, d, x, y, centre);
                            Tile(tiles, a.Water, centre, 2, Color.white);
                            break;
                        default:
                            Background(tiles, a, d, x, y, centre);
                            if (c == 'S')
                            {
                                level.Start = new Vector2(x + 0.5f, y);
                                foundStart = true;
                            }
                            else if (c >= '1' && c <= '9')
                            {
                                customerCells.Add(new KeyValuePair<int, Vector2Int>(c - '0', new Vector2Int(x, y)));
                            }
                            break;
                    }
                }
            }

            customerCells.Sort((p, q) => p.Key.CompareTo(q.Key));
            for (int i = 0; i < customerCells.Count; i++)
            {
                Vector2Int cell = customerCells[i].Value;
                bool goal = i == customerCells.Count - 1;
                int look = goal ? 2 : i % 2;

                var go = new GameObject("Customer " + customerCells[i].Key);
                go.transform.SetParent(people, false);
                go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
                var customer = go.AddComponent<Customer>();
                customer.Init(i + 1, goal, a.Customers[look], a.ServedCustomers[look],
                    new Vector2(cell.x + 0.5f, cell.y), cell.x > d.Width / 2);
                level.Customers.Add(customer);
                level.CustomerAt[cell] = customer;
            }

            if (!foundStart)
            {
                Debug.LogWarning("[Last Orders] Level '" + d.Name + "' has no S (start). Using bottom-left.");
                level.Start = new Vector2(1.5f, 1f);
            }
            if (level.Customers.Count == 0)
                Debug.LogError("[Last Orders] Level '" + d.Name + "' has no customers (1-9), so it cannot be won.");

            DecorPlacer.Place(d, a, decor);
            return level;
        }

        /// <summary>Wood panelling just above a counter or floor, room wallpaper everywhere else.</summary>
        static void Background(Transform parent, GameAssets a, LevelData d, int x, int y, Vector2 centre)
        {
            if (d.Solid(x, y - 1))
            {
                if (a.Wainscot != null) Tile(parent, a.Wainscot, centre, 0, Color.white);
                else Tile(parent, a.Wall, centre, 0, WainscotTint);
                return;
            }
            int zone = d.Zone(y);
            if (a.ZoneWalls[zone] != null) Tile(parent, a.ZoneWalls[zone], centre, 0, Color.white);
            else Tile(parent, a.Wall, centre, 0, GameAssets.ZoneTints[zone]);
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static void Tile(Transform parent, Sprite sprite, Vector2 centre, int order, Color tint)
        {
            if (sprite == null) return;
            var go = new GameObject("t");
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var sr = go.AddComponent<SpriteRenderer>();
            GameAssets.Fit(sr, sprite);
            sr.sortingOrder = order;
            sr.color = tint;
        }
    }
}
