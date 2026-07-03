using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Structures;

namespace BulletHeaven.UI
{
    // Mini world-anchored HP bars over damaged structures (and the core).
    // Full-health structures draw nothing to keep the field readable.
    public class StructureHPBarUI : MonoBehaviour
    {
        private const float BarWorldWidth = 1.2f;

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState == GameState.GameOver) return;
            if (Camera.main == null) return;

            var all = StructureRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var s = all[i];
                if (s == null) continue;

                float current, max;
                if      (s is StructureBase sb)  { current = sb.CurrentHP;  max = sb.MaxHP; }
                else if (s is BaseCore core)     { current = core.CurrentHP; max = core.MaxHP; }
                else continue;

                if (max <= 0f || current >= max - 0.5f) continue; // undamaged → no bar

                DrawBar(s.transform.position, Mathf.Clamp01(current / max));
            }
        }

        private void DrawBar(Vector3 worldPos, float pct)
        {
            var cam = Camera.main;
            Vector3 top = cam.WorldToScreenPoint(worldPos + Vector3.up * 0.8f);
            if (top.z < 0f) return; // behind camera

            Vector3 edge = cam.WorldToScreenPoint(worldPos + Vector3.up * 0.8f + Vector3.right * BarWorldWidth);
            float w = Mathf.Abs(edge.x - top.x);
            float h = Mathf.Max(3f, Screen.height * 0.006f);

            // GUI y is top-down
            var bg = new Rect(top.x - w * 0.5f, Screen.height - top.y - h * 0.5f, w, h);

            GUI.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
            GUI.DrawTexture(bg, Texture2D.whiteTexture);
            GUI.color = pct > 0.5f ? new Color(0.3f, 0.85f, 0.35f) : (pct > 0.25f ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.9f, 0.2f, 0.2f));
            GUI.DrawTexture(new Rect(bg.x, bg.y, bg.width * pct, bg.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
