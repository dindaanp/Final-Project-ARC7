using UnityEngine;
using RobotArena.Enemy; // Menyatukan namespace agar BastionAI dan RobotFSM bisa melihatnya

namespace RobotArena 
{
    public class DDAManager : MonoBehaviour
    {
        public static DDAManager Instance { get; private set; }

        [Header("Difficulty State")]
        [Range(0, 1)] public float currentDifficulty = 0.5f;
        public string currentLevel = "Normal";

        // Properti ini akan dibaca oleh ArenaGenerator (PCG)
        // Menggunakan struct DifficultySettings buatan temanmu
        public DifficultySettings CurrentSettings
        {
            get
            {
                DifficultyTuning tuning = new DifficultyTuning { coverEasy = 10, coverHard = 5 };
                return DifficultySettings.Create(currentDifficulty, tuning);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void UpdateDifficulty(float performanceScore, bool isWin)
        {
            float target = performanceScore;
            if (!isWin) target = Mathf.Min(0.3f, target);

            // Algoritma DDA: Interpolasi Linear
            currentDifficulty = Mathf.Clamp01(currentDifficulty + (target - 0.5f) * 0.6f);

            if (currentDifficulty < 0.35f) currentLevel = "Easy";
            else if (currentDifficulty < 0.65f) currentLevel = "Normal";
            else currentLevel = "Hard";

            Debug.Log($"[DDA] Score: {performanceScore:F2} | New Diff: {currentDifficulty:F2} ({currentLevel})");

            // 1. Ubah perilaku robot yang ada di scene
            ApplyDifficultyToAllNPCs();

            // 2. Panggil PCG (ArenaGenerator) milik temanmu
            ArenaGenerator generator = FindAnyObjectByType<ArenaGenerator>();
            if (generator != null)
            {
                // Memanggil fungsi Generate yang ada di script temanmu
                generator.Generate(CurrentSettings);
            }
            else
            {
                Debug.LogWarning("[DDA] ArenaGenerator tidak ditemukan di scene.");
            }
        }

        private void ApplyDifficultyToAllNPCs()
        {
            // Cari semua robot tipe Bastion
            var bastions = FindObjectsByType<BastionAI>(FindObjectsInactive.Exclude);
            foreach (var b in bastions) b.ApplyDDA(currentDifficulty);

            // Cari semua robot tipe RobotFSM (Hound & Lance)
            var fsmRobots = FindObjectsByType<RobotFSM>(FindObjectsInactive.Exclude);
            foreach (var f in fsmRobots)
            {
                f.ApplyDifficulty(currentDifficulty);
            }
        }

        // ==========================================
        // FUNGSI UNTUK DIPANGGIL OLEH ARENAGENERATOR (PCG)
        // (Jika temanmu butuh fungsi ini, biarkan saja)
        // ==========================================
        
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