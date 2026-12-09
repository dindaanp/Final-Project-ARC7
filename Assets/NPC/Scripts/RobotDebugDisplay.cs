using UnityEngine;
using RobotArena; 

namespace RobotArena.DebugTools
{
    // Tempel di prefab NPC. Menampilkan teks di atas kepala NPC saat Debug Mode (F1) aktif.
    // Memakai OnGUI sehingga TIDAK perlu membuat child object atau Canvas.
    public class RobotDebugDisplay : MonoBehaviour
    {
        [SerializeField] private float labelHeight = 2.4f;

        private IDebugInfo info;
        private Enemy.RobotPerception perception;
        private Camera cam;
        private GUIStyle style;
        private GUIStyle shadowStyle;

        private float cachedTopOffset = -1f; // offset tinggi kepala (di-cache per instance)

        private void Awake()
        {
            info = GetComponentInChildren<IDebugInfo>();
            perception = GetComponentInChildren<Enemy.RobotPerception>();
        }

        // Paksa ambil ulang tiap kali object diaktifkan (spawn ulang / object pooling)
        private void OnEnable()
        {
            info = null;
            perception = null;
            cam = null;
            style = null;          // reset style agar dibuat ulang dengan skin yang valid
            shadowStyle = null;    // reset shadow style juga
            cachedTopOffset = -1f; // reset cache tinggi kepala
        }

        private IDebugInfo GetInfo()
        {
            // Interface tidak mendeteksi "fake null" Unity, jadi cek sebagai UnityEngine.Object
            if (info == null || (info is UnityEngine.Object o && o == null))
                info = GetComponentInChildren<IDebugInfo>();
            return info;
        }

        private Enemy.RobotPerception GetPerception()
        {
            if (perception == null)
                perception = GetComponentInChildren<Enemy.RobotPerception>();
            return perception;
        }

        private bool DebugOn =>
            AIDebugManager.Instance != null && AIDebugManager.Instance.DebugEnabled;

        private static GUIStyle MakeStyle(Color c)
        {
            var s = new GUIStyle(GUI.skin.label);
            s.alignment = TextAnchor.LowerCenter;
            s.fontSize = 13;
            s.fontStyle = FontStyle.Bold;
            s.richText = true;
            s.normal.textColor = c;
            s.hover.textColor = c;
            s.active.textColor = c;
            s.focused.textColor = c;
            s.onNormal.textColor = c;
            s.onHover.textColor = c;
            s.onActive.textColor = c;
            s.onFocused.textColor = c;
            return s;
        }

        private static string StripTags(string t)
        {
            // Untuk bayangan: buang tag rich text supaya bayangan benar-benar hitam polos
            return System.Text.RegularExpressions.Regex.Replace(t, "<.*?>", string.Empty);
        }

        // Hitung tinggi kepala robot dari bounds collider/renderer.
        // Fallback ke labelHeight kalau tidak ada collider/renderer.
        private float GetTopOffset()
        {
            if (cachedTopOffset >= 0f) return cachedTopOffset;

            float top = labelHeight;

            var cols = GetComponentsInChildren<Collider>();
            if (cols.Length > 0)
            {
                Bounds b = cols[0].bounds;
                for (int i = 1; i < cols.Length; i++) b.Encapsulate(cols[i].bounds);
                top = b.max.y - transform.position.y + 0.3f; // 0.3 = jarak ekstra di atas kepala
            }
            else
            {
                var rends = GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    top = b.max.y - transform.position.y + 0.3f;
                }
            }

            cachedTopOffset = top;
            return cachedTopOffset;
        }

        private void OnGUI()
        {
            if (!DebugOn) return;

            IDebugInfo dbg = GetInfo();
            if (dbg == null) return;

            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * GetTopOffset());
            if (screen.z < 0f) return; // di belakang kamera

            if (style == null)
            {
                style = MakeStyle(Color.white);
                shadowStyle = MakeStyle(Color.black);
            }

            // Pastikan warna tetap benar walau ada script lain yang mengubah style/global GUI
            style.normal.textColor = Color.white;
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            style.focused.textColor = Color.white;
            style.onNormal.textColor = Color.white;
            style.onHover.textColor = Color.white;
            style.onActive.textColor = Color.white;
            style.onFocused.textColor = Color.white;

            shadowStyle.normal.textColor = Color.black;
            shadowStyle.hover.textColor = Color.black;
            shadowStyle.active.textColor = Color.black;
            shadowStyle.focused.textColor = Color.black;
            shadowStyle.onNormal.textColor = Color.black;
            shadowStyle.onHover.textColor = Color.black;
            shadowStyle.onActive.textColor = Color.black;
            shadowStyle.onFocused.textColor = Color.black;

            string text = dbg.GetDebugText();

            // Paksa semua tag <color=...> jadi putih, tapi tetap pertahankan tag lain (b, i, size)
            text = System.Text.RegularExpressions.Regex.Replace(
                text, @"<color=[^>]*>", "<color=white>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            Vector2 size = style.CalcSize(new GUIContent(text));
            Rect rect = new Rect(screen.x - size.x * 0.5f, Screen.height - screen.y - size.y, size.x, size.y);

            Color oldColor = GUI.color;
            Color oldContent = GUI.contentColor;
            GUI.color = Color.white;
            GUI.contentColor = Color.white;

            // Bayangan satu arah (seperti aslinya), lalu teks putih di atasnya
            GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), StripTags(text), shadowStyle);
            GUI.Label(rect, text, style);

            GUI.color = oldColor;
            GUI.contentColor = oldContent;
        }

        // Lingkaran perception + garis ke posisi terakhir Player yang diingat (Scene view)
        private void OnDrawGizmos()
        {
            if (!DebugOn) return;

            var p = GetPerception();
            if (p == null) return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, p.DetectionRadius);

            if (p.HasMemoryOfPlayer)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, p.LastKnownPlayerPosition);
                Gizmos.DrawWireSphere(p.LastKnownPlayerPosition, 0.4f);
            }
        }
    }
}