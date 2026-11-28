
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

        [Header("Generation Settings")]
        [SerializeField] private int maxAttempts = 20;

        [Header("Fallback Cover Layout")]
        [SerializeField] private GameObject[] fallbackCovers;

        private List<GameObject> coverModules =
            new List<GameObject>();

        private void CollectCoverModules()
        {
            coverModules.Clear();

            if (coverModulesParent == null)
            {
                Debug.LogError("[PCG] CoverModules Parent belum diisi!");
                return;
            }

            foreach (Transform child in coverModulesParent)
            {
                coverModules.Add(child.gameObject);
            }
        }

        public void Generate(DifficultySettings settings)
        {
            CollectCoverModules();

            if (coverModules.Count < 4)
            {
                Debug.LogError("[PCG] Modul cover tidak mencukupi.");
                return;
            }

            if (playerSpawnPoint == null)
            {
                Debug.LogError("[PCG] PlayerSpawnPoint belum diisi!");
                return;
            }

            int activeCount = Mathf.Clamp(
                settings.activeCoverCount,
                ArenaValidator.MinActiveCovers,
                coverModules.Count
            );

            // Simpan layout sebelumnya
            List<GameObject> previousLayout =
                new List<GameObject>();

            foreach (GameObject cover in coverModules)
            {
                if (cover.activeSelf)
                    previousLayout.Add(cover);

                // Collider perlu aktif saat validasi
                cover.SetActive(true);
            }

            Physics.SyncTransforms();

            string reason = "";

            // Constrained Random Generation
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                ShuffleCovers();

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
                        "[PCG] Generation SUCCESS" +
                        "\nDifficulty: " +
                        settings.difficulty.ToString("F2") +
                        "\nLevel: " + settings.level +
                        "\nCover aktif: " + selectedCovers.Count +
                        "/" + coverModules.Count +
                        "\nPercobaan: " + attempt +
                        "\nValidation: " + reason
                    );

                    return;
                }

                Debug.Log(
                    "[PCG] Attempt " + attempt +
                    " gagal: " + reason
                );
            }

            // Fallback jika semua percobaan gagal
            Debug.LogWarning(
                "[PCG] Generation gagal. Mencoba fallback."
            );

            if (!ApplyFallback())
            {
                ApplyLayout(previousLayout);

                Debug.LogError(
                    "[PCG] Fallback tidak valid. " +
                    "Layout sebelumnya dikembalikan."
                );
            }
        }

        private void ShuffleCovers()
        {
            for (int i = coverModules.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);

                GameObject temp = coverModules[i];
                coverModules[i] = coverModules[j];
                coverModules[j] = temp;
            }
        }

        private void ApplyLayout(List<GameObject> selectedCovers)
        {
            foreach (GameObject cover in coverModules)
            {
                cover.SetActive(selectedCovers.Contains(cover));
            }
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
                    "[PCG] FALLBACK ACTIVE" +
                    "\nCover aktif: " + selectedCovers.Count
                );

                return true;
            }

            Debug.LogError("[PCG] Fallback gagal: " + reason);
            return false;
        }

        // ==========================
        // TESTING
        // ==========================

        private void TestGenerate(float difficulty)
        {
            DifficultyTuning tuning = new DifficultyTuning
            {
                coverEasy = 6,
                coverHard = 4
            };

            Generate(DifficultySettings.Create(difficulty, tuning));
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
                Debug.LogWarning("[PCG] DDAManager tidak ditemukan!");
                return;
            }

            Generate(DDAManager.Instance.CurrentSettings);
        }
    }
}