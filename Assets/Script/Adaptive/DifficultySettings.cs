using UnityEngine;

namespace RobotArena
{
    public enum DifficultyLevel
    {
        Easy,
        Normal,
        Hard
    }

    // Rentang nilai "mudah" dan "sulit" untuk 7 parameter. Disetel di Inspector DDAManager (hasil playtest).
    [System.Serializable]
    public class DifficultyTuning
    {
        [Header("PCG (dibaca ArenaGenerator)")]
        public int coverEasy = 10;
        public int coverHard = 5;
        public int robotsEasy = 2;
        public int robotsHard = 4;
        [Range(0f, 1f)] public float powerUpFractionEasy = 1f;
        [Range(0f, 1f)] public float powerUpFractionHard = 0.5f;

        [Header("Game AI (dibaca DifficultyModifiers)")]
        public float detectionEasy = 10f;
        public float detectionHard = 18f;
        public float cooldownMultiplierEasy = 1.8f;
        public float cooldownMultiplierHard = 0.7f;
        public float attackWeightEasy = 0.7f;
        public float attackWeightHard = 1.4f;
        public float coverWeightEasy = 1.4f;
        public float coverWeightHard = 0.8f;

        [Header("Batas level tampilan")]
        public float easyBelow = 0.35f;
        public float hardAbove = 0.65f;
    }

    // KONTRAK BERSAMA. Hasil keputusan DDA untuk satu ronde.
    // Winda membaca bagian PCG, Dinda membaca bagian AI. Hanya Salma yang mengubah file ini.
    [System.Serializable]
    public struct DifficultySettings
    {
        public float difficulty;          // 0 (mudah) sampai 1 (sulit)
        public DifficultyLevel level;

        // ---- PCG (untuk ArenaGenerator) ----
        public int activeCoverCount;                  // jumlah modul cover yang diaktifkan
        public int activeRobotCount;                  // jumlah robot aktif (2-4, minimal 1 HOUND)
        public float activePowerUpSpawnerFraction;    // 1 = semua spawner aktif, 0.5 = setengah

        // ---- Game AI (untuk DifficultyModifiers) ----
        public float detectionRadius;                 // meter
        public float attackCooldownMultiplier;        // pengali cooldown serangan
        public float attackWeightMultiplier;          // pengali bobot Utility "menyerang" dari bobot dasar role
        public float coverWeightMultiplier;           // pengali bobot Utility "berlindung" dari bobot dasar role

        // Membuat settings dari satu angka difficulty. Dipakai DDAManager dan juga bisa dipakai
        // Winda/Dinda untuk menguji tanpa DDAManager, misalnya: DifficultySettings.Create(0.8f)
        public static DifficultySettings Create(float difficulty, DifficultyTuning tuning = null)
        {
            if (tuning == null) tuning = new DifficultyTuning();

            float t = Mathf.Clamp01(difficulty);
            DifficultySettings s = new DifficultySettings();

            s.difficulty = t;
            s.level = t < tuning.easyBelow ? DifficultyLevel.Easy
                    : t > tuning.hardAbove ? DifficultyLevel.Hard
                    : DifficultyLevel.Normal;

            s.activeCoverCount = Mathf.RoundToInt(Mathf.Lerp(tuning.coverEasy, tuning.coverHard, t));
            s.activeRobotCount = Mathf.RoundToInt(Mathf.Lerp(tuning.robotsEasy, tuning.robotsHard, t));
            s.activePowerUpSpawnerFraction = Mathf.Lerp(tuning.powerUpFractionEasy, tuning.powerUpFractionHard, t);

            s.detectionRadius = Mathf.Lerp(tuning.detectionEasy, tuning.detectionHard, t);
            s.attackCooldownMultiplier = Mathf.Lerp(tuning.cooldownMultiplierEasy, tuning.cooldownMultiplierHard, t);
            s.attackWeightMultiplier = Mathf.Lerp(tuning.attackWeightEasy, tuning.attackWeightHard, t);
            s.coverWeightMultiplier = Mathf.Lerp(tuning.coverWeightEasy, tuning.coverWeightHard, t);

            return s;
        }

        // Berapa spawner power-up yang aktif dari 'total' spawner (minimal 1).
        public int ActivePowerUpSpawners(int total)
        {
            return Mathf.Clamp(Mathf.RoundToInt(total * activePowerUpSpawnerFraction), 1, Mathf.Max(1, total));
        }

        public override string ToString()
        {
            return "Difficulty " + difficulty.ToString("F2") + " (" + level + ")\n" +
                   "  PCG : cover=" + activeCoverCount +
                   " | robot=" + activeRobotCount +
                   " | spawner power-up=" + Mathf.RoundToInt(activePowerUpSpawnerFraction * 100f) + "%\n" +
                   "  AI  : deteksi=" + detectionRadius.ToString("F1") + "m" +
                   " | cooldown x" + attackCooldownMultiplier.ToString("F2") +
                   " | bobot serang x" + attackWeightMultiplier.ToString("F2") +
                   " | bobot cover x" + coverWeightMultiplier.ToString("F2");
        }
    }
}