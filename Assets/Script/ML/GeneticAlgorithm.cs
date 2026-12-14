using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using RobotArena.Enemy;

namespace RobotArena.ML
{
    // ============================================================
    // GENETIC ALGORITHM untuk robot musuh (RobotFSM).
    //
    // Siklus (1 ronde = 1 generasi):
    //   1. BeginRound  : setiap robot aktif menerima satu genome (DNA) dari populasi TIPE-nya.
    //   2. Bermain     : robot mencatat damage ke Player, waktu hidup, dan apakah membunuh Player.
    //   3. EndRound    : hitung FITNESS tiap genome, lalu EVOLVE:
    //                      - Elitism   : genome terbaik disalin utuh ke generasi baru.
    //                      - Selection : orang tua dipilih lewat tournament selection.
    //                      - Crossover : gen anak diambil acak dari ayah/ibu (uniform crossover).
    //                      - Mutation  : sebagian gen digeser sedikit secara acak (Gaussian).
    //   4. Ronde berikutnya memakai populasi baru.
    //
    // Catatan desain:
    //   - Populasi DIPISAH per tipe robot (Attacker, Sniper, ...), karena gen yang
    //     bagus untuk robot yang bergerak belum tentu bagus untuk sniper yang diam.
    //   - Elit yang tidak ikut bertarung tetap disimpan beserta fitness-nya
    //     (model (mu + lambda)), jadi DNA terbaik tidak hilang walau robot sedikit.
    //   - Fitness elit dirata-rata dari semua ronde ia diuji, supaya tidak tertipu
    //     oleh satu ronde yang kebetulan beruntung.
    //
    // Data disimpan di field static, jadi tetap ada walau scene di-reload
    // (GameManager me-reload scene setiap ganti ronde / retry).
    // ============================================================
    public static class GeneticAlgorithm
    {
        // ---------------- Parameter GA ----------------
        public static int PopulationSize = 4;      // per tipe robot
        public static int EliteCount = 2;
        public static int TournamentSize = 2;
        public static float MutationRate = 0.25f;     // peluang tiap gen bermutasi
        public static float MutationStrength = 0.15f; // standar deviasi mutasi
        public static float RetestEliteChance = 0.3f; // kalau hanya 1 robot: peluang menguji ulang elit

        // Bobot fitness (total = 1)
        public static float DamageWeight = 0.5f;    // damage ke Player / Max HP Player
        public static float SurvivalWeight = 0.3f;  // lama hidup / durasi ronde
        public static float KillWeight = 0.2f;      // bonus kalau dia yang membunuh Player

        public static bool WriteCsvLog = true;

        // ---------------- State ----------------
        public static int Generation { get; private set; } = 1;
        public static bool RoundRunning { get; private set; }
        public static float RoundStartTime { get; private set; }

        // Satu populasi per tipe robot
        private static readonly Dictionary<string, List<RobotGenome>> populations =
            new Dictionary<string, List<RobotGenome>>();

        private static readonly List<RobotGenome> activeGenomes = new List<RobotGenome>();
        private static readonly List<GenerationRecord> history = new List<GenerationRecord>();
        private static int nextId = 1;

        public static IReadOnlyList<RobotGenome> ActiveGenomes => activeGenomes;
        public static IReadOnlyList<GenerationRecord> History => history;
        public static IEnumerable<string> Roles => populations.Keys;

        public static IReadOnlyList<RobotGenome> GetPopulation(string role)
        {
            return populations.TryGetValue(role, out var p)
                ? p
                : (IReadOnlyList<RobotGenome>)Array.Empty<RobotGenome>();
        }

        [Serializable]
        public struct GenerationRecord
        {
            public int generation;
            public bool playerWon;
            public float bestFitness;      // fitness ronde ini (bukan rata-rata)
            public float averageFitness;
            public string bestGenes;
        }

        // ========================================
        // RESET (game baru)
        // ========================================

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Generation = 1;
            RoundRunning = false;
            populations.Clear();
            activeGenomes.Clear();
            history.Clear();
            nextId = 1;
        }

        private static List<RobotGenome> EnsurePopulation(string role, int minSize)
        {
            if (!populations.TryGetValue(role, out var pop))
            {
                pop = new List<RobotGenome>();
                populations[role] = pop;
                Debug.Log($"[GA] Populasi awal '{role}' dibuat: {PopulationSize} DNA acak.");
            }

            int target = Mathf.Max(PopulationSize, minSize);
            while (pop.Count < target)
                pop.Add(RobotGenome.CreateRandom(nextId++, Generation, role));

            return pop;
        }

        // ========================================
        // 1. BEGIN ROUND : bagikan DNA ke robot
        // ========================================

        public static void BeginRound(IList<RobotFSM> robots)
        {
            activeGenomes.Clear();

            // Kelompokkan robot aktif per tipe
            Dictionary<string, List<RobotFSM>> byRole = new Dictionary<string, List<RobotFSM>>();
            foreach (RobotFSM r in robots)
            {
                if (r == null || !r.isActiveAndEnabled) continue;
                if (!byRole.TryGetValue(r.GARole, out var list))
                {
                    list = new List<RobotFSM>();
                    byRole[r.GARole] = list;
                }
                list.Add(r);
            }

            float now = Time.time;
            StringBuilder log = new StringBuilder();
            log.AppendLine($"[GA] GENERASI {Generation} dimulai.");

            foreach (var pair in byRole)
            {
                List<RobotFSM> list = pair.Value;
                list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

                List<RobotGenome> pop = EnsurePopulation(pair.Key, list.Count);
                List<RobotGenome> pick = PickGenomesForRound(pop, list.Count);

                for (int i = 0; i < list.Count; i++)
                {
                    RobotGenome g = pick[i];
                    g.ResetStats(list[i].name, now);
                    list[i].SetGenome(g);
                    activeGenomes.Add(g);
                    log.AppendLine($"   {list[i].name,-18} <- {g}");
                }
            }

            RoundStartTime = now;
            RoundRunning = true;
            Debug.Log(log.ToString());
        }

        // Pilih DNA yang bertarung ronde ini.
        // Elit maksimal (jumlah robot - 1), sisanya Anak/Acak, supaya DNA baru selalu diuji.
        // Elit yang tidak terpilih TIDAK hilang: fitness-nya tetap dipakai saat evolusi.
        private static List<RobotGenome> PickGenomesForRound(List<RobotGenome> pop, int robotCount)
        {
            List<RobotGenome> elites = new List<RobotGenome>();
            List<RobotGenome> others = new List<RobotGenome>();
            foreach (RobotGenome g in pop)
                (g.origin == "Elit" ? elites : others).Add(g);

            int eliteSlots = Mathf.Clamp(robotCount - 1, 0, elites.Count);

            // Kalau cuma 1 robot, sesekali uji ulang elit supaya fitness-nya makin akurat
            if (robotCount == 1 && elites.Count > 0 && UnityEngine.Random.value < RetestEliteChance)
                eliteSlots = 1;

            List<RobotGenome> pick = new List<RobotGenome>();
            for (int i = 0; i < eliteSlots; i++) pick.Add(elites[i]);
            foreach (RobotGenome g in others)
                if (pick.Count < robotCount) pick.Add(g);
            foreach (RobotGenome g in elites)
                if (pick.Count < robotCount && !pick.Contains(g)) pick.Add(g);

            // Acak urutan supaya DNA tidak selalu jatuh ke robot yang sama
            for (int i = pick.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                RobotGenome t = pick[i]; pick[i] = pick[j]; pick[j] = t;
            }
            return pick;
        }

        // ========================================
        // 2. END ROUND : evaluasi + evolusi
        // ========================================

        public static void EndRound(bool playerWon, float playerMaxHP)
        {
            if (!RoundRunning) return;
            RoundRunning = false;

            float now = Time.time;
            float duration = Mathf.Max(1f, now - RoundStartTime);
            playerMaxHP = Mathf.Max(1f, playerMaxHP);

            if (activeGenomes.Count == 0)
            {
                Debug.LogWarning("[GA] Tidak ada robot yang dievaluasi, populasi tidak berubah.");
                return;
            }

            // --- Hitung fitness ronde ini ---
            HashSet<string> rolesThisRound = new HashSet<string>();
            foreach (RobotGenome g in activeGenomes)
            {
                g.survivalTime = (g.IsDead ? g.deathTime : now) - g.spawnTime;
                g.AddEvaluation(CalculateFitness(g, duration, playerMaxHP));
                rolesThisRound.Add(g.role);
            }

            List<RobotGenome> ranked = new List<RobotGenome>(activeGenomes);
            ranked.Sort((a, b) => b.lastFitness.CompareTo(a.lastFitness));

            float best = ranked[0].lastFitness;
            float sum = 0f;
            foreach (RobotGenome g in ranked) sum += g.lastFitness;
            float avg = sum / ranked.Count;

            history.Add(new GenerationRecord
            {
                generation = Generation,
                playerWon = playerWon,
                bestFitness = best,
                averageFitness = avg,
                bestGenes = ranked[0].role + " " + ranked[0].GenesToString()
            });

            LogEvaluation(ranked, duration, playerWon, best, avg);
            AppendCsv(ranked, playerWon);

            // --- Evolusi per tipe robot yang bertarung ronde ini ---
            Generation++;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"[GA] Populasi GENERASI {Generation}:");

            foreach (string role in rolesThisRound)
            {
                List<RobotGenome> pop = populations[role];

                // Kandidat orang tua = semua DNA yang PERNAH diuji
                // (yang baru diuji + elit lama yang tidak ikut bertarung).
                List<RobotGenome> candidates = new List<RobotGenome>();
                foreach (RobotGenome g in pop)
                    if (g.evalCount > 0) candidates.Add(g);

                candidates.Sort((a, b) => b.fitness.CompareTo(a.fitness));
                if (candidates.Count == 0) continue;

                populations[role] = Evolve(candidates, role);

                foreach (RobotGenome g in populations[role])
                    sb.AppendLine($"   {g}  (fitness rata-rata {g.fitness:F3}, diuji {g.evalCount}x)");
            }

            Debug.Log(sb.ToString());
        }

        public static float CalculateFitness(RobotGenome g, float roundDuration, float playerMaxHP)
        {
            float damageScore = Mathf.Clamp01(g.damageDealt / playerMaxHP);
            float survivalScore = Mathf.Clamp01(g.survivalTime / roundDuration);
            float killScore = g.killedPlayer ? 1f : 0f;

            return damageScore * DamageWeight +
                   survivalScore * SurvivalWeight +
                   killScore * KillWeight;
        }

        // ========================================
        // OPERATOR GENETIK
        // ========================================

        private static List<RobotGenome> Evolve(List<RobotGenome> ranked, string role)
        {
            List<RobotGenome> next = new List<RobotGenome>();

            // a) Elitism: DNA terbaik disalin tanpa perubahan (fitness & jumlah uji ikut dibawa)
            int elites = Mathf.Min(EliteCount, ranked.Count);
            for (int i = 0; i < elites; i++)
                next.Add(ranked[i].CloneAs(nextId++, Generation, "Elit"));

            // b) Sisanya diisi anak hasil crossover + mutasi
            while (next.Count < PopulationSize)
            {
                RobotGenome p1 = TournamentSelect(ranked);
                RobotGenome p2 = TournamentSelect(ranked);

                // Usahakan dua orang tua berbeda
                for (int tries = 0; tries < 3 && p2 == p1 && ranked.Count > 1; tries++)
                    p2 = TournamentSelect(ranked);

                RobotGenome child = Crossover(p1, p2, role);
                Mutate(child);
                next.Add(child);
            }

            return next;
        }

        // Ambil beberapa kandidat acak, menangkan yang fitness-nya paling tinggi.
        private static RobotGenome TournamentSelect(List<RobotGenome> pool)
        {
            RobotGenome best = null;
            int k = Mathf.Max(1, Mathf.Min(TournamentSize, pool.Count));

            for (int i = 0; i < k; i++)
            {
                RobotGenome c = pool[UnityEngine.Random.Range(0, pool.Count)];
                if (best == null || c.fitness > best.fitness) best = c;
            }
            return best;
        }

        // Uniform crossover: tiap gen 50% dari ayah, 50% dari ibu.
        private static RobotGenome Crossover(RobotGenome a, RobotGenome b, string role)
        {
            RobotGenome child = new RobotGenome
            {
                role = role,
                id = nextId++,
                generationBorn = Generation,
                origin = "Anak",
                parentA = a.id,
                parentB = b.id
            };

            for (int i = 0; i < RobotGenome.GeneCount; i++)
                child.genes[i] = UnityEngine.Random.value < 0.5f ? a.genes[i] : b.genes[i];

            return child;
        }

        // Mutasi Gaussian: gen digeser sedikit, lalu dibatasi 0..1.
        // Kalau kedua orang tua sama (mis. populasi kecil), minimal satu gen dipaksa bermutasi.
        private static void Mutate(RobotGenome g)
        {
            bool mutated = false;
            for (int i = 0; i < RobotGenome.GeneCount; i++)
            {
                if (UnityEngine.Random.value < MutationRate)
                {
                    g.genes[i] = Mathf.Clamp01(g.genes[i] + Gaussian() * MutationStrength);
                    mutated = true;
                }
            }

            if (!mutated && g.parentA == g.parentB)
            {
                int i = UnityEngine.Random.Range(0, RobotGenome.GeneCount);
                g.genes[i] = Mathf.Clamp01(g.genes[i] + Gaussian() * MutationStrength);
            }
        }

        // Box-Muller: angka acak berdistribusi normal (mean 0, std 1)
        private static float Gaussian()
        {
            float u1 = Mathf.Max(1e-6f, UnityEngine.Random.value);
            float u2 = UnityEngine.Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Sin(2f * Mathf.PI * u2);
        }

        // ========================================
        // LOG
        // ========================================

        private static void LogEvaluation(List<RobotGenome> ranked, float duration,
            bool playerWon, float best, float avg)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"[GA] EVALUASI GENERASI {Generation} " +
                          $"(durasi {duration:F1}s, Player {(playerWon ? "MENANG" : "KALAH")})");
            sb.AppendLine("   Rank | Robot              | Tipe     | DNA                                  | Dmg  | Hidup | Kill | Fitness | Rata2");

            for (int i = 0; i < ranked.Count; i++)
            {
                RobotGenome g = ranked[i];
                sb.AppendLine($"   {i + 1,4} | {g.robotName,-18} | {g.role,-8} | {g.GenesToString(),-36} | " +
                              $"{g.damageDealt,4:F0} | {g.survivalTime,4:F1}s | {(g.killedPlayer ? "YA" : "-"),4} | " +
                              $"{g.lastFitness:F3}   | {g.fitness:F3} ({g.evalCount}x)");
            }

            sb.AppendLine($"   Best: {best:F3}   Rata-rata: {avg:F3}");
            Debug.Log(sb.ToString());
        }

        // File CSV untuk bahan grafik di laporan.
        // Lokasi: Application.persistentDataPath/ga_log.csv (path dicetak di Console).
        private const string CsvHeaderStart = "timestamp,generation,player_won,genome_id,origin,role,robot";

        private static void AppendCsv(List<RobotGenome> ranked, bool playerWon)
        {
            if (!WriteCsvLog) return;

            try
            {
                string path = Path.Combine(Application.persistentDataPath, "ga_log.csv");

                // Format kolom berubah dari versi lama -> simpan file lama dengan nama lain
                if (File.Exists(path))
                {
                    string first;
                    using (StreamReader reader = new StreamReader(path))
                        first = reader.ReadLine() ?? "";
                    if (!first.StartsWith(CsvHeaderStart))
                    {
                        string old = Path.Combine(Application.persistentDataPath, "ga_log_lama.csv");
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(path, old);
                        Debug.Log("[GA] Format CSV lama dipindah ke: " + old);
                    }
                }

                bool newFile = !File.Exists(path);

                StringBuilder sb = new StringBuilder();
                if (newFile)
                {
                    sb.Append(CsvHeaderStart);
                    foreach (string n in RobotGenome.GeneNames) sb.Append(',').Append(n.ToLower());
                    sb.AppendLine(",damage,survival,killed_player,fitness,fitness_avg,eval_count");
                }

                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;

                foreach (RobotGenome g in ranked)
                {
                    sb.Append(stamp).Append(',').Append(Generation).Append(',')
                      .Append(playerWon ? 1 : 0).Append(',').Append(g.id).Append(',')
                      .Append(g.origin).Append(',').Append(g.role).Append(',')
                      .Append(g.robotName.Replace(',', '_'));
                    foreach (float v in g.genes) sb.Append(',').Append(v.ToString("F3", inv));
                    sb.Append(',').Append(g.damageDealt.ToString("F1", inv))
                      .Append(',').Append(g.survivalTime.ToString("F1", inv))
                      .Append(',').Append(g.killedPlayer ? 1 : 0)
                      .Append(',').Append(g.lastFitness.ToString("F4", inv))
                      .Append(',').Append(g.fitness.ToString("F4", inv))
                      .Append(',').Append(g.evalCount).AppendLine();
                }

                File.AppendAllText(path, sb.ToString());
                if (newFile) Debug.Log("[GA] Log CSV: " + path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[GA] Gagal menulis CSV: " + ex.Message);
            }
        }
    }
}
