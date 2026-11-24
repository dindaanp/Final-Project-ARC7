using UnityEngine;

namespace RobotArena
{
    // Hasil pengukuran satu ronde. Dibaca oleh DDAManager untuk menghitung Performance Score.
    [System.Serializable]
    public struct RoundMetrics
    {
        public int roundNumber;
        public bool won;
        public float hpRemaining;   // 0-1 (sisa HP dibagi HP maksimum)
        public float damageTaken;   // total penurunan HP selama ronde
        public float maxHP;
        public float duration;      // detik
        public int shotsFired;
        public int shotsHit;

        public float Accuracy
        {
            get { return shotsFired > 0 ? (float)shotsHit / shotsFired : 0f; }
        }

        public override string ToString()
        {
            return "Ronde " + roundNumber +
                   " | menang=" + won +
                   " | HP sisa=" + Mathf.RoundToInt(hpRemaining * 100f) + "%" +
                   " | damage diterima=" + damageTaken.ToString("F0") +
                   " | waktu=" + duration.ToString("F1") + "s" +
                   " | accuracy=" + Mathf.RoundToInt(Accuracy * 100f) + "% (" + shotsHit + "/" + shotsFired + ")";
        }
    }

    // Pasang SATU kali di GameObject kosong "PerformanceTracker".
    // Alur: StartRound(n) di awal ronde -> EndRound(menang?) di akhir ronde -> kirim hasilnya ke DDAManager.
    public class PerformanceTracker : MonoBehaviour
    {
        public static PerformanceTracker Instance { get; private set; }

        [Tooltip("Boleh dikosongkan: dicari otomatis (HealthSystem ber-Team Player).")]
        [SerializeField] private HealthSystem player;

        public bool IsTracking { get; private set; }
        public int RoundNumber { get; private set; }

        private float startTime;
        private float damageTaken;
        private int shotsFired;
        private int shotsHit;
        private int lastHP;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unsubscribe();
        }

        public void StartRound(int roundNumber)
        {
            FindPlayerIfNeeded();
            if (player == null)
            {
                Debug.LogWarning("PerformanceTracker: tidak ada HealthSystem ber-Team Player di scene.", this);
                return;
            }

            Unsubscribe();

            RoundNumber = roundNumber;
            startTime = Time.time;
            damageTaken = 0f;
            shotsFired = 0;
            shotsHit = 0;
            lastHP = player.CurrentHP;

            player.OnHealthChanged += HandleHealthChanged;
            IsTracking = true;
        }

        public RoundMetrics EndRound(bool won)
        {
            RoundMetrics result = Snapshot(won);
            IsTracking = false;
            Unsubscribe();
            return result;
        }

        // Dipakai juga oleh panel FORGE untuk menampilkan angka yang sedang berjalan.
        public RoundMetrics Snapshot(bool won = false)
        {
            RoundMetrics m = new RoundMetrics();
            m.roundNumber = RoundNumber;
            m.won = won;
            m.damageTaken = damageTaken;
            m.duration = Time.time - startTime;
            m.shotsFired = shotsFired;
            m.shotsHit = shotsHit;

            if (player != null)
            {
                m.maxHP = player.MaxHP;
                m.hpRemaining = player.IsDead ? 0f : player.HPPercent;
            }
            return m;
        }

        // Dipanggil dari PlayerShooting (satu kali per peluru yang dilepas).
        public static void RecordShot()
        {
            if (Instance != null && Instance.IsTracking) Instance.shotsFired++;
        }

        // Dipanggil dari Projectile saat peluru Player melukai musuh.
        public static void RecordHit()
        {
            if (Instance != null && Instance.IsTracking) Instance.shotsHit++;
        }

        private void HandleHealthChanged(int current, int max)
        {
            if (!IsTracking) return;

            // Hanya penurunan HP yang dihitung sebagai damage (Heal tidak mengurangi).
            if (current < lastHP) damageTaken += lastHP - current;
            lastHP = current;
        }

        private void Unsubscribe()
        {
            if (player != null) player.OnHealthChanged -= HandleHealthChanged;
        }

        private void FindPlayerIfNeeded()
        {
            if (player != null) return;

            foreach (HealthSystem hs in FindObjectsByType<HealthSystem>(FindObjectsInactive.Exclude))
            {
                if (hs.Team == Team.Player)
                {
                    player = hs;
                    return;
                }
            }
        }

        // ---- Alat uji: klik titik tiga (⋮) di komponen ini saat Play ----
        [ContextMenu("TEST - Mulai Ronde 1")]
        private void TestStart()
        {
            StartRound(1);
            Debug.Log("PerformanceTracker: ronde 1 dimulai.", this);
        }

        [ContextMenu("TEST - Selesai (menang) dan cetak hasil")]
        private void TestEnd()
        {
            Debug.Log("PerformanceTracker: " + EndRound(true), this);
        }

        [ContextMenu("TEST - Cetak angka sekarang")]
        private void TestPrint()
        {
            Debug.Log("PerformanceTracker (sementara): " + Snapshot(), this);
        }
    }
}