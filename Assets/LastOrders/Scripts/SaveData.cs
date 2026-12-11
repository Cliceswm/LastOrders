using UnityEngine;

namespace LastOrders
{
    /// <summary>Local save data (PlayerPrefs): personal bests, unlocked orders and sound setting.</summary>
    public static class SaveData
    {
        const string Prefix = "LO_";

        public static int BestAttempts(int order) { return PlayerPrefs.GetInt(Prefix + "best_" + order, 0); }
        public static float BestTime(int order) { return PlayerPrefs.GetFloat(Prefix + "time_" + order, 0f); }
        public static int BestStars(int order) { return PlayerPrefs.GetInt(Prefix + "stars_" + order, 0); }

        /// <summary>Stores a result. Returns true when it is a new personal best.</summary>
        public static bool Record(int order, int attempts, float time, int stars)
        {
            int best = BestAttempts(order);
            bool newBest = best == 0 || attempts < best;
            if (newBest) PlayerPrefs.SetInt(Prefix + "best_" + order, attempts);

            float bestTime = BestTime(order);
            if (bestTime <= 0f || time < bestTime) PlayerPrefs.SetFloat(Prefix + "time_" + order, time);

            if (stars > BestStars(order)) PlayerPrefs.SetInt(Prefix + "stars_" + order, stars);

            if (order + 1 >= Unlocked) PlayerPrefs.SetInt(Prefix + "unlocked", order + 2);
            PlayerPrefs.Save();
            return newBest;
        }

        /// <summary>Number of orders the player can choose (1 = only the first).</summary>
        public static int Unlocked { get { return Mathf.Max(1, PlayerPrefs.GetInt(Prefix + "unlocked", 1)); } }

        public static bool Muted
        {
            get { return PlayerPrefs.GetInt(Prefix + "muted", 0) == 1; }
            set { PlayerPrefs.SetInt(Prefix + "muted", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool SeenTutorial
        {
            get { return PlayerPrefs.GetInt(Prefix + "tutorial", 0) == 1; }
            set { PlayerPrefs.SetInt(Prefix + "tutorial", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static void ResetAll()
        {
            foreach (var key in new[] { "unlocked", "muted", "tutorial" }) PlayerPrefs.DeleteKey(Prefix + key);
            for (int i = 0; i < 20; i++)
            {
                PlayerPrefs.DeleteKey(Prefix + "best_" + i);
                PlayerPrefs.DeleteKey(Prefix + "time_" + i);
                PlayerPrefs.DeleteKey(Prefix + "stars_" + i);
            }
            PlayerPrefs.Save();
        }

        public static int Stars(int attempts, int par)
        {
            // CA1 rule: 3 stars at or under par, 2 stars up to par + 5, otherwise 1 star.
            if (attempts <= par) return 3;
            if (attempts <= par + 5) return 2;
            return 1;
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
    }
}
