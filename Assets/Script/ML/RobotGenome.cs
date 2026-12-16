using System;
using UnityEngine;

namespace RobotArena.ML
{
    // "DNA" satu robot untuk Genetic Algorithm.
    // Setiap gen bernilai 0..1, lalu diubah menjadi pengali (multiplier)
    // untuk parameter AI di RobotFSM. DDA tetap berjalan; gen dikalikan DI ATAS nilai DDA.
    //
    //  Gen 0  Agresif : bobot aksi Attack naik, bobot Cover turun sedikit.
    //  Gen 1  Tembak  : cooldown senjata lebih pendek, TAPI damage per peluru sedikit turun (trade-off).
    //  Gen 2  Takut   : robot lebih cepat kabur (retreat) dan lebih suka cover.
    //  Gen 3  Jarak   : jarak tempur ideal (dekat <-> jauh).
    //  Gen 4  Gesit   : kecepatan jalan naik, TAPI Max HP sedikit turun (trade-off).
    //
    // Trade-off sengaja dibuat supaya GA tidak sekadar menaikkan semua gen ke 1.
    [Serializable]
    public class RobotGenome
    {
        public const int GeneCount = 5;

        public static readonly string[] GeneNames =
            { "Agresif", "Tembak", "Takut", "Jarak", "Gesit" };

        public static readonly string[] GeneShort =
            { "A", "T", "K", "J", "G" };

        public float[] genes = new float[GeneCount];

        [Header("Silsilah")]
        public string role = "-";        // populasi/tipe robot (Attacker, Sniper, ...)
        public int id;
        public int generationBorn;
        public string origin = "Acak";   // Acak / Elit / Anak
        public int parentA = -1;
        public int parentB = -1;

        [Header("Hasil evaluasi")]
        public float fitness;            // rata-rata fitness dari semua ronde DNA ini diuji
        public float lastFitness;        // fitness ronde terakhir saja
        public int evalCount;            // berapa kali DNA ini sudah diuji
        public bool evaluated;           // sudah diuji di ronde ini?

        // ---- Statistik selama satu ronde (diisi saat bermain) ----
        [NonSerialized] public string robotName = "-";
        [NonSerialized] public float spawnTime;
        [NonSerialized] public float deathTime = -1f;
        [NonSerialized] public float damageDealt;
        [NonSerialized] public bool killedPlayer;
        [NonSerialized] public float survivalTime;

        public bool IsDead => deathTime >= 0f;

        // ========================================
        // GEN -> PARAMETER AI
        // ========================================

        public float Aggression => genes[0];
        public float FireRate   => genes[1];
        public float Fear       => genes[2];
        public float Range      => genes[3];
        public float Agility    => genes[4];

        public float AttackWeightMul => Mathf.Lerp(0.6f, 1.6f, Aggression);
        public float CoverWeightMul  => Mathf.Lerp(0.5f, 1.6f, Fear) * Mathf.Lerp(1.1f, 0.8f, Aggression);
        public float RetreatMul      => Mathf.Lerp(0.3f, 1.8f, Fear);
        public float CooldownMul     => Mathf.Lerp(1.5f, 0.6f, FireRate);
        public float DamageMul       => Mathf.Lerp(1.2f, 0.8f, FireRate);
        public float DistanceMul     => Mathf.Lerp(0.6f, 1.5f, Range);
        public float SpeedMul        => Mathf.Lerp(0.8f, 1.3f, Agility);
        public float HPMul           => Mathf.Lerp(1.15f, 0.85f, Agility);

        // ========================================
        // PEMBUATAN
        // ========================================

        public static RobotGenome CreateRandom(int id, int generation, string role)
        {
            RobotGenome g = new RobotGenome
            {
                role = role,
                id = id,
                generationBorn = generation,
                origin = "Acak"
            };

            for (int i = 0; i < GeneCount; i++)
                g.genes[i] = UnityEngine.Random.value;

            return g;
        }

        public RobotGenome CloneAs(int newId, int generation, string newOrigin)
        {
            RobotGenome g = new RobotGenome
            {
                role = role,
                id = newId,
                generationBorn = generation,
                origin = newOrigin,
                parentA = id,
                parentB = -1,
                fitness = fitness,
                lastFitness = lastFitness,
                evalCount = evalCount
            };

            Array.Copy(genes, g.genes, GeneCount);
            return g;
        }

        // ========================================
        // STATISTIK RONDE
        // ========================================

        public void ResetStats(string name, float time)
        {
            robotName = name;
            spawnTime = time;
            deathTime = -1f;
            damageDealt = 0f;
            killedPlayer = false;
            survivalTime = 0f;
            evaluated = false;
        }

        // Dipanggil saat robot ini melukai Player.
        public void RecordDamage(float amount, bool playerDiedFromThisHit)
        {
            damageDealt += Mathf.Max(0f, amount);
            if (playerDiedFromThisHit) killedPlayer = true;
        }

        // Fitness dirata-rata supaya DNA yang kebetulan beruntung sekali
        // tidak langsung dianggap paling bagus (mengurangi noise).
        public void AddEvaluation(float roundFitness)
        {
            lastFitness = roundFitness;
            fitness = (fitness * evalCount + roundFitness) / (evalCount + 1);
            evalCount++;
            evaluated = true;
        }

        public void RecordDeath(float time)
        {
            if (!IsDead) deathTime = time;
        }

        // ========================================
        // TAMPILAN
        // ========================================

        public string GenesToString()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < GeneCount; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(GeneShort[i]).Append(':').Append(genes[i].ToString("F2"));
            }
            return sb.ToString();
        }

        public override string ToString()
        {
            return $"#{id} {role} [{origin}] {GenesToString()}";
        }
    }
}