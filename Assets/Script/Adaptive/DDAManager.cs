using System;
using UnityEngine;

namespace RobotArena
{
    // Rincian score, dipakai panel FORGE. Semua angka 0-1 (1 = bermain bagus).
    [Serializable]
    public struct ScoreBreakdown
    {
        public float hp;
        public float damage;
        public float time;
        public float accuracy;
        public float failure;
        public float score;
        public bool capped;    // true kalau score dibatasi karena ronde kalah
    }

    // Pasang SATU kali di GameObject kosong "DDAManager".
    // Alur: RoundManager memanggil OnRoundFinished(hasilRonde) -> dapat DifficultySettings untuk ronde berikutnya.
    public class DDAManager : MonoBehaviour
    {
        public static DDAManager Instance { get; private set; }

        [Header("Bobot metrik (idealnya berjumlah 1)")]
        [SerializeField] private float hpWeight = 0.30f;
        [SerializeField] private float damageWeight = 0.20f;
        [SerializeField] private float timeWeight = 0.20f;
        [SerializeField] private float accuracyWeight = 0.15f;
        [SerializeField] private float failureWeight = 0.15f;

        [Header("Normalisasi")]
        [Tooltip("Waktu penyelesaian terbaik (detik). Secepat ini atau lebih = nilai 1.")]
        [SerializeField] private float bestTimeSeconds = 30f;
        [Tooltip("Rentang waktu dari nilai 1 sampai nilai 0 (detik).")]
        [SerializeField] private float timeSpanSeconds = 90f;
        [SerializeField] private int maxFailuresCounted = 3;

        [Header("Adaptasi")]
        [SerializeField, Range(0f, 1f)] private float startDifficulty = 0.5f;
        [Tooltip("Pengali perubahan per ronde. Kecil = bertahap.")]
        [SerializeField] private float changeRate = 0.6f;
        [Tooltip("Batas maksimum score kalau ronde kalah.")]
        [SerializeField, Range(0f, 1f)] private float lostRoundScoreCap = 0.3f;

        [Header("Rentang 7 parameter (nilai mudah dan sulit)")]
        [SerializeField] private DifficultyTuning tuning = new DifficultyTuning();

        [Header("Opsi")]
        [Tooltip("Centang kalau scene dimuat ulang saat Retry, supaya difficulty tidak hilang.")]
        [SerializeField] private bool persistAcrossScenes = false;

        public float CurrentDifficulty { get; private set; }
        public DifficultySettings CurrentSettings { get; private set; }
        public ScoreBreakdown LastBreakdown { get; private set; }
        public RoundMetrics LastMetrics { get; private set; }
        public int FailuresThisRound { get; private set; }
        public DifficultyTuning Tuning { get { return tuning; } }

        // Dipanggil setiap kali difficulty berubah (untuk panel FORGE dan log).
        public event Action<DifficultySettings> OnDifficultyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (persistAcrossScenes) DontDestroyOnLoad(gameObject);

            ResetAll();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // Dipanggil saat permainan baru dimulai dari ronde 1.
        public void ResetAll()
        {
            CurrentDifficulty = startDifficulty;
            FailuresThisRound = 0;
            LastBreakdown = new ScoreBreakdown();
            LastMetrics = new RoundMetrics();
            CurrentSettings = DifficultySettings.Create(CurrentDifficulty, tuning);
        }

        // Dipanggil RoundManager di akhir tiap ronde (menang maupun kalah).
        // Mengembalikan settings untuk ronde berikutnya (atau retry ronde yang sama).
        public DifficultySettings OnRoundFinished(RoundMetrics metrics)
        {
            if (!metrics.won) FailuresThisRound++;

            DifficultySettings settings = Evaluate(metrics, FailuresThisRound);

            // Ronde dimenangkan: hitungan kegagalan untuk ronde berikutnya mulai dari nol.
            if (metrics.won) FailuresThisRound = 0;

            return settings;
        }

        public DifficultySettings Evaluate(RoundMetrics m, int failures)
        {
            LastMetrics = m;

            // 1) Normalisasi tiap metrik ke 0-1 (1 = bagus)
            float maxHP = m.maxHP > 0f ? m.maxHP : 100f;

            ScoreBreakdown b = new ScoreBreakdown();
            b.hp = Mathf.Clamp01(m.hpRemaining);
            b.damage = Mathf.Clamp01(1f - m.damageTaken / (2f * maxHP));
            b.time = Mathf.Clamp01(1f - (m.duration - bestTimeSeconds) / Mathf.Max(1f, timeSpanSeconds));
            b.accuracy = Mathf.Clamp01(m.Accuracy);

            int cap = Mathf.Max(1, maxFailuresCounted);
            b.failure = 1f - Mathf.Min(failures, cap) / (float)cap;

            // 2) Jumlah berbobot
            float totalWeight = hpWeight + damageWeight + timeWeight + accuracyWeight + failureWeight;
            if (totalWeight <= 0f) totalWeight = 1f;

            float score = (b.hp * hpWeight +
                           b.damage * damageWeight +
                           b.time * timeWeight +
                           b.accuracy * accuracyWeight +
                           b.failure * failureWeight) / totalWeight;

            // 3) Ronde kalah: score dibatasi
            if (!m.won && score > lostRoundScoreCap)
            {
                score = lostRoundScoreCap;
                b.capped = true;
            }
            b.score = score;
            LastBreakdown = b;

            // 4) Difficulty baru = lama + (target - 0,5) x pengali, dibatasi 0-1
            float target = score;
            CurrentDifficulty = Mathf.Clamp01(CurrentDifficulty + (target - 0.5f) * changeRate);

            // 5) Ubah 7 parameter
            CurrentSettings = DifficultySettings.Create(CurrentDifficulty, tuning);

            if (OnDifficultyChanged != null) OnDifficultyChanged(CurrentSettings);
            return CurrentSettings;
        }

        // ---------------- Alat uji: klik titik tiga (⋮) di komponen ini saat Play ----------------

        [ContextMenu("TEST - Reset ke difficulty awal")]
        private void TestReset()
        {
            ResetAll();
            Debug.Log("DDAManager direset.\n" + CurrentSettings, this);
        }

        [ContextMenu("TEST - Simulasi performa BAGUS (menang)")]
        private void TestGood()
        {
            RoundMetrics m = new RoundMetrics();
            m.roundNumber = 1;
            m.won = true;
            m.hpRemaining = 0.9f;
            m.damageTaken = 20f;
            m.maxHP = 150f;
            m.duration = 40f;
            m.shotsFired = 100;
            m.shotsHit = 70;
            PrintResult(m);
        }

        [ContextMenu("TEST - Simulasi performa BURUK (kalah)")]
        private void TestBad()
        {
            RoundMetrics m = new RoundMetrics();
            m.roundNumber = 1;
            m.won = false;
            m.hpRemaining = 0f;
            m.damageTaken = 300f;
            m.maxHP = 150f;
            m.duration = 150f;
            m.shotsFired = 100;
            m.shotsHit = 20;
            PrintResult(m);
        }

        private void PrintResult(RoundMetrics m)
        {
            DifficultySettings s = OnRoundFinished(m);
            ScoreBreakdown b = LastBreakdown;

            Debug.Log("DDAManager\n" + m + "\n" +
                      "Normalisasi: HP=" + b.hp.ToString("F2") +
                      " damage=" + b.damage.ToString("F2") +
                      " waktu=" + b.time.ToString("F2") +
                      " accuracy=" + b.accuracy.ToString("F2") +
                      " gagal=" + b.failure.ToString("F2") + "\n" +
                      "Performance Score = " + b.score.ToString("F3") + (b.capped ? " (dibatasi, ronde kalah)" : "") + "\n" +
                      s, this);
        }
    }
}