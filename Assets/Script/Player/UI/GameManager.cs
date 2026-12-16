
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using RobotArena.Enemy;
using RobotArena.ML;

namespace RobotArena
{
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private HealthSystem player;

        [Header("Musuh")]
        [SerializeField] private bool autoFindEnemies = true;

        [SerializeField]
        private List<HealthSystem> enemies =
            new List<HealthSystem>();

        [Header("Round Settings")]
        [SerializeField] private int totalRounds = 3;

        [Header("UI")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;

        [Header("Round Debug")]
        [SerializeField] private int currentRound = 1;
        [SerializeField] private int aliveEnemies;
        [SerializeField] private float roundDifficulty;
        [SerializeField] private float nextDifficulty;
        [SerializeField] private float performanceScore;

        public bool IsGameOver { get; private set; }

        public int CurrentRound => currentRound;

        public int TotalRounds => totalRounds;

        public int AliveEnemies => aliveEnemies;

        public bool IsFinalRound =>
            currentRound >= totalRounds;

        public bool LastRoundWon { get; private set; }

        public float RoundDifficulty => roundDifficulty;

        public float NextDifficulty => nextDifficulty;

        public float PerformanceScore => performanceScore;

        public RoundMetrics LastMetrics { get; private set; }

        private bool isLoading;

        // ========================================
        // SESSION STATE
        // Bertahan ketika scene dimuat ulang.
        // ========================================

        private static int savedRound = 1;
        private static float savedDifficulty = 0.5f;
        private static int savedFailures = 0;
        private static bool hasSavedSession = false;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionState()
        {
            savedRound = 1;
            savedDifficulty = 0.5f;
            savedFailures = 0;
            hasSavedSession = false;
        }

        // ========================================
        // START ROUND
        // ========================================

        private IEnumerator Start()
        {
            Time.timeScale = 1f;

            IsGameOver = false;
            LastRoundWon = false;
            isLoading = false;

            currentRound = savedRound;

            if (winPanel != null)
                winPanel.SetActive(false);

            if (losePanel != null)
                losePanel.SetActive(false);

            // 1. Siapkan difficulty dan generate arena
            if (DDAManager.Instance == null)
            {
                Debug.LogError(
                    "[GAME] DDAManager tidak ditemukan!"
                );

                yield break;
            }

            if (hasSavedSession)
            {
                DDAManager.Instance.RestoreRoundState(
                    savedDifficulty,
                    savedFailures
                );
            }
            else
            {
                DDAManager.Instance.ResetAll();
            }

            roundDifficulty =
                DDAManager.Instance.CurrentDifficulty;

            nextDifficulty = roundDifficulty;

            // PCG mengatur cover, enemy, dan power-up
            DDAManager.Instance.ApplyCurrentDifficulty();

            // 2. Cari enemy SETELAH PCG selesai
            RegisterEnemies();

            if (player != null)
            {
                player.OnDeath += HandlePlayerDeath;
            }
            else
            {
                Debug.LogError(
                    "[GAME] Player belum diisi!"
                );

                yield break;
            }

            // Tunggu komponen scene selesai inisialisasi
            yield return null;

            if (IsGameOver)
                yield break;

            // GENETIC ALGORITHM: bagikan DNA ke robot aktif (sesudah PCG)
            GeneticAlgorithm.BeginRound(
                FindObjectsByType<RobotFSM>(FindObjectsInactive.Exclude)
            );

            // Terapkan kembali AI setelah inisialisasi NPC
            // (DDA + DNA dari GA digabung di RobotFSM.ApplyDifficulty)
            DDAManager.Instance.ApplyDifficultyToAllNPCs();

            // 3. Mulai merekam performa player
            if (PerformanceTracker.Instance != null)
            {
                PerformanceTracker.Instance.StartRound(
                    currentRound
                );
            }
            else
            {
                Debug.LogError(
                    "[GAME] PerformanceTracker tidak ditemukan!"
                );
            }

            Debug.Log(
                "[GAME] ROUND START" +
                "\nRound: " + currentRound +
                "/" + totalRounds +
                "\nDifficulty: " +
                roundDifficulty.ToString("F2") +
                "\nLevel: " +
                DDAManager.Instance.currentLevel +
                "\nEnemy aktif: " + aliveEnemies
            );
        }

        // ========================================
        // ENEMY REGISTRATION
        // ========================================

        private void RegisterEnemies()
        {
            foreach (HealthSystem e in enemies)
            {
                if (e != null)
                    e.OnDeath -= HandleEnemyDeath;
            }

            if (autoFindEnemies)
            {
                enemies.Clear();

                HealthSystem[] all =
                    FindObjectsByType<HealthSystem>(
                        FindObjectsInactive.Exclude
                    );

                foreach (HealthSystem h in all)
                {
                    if (h.Team == Team.Enemy)
                    {
                        enemies.Add(h);
                    }
                }
            }

            aliveEnemies = 0;

            HashSet<HealthSystem> registered =
                new HashSet<HealthSystem>();

            foreach (HealthSystem e in enemies)
            {
                if (e == null ||
                    !e.gameObject.activeInHierarchy ||
                    e.IsDead ||
                    !registered.Add(e))
                {
                    continue;
                }

                aliveEnemies++;

                e.OnDeath += HandleEnemyDeath;
            }

            Debug.Log(
                "[GAME] Enemy terdaftar: " +
                aliveEnemies
            );

            if (aliveEnemies == 0)
            {
                Debug.LogError(
                    "[GAME] Tidak ada enemy aktif."
                );
            }
        }

        // ========================================
        // WIN / LOSE DETECTION
        // ========================================

        private void HandleEnemyDeath()
        {
            if (IsGameOver)
                return;

            aliveEnemies =
                Mathf.Max(0, aliveEnemies - 1);

            Debug.Log(
                "[GAME] Enemy tersisa: " +
                aliveEnemies
            );

            if (aliveEnemies <= 0)
            {
                EndGame(true);
            }
        }

        private void HandlePlayerDeath()
        {
            if (IsGameOver)
                return;

            EndGame(false);
        }

        // ========================================
        // END ROUND + DDA EVALUATION
        // ========================================

        private void EndGame(bool win)
        {
            if (IsGameOver)
                return;

            IsGameOver = true;
            LastRoundWon = win;

            // GENETIC ALGORITHM: hitung fitness tiap robot lalu evolusi
            // untuk menghasilkan populasi ronde berikutnya.
            GeneticAlgorithm.EndRound(
                win,
                player != null ? player.MaxHP : 100f
            );

            // Ambil performa aktual player
            if (PerformanceTracker.Instance != null &&
                PerformanceTracker.Instance.IsTracking &&
                DDAManager.Instance != null)
            {
                LastMetrics =
                    PerformanceTracker.Instance.EndRound(win);

                // Hitung difficulty untuk ronde berikutnya
                DifficultySettings settings =
                    DDAManager.Instance.OnRoundFinished(
                        LastMetrics
                    );

                nextDifficulty = settings.difficulty;

                performanceScore =
                    DDAManager.Instance.LastPerformanceScore;

                Debug.Log(
                    "[GAME] ROUND RESULT" +
                    "\n" + LastMetrics +
                    "\nPerformance Score: " +
                    performanceScore.ToString("F3") +
                    "\nPrevious Difficulty: " +
                    roundDifficulty.ToString("F3") +
                    "\nNext Difficulty: " +
                    nextDifficulty.ToString("F3") +
                    "\nNext Level: " + settings.level
                );
            }
            else
            {
                Debug.LogWarning(
                    "[GAME] Evaluasi performa tidak tersedia."
                );
            }

            // Tampilkan UI hasil ronde
            if (win)
            {
                if (winPanel != null)
                    winPanel.SetActive(true);

                if (IsFinalRound)
                {
                    Debug.Log(
                        "[GAME] SIMULATION PASSED!"
                    );
                }
                else
                {
                    Debug.Log(
                        "[GAME] ROUND CLEARED! " +
                        "Next Round: " + (currentRound + 1)
                    );
                }
            }
            else
            {
                if (losePanel != null)
                    losePanel.SetActive(true);

                Debug.Log(
                    "[GAME] SYSTEM FAILURE. " +
                    "Retry Round " + currentRound
                );
            }

            // Bekukan gameplay setelah evaluasi selesai
            Time.timeScale = 0f;
        }

        // ========================================
        // NEXT ROUND
        // ========================================

        public void NextRound()
        {
            if (!IsGameOver ||
                !LastRoundWon ||
                IsFinalRound ||
                isLoading)
            {
                return;
            }

            SaveSession(currentRound + 1);

            ReloadScene();
        }

        // ========================================
        // RETRY CURRENT ROUND
        // ========================================

        public void RetryRound()
        {
            if (!IsGameOver ||
                LastRoundWon ||
                isLoading)
            {
                return;
            }

            SaveSession(currentRound);

            ReloadScene();
        }

        // ========================================
        // START NEW GAME
        // ========================================

        public void RestartGame()
        {
            if (isLoading)
                return;

            ResetSessionState();
            GeneticAlgorithm.Reset();

            ReloadScene();
        }

        // Kompatibilitas tombol Restart lama
        public void Restart()
        {
            if (isLoading)
                return;

            if (!IsGameOver)
            {
                RestartGame();
                return;
            }

            if (LastRoundWon)
            {
                if (IsFinalRound)
                    RestartGame();
                else
                    NextRound();
            }
            else
            {
                RetryRound();
            }
        }

        // ========================================
        // SAVE SESSION
        // ========================================

        private void SaveSession(int round)
        {
            savedRound = round;

            if (DDAManager.Instance != null)
            {
                savedDifficulty =
                    DDAManager.Instance.CurrentDifficulty;

                savedFailures =
                    DDAManager.Instance.FailuresThisRound;
            }
            else
            {
                savedDifficulty = nextDifficulty;
            }

            hasSavedSession = true;

            Debug.Log(
                "[GAME] Session Saved" +
                "\nRound: " + savedRound +
                "\nDifficulty: " +
                savedDifficulty.ToString("F3") +
                "\nFailures: " + savedFailures
            );
        }

        // ========================================
        // SCENE RELOAD
        // ========================================

        private void ReloadScene()
        {
            int sceneIndex =
                SceneManager.GetActiveScene().buildIndex;

            if (sceneIndex < 0)
            {
                Debug.LogError(
                    "[GAME] Scene belum masuk Scene List."
                );

                return;
            }

            isLoading = true;

            Time.timeScale = 1f;

            SceneManager.LoadScene(sceneIndex);
        }

        // ========================================
        // CLEANUP
        // ========================================

        private void OnDestroy()
        {
            if (player != null)
            {
                player.OnDeath -= HandlePlayerDeath;
            }

            foreach (HealthSystem e in enemies)
            {
                if (e != null)
                    e.OnDeath -= HandleEnemyDeath;
            }
        }

        // ========================================
        // DEBUG TESTING
        // ========================================

        [ContextMenu("TEST - Print Round Status")]
        private void TestPrintStatus()
        {
            Debug.Log(
                "[GAME TEST]" +
                "\nRound: " + currentRound +
                "/" + totalRounds +
                "\nEnemy tersisa: " + aliveEnemies +
                "\nDifficulty: " +
                roundDifficulty.ToString("F3") +
                "\nNext Difficulty: " +
                nextDifficulty.ToString("F3") +
                "\nGame Over: " + IsGameOver
            );
        }

        [ContextMenu("TEST - Continue After Round")]
        private void TestContinue()
        {
            if (Application.isPlaying && IsGameOver)
                Restart();
        }
    }
}