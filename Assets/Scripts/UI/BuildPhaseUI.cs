using UnityEngine;
using UnityEngine.InputSystem;
using BulletHeaven.Core;
using BulletHeaven.Enemies;
using BulletHeaven.Structures;

namespace BulletHeaven.UI
{
    // Build-phase overlay: tap a structure (or the core) for an upgrade/repair
    // action sheet, spend scrap, and start the next wave early.
    public class BuildPhaseUI : MonoBehaviour
    {
        private const int   StructureLayerMask = 1 << 9;
        private const float RepairHPPerScrap   = 10f;

        private WaveSpawner   _waveSpawner;
        private StructureBase _selected;
        private bool          _coreSelected;

        // Screen-space rects (GUI coords) that swallow taps so UI clicks don't reselect.
        private Rect _sheetRect;
        private Rect _bottomBarRect;

        // Cached GUIStyles -- OnGUI runs every frame, so allocating these inline would GC every frame.
        private GUIStyle _sheetTitleStyle;
        private GUIStyle _sheetInfoStyle;
        private GUIStyle _btnStyle;

        void Start()
        {
            _waveSpawner = FindAnyObjectByType<WaveSpawner>();
            if (_waveSpawner != null) _waveSpawner.OnBuildPhaseEnded += Deselect;
        }

        void OnDestroy()
        {
            if (_waveSpawner != null) _waveSpawner.OnBuildPhaseEnded -= Deselect;
        }

        private bool Active =>
            _waveSpawner != null && _waveSpawner.InBuildPhase &&
            GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.InRun;

        void Update()
        {
            if (!Active) return;
            HandleTap();
        }

        private void HandleTap()
        {
            Vector2? screenPos = null;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                screenPos = Mouse.current.position.ReadValue();
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();

            if (screenPos == null || Camera.main == null) return;

            // Input System y is bottom-up; GUI rects are top-down.
            var guiPos = new Vector2(screenPos.Value.x, Screen.height - screenPos.Value.y);
            if (_sheetRect.Contains(guiPos) || _bottomBarRect.Contains(guiPos)) return;

            Vector2 world = Camera.main.ScreenToWorldPoint(screenPos.Value);
            var hit = Physics2D.OverlapPoint(world, StructureLayerMask);

            _selected     = hit != null ? hit.GetComponent<StructureBase>() : null;
            _coreSelected = hit != null && _selected == null && hit.GetComponent<BaseCore>() != null;
        }

        private void Deselect()
        {
            _selected     = null;
            _coreSelected = false;
        }

        void OnGUI()
        {
            if (!Active) { _sheetRect = _bottomBarRect = Rect.zero; return; }

            var runData = GameManager.Instance.RunData;
            DrawBottomBar(runData);

            if (_selected != null)          DrawStructureSheet(runData);
            else if (_coreSelected)         DrawCoreSheet(runData);
            else                            _sheetRect = Rect.zero;
        }

        private void DrawBottomBar(RunData runData)
        {
            _btnStyle ??= new GUIStyle(GUI.skin.button);
            _btnStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.026f);

            float barW = Screen.width * 0.3f;
            float barH = Screen.height * 0.07f;
            _bottomBarRect = MobileUI.EnsureMinSize(new Rect((Screen.width - barW) * 0.5f,
                Screen.height * 0.86f - MobileUI.SafeBottom, barW, barH));

            if (GUI.Button(_bottomBarRect, $"Start Next Wave ({Mathf.CeilToInt(_waveSpawner.BuildPhaseRemaining)}s)", _btnStyle))
            {
                Deselect();
                _waveSpawner.SkipBuildPhase();
            }
        }

        private void DrawStructureSheet(RunData runData)
        {
            if (_selected == null) { _sheetRect = Rect.zero; return; } // destroyed while selected

            var cfg = _selected.Config;
            DrawSheetFrame($"{cfg.displayName}  (Tier {_selected.TierIndex + 1})",
                           $"HP {Mathf.CeilToInt(_selected.CurrentHP)}/{Mathf.CeilToInt(_selected.MaxHP)}");

            float btnW = _sheetRect.width * 0.42f;
            float btnH = _sheetRect.height * 0.3f;
            float btnY = _sheetRect.y + _sheetRect.height * 0.58f;

            // Upgrade
            if (_selected.CanUpgrade)
            {
                int cost = _selected.NextUpgradeScrapCost;
                GUI.enabled = runData.CurrentScrap >= cost;
                if (GUI.Button(MobileUI.EnsureMinSize(new Rect(_sheetRect.x + _sheetRect.width * 0.05f, btnY, btnW, btnH)),
                               $"Upgrade ({cost})", _btnStyle))
                {
                    if (runData.SpendScrap(cost)) _selected.Upgrade();
                }
                GUI.enabled = true;
            }

            // Repair
            DrawRepairButton(runData,
                new Rect(_sheetRect.x + _sheetRect.width * 0.53f, btnY, btnW, btnH),
                _selected.MissingHP,
                hp => _selected.Repair(hp));
        }

        private void DrawCoreSheet(RunData runData)
        {
            var core = BaseCore.Instance;
            if (core == null) { _sheetRect = Rect.zero; return; }

            DrawSheetFrame("Base Core",
                           $"HP {Mathf.CeilToInt(core.CurrentHP)}/{Mathf.CeilToInt(core.MaxHP)}");

            float btnW = _sheetRect.width * 0.42f;
            float btnH = _sheetRect.height * 0.3f;
            float btnY = _sheetRect.y + _sheetRect.height * 0.58f;

            DrawRepairButton(runData,
                new Rect(_sheetRect.x + _sheetRect.width * 0.29f, btnY, btnW, btnH),
                core.MaxHP - core.CurrentHP,
                hp => core.Repair(hp));
        }

        private void DrawRepairButton(RunData runData, Rect rect, float missingHP, System.Action<float> repair)
        {
            int fullCost = Mathf.CeilToInt(missingHP / RepairHPPerScrap);
            bool canRepair = missingHP > 0.5f && runData.CurrentScrap > 0;

            GUI.enabled = canRepair;
            if (GUI.Button(MobileUI.EnsureMinSize(rect), missingHP > 0.5f ? $"Repair ({fullCost})" : "Repaired", _btnStyle))
            {
                // Spend what we can afford: partial repairs allowed.
                int spend = Mathf.Min(fullCost, runData.CurrentScrap);
                if (runData.SpendScrap(spend)) repair(spend * RepairHPPerScrap);
            }
            GUI.enabled = true;
        }

        private void DrawSheetFrame(string title, string info)
        {
            float w = Screen.width * 0.4f;
            float h = Screen.height * 0.2f;
            _sheetRect = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.62f - MobileUI.SafeBottom, w, h);

            GUI.color = new Color(0.12f, 0.12f, 0.16f, 0.95f);
            GUI.DrawTexture(_sheetRect, Texture2D.whiteTexture);
            GUI.color = Color.white;

            _sheetTitleStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _sheetTitleStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.028f);
            _sheetInfoStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, normal = { textColor = Color.white } };
            _sheetInfoStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.022f);

            GUI.Label(new Rect(_sheetRect.x, _sheetRect.y + _sheetRect.height * 0.06f, _sheetRect.width, _sheetRect.height * 0.25f), title, _sheetTitleStyle);
            GUI.Label(new Rect(_sheetRect.x, _sheetRect.y + _sheetRect.height * 0.32f, _sheetRect.width, _sheetRect.height * 0.25f), info, _sheetInfoStyle);
        }
    }
}
