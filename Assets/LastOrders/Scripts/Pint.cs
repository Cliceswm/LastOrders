using System.Collections.Generic;
using UnityEngine;

namespace LastOrders
{
    /// <summary>
    /// The player: one pint. The only control is drag back and release (slingshot).
    ///
    /// Movement and collision are done directly against the level grid instead of with Unity's physics engine:
    ///   - the hitbox matches the glass exactly (0.5 x 0.94 tiles)
    ///   - movement is split into small steps, so the pint can never pass through a thin counter
    ///   - corner correction: clipping a ledge corner on the way up slides the pint past it
    ///   - step-up: landing just short of a ledge top lifts the pint onto it
    ///   - resting snaps the pint exactly onto the surface (no jitter)
    /// Press H in play mode to show the hitbox.
    /// </summary>
    public class Pint : MonoBehaviour
    {
        public enum PintState { Resting, Aiming, Flying, Spilling, Finished }

        // ---- Tuning (change during playtesting and record it in your playtest log) ----
        public const float MaxSpeed = 17f;          // launch speed at full power (tiles per second)
        public const float Gravity = 9.81f * 1.6f;  // tiles per second squared
        public const float MaxDragPixels = 255f;    // drag (in 720p screen pixels) for full power
        public const float MinDragPixels = 24f;     // shorter drags cancel (no attempt counted)
        const float HalfW = 0.25f, HalfH = 0.47f;   // hitbox half size
        const float Eps = 0.0001f;
        const float Bounce = 0.15f;                 // floor landings (low, so the pint settles)
        public const float WallBounce = 0.7f;       // side walls: strong ricochet, lets you bank shots off walls
        public const float CeilingBounce = 0.4f;    // head bumps on the underside of counters
        const float CornerSlide = 0.2f;             // how far a corner clip can be corrected
        const float StepUp = 0.2f;                  // how high a ledge the pint can step onto
        static readonly float FrictionBar = Mathf.Sqrt(0.54f);
        static readonly float FrictionPuddle = Mathf.Sqrt(0.012f);
        const int DotCount = 12;
        const float DotStep = 0.05f;

        public PintState State { get; private set; }
        public Vector2 Position { get { return pos; } }

        GameRoot game;
        Level level;
        LevelData map;
        Vector2 pos, vel, respawn;
        int checkpoint;
        float flightTime, stillTime, spillTimer, squash, lastClink;
        Vector2 pressScreen;
        bool debugBox;

        Transform visual;
        Vector3 visualScale;
        SpriteRenderer hitbox;
        readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
        readonly Vector2[] dropVel = new Vector2[DotCount];
        readonly List<Vector2Int> hits = new List<Vector2Int>();

        public static Pint Create(GameRoot game, Level level)
        {
            var go = new GameObject("Pint");
            var pint = go.AddComponent<Pint>();
            pint.Setup(game, level);
            return pint;
        }

        void Setup(GameRoot owner, Level lv)
        {
            game = owner;
            level = lv;
            map = lv.Data;

            var v = new GameObject("Sprite");
            v.transform.SetParent(transform, false);
            var sr = v.AddComponent<SpriteRenderer>();
            GameAssets.Fit(sr, game.Assets.Pint);
            sr.sortingOrder = 5;
            visual = v.transform;
            visualScale = visual.localScale;

            var hb = new GameObject("Hitbox (H)");
            hb.transform.SetParent(transform, false);
            hitbox = hb.AddComponent<SpriteRenderer>();
            GameAssets.FitTo(hitbox, game.Assets.Dot, HalfW * 2f, HalfH * 2f);
            hitbox.color = new Color(0.36f, 1f, 0.54f, 0.45f);
            hitbox.sortingOrder = 7;
            hitbox.enabled = false;

            for (int i = 0; i < DotCount; i++)
            {
                var d = new GameObject("AimDot");
                d.transform.SetParent(transform, false);
                var dsr = d.AddComponent<SpriteRenderer>();
                GameAssets.Fit(dsr, game.Assets.Dot, 0.18f);
                dsr.sortingOrder = 6;
                dsr.enabled = false;
                dots.Add(dsr);
            }

            respawn = lv.Start;
            PlaceAt(respawn);
            Rest();
        }

        // ================= Update: input, physics, visuals =================

        void Update()
        {
            if (PlayerInput.DebugToggle) { debugBox = !debugBox; hitbox.enabled = debugBox; }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            HandleInput();
            if (State == PintState.Flying) Simulate(dt);
            else if (State == PintState.Spilling) UpdateSpill(dt);

            transform.position = new Vector3(pos.x, pos.y, 0f);
            squash = Mathf.MoveTowards(squash, 0f, dt * 1.8f);
            visual.localScale = new Vector3(visualScale.x * (1f + squash), visualScale.y * (1f - squash), 1f);
            visual.localPosition = new Vector3(0f, -squash * HalfH, 0f);
        }

        void HandleInput()
        {
            bool canInput = game.State == GameState.Playing && !game.InputLocked;

            if (State == PintState.Aiming)
            {
                if (!canInput) { HideDots(); State = PintState.Resting; return; }

                Vector2 v;
                float power;
                bool valid = AimVelocity(out v, out power);
                if (PlayerInput.Released || !PlayerInput.Held)
                {
                    HideDots();
                    if (valid) Launch(v);
                    else State = PintState.Resting;
                    return;
                }
                ShowDots(v, valid, power);
            }
            else if (State == PintState.Resting && canInput && PlayerInput.Pressed && !game.PointerOverUI())
            {
                State = PintState.Aiming;
                pressScreen = PlayerInput.Position;
            }
        }

        bool AimVelocity(out Vector2 velocity, out float power)
        {
            float scale = 720f / Mathf.Max(1f, Screen.height);
            Vector2 drag = (pressScreen - PlayerInput.Position) * scale;
            float length = Mathf.Min(drag.magnitude, MaxDragPixels);
            power = length / MaxDragPixels;
            velocity = drag.sqrMagnitude > 0.0001f ? drag.normalized * power * MaxSpeed : Vector2.zero;
            return length >= MinDragPixels;
        }

        void ShowDots(Vector2 v, bool valid, float power)
        {
            for (int i = 0; i < dots.Count; i++)
            {
                float t = (i + 1) * DotStep;
                Vector2 p = pos + v * t + 0.5f * new Vector2(0f, -Gravity) * t * t;
                dots[i].transform.position = new Vector3(p.x, p.y, 0f);
                dots[i].enabled = valid;
                Color c = power > 0.85f ? Palette.Red : Palette.Cream;
                c.a = 1f - i / (float)(dots.Count + 2);
                dots[i].color = c;
            }
        }

        void HideDots()
        {
            foreach (var d in dots) d.enabled = false;
        }

        void Launch(Vector2 v)
        {
            vel = v;
            State = PintState.Flying;
            flightTime = 0f;
            stillTime = 0f;
            squash = -0.15f;
            game.OnLaunch();
        }

        // ================= Grid physics =================

        void Simulate(float dt)
        {
            flightTime += dt;
            float fastest = Mathf.Max(Mathf.Abs(vel.x), Mathf.Abs(vel.y));
            int steps = Mathf.Max(1, Mathf.CeilToInt(fastest * dt / 0.1f)); // never move more than 0.1 tile per step
            float sdt = dt / steps;

            for (int i = 0; i < steps && State == PintState.Flying; i++)
            {
                bool onGround = Grounded() && vel.y <= 0f;
                if (onGround)
                {
                    vel.y = 0f;
                    float decel = (OnlyPuddleBelow() ? FrictionPuddle : FrictionBar) * Gravity * sdt;
                    vel.x = Mathf.Abs(vel.x) <= decel ? 0f : vel.x - Mathf.Sign(vel.x) * decel;
                }
                else
                {
                    vel.y -= Gravity * sdt;
                }

                if (MoveX(vel.x * sdt))
                {
                    Clink(Mathf.Abs(vel.x));
                    vel.x = -vel.x * WallBounce;
                }

                float vy = vel.y;
                if (MoveY(vy * sdt))
                {
                    if (vy < 0f)
                    {
                        Clink(-vy);
                        vel.y = -vy * Bounce > 1.2f ? -vy * Bounce : 0f; // small landings stick
                    }
                    else
                    {
                        vel.y = -vy * CeilingBounce; // head bump
                    }
                }

                CheckCells();
                if (State != PintState.Flying) return;
                if (pos.y < -3f) { Spill(); return; }
            }

            float speed = vel.magnitude;
            stillTime = speed < 0.06f ? stillTime + dt : 0f;
            if ((Grounded() && stillTime > 0.08f) || stillTime > 0.6f || (flightTime > 10f && speed < 0.8f))
                Rest();
        }

        /// <summary>Collects the solid cells overlapped by the hitbox at (cx, cy).</summary>
        bool Overlaps(float cx, float cy)
        {
            hits.Clear();
            int x0 = Mathf.FloorToInt(cx - HalfW + 1e-6f), x1 = Mathf.FloorToInt(cx + HalfW - 1e-6f);
            int y0 = Mathf.FloorToInt(cy - HalfH + 1e-6f), y1 = Mathf.FloorToInt(cy + HalfH - 1e-6f);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    if (map.Solid(x, y)) hits.Add(new Vector2Int(x, y));
            return hits.Count > 0;
        }

        bool MoveX(float dx)
        {
            pos.x += dx;
            if (!Overlaps(pos.x, pos.y)) return false;

            int top = int.MinValue, minX = int.MaxValue, maxX = int.MinValue;
            foreach (var h in hits) { top = Mathf.Max(top, h.y + 1); minX = Mathf.Min(minX, h.x); maxX = Mathf.Max(maxX, h.x); }

            // Step-up: the obstacle is only a tiny lip above our feet, so climb onto it.
            float lip = top - (pos.y - HalfH);
            if (lip > 0f && lip <= StepUp && vel.y <= 0f && !Overlaps(pos.x, top + HalfH + Eps))
            {
                pos.y = top + HalfH + Eps;
                return false;
            }

            pos.x = dx > 0f ? minX - HalfW - Eps : maxX + 1 + HalfW + Eps;
            return true;
        }

        bool MoveY(float dy)
        {
            pos.y += dy;
            if (!Overlaps(pos.x, pos.y)) return false;

            // Corner correction: moving up and only clipping an edge, so slide sideways past it.
            if (dy > 0f)
            {
                foreach (float side in new[] { 1f, -1f })
                {
                    for (float k = 0.02f; k <= CornerSlide; k += 0.02f)
                    {
                        if (!Overlaps(pos.x + side * k, pos.y)) { pos.x += side * k; return false; }
                    }
                }
                Overlaps(pos.x, pos.y);
            }

            int top = int.MinValue, bottom = int.MaxValue;
            foreach (var h in hits) { top = Mathf.Max(top, h.y + 1); bottom = Mathf.Min(bottom, h.y); }
            pos.y = dy < 0f ? top + HalfH + Eps : bottom - HalfH - Eps;
            return true;
        }

        bool Grounded()
        {
            int y = Mathf.FloorToInt(pos.y - HalfH - 0.02f);
            int x0 = Mathf.FloorToInt(pos.x - HalfW + 1e-6f), x1 = Mathf.FloorToInt(pos.x + HalfW - 1e-6f);
            for (int x = x0; x <= x1; x++) if (map.Solid(x, y)) return true;
            return false;
        }

        bool OnlyPuddleBelow()
        {
            int y = Mathf.FloorToInt(pos.y - HalfH - 0.02f);
            int x0 = Mathf.FloorToInt(pos.x - HalfW + 1e-6f), x1 = Mathf.FloorToInt(pos.x + HalfW - 1e-6f);
            bool any = false;
            for (int x = x0; x <= x1; x++)
            {
                char c = map.Get(x, y);
                if (!LevelData.IsSolid(c)) continue;
                if (c != '~') return false;
                any = true;
            }
            return any;
        }

        /// <summary>Water and customers are checked on the grid as well.</summary>
        void CheckCells()
        {
            int x0 = Mathf.FloorToInt(pos.x - HalfW + 1e-6f), x1 = Mathf.FloorToInt(pos.x + HalfW - 1e-6f);
            int y0 = Mathf.FloorToInt(pos.y - HalfH + 1e-6f), y1 = Mathf.FloorToInt(pos.y + HalfH - 1e-6f);
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    char c = map.Get(x, y);
                    if (c == 'W' && pos.y - HalfH < y + 0.7f) { Spill(); return; }

                    Customer customer;
                    if (c >= '1' && c <= '9' && level.CustomerAt.TryGetValue(new Vector2Int(x, y), out customer)
                        && !customer.Served && Mathf.Abs(pos.x - (x + 0.5f)) < 0.45f + HalfW)
                    {
                        customer.Serve();
                        if (customer.Number > checkpoint) { checkpoint = customer.Number; respawn = customer.StandPoint; }
                        game.OnCustomerServed(customer);
                        if (customer.IsGoal)
                        {
                            vel = Vector2.zero;
                            State = PintState.Finished;
                            game.CompleteOrder();
                            return;
                        }
                    }
                }
            }
        }

        void Rest()
        {
            vel = Vector2.zero;
            State = PintState.Resting;
            if (Grounded()) pos.y = Mathf.FloorToInt(pos.y - HalfH - 0.02f) + 1 + HalfH + Eps; // snap onto surface
        }

        void PlaceAt(Vector2 bottomCentre)
        {
            pos = bottomCentre + new Vector2(0f, HalfH + Eps);
            transform.position = pos;
        }

        void Clink(float impact)
        {
            if (impact < 4f) return;
            squash = Mathf.Min(0.3f, impact / 40f);
            if (Time.time - lastClink < 0.1f) return;
            lastClink = Time.time;
            game.Audio.Play(game.Assets.Land, Mathf.Clamp01(impact / 15f), 0.1f);
        }

        // ================= Spill and respawn =================

        void Spill()
        {
            State = PintState.Spilling;
            spillTimer = 0.9f;
            visual.gameObject.SetActive(false);
            HideDots();
            for (int i = 0; i < dots.Count; i++)
            {
                dropVel[i] = new Vector2(Random.Range(-3f, 3f), Random.Range(3f, 8f));
                dots[i].transform.position = new Vector3(pos.x, pos.y, 0f);
                dots[i].enabled = true;
            }
            game.OnSpill(checkpoint);
        }

        void UpdateSpill(float dt)
        {
            spillTimer -= dt;
            float alpha = Mathf.Clamp01(spillTimer / 0.9f);
            for (int i = 0; i < dots.Count; i++)
            {
                dropVel[i] += new Vector2(0f, -Gravity) * dt;
                dots[i].transform.position += (Vector3)(dropVel[i] * dt);
                Color c = Palette.Blue;
                c.a = alpha;
                dots[i].color = c;
            }
            if (spillTimer > 0f) return;

            HideDots();
            PlaceAt(respawn);
            visual.gameObject.SetActive(true);
            squash = 0.25f;
            Rest();
            game.OnRespawned();
        }
    }
}
