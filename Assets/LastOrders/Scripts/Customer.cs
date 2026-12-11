using UnityEngine;

namespace LastOrders
{
    /// <summary>A customer: a checkpoint. The last customer of a level is the goal.</summary>
    public class Customer : MonoBehaviour
    {
        public int Number { get; private set; }
        public bool IsGoal { get; private set; }
        public bool Served { get; private set; }
        /// <summary>Where the pint respawns after serving this customer (bottom-centre of the cell).</summary>
        public Vector2 StandPoint { get; private set; }

        SpriteRenderer sr;
        Sprite servedSprite;
        Transform visual;
        Vector3 baseScale;
        float hop;
        float seed;

        public void Init(int number, bool goal, Sprite sprite, Sprite served, Vector2 standPoint, bool faceLeft)
        {
            Number = number;
            IsGoal = goal;
            StandPoint = standPoint;
            seed = number * 1.7f;
            servedSprite = served;

            var go = new GameObject("Sprite");
            go.transform.SetParent(transform, false);
            sr = go.AddComponent<SpriteRenderer>();
            GameAssets.Fit(sr, sprite);
            sr.sortingOrder = 3;
            sr.flipX = faceLeft; // customers on the right face into the room
            visual = go.transform;
            baseScale = visual.localScale;
        }

        public void Serve()
        {
            Served = true;
            hop = 1f;
            if (servedSprite != null) sr.sprite = servedSprite;
        }

        void Update()
        {
            if (visual == null) return;
            float bob = Served ? 0f : Mathf.Sin(Time.time * 2.2f + seed) * 0.04f;
            float jump = 0f;
            if (hop > 0f)
            {
                hop -= Time.deltaTime * 2.2f;
                jump = Mathf.Sin(Mathf.Clamp01(1f - hop) * Mathf.PI) * 0.4f;
            }
            visual.localPosition = new Vector3(0f, bob + jump, 0f);
            visual.localScale = baseScale;
        }
    }
}
