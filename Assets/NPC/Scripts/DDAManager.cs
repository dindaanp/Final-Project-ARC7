using UnityEngine;

namespace RobotArena.Enemy // Menyatukan namespace agar BastionAI bisa melihatnya
{
    public class DDAManager : MonoBehaviour
    {
        public static DDAManager Instance { get; private set; }

        [Header("Difficulty State")]
        [Range(0, 1)] public float currentDifficulty = 0.5f;
        public string currentLevel = "Normal";

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void UpdateDifficulty(float performanceScore, bool isWin)
        {
            float target = performanceScore;
            if (!isWin) target = Mathf.Min(0.3f, target);

            currentDifficulty = Mathf.Clamp01(currentDifficulty + (target - 0.5f) * 0.6f);

            if (currentDifficulty < 0.35f) currentLevel = "Easy";
            else if (currentDifficulty < 0.65f) currentLevel = "Normal";
            else currentLevel = "Hard";

            Debug.Log($"[DDA] Score: {performanceScore:F2} | New Diff: {currentDifficulty:F2} ({currentLevel})");

            ApplyDifficultyToAllNPCs();
        }

        private void ApplyDifficultyToAllNPCs()
        {
            var bastions = FindObjectsByType<BastionAI>(FindObjectsInactive.Exclude);
            foreach (var b in bastions) b.ApplyDDA(currentDifficulty);

            var fsmRobots = FindObjectsByType<RobotFSM>(FindObjectsInactive.Exclude);
            foreach (var f in fsmRobots)
            {
                f.ApplyDifficulty(currentDifficulty);
            }
        }

        public int GetCoverCount()
        {
            return Mathf.RoundToInt(Mathf.Lerp(10f, 5f, currentDifficulty));
        }

        public int GetRobotCount()
        {
            return Mathf.RoundToInt(Mathf.Lerp(2f, 4f, currentDifficulty));
        }

        public bool IsPowerupSpawnerActive(int spawnerIndex)
        {
            int half = Mathf.CeilToInt(0.5f * spawnerIndex);
            return currentDifficulty < 0.5f || spawnerIndex < half;
        }
    }
}