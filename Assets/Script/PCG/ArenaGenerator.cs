
using System.Collections.Generic;
using UnityEngine;

namespace RobotArena
{
    public class ArenaGenerator : MonoBehaviour
    {
        [Header("Cover Modules")]
        [SerializeField] private Transform coverModulesParent;

        [Header("Spawn Points")]
        [SerializeField] private Transform playerSpawnPoint;

        [Header("Enemy Modules")]
        [SerializeField] private Transform npcRoot;
        [SerializeField] private GameObject[] houndEnemies;

        [Header("Power Up Modules")]
        [SerializeField] private Transform powerUpSpawnerRoot;
        [SerializeField] private float respawnDelayEasy = 10f;
        [SerializeField] private float respawnDelayHard = 30f;

        [Header("Generation Settings")]
        [SerializeField] private int maxAttempts = 20;

        [Header("Fallback Cover Layout")]
        [SerializeField] private GameObject[] fallbackCovers;

        private List<GameObject> coverModules =
            new List<GameObject>();

        private List<GameObject> enemyModules =
            new List<GameObject>();

        private List<GameObject> powerUpModules =
            new List<GameObject>();

        // ========================================
        // COLLECT MODULES
        // ========================================

        private void CollectCoverModules()
        {
            coverModules.Clear();

            if (coverModulesParent == null)
            {
                Debug.LogError(
                    "[PCG] CoverModules Parent belum diisi!"
                );

                return;
            }

            foreach (Transform child in coverModulesParent)
            {
                coverModules.Add(child.gameObject);
            }
        }

        private void CollectEnemyModules()
        {
            enemyModules.Clear();

            if (npcRoot == null)
            {
                Debug.LogError(
                    "[PCG] NPC Root belum diisi!"
                );

                return;
            }

            foreach (Transform child in npcRoot)
            {
                enemyModules.Add(child.gameObject);
            }
        }

        private void CollectPowerUpModules()
        {
            powerUpModules.Clear();

            if (powerUpSpawnerRoot == null)
            {
                Debug.LogError(
                    "[PCG] Power Up Spawner Root belum diisi!"
                );

                return;
            }

            foreach (Transform child in powerUpSpawnerRoot)
            {
                if (child.GetComponent<PowerUpSpawner>() != null)
                {
                    powerUpModules.Add(child.gameObject);
                }
            }
        }

        // ========================================
        // MAIN GENERATION
        // ========================================

        public void Generate(DifficultySettings settings)
        {
            Debug.Log(
                "[PCG] Starting Generation" +
                "\nDifficulty: " +
                settings.difficulty.ToString("F2") +
                "\nLevel: " + settings.level
            );

            GenerateCovers(settings);
            GenerateEnemies(settings);
            GeneratePowerUps(settings);
        }

        // ========================================
        // PCG COVER
        // ========================================

        private void GenerateCovers(DifficultySettings settings)
        {
            CollectCoverModules();

            if (coverModules.Count < ArenaValidator.MinActiveCovers)
            {
                Debug.LogError(
                    "[PCG COVER] Modul cover tidak mencukupi."
                );

                return;
            }

            if (playerSpawnPoint == null)
            {
                Debug.LogError(
                    "[PCG COVER] PlayerSpawnPoint belum diisi!"
                );

                return;
            }

            int activeCount = Mathf.Clamp(
                settings.activeCoverCount,
                ArenaValidator.MinActiveCovers,
                coverModules.Count
            );

            List<GameObject> previousLayout =
                new List<GameObject>();

            foreach (GameObject cover in coverModules)
            {
                if (cover.activeSelf)
                    previousLayout.Add(cover);

                cover.SetActive(true);
            }

            Physics.SyncTransforms();

            string reason = "";

            for (int attempt = 1;
                attempt <= maxAttempts;
                attempt++)
            {
                ShuffleObjects(coverModules);

                List<GameObject> selectedCovers =
                    coverModules.GetRange(0, activeCount);

                bool isValid = ArenaValidator.ValidateCovers(
                    selectedCovers,
                    playerSpawnPoint.position,
                    out reason
                );

                if (isValid)
                {
                    ApplyLayout(selectedCovers);

                    Debug.Log(
                        "[PCG COVER] Generation SUCCESS" +
                        "\nDifficulty: " +
                        settings.difficulty.ToString("F2") +
                        "\nLevel: " + settings.level +
                        "\nCover aktif: " +
                        selectedCovers.Count +
                        "/" + coverModules.Count +
                        "\nPercobaan: " + attempt +
                        "\nValidation: " + reason
                    );

                    return;
                }

                Debug.Log(
                    "[PCG COVER] Attempt " + attempt +
                    " gagal: " + reason
                );
            }

            Debug.LogWarning(
                "[PCG COVER] Generation gagal. Mencoba fallback."
            );

            if (!ApplyFallback())
            {
                ApplyLayout(previousLayout);

                Debug.LogError(
                    "[PCG COVER] Fallback tidak valid. " +
                    "Layout sebelumnya dikembalikan."
                );
            }
        }

        private void ApplyLayout(
            List<GameObject> selectedCovers)
        {
            foreach (GameObject cover in coverModules)
            {
                cover.SetActive(
                    selectedCovers.Contains(cover)
                );
            }

            Physics.SyncTransforms();
        }

        private bool ApplyFallback()
        {
            List<GameObject> selectedCovers =
                new List<GameObject>();

            if (fallbackCovers == null)
                return false;

            foreach (GameObject cover in fallbackCovers)
            {
                if (cover != null &&
                    coverModules.Contains(cover) &&
                    !selectedCovers.Contains(cover))
                {
                    selectedCovers.Add(cover);
                }
            }

            string reason;

            if (ArenaValidator.ValidateCovers(
                selectedCovers,
                playerSpawnPoint.position,
                out reason))
            {
                ApplyLayout(selectedCovers);

                Debug.LogWarning(
                    "[PCG COVER] FALLBACK ACTIVE" +
                    "\nCover aktif: " +
                    selectedCovers.Count
                );

                return true;
            }

            Debug.LogError(
                "[PCG COVER] Fallback gagal: " + reason
            );

            return false;
        }

        // ========================================
        // PCG ENEMY
        // ========================================

        private void GenerateEnemies(
            DifficultySettings settings)
        {
            CollectEnemyModules();

            if (enemyModules.Count < 2)
            {
                Debug.LogError(
                    "[PCG ENEMY] Jumlah enemy tidak mencukupi."
                );

                return;
            }

            int activeCount = Mathf.Clamp(
                settings.activeRobotCount,
                2,
                enemyModules.Count
            );

            List<GameObject> selectedEnemies =
                new List<GameObject>();

            List<GameObject> validHounds =
                new List<GameObject>();

            if (houndEnemies != null)
            {
                foreach (GameObject hound in houndEnemies)
                {
                    if (hound != null &&
                        enemyModules.Contains(hound) &&
                        !validHounds.Contains(hound))
                    {
                        validHounds.Add(hound);
                    }
                }
            }

            // Constraint: minimal satu HOUND
            if (validHounds.Count == 0)
            {
                Debug.LogError(
                    "[PCG ENEMY] HOUND belum dikonfigurasi!"
                );

                return;
            }

            GameObject selectedHound = validHounds[
                Random.Range(0, validHounds.Count)
            ];

            selectedEnemies.Add(selectedHound);

            ShuffleObjects(enemyModules);

            foreach (GameObject enemy in enemyModules)
            {
                if (selectedEnemies.Count >= activeCount)
                    break;

                if (!selectedEnemies.Contains(enemy))
                {
                    selectedEnemies.Add(enemy);
                }
            }

            foreach (GameObject enemy in enemyModules)
            {
                enemy.SetActive(
                    selectedEnemies.Contains(enemy)
                );
            }

            List<string> activeEnemyNames =
                new List<string>();

            foreach (GameObject enemy in selectedEnemies)
            {
                activeEnemyNames.Add(enemy.name);
            }

            Debug.Log(
                "[PCG ENEMY] Generation SUCCESS" +
                "\nDifficulty: " +
                settings.difficulty.ToString("F2") +
                "\nLevel: " + settings.level +
                "\nEnemy aktif: " +
                selectedEnemies.Count +
                "/" + enemyModules.Count +
                "\nKomposisi: " +
                string.Join(", ", activeEnemyNames) +
                "\nValidation: Minimal 1 HOUND aktif."
            );
        }

        // ========================================
        // PCG POWER UP
        // ========================================

        private void GeneratePowerUps(
            DifficultySettings settings)
        {
            CollectPowerUpModules();

            if (powerUpModules.Count == 0)
            {
                Debug.LogError(
                    "[PCG POWER UP] Tidak ada spawner ditemukan."
                );

                return;
            }

            // Hitung jumlah spawner berdasarkan difficulty
            int activeCount =
                settings.ActivePowerUpSpawners(
                    powerUpModules.Count
                );

            // Interpolasi respawn delay
            float respawnDelay = Mathf.Lerp(
                respawnDelayEasy,
                respawnDelayHard,
                Mathf.Clamp01(settings.difficulty)
            );

            // Acak spawner yang akan digunakan
            ShuffleObjects(powerUpModules);

            List<GameObject> selectedSpawners =
                powerUpModules.GetRange(0, activeCount);

            // Terapkan hasil generation
            foreach (GameObject module in powerUpModules)
            {
                PowerUpSpawner spawner =
                    module.GetComponent<PowerUpSpawner>();

                bool shouldBeActive =
                    selectedSpawners.Contains(module);

                if (shouldBeActive)
                {
                    // Atur delay sebelum mengaktifkan spawner
                    spawner.SetRespawnDelay(respawnDelay);
                    module.SetActive(true);
                }
                else
                {
                    module.SetActive(false);
                }
            }

            List<string> activeSpawnerNames =
                new List<string>();

            foreach (GameObject module in selectedSpawners)
            {
                activeSpawnerNames.Add(module.name);
            }

            Debug.Log(
                "[PCG POWER UP] Generation SUCCESS" +
                "\nDifficulty: " +
                settings.difficulty.ToString("F2") +
                "\nLevel: " + settings.level +
                "\nSpawner aktif: " +
                selectedSpawners.Count +
                "/" + powerUpModules.Count +
                "\nRespawn delay: " +
                respawnDelay.ToString("F1") + " detik" +
                "\nSpawner: " +
                string.Join(", ", activeSpawnerNames) +
                "\nValidation: Minimal 1 spawner aktif."
            );
        }

        // ========================================
        // RANDOM SHUFFLE
        // ========================================

        private void ShuffleObjects(List<GameObject> objects)
        {
            for (int i = objects.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);

                GameObject temp = objects[i];
                objects[i] = objects[j];
                objects[j] = temp;
            }
        }

        // ========================================
        // TESTING
        // ========================================

        private void TestGenerate(float difficulty)
        {
            DifficultyTuning tuning = new DifficultyTuning
            {
                coverEasy = 6,
                coverHard = 4,

                robotsEasy = 2,
                robotsHard = 4,

                powerUpFractionEasy = 1f,
                powerUpFractionHard = 0.5f
            };

            DifficultySettings settings =
                DifficultySettings.Create(difficulty, tuning);

            Generate(settings);
        }

        [ContextMenu("TEST - Generate Easy")]
        private void TestEasy()
        {
            TestGenerate(0f);
        }

        [ContextMenu("TEST - Generate Normal")]
        private void TestNormal()
        {
            TestGenerate(0.5f);
        }

        [ContextMenu("TEST - Generate Hard")]
        private void TestHard()
        {
            TestGenerate(1f);
        }

        [ContextMenu("TEST - Generate from DDA")]
        private void TestFromDDA()
        {
            if (DDAManager.Instance == null)
            {
                Debug.LogWarning(
                    "[PCG] DDAManager tidak ditemukan!"
                );

                return;
            }

            Generate(
                DDAManager.Instance.CurrentSettings
            );
        }
    }
}