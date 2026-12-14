using UnityEngine;
using RobotArena;
using RobotArena.Enemy;

public class ForgeHUD : MonoBehaviour
{
    [Header("Pengaturan HUD")]
    public bool showHUD = true;
    public KeyCode toggleKey = KeyCode.Tab;

    private GUIStyle styleText;
    private Texture2D bgTexture;
    private Texture2D lineTexture;

    private int totalEnemies = 0;
    private int aliveEnemies = 0;
    private float nextRefresh = 0f;

    private void Start()
    {
        bgTexture = MakeTex(new Color(0.05f, 0.05f, 0.05f, 0.85f));
        lineTexture = MakeTex(Color.cyan);

        // Hitung total musuh di awal game
        totalEnemies = 0;
        foreach (var e in FindObjectsByType<HealthSystem>(FindObjectsSortMode.None))
        {
            if (e.Team == Team.Enemy) totalEnemies++;
        }
    }

    private Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private void OnEnable()
    {
     
        styleText = null;
    }

    private void Update()
    {
       
        if (Input.GetKeyDown(toggleKey)) showHUD = !showHUD;

        // Refresh jumlah musuh 2x per detik saja
        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            aliveEnemies = 0;
            foreach (var e in FindObjectsByType<HealthSystem>(FindObjectsSortMode.None))
            {
                if (e.Team == Team.Enemy && !e.IsDead) aliveEnemies++;
            }
        }
    }

    private void OnGUI()
    {
        if (!showHUD) return;

        
        if (styleText == null)
        {
            styleText = new GUIStyle(GUI.skin.label);
            styleText.fontSize = 14;
            styleText.richText = true;
            styleText.alignment = TextAnchor.UpperLeft;
            styleText.normal.textColor = Color.white;
        }

        styleText.normal.textColor = Color.white;
        styleText.hover.textColor = Color.white;
        styleText.active.textColor = Color.white;
        styleText.focused.textColor = Color.white;
        styleText.onNormal.textColor = Color.white;
        styleText.onHover.textColor = Color.white;
        styleText.onActive.textColor = Color.white;
        styleText.onFocused.textColor = Color.white;

        if (DDAManager.Instance == null)
        {
            GUI.Label(new Rect(20, 20, 400, 30), "ForgeHUD: DDAManager.Instance = null", styleText);
            return;
        }

        float diff = DDAManager.Instance.currentDifficulty;
        string level = DDAManager.Instance.currentLevel;

        string hud = "";
        hud += "<color=#00FFFF><size=18>FORGE // DIAGNOSTIC OVERLAY</size></color>\n";
        hud += "<color=#888888>--------------------------------------</color>\n\n"; 

        hud += "<b>[ DDA SYSTEM ]</b>\n";
        hud += $"Tier      : <color=#FFD700>{level.ToUpper()}</color>\n";
        hud += $"Difficulty: {diff * 100f:F1} / 100.0\n";
        hud += $"Score     : {diff * 100f:F1} (Target)\n\n";

        hud += "<b>[ PCG ARENA ]</b>\n";
        int estCover = Mathf.RoundToInt(Mathf.Lerp(10f, 5f, diff));
        hud += $"Covers    : ~{estCover} Active\n";
        hud += $"Spawner   : {(diff > 0.5f ? "Reduced" : "Normal")}\n\n";

        hud += "<b>[ GAME AI STATUS ]</b>\n";
        hud += $"Enemies   : {aliveEnemies} Alive / {totalEnemies} Total\n";
        hud += "Behavior  : <color=#00FF00>Dynamic Adaptation</color>\n";
        hud += "Lance     : Stationary\n";
        hud += "Bastion   : Cover Seeker\n\n";
        hud += $"<color=#888888>Press [{toggleKey}] to Hide</color>"; 

        
        hud = System.Text.RegularExpressions.Regex.Replace(
            hud, @"<color=#555555>", "<color=#888888>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        Vector2 size = styleText.CalcSize(new GUIContent(hud));

        
        float panelY = 80f;
        Rect rect = new Rect(20, panelY, size.x + 40, size.y + 40);

        GUI.DrawTexture(rect, bgTexture);
        GUI.DrawTexture(new Rect(20, panelY, 4, rect.height), lineTexture);
        GUI.Label(new Rect(35, panelY + 10, size.x, size.y), hud, styleText);
    }
}