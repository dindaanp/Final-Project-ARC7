using UnityEngine;

namespace RobotArena.ML
{
    // Panel info Genetic Algorithm di pojok kanan atas. Tekan F2 untuk show/hide.
    // TIDAK perlu dipasang manual: dibuat otomatis saat game mulai
    // dan hanya tampil kalau GA sedang dipakai (ada GameManager di scene).
    public class GeneticHUD : MonoBehaviour
    {
        private static bool s_visible = true;
        private GUIStyle style;
        private Texture2D bg;
        private bool hasGameManager;
        private float nextCheck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<GeneticHUD>() != null) return;
            GameObject go = new GameObject("[GeneticHUD]");
            DontDestroyOnLoad(go);
            go.AddComponent<GeneticHUD>();
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.5f;
                hasGameManager = FindAnyObjectByType<GameManager>() != null;
            }

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.f2Key.wasPressedThisFrame)
                s_visible = !s_visible;
#else
            if (Input.GetKeyDown(KeyCode.F2)) s_visible = !s_visible;
#endif
        }

        private void OnGUI()
        {
            if (!s_visible) return;
            if (GeneticAlgorithm.ActiveGenomes.Count == 0 && GeneticAlgorithm.History.Count == 0) return;
            if (!hasGameManager) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = false };
                style.normal.textColor = Color.white;
                bg = new Texture2D(1, 1);
                bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.7f));
                bg.Apply();
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine($"<color=#FF9F1C><size=16><b>GENETIC ALGORITHM // GEN {GeneticAlgorithm.Generation}</b></size></color>");
            sb.AppendLine("<color=#888888>A=Agresif T=Tembak K=Takut J=Jarak G=Gesit</color>");
            sb.AppendLine();

            sb.AppendLine("<b>[ DNA ROBOT AKTIF ]</b>");
            foreach (RobotGenome g in GeneticAlgorithm.ActiveGenomes)
            {
                string status = g.IsDead ? "<color=#FF5555>MATI</color>" : "<color=#55FF55>HIDUP</color>";
                string origin = g.origin == "Elit" ? "<color=#FFD700>Elit</color>"
                              : g.origin == "Anak" ? "<color=#00FFFF>Anak</color>" : "Acak";
                sb.AppendLine($"{g.robotName} <color=#AAAAAA>({g.role})</color> [{origin}] {status}  dmg {g.damageDealt:F0}");
                sb.AppendLine($"   {g.GenesToString()}");
            }

            var hist = GeneticAlgorithm.History;
            if (hist.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("<b>[ RIWAYAT FITNESS ]</b>");
                int start = Mathf.Max(0, hist.Count - 5);
                for (int i = start; i < hist.Count; i++)
                {
                    var h = hist[i];
                    sb.AppendLine($"Gen {h.generation}: best {h.bestFitness:F2}  avg {h.averageFitness:F2}  " +
                                  $"{(h.playerWon ? "P-win" : "P-lose")}");
                }
            }

            sb.Append("<color=#888888>[F2] sembunyikan</color>");

            string text = sb.ToString();
            Vector2 size = style.CalcSize(new GUIContent(text));
            float x = Screen.width - size.x - 40f;
            Rect rect = new Rect(x, 20f, size.x + 24f, size.y + 20f);
            GUI.DrawTexture(rect, bg);
            GUI.Label(new Rect(x + 12f, 30f, size.x, size.y), text, style);
        }
    }
}
