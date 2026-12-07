
using UnityEngine;
using RobotArena.Enemy;

namespace RobotArena
{
    public class DDAManager : MonoBehaviour
    {
        public static DDAManager Instance { get; private set; }

        [Header("Difficulty State")]
        [Range(0f, 1f)]
        public float currentDifficulty = 0.5f;

        public string currentLevel = "Normal";

        [Header("Performance Weights")]
        [SerializeField] private float hpWeight = 0.30f;
        [SerializeField] private float damageWeight = 0.20f;
        [SerializeField] private float timeWeight = 0.20f;
        [SerializeField] private float accuracyWeight = 0.15f;
        [SerializeField] private float failureWeight = 0.15f;

        [Header("Normalization")]
        [SerializeField] private float bestTimeSeconds = 30f;
        [SerializeField] private float timeSpanSeconds = 90f;
        [SerializeField] private int maxFailuresCounted = 3;

        [Header("Difficulty Adjustment")]
        [SerializeField] private float startDifficulty = 0.5f;
        [SerializeField] private float changeRate = 0.6f;

        [SerializeField, Range(0f, 1f)]
        private float lostRoundScoreCap = 0.3f;

        [Header("Difficulty Tuning")]
        [SerializeField]
        private DifficultyTuning tuning = new DifficultyTuning
        {
            coverEasy = 6,
            coverHard = 4,
            robotsEasy = 2,
            robotsHard = 4,
            powerUpFractionEasy = 1f,
            powerUpFractionHard = 0.5f
        };

        [Header("Performance Debug")]
        [SerializeField] private float lastHPScore;
        [SerializeField] private float lastDamageScore;
        [SerializeField] private float lastTimeScore;
        [SerializeField] private float lastAccuracyScore;
        [SerializeField] private float lastFailureScore;
        [SerializeField] private float lastPerformanceScore;
        [SerializeField] private int failuresThisRound;

        public float CurrentDifficulty => currentDifficulty;
        public float LastPerformanceScore => lastPerformanceScore;
        public int FailuresThisRound => failuresThisRound;

        public RoundMetrics LastMetrics { get; private set; }

        public DifficultySettings CurrentSettings
        {
            get
            {
                return DifficultySettings.Create(
                    currentDifficulty, tuning
                );
            }
        }

        // ========================================
        // SINGLETON
        // ========================================

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            ResetAll();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ========================================
        // RESET
        // ========================================

        public void ResetAll()
        {
            currentDifficulty = Mathf.Clamp01(startDifficulty);

            failuresThisRound = 0;

            lastHPScore = 0f;
            lastDamageScore = 0f;
            lastTimeScore = 0f;
            lastAccuracyScore = 0f;
            lastFailureScore = 0f;
            lastPerformanceScore = 0f;

            LastMetrics = new RoundMetrics();

            UpdateLevel();
        }

        public void RestoreRoundState(
            float difficulty, int failures)
        {
            currentDifficulty = Mathf.Clamp01(difficulty);
            failuresThisRound = Mathf.Max(0, failures);

            UpdateLevel();

            Debug.Log(
                "[DDA] Round State Restored" +
                "\nDifficulty: " + currentDifficulty.ToString("F2") +
                "\nLevel: " + currentLevel +
                "\nFailures: " + failuresThisRound
            );
        }

        // ========================================
        // PERFORMANCE SCORE
        // ========================================

        public float CalculatePerformanceScore(
            RoundMetrics metrics)
        {
            float maxHP = Mathf.Max(1f, metrics.maxHP);

            // 1. HP remaining
            lastHPScore = Mathf.Clamp01(
                metrics.hpRemaining
            );

            // 2. Damage taken
            lastDamageScore = Mathf.Clamp01(
                1f - metrics.damageTaken / (2f * maxHP)
            );

            // 3. Completion time
            lastTimeScore = Mathf.Clamp01(
                1f -
                (metrics.duration - bestTimeSeconds) /
                Mathf.Max(1f, timeSpanSeconds)
            );

            // 4. Accuracy
            lastAccuracyScore = Mathf.Clamp01(
                metrics.Accuracy
            );

            // 5. Failures
            int failureCap = Mathf.Max(
                1, maxFailuresCounted
            );

            lastFailureScore = Mathf.Clamp01(
                1f -
                Mathf.Min(failuresThisRound, failureCap) /
                (float)failureCap
            );

            float totalWeight =
                hpWeight +
                damageWeight +
                timeWeight +
                accuracyWeight +
                failureWeight;

            totalWeight = Mathf.Max(0.0001f, totalWeight);

            float score =
                (
                    lastHPScore * hpWeight +
                    lastDamageScore * damageWeight +
                    lastTimeScore * timeWeight +
                    lastAccuracyScore * accuracyWeight +
                    lastFailureScore * failureWeight
                ) / totalWeight;

            score = Mathf.Clamp01(score);

            // Batasi score apabila pemain kalah
            if (!metrics.won)
            {
                score = Mathf.Min(
                    score, lostRoundScoreCap
                );
            }

            lastPerformanceScore = score;

            return score;
        }

        // ========================================
        // ROUND EVALUATION
        // ========================================

        public DifficultySettings OnRoundFinished(
            RoundMetrics metrics)
        {
            LastMetrics = metrics;

            if (!metrics.won)
                failuresThisRound++;

            float score =
                CalculatePerformanceScore(metrics);

            UpdateDifficulty(score, metrics.won);

            Debug.Log(
                "[DDA] ROUND EVALUATION" +
                "\n" + metrics +
                "\nHP Score: " +
                lastHPScore.ToString("F2") +
                "\nDamage Score: " +
                lastDamageScore.ToString("F2") +
                "\nTime Score: " +
                lastTimeScore.ToString("F2") +
                "\nAccuracy Score: " +
                lastAccuracyScore.ToString("F2") +
                "\nFailure Score: " +
                lastFailureScore.ToString("F2") +
                "\nPerformance Score: " +
                lastPerformanceScore.ToString("F3") +
                "\nFailures: " + failuresThisRound
            );

            if (metrics.won)
                failuresThisRound = 0;

            return CurrentSettings;
        }

        // ========================================
        // UPDATE DIFFICULTY
        // ========================================

        public void UpdateDifficulty(
            float performanceScore, bool isWin)
        {
            float previousDifficulty = currentDifficulty;

            float target = Mathf.Clamp01(performanceScore);

            if (!isWin)
            {
                target = Mathf.Min(
                    lostRoundScoreCap, target
                );
            }

            lastPerformanceScore = target;

            currentDifficulty = Mathf.Clamp01(
                currentDifficulty +
                (target - 0.5f) * changeRate
            );

            UpdateLevel();

            Debug.Log(
                "[DDA] Difficulty Updated" +
                "\nPrevious: " +
                previousDifficulty.ToString("F3") +
                "\nPerformance Score: " +
                target.ToString("F3") +
                "\nNew Difficulty: " +
                currentDifficulty.ToString("F3") +
                "\nLevel: " + currentLevel +
                "\n" + CurrentSettings
            );
        }

        private void UpdateLevel()
        {
            currentLevel =
                CurrentSettings.level.ToString();
        }

        // ========================================
        // APPLY DIFFICULTY
        // Dipanggil ketika ronde baru dimulai
        // ========================================

        public void ApplyCurrentDifficulty()
        {
            ArenaGenerator generator =
                FindAnyObjectByType<ArenaGenerator>();

            if (generator != null)
            {
                generator.Generate(CurrentSettings);
            }
            else
            {
                Debug.LogWarning(
                    "[DDA] ArenaGenerator tidak ditemukan."
                );
            }

            // PCG dijalankan terlebih dahulu,
            // kemudian difficulty diterapkan pada NPC aktif.
            ApplyDifficultyToAllNPCs();
        }

        public void ApplyDifficultyToAllNPCs()
        {
            var bastions =
                FindObjectsByType<BastionAI>(
                    FindObjectsInactive.Exclude
                );

            foreach (var b in bastions)
            {
                b.ApplyDDA(currentDifficulty);
            }

            var fsmRobots =
                FindObjectsByType<RobotFSM>(
                    FindObjectsInactive.Exclude
                );

            foreach (var f in fsmRobots)
            {
                f.ApplyDifficulty(currentDifficulty);
            }

            Debug.Log(
                "[DDA AI] Difficulty diterapkan." +
                "\nDifficulty: " +
                currentDifficulty.ToString("F2") +
                "\nBastion: " + bastions.Length +
                "\nFSM Robots: " + fsmRobots.Length
            );
        }

        // ========================================
        // COMPATIBILITY
        // ========================================

        public int GetCoverCount()
        {
            return CurrentSettings.activeCoverCount;
        }

        public int GetRobotCount()
        {
            return CurrentSettings.activeRobotCount;
        }

        public bool IsPowerupSpawnerActive(
            int spawnerIndex)
        {
            // Kompatibilitas dengan dua spawner
            // yang tersedia pada scene saat ini.
            int activeCount =
                CurrentSettings.ActivePowerUpSpawners(2);

            return spawnerIndex >= 0 &&
                   spawnerIndex < activeCount;
        }

        // ========================================
        // MANUAL TESTING
        // ========================================

        [ContextMenu("TEST - Reset Difficulty")]
        private void TestReset()
        {
            ResetAll();

            Debug.Log(
                "[DDA TEST] Difficulty Reset\n" +
                CurrentSettings
            );
        }

        [ContextMenu("TEST - Good Performance")]
        private void TestGoodPerformance()
        {
            RoundMetrics metrics = new RoundMetrics
            {
                roundNumber = 1,
                won = true,
                hpRemaining = 0.9f,
                maxHP = 150f,
                damageTaken = 20f,
                duration = 40f,
                shotsFired = 100,
                shotsHit = 70
            };

            OnRoundFinished(metrics);
        }

        [ContextMenu("TEST - Average Performance")]
        private void TestAveragePerformance()
        {
            RoundMetrics metrics = new RoundMetrics
            {
                roundNumber = 1,
                won = true,
                hpRemaining = 0.4f,
                maxHP = 150f,
                damageTaken = 150f,
                duration = 100f,
                shotsFired = 100,
                shotsHit = 30
            };

            OnRoundFinished(metrics);
        }

        [ContextMenu("TEST - Bad Performance")]
        private void TestBadPerformance()
        {
            RoundMetrics metrics = new RoundMetrics
            {
                roundNumber = 1,
                won = false,
                hpRemaining = 0f,
                maxHP = 150f,
                damageTaken = 300f,
                duration = 150f,
                shotsFired = 100,
                shotsHit = 20
            };

            OnRoundFinished(metrics);
        }

        [ContextMenu("TEST - Apply Difficulty to Arena")]
        private void TestApplyDifficulty()
        {
            ApplyCurrentDifficulty();
        }

        [ContextMenu("TEST - Evaluate Actual Player")]
        private void TestActualPlayer()
        {
            if (PerformanceTracker.Instance == null)
            {
                Debug.LogWarning(
                    "[DDA TEST] PerformanceTracker tidak ditemukan."
                );
                return;
            }

            if (!PerformanceTracker.Instance.IsTracking)
            {
                Debug.LogWarning(
                    "[DDA TEST] Tracking belum dimulai."
                );
                return;
            }

            RoundMetrics metrics =
                PerformanceTracker.Instance.EndRound(true);

            OnRoundFinished(metrics);
        }
    }
}