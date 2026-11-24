using UnityEngine;

namespace RobotArena.Enemy
{
    // Pasang SATU kali di GameObject kosong "NpcDifficultyApplier" di scene RobotArena.
    // Saat ronde dimulai, difficulty diterapkan ke semua robot yang AKTIF
    // (robot yang dinonaktifkan PCG otomatis dilewati).
    //
    // MODE UJI: selama DDAManager belum jadi, biarkan 'Use Test Value' tercentang lalu
    // geser slider 'Test Difficulty' (bisa saat Play, langsung berlaku).
    // SEBELUM DEMO: hilangkan centang 'Use Test Value' supaya memakai nilai dari DDA.
    public class NpcDifficultyApplier : MonoBehaviour
    {
        [Header("Mode uji (tanpa DDA)")]
        [SerializeField] private bool useTestValue = true;
        [SerializeField, Range(0f, 1f)] private float testDifficulty = 0.5f;

        private void Start()
        {
            Apply();
        }

        // Geser slider saat Play: perubahan langsung diterapkan ke semua robot.
        private void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled && useTestValue) Apply();
        }

        [ContextMenu("Terapkan Sekarang")]
        public void Apply()
        {
            float d = useTestValue ? testDifficulty : DDAState.Difficulty;

            RobotFSM[] robots = FindObjectsByType<RobotFSM>(FindObjectsInactive.Exclude);
            foreach (RobotFSM robot in robots)
            {
                robot.ApplyDifficulty(d);
            }
        }
    }
}