using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Enemies;

namespace BulletHeaven.UI
{
    // Debug panel (F10): direct levers for balancing — grant currencies/XP,
    // force a level-up, fast-forward waves. Only spawned by DevModeController
    // in debug builds; no rewind/snapshotting by design.
    public class DevModeUI : MonoBehaviour
    {
        private GUIStyle _labelStyle;
        private GUIStyle _btnStyle;

        void OnGUI()
        {
            var controller = DevModeController.Instance;
            if (controller == null || !controller.PanelOpen) return;

            float w = Screen.width * 0.20f;
            float h = Screen.height * 0.52f;
            float x = Screen.width * 0.01f;
            float y = Screen.height * 0.24f;

            GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.92f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _labelStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true, normal = { textColor = new Color(1f, 0.8f, 0.3f) } };
            _labelStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.018f);
            _btnStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };
            _btnStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.017f);

            var save    = SaveManager.Instance;
            var run     = GameManager.Instance != null ? GameManager.Instance.RunData : null;
            var spawner = FindAnyObjectByType<WaveSpawner>();
            var xp      = XPManager.Instance;

            float rowH = h * 0.085f;
            float pad  = w * 0.05f;
            float rowY = y + h * 0.02f;
            float btnW = w - pad * 2f;

            GUI.Label(new Rect(x + pad, rowY, btnW, rowH), "DEV MODE (F10)", _labelStyle);
            rowY += rowH;

            string status = save != null
                ? $"res {save.Data.macroResources}  hero {save.Data.heroPoints}" +
                  (run != null ? $"  scrap {run.CurrentScrap}  wave {(spawner != null ? spawner.CurrentWaveNumber : run.CurrentWave)}" : "")
                : "no save";
            GUI.Label(new Rect(x + pad, rowY, btnW, rowH), status, _labelStyle);
            rowY += rowH * 1.1f;

            GUI.enabled = save != null;
            if (GUI.Button(new Rect(x + pad, rowY, btnW, rowH), "+100 resources", _btnStyle))
            { save.Data.macroResources += 100; save.Save(); }
            rowY += rowH * 1.1f;

            if (GUI.Button(new Rect(x + pad, rowY, btnW, rowH), "+3 hero points", _btnStyle))
            { save.Data.heroPoints += 3; save.Save(); }
            rowY += rowH * 1.1f;

            GUI.enabled = run != null;
            if (GUI.Button(new Rect(x + pad, rowY, btnW, rowH), "+50 scrap (run)", _btnStyle))
                run.AddScrap(50);
            rowY += rowH * 1.1f;

            GUI.enabled = xp != null;
            if (GUI.Button(new Rect(x + pad, rowY, btnW, rowH), "+100 XP", _btnStyle))
                xp.AddXP(100f);
            rowY += rowH * 1.1f;

            if (GUI.Button(new Rect(x + pad, rowY, btnW, rowH), "Level up", _btnStyle))
                xp.AddXP(Mathf.Max(0.01f, xp.XPToNextLevel - xp.XPIntoLevel));
            rowY += rowH * 1.1f;

            GUI.enabled = spawner != null;
            if (GUI.Button(new Rect(x + pad, rowY, btnW, rowH), "Jump +5 waves", _btnStyle))
                spawner.DevJumpToWave(spawner.CurrentWaveNumber + 5);
            rowY += rowH * 1.1f;

            if (GUI.Button(new Rect(x + pad, rowY, btnW, rowH), "Jump +10 waves", _btnStyle))
                spawner.DevJumpToWave(spawner.CurrentWaveNumber + 10);

            GUI.enabled = true;
        }
    }
}
