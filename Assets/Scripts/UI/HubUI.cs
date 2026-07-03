using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Enemies;
using BulletHeaven.Meta;
using BulletHeaven.Player;

namespace BulletHeaven.UI
{
    // Placeholder Hub screen: passive tree panel (left) + resources/Start Run (right).
    public class HubUI : MonoBehaviour
    {
        [SerializeField] private PassiveTreeData passiveTree;
        [SerializeField] private BaseDesignerUI  baseDesigner;

        private HeroTreeUI _heroTreeUI; // found lazily in the Hub scene

        private static readonly StatType[] Categories =
        {
            StatType.MaxHP, StatType.Speed, StatType.DamageMultiplier,
            StatType.XPGainMultiplier, StatType.PickupRadius
        };

        // Cached GUIStyles -- OnGUI runs every frame, so allocating these inline would GC every frame.
        private GUIStyle _titleStyle;
        private GUIStyle _nodeLabelStyle;
        private GUIStyle _nodeBtnStyle;
        private GUIStyle _resetStyle;
        private GUIStyle _resourceLabelStyle;
        private GUIStyle _startBtnStyle;

        void OnGUI()
        {
            if (SaveManager.Instance == null || passiveTree == null) return;
            if (BaseDesignerUI.IsOpen || HeroTreeUI.IsOpen) return; // full-screen panels take over
            var save = SaveManager.Instance;

            DrawBackground();
            DrawEncampmentSelector(save);
            DrawPassiveTreePanel(save);
            DrawResourcePanel(save);
        }

        // Campaign target: which encampment the designer edits and runs launch into.
        private void DrawEncampmentSelector(SaveManager save)
        {
            var catalog = Resources.Load<EncampmentCatalog>("EncampmentCatalog");
            if (catalog == null || catalog.encampments == null || catalog.encampments.Length == 0) return;

            _nodeBtnStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };

            float w = Screen.width * 0.13f;
            float h = Screen.height * 0.045f;
            float x = Screen.width * 0.68f;
            float y = Screen.height * 0.10f;

            for (int i = 0; i < catalog.encampments.Length; i++)
            {
                var enc = catalog.encampments[i];
                if (enc == null) continue;

                bool active = save.Data.selectedEncampmentId == enc.encampmentId;
                GUI.backgroundColor = active ? new Color(0.4f, 0.9f, 0.5f) : Color.white;
                var rect = MobileUI.EnsureMinSize(new Rect(x + i * (w + Screen.width * 0.008f), y, w, h));
                if (GUI.Button(rect, enc.displayName, _nodeBtnStyle) && !active)
                {
                    save.Data.selectedEncampmentId = enc.encampmentId;
                    save.Save();
                }
                GUI.backgroundColor = Color.white;
            }
        }

        private void DrawBackground()
        {
            GUI.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _titleStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _titleStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.05f);
            GUI.Label(new Rect(0, Screen.height * 0.02f, Screen.width, Screen.height * 0.08f), "HUB", _titleStyle);
        }

        private void DrawPassiveTreePanel(SaveManager save)
        {
            float panelX = Screen.width * 0.05f;
            float panelY = Screen.height * 0.15f;
            float panelW = Screen.width * 0.6f;
            float panelH = Screen.height * 0.75f;

            GUI.color = new Color(0.15f, 0.15f, 0.18f, 0.9f);
            GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _nodeLabelStyle ??= new GUIStyle(GUI.skin.label) { normal = { textColor = Color.white } };
            _nodeLabelStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.025f);
            _nodeBtnStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };
            _nodeBtnStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.018f);

            float rowHeight = panelH / Categories.Length;
            for (int i = 0; i < Categories.Length; i++)
            {
                var stat = Categories[i];
                float rowY = panelY + i * rowHeight;

                GUI.Label(new Rect(panelX + 10, rowY + rowHeight * 0.35f, panelW * 0.2f, rowHeight * 0.3f),
                          stat.ToString(), _nodeLabelStyle);

                for (int tier = 1; tier <= 3; tier++)
                {
                    var node = passiveTree.FindByStatTier(stat, tier);
                    if (node == null) continue;

                    bool owned  = save.IsNodeOwned(node.nodeId);
                    bool canBuy = save.CanPurchase(passiveTree, node.nodeId);

                    float btnX = panelX + panelW * 0.22f + (tier - 1) * (panelW * 0.24f);
                    float btnY = rowY + rowHeight * 0.1f;
                    float btnW = panelW * 0.22f;
                    float btnH = rowHeight * 0.8f;

                    string label = owned
                        ? $"T{tier} OWNED\n+{node.statDelta}"
                        : $"T{tier}\n+{node.statDelta}\ncost {node.cost}";

                    GUI.enabled = !owned && canBuy;
                    if (GUI.Button(MobileUI.EnsureMinSize(new Rect(btnX, btnY, btnW, btnH)), label, _nodeBtnStyle))
                        save.PurchaseNode(passiveTree, node.nodeId);
                    GUI.enabled = true;
                }
            }

            _resetStyle ??= new GUIStyle(GUI.skin.button);
            _resetStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.022f);
            var resetRect  = MobileUI.EnsureMinSize(new Rect(panelX + 10, panelY + panelH - Screen.height * 0.06f, panelW * 0.28f, Screen.height * 0.05f));
            if (GUI.Button(resetRect, "Reset Tree (Free Respec)", _resetStyle))
                save.ResetPassiveTree(passiveTree);
        }

        private void DrawResourcePanel(SaveManager save)
        {
            float panelX = Screen.width * 0.68f;
            float panelY = Screen.height * 0.15f;
            float panelW = Screen.width * 0.27f;
            float panelH = Screen.height * 0.75f;

            GUI.color = new Color(0.15f, 0.15f, 0.18f, 0.9f);
            GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _resourceLabelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white } };
            _resourceLabelStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.03f);

            GUI.Label(new Rect(panelX, panelY + 20, panelW, panelH * 0.15f),
                      $"Resources: {save.Data.macroResources}", _resourceLabelStyle);
            GUI.Label(new Rect(panelX, panelY + panelH * 0.2f, panelW, panelH * 0.15f),
                      $"Tiers Unlocked: {save.Data.unlockedTiers}", _resourceLabelStyle);
            GUI.Label(new Rect(panelX, panelY + panelH * 0.32f, panelW, panelH * 0.12f),
                      $"Lives: {save.Data.livesPurchased}/{SaveManager.MaxLives}", _resourceLabelStyle);

            // Lives upgrade: unlocks respawn-at-base, one respawn per life per run
            if (save.Data.livesPurchased < SaveManager.MaxLives)
            {
                _nodeBtnStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };
                var lifeRect = MobileUI.EnsureMinSize(new Rect(panelX + panelW * 0.1f, panelY + panelH * 0.40f, panelW * 0.8f, panelH * 0.09f));
                GUI.enabled = save.CanPurchaseLife;
                if (GUI.Button(lifeRect, $"Buy Life (respawn at base)\ncost {save.NextLifeCost}", _nodeBtnStyle))
                    save.PurchaseLife();
                GUI.enabled = true;
            }

            DrawBaseUpgradeRow(save, panelX, panelY + panelH * 0.51f, panelW, panelH * 0.10f);

            _startBtnStyle ??= new GUIStyle(GUI.skin.button);
            _startBtnStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.03f);

            var designerRect = MobileUI.EnsureMinSize(new Rect(panelX + panelW * 0.1f, panelY + panelH * 0.62f, panelW * 0.8f, panelH * 0.10f));
            if (baseDesigner != null && GUI.Button(designerRect, "Base Designer", _startBtnStyle))
                baseDesigner.Open();

            var heroRect = MobileUI.EnsureMinSize(new Rect(panelX + panelW * 0.1f, panelY + panelH * 0.735f, panelW * 0.8f, panelH * 0.10f));
            if (GUI.Button(heroRect, $"Hero Tree ({save.Data.heroPoints} pts)", _startBtnStyle))
            {
                _heroTreeUI ??= FindAnyObjectByType<HeroTreeUI>();
                _heroTreeUI?.Open();
            }

            var startRect = MobileUI.EnsureMinSize(new Rect(panelX + panelW * 0.1f, panelY + panelH * 0.85f, panelW * 0.8f, panelH * 0.11f));
            if (GUI.Button(startRect, "Start Run", _startBtnStyle))
                GameManager.Instance?.StartRun();
        }

        // Base capacity sinks: designer grid size and turret/wall slot caps.
        private void DrawBaseUpgradeRow(SaveManager save, float x, float y, float w, float h)
        {
            _nodeBtnStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };
            float btnW = w * 0.30f;

            var gridRect = MobileUI.EnsureMinSize(new Rect(x + w * 0.02f, y, btnW, h));
            bool gridMaxed = save.Data.gridExtentLevel >= SaveManager.MaxGridExtentLevel;
            GUI.enabled = save.CanPurchaseGridExtent;
            if (GUI.Button(gridRect, gridMaxed ? "Grid\nMAX" : $"Grid +1\ncost {save.NextGridExtentCost}", _nodeBtnStyle))
                save.PurchaseGridExtent();

            var turretRect = MobileUI.EnsureMinSize(new Rect(x + w * 0.35f, y, btnW, h));
            bool turretMaxed = save.Data.turretSlotLevel >= SaveManager.MaxTurretSlotLevel;
            GUI.enabled = save.CanPurchaseTurretSlot;
            if (GUI.Button(turretRect, turretMaxed ? "T slots\nMAX" : $"T slots +2\ncost {save.NextTurretSlotCost}", _nodeBtnStyle))
                save.PurchaseTurretSlot();

            var wallRect = MobileUI.EnsureMinSize(new Rect(x + w * 0.68f, y, btnW, h));
            bool wallMaxed = save.Data.wallSlotLevel >= SaveManager.MaxWallSlotLevel;
            GUI.enabled = save.CanPurchaseWallSlot;
            if (GUI.Button(wallRect, wallMaxed ? "W slots\nMAX" : $"W slots +5\ncost {save.NextWallSlotCost}", _nodeBtnStyle))
                save.PurchaseWallSlot();

            GUI.enabled = true;
        }
    }
}
