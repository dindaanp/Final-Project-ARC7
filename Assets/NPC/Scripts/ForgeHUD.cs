using UnityEngine;
using RobotArena;        // Agar bisa akses DDAManager, HealthSystem, dan Team
using RobotArena.Enemy;  // Agar bisa akses script AI jika diperlukan

public class ForgeHUD : MonoBehaviour
{
    [Header("Pengaturan Tampilan")]
    public bool showHUD = true;
    public KeyCode toggleKey = KeyCode.Tab; // Tekan TAB untuk sembunyikan/munculkan

    [Header("Warna Tema")]
    public Color headerColor = new Color(1f, 0.8f, 0.2f); // Warna Emas/Kuning
    public Color normalColor = Color.white;
    public Color highlightColor = new Color(0.2f, 1f, 0.5f); // Warna Hijau

    private GUIStyle style;
    private Texture2D bgTexture;

    private void Start()
    {
        // Membuat background hitam transparan
        bgTexture = new Texture2D(1, 1);
        bgTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.7f)); // Hitam 70% transparan
        bgTexture.Apply();
    }

    private void Update()
    {
        // Fitur Toggle (sembunyikan/munculkan HUD)
        if (Input.GetKeyDown(toggleKey))
        {
            showHUD = !showHUD;
        }
    }

    private void OnGUI()
    {
        if (!showHUD || DDAManager.Instance == null) return;

        // Inisialisasi Style Teks
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = 16;
            style.richText = true; // Agar bisa pakai tag warna <color>
            style.alignment = TextAnchor.UpperLeft;
            style.padding = new RectOffset(15, 15, 15, 15);
        }

        // Ambil Data DDA
        float diff = DDAManager.Instance.currentDifficulty;
        string level = DDAManager.Instance.currentLevel;
        int robotCount = Mathf.RoundToInt(Mathf.Lerp(2f, 4f, diff));
        int coverCount = Mathf.RoundToInt(Mathf.Lerp(10f, 5f, diff));

        // Susun Teks (Menggunakan Rich Text)
        string hudText = 
            $"<color=#{ColorUtility.ToHtmlStringRGB(headerColor)}><b>=== FORGE DIAGNOSTIC HUD ===</b></color>\n\n" +
            
            $"<b>[ DDA SYSTEM ]</b>\n" +
            $"Difficulty Tier : <b><color=#{ColorUtility.ToHtmlStringRGB(highlightColor)}>{level.ToUpper()}</color></b>\n" +
            $"Current Score   : {diff * 100f:F1} / 100.0\n" +
            $"Params Updated  : 7 (PCG & AI)\n\n" +
            
            $"<b>[ PCG ARENA ]</b>\n" +
            $"Active Covers   : {coverCount} / 12\n" +
            $"Spawned Bots    : {robotCount} / 4\n\n" +
            
            $"<b>[ GAME AI STATUS ]</b>\n" +
            $"Robots Alive    : {GetAliveRobots()} (Target)\n" +
            $"AI Behavior     : <color=#00FF00>Dynamic</color>\n" +
            $"Sniper Mode     : Stationary\n" +
            $"Bastion Mode    : Cover Seeker\n\n" +
            
            $"<color=#AAAAAA><i>Tekan [{toggleKey}] untuk menyembunyikan HUD</i></color>";

        // Hitung ukuran background secara otomatis
        Vector2 textSize = style.CalcSize(new GUIContent(hudText));
        Rect bgRect = new Rect(20, 20, textSize.x + 30, textSize.y + 30);

        // Gambar Background Hitam
        GUI.DrawTexture(bgRect, bgTexture);

        // Gambar Teks
        GUI.Label(bgRect, hudText, style);
    }

    private int GetAliveRobots()
    {
        // Cari semua HealthSystem di scene
        var bots = FindObjectsByType<HealthSystem>(FindObjectsInactive.Exclude);
        int count = 0;
        foreach (var bot in bots)
        {
            // Cek apakah Team-nya Enemy dan masih hidup
            if (bot.Team == Team.Enemy && !bot.IsDead) count++;
        }
        return count;
    }
}