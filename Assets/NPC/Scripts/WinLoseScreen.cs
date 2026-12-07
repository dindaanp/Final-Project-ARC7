
using UnityEngine;

namespace RobotArena
{
    public class WinLoseScreen : MonoBehaviour
    {
        [Header("Teks Menang")]
        [SerializeField] private string winTitle =
            "SIMULATION PASSED";

        [SerializeField] private string winSubtitle =
            "ARC-7 cleared for deployment.";

        [Header("Teks Kalah")]
        [SerializeField] private string loseTitle =
            "SYSTEM FAILURE";

        [SerializeField] private string loseSubtitle =
            "Combat parameters require recalibration.";

        [Header("Tombol")]
        [SerializeField] private string retryLabel =
            "REBOOT & RETRY";

        private GameManager gameManager;

        private readonly Color panelColor =
            new Color32(17, 28, 41, 255);

        private readonly Color sectionColor =
            new Color32(9, 18, 29, 255);

        private readonly Color borderColor =
            new Color32(52, 73, 91, 255);

        private readonly Color textColor =
            new Color32(235, 242, 250, 255);

        private readonly Color mutedColor =
            new Color32(160, 180, 198, 255);

        private readonly Color cyanColor =
            new Color32(100, 222, 194, 255);

        private readonly Color redColor =
            new Color32(255, 107, 107, 255);

        private readonly Color amberColor =
            new Color32(243, 186, 101, 255);

        private float uiScale;

        private void Start()
        {
            gameManager =
                FindAnyObjectByType<GameManager>();

            if (gameManager == null)
            {
                Debug.LogWarning(
                    "[FORGE UI] GameManager tidak ditemukan."
                );

                enabled = false;
            }
        }

        private void Update()
        {
            if (gameManager != null &&
                gameManager.IsGameOver)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        // ========================================
        // MAIN UI
        // ========================================

        private void OnGUI()
        {
            if (gameManager == null ||
                !gameManager.IsGameOver)
                return;

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            Color oldContentColor = GUI.contentColor;
            Color oldBackgroundColor = GUI.backgroundColor;
            int oldDepth = GUI.depth;

            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.color = Color.white;
                GUI.contentColor = Color.white;
                GUI.backgroundColor = Color.white;
                GUI.depth = -1000;

                bool won = gameManager.LastRoundWon;
                bool final = won && gameManager.IsFinalRound;

                Color accent = won ? cyanColor : redColor;

                // Responsive scaling.
                // Tidak menggunakan GUI.matrix untuk scaling.
                uiScale = Mathf.Min(
                    Screen.width / 1060f,
                    Screen.height / 660f
                );

                // Background
                DrawRect(
                    new Rect(
                        0,
                        0,
                        Screen.width,
                        Screen.height
                    ),
                    new Color(0f, 0f, 0f, 0.88f)
                );

                float width = S(1000f);
                float height = S(620f);

                Rect card = new Rect(
                    (Screen.width - width) / 2f,
                    (Screen.height - height) / 2f,
                    width,
                    height
                );

                DrawRect(card, panelColor);
                DrawBorder(card, borderColor, S(2));

                DrawRect(
                    R(card, 0, 0, 1000, 5),
                    accent
                );

                DrawHeader(card, won, final, accent);
                DrawPerformance(card, accent);
                DrawDifficulty(card, final);
                DrawActionButton(card, won, final);
                DrawFooter(card);
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.color = oldColor;
                GUI.contentColor = oldContentColor;
                GUI.backgroundColor = oldBackgroundColor;
                GUI.depth = oldDepth;
            }
        }

        // ========================================
        // HEADER
        // ========================================

        private void DrawHeader(
            Rect card,
            bool won,
            bool final,
            Color accent)
        {
            DrawText(
                R(card, 30, 18, 500, 28),
                "ARC-7  //  FORGE SYSTEM",
                20,
                mutedColor,
                TextAnchor.MiddleLeft,
                true
            );

            DrawText(
                R(card, 650, 18, 320, 28),
                $"TRIAL {gameManager.CurrentRound:00}" +
                $" / {gameManager.TotalRounds:00}",
                20,
                accent,
                TextAnchor.MiddleRight,
                true
            );

            DrawRect(
                R(card, 30, 58, 940, 2),
                borderColor
            );

            string title;

            if (final)
                title = winTitle;
            else if (won)
                title = "ROUND CLEARED";
            else
                title = loseTitle;

            DrawText(
                R(card, 20, 68, 960, 65),
                title,
                52,
                accent,
                TextAnchor.MiddleCenter,
                true
            );

            string subtitle = final
                ? winSubtitle
                : won
                    ? "Combat evaluation successfully completed."
                    : loseSubtitle;

            DrawText(
                R(card, 30, 135, 940, 32),
                subtitle,
                23,
                textColor,
                TextAnchor.MiddleCenter
            );
        }

        // ========================================
        // PERFORMANCE ANALYSIS
        // ========================================

        private void DrawPerformance(
            Rect card,
            Color accent)
        {
            DrawRect(
                R(card, 30, 180, 940, 205),
                sectionColor
            );

            DrawBorder(
                R(card, 30, 180, 940, 205),
                borderColor,
                S(1)
            );

            DrawText(
                R(card, 50, 187, 900, 30),
                "01  /  PERFORMANCE ANALYSIS",
                20,
                mutedColor,
                TextAnchor.MiddleLeft,
                true
            );

            RoundMetrics m = gameManager.LastMetrics;

            if (m.roundNumber <= 0)
            {
                DrawText(
                    R(card, 50, 225, 900, 120),
                    "Performance data unavailable.",
                    28,
                    amberColor,
                    TextAnchor.MiddleCenter
                );

                return;
            }

            DrawMetric(
                card, 50, 225,
                "HP REMAINING",
                $"{m.hpRemaining * 100f:F0}%",
                textColor
            );

            DrawMetric(
                card, 355, 225,
                "DAMAGE TAKEN",
                $"{m.damageTaken:F0}",
                textColor
            );

            DrawMetric(
                card, 660, 225,
                "DURATION",
                $"{m.duration:F1}s",
                textColor
            );

            DrawMetric(
                card, 50, 300,
                "ACCURACY",
                $"{m.Accuracy * 100f:F0}%",
                textColor
            );

            DrawMetric(
                card, 355, 300,
                "SHOTS HIT / FIRED",
                $"{m.shotsHit}/{m.shotsFired}",
                textColor
            );

            DrawMetric(
                card, 660, 300,
                "PERFORMANCE SCORE",
                $"{gameManager.PerformanceScore * 100f:F1}%",
                accent
            );
        }

        // ========================================
        // DIFFICULTY RECALIBRATION
        // ========================================

        private void DrawDifficulty(
            Rect card,
            bool final)
        {
            DrawRect(
                R(card, 30, 400, 940, 125),
                sectionColor
            );

            DrawBorder(
                R(card, 30, 400, 940, 125),
                borderColor,
                S(1)
            );

            DrawText(
                R(card, 50, 405, 900, 27),
                final
                    ? "02  /  FINAL DIAGNOSTIC"
                    : "02  /  DIFFICULTY RECALIBRATION",
                20,
                mutedColor,
                TextAnchor.MiddleLeft,
                true
            );

            if (final)
            {
                DrawText(
                    R(card, 50, 440, 900, 55),
                    "ALL TRIALS COMPLETED",
                    34,
                    cyanColor,
                    TextAnchor.MiddleCenter,
                    true
                );

                return;
            }

            float previous =
                gameManager.RoundDifficulty;

            float next =
                gameManager.NextDifficulty;

            float difference = next - previous;

            Color changeColor =
                difference > 0.001f
                    ? amberColor
                    : difference < -0.001f
                        ? cyanColor
                        : mutedColor;

            DrawText(
                R(card, 50, 437, 380, 25),
                "PREVIOUS DIFFICULTY",
                18,
                mutedColor,
                TextAnchor.MiddleLeft,
                true
            );

            DrawText(
                R(card, 50, 464, 380, 36),
                $"{previous:F2}  /  {GetLevel(previous)}",
                30,
                textColor,
                TextAnchor.MiddleLeft,
                true
            );

            DrawText(
                R(card, 450, 440, 100, 55),
                ">>",
                34,
                mutedColor,
                TextAnchor.MiddleCenter,
                true
            );

            DrawText(
                R(card, 580, 437, 370, 25),
                "ADJUSTED DIFFICULTY",
                18,
                mutedColor,
                TextAnchor.MiddleRight,
                true
            );

            DrawText(
                R(card, 580, 464, 370, 36),
                $"{next:F2}  /  {GetLevel(next)}",
                30,
                changeColor,
                TextAnchor.MiddleRight,
                true
            );

            Rect bar = R(card, 50, 508, 900, 7);

            DrawRect(bar, borderColor);

            DrawRect(
                new Rect(
                    bar.x,
                    bar.y,
                    bar.width * Mathf.Clamp01(next),
                    bar.height
                ),
                changeColor
            );
        }

        // ========================================
        // ACTION BUTTON
        // ========================================

        private void DrawActionButton(
            Rect card,
            bool won,
            bool final)
        {
            Rect button = R(card, 30, 540, 940, 53);

            bool hover =
                Event.current != null &&
                button.Contains(
                    Event.current.mousePosition
                );

            Color buttonColor = hover
                ? new Color32(40, 100, 120, 255)
                : new Color32(24, 63, 80, 255);

            DrawRect(button, buttonColor);

            DrawBorder(
                button,
                new Color32(77, 156, 181, 255),
                S(2)
            );

            string label;

            if (final)
                label = "RESTART SIMULATION";
            else if (won)
                label = "INITIATE NEXT TRIAL  >>";
            else
                label = retryLabel;

            // Button transparan untuk menerima klik.
            // Teks digambar terpisah agar ukuran
            // dan alignment lebih konsisten.
            bool clicked = GUI.Button(
                button,
                GUIContent.none,
                GUIStyle.none
            );

            DrawText(
                button,
                label,
                28,
                textColor,
                TextAnchor.MiddleCenter,
                true
            );

            if (!clicked)
                return;

            if (final)
                gameManager.RestartGame();
            else if (won)
                gameManager.NextRound();
            else
                gameManager.RetryRound();
        }

        private void DrawFooter(Rect card)
        {
            DrawText(
                R(card, 30, 596, 940, 20),
                "FORGE  //  ADAPTIVE REGULATION ENGINE",
                14,
                mutedColor,
                TextAnchor.MiddleCenter
            );
        }

        // ========================================
        // DRAWING HELPERS
        // ========================================

        private float S(float value)
        {
            return value * uiScale;
        }

        private Rect R(
            Rect parent,
            float x,
            float y,
            float width,
            float height)
        {
            return new Rect(
                parent.x + S(x),
                parent.y + S(y),
                S(width),
                S(height)
            );
        }

        private void DrawMetric(
            Rect card,
            float x,
            float y,
            string label,
            string value,
            Color color)
        {
            DrawText(
                R(card, x, y, 290, 25),
                label,
                18,
                mutedColor,
                TextAnchor.MiddleLeft,
                true
            );

            DrawText(
                R(card, x, y + 25, 290, 43),
                value,
                38,
                color,
                TextAnchor.MiddleLeft,
                true
            );
        }

        private void DrawText(
            Rect rect,
            string text,
            int size,
            Color color,
            TextAnchor alignment,
            bool bold = false)
        {
            // Style dibuat langsung ketika menggambar.
            // Tidak bergantung pada GUIStyle cache.
            GUIStyle style =
                new GUIStyle(GUI.skin.label);

            style.fontSize = Mathf.Max(
                10,
                Mathf.RoundToInt(size * uiScale)
            );

            style.fontStyle = bold
                ? FontStyle.Bold
                : FontStyle.Normal;

            style.alignment = alignment;
            style.wordWrap = false;
            style.clipping = TextClipping.Clip;
            style.padding = new RectOffset(0, 0, 0, 0);

            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;

            GUI.Label(
                rect,
                text ?? string.Empty,
                style
            );
        }

        private void DrawRect(
            Rect rect,
            Color color)
        {
            Color previous = GUI.color;

            GUI.color = color;

            GUI.DrawTexture(
                rect,
                Texture2D.whiteTexture
            );

            GUI.color = previous;
        }

        private void DrawBorder(
            Rect rect,
            Color color,
            float thickness)
        {
            DrawRect(
                new Rect(
                    rect.x,
                    rect.y,
                    rect.width,
                    thickness
                ),
                color
            );

            DrawRect(
                new Rect(
                    rect.x,
                    rect.yMax - thickness,
                    rect.width,
                    thickness
                ),
                color
            );

            DrawRect(
                new Rect(
                    rect.x,
                    rect.y,
                    thickness,
                    rect.height
                ),
                color
            );

            DrawRect(
                new Rect(
                    rect.xMax - thickness,
                    rect.y,
                    thickness,
                    rect.height
                ),
                color
            );
        }

        private string GetLevel(float difficulty)
        {
            return DifficultySettings
                .Create(difficulty)
                .level
                .ToString()
                .ToUpperInvariant();
        }
    }
}