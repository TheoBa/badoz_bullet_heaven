using System.Collections.Generic;
using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Grid;
using BulletHeaven.Structures;

namespace BulletHeaven.UI
{
    // Hub base designer. v1.1: buying and placing are decoupled — Buy spends
    // macro-resources into a per-type inventory (cost scales with units owned),
    // placing/removing moves units between inventory and the layout for free.
    // Layout persists in SaveData per level.
    public class BaseDesignerUI : MonoBehaviour
    {
        // Cells from -Extent..+Extent on both axes; core sits at (0,0).
        // Grows from 4 toward 10 (21x21) via the purchasable gridExtentLevel.
        private int GridExtent =>
            4 + (SaveManager.Instance != null ? SaveManager.Instance.Data.gridExtentLevel : 0);

        // Placement caps, raised by the purchasable slot levels.
        public static int MaxTurretSlots(SaveData data) => 4 + 2 * data.turretSlotLevel;
        public static int MaxWallSlots(SaveData data)   => 10 + 5 * data.wallSlotLevel;

        [SerializeField] private StructureCatalog catalog;

        // The designer always edits the hub-selected encampment's base.
        private string levelId =>
            SaveManager.Instance != null
                ? SaveManager.Instance.Data.selectedEncampmentId
                : SaveData.DefaultLevelId;

        public static bool IsOpen { get; private set; }

        void Awake()
        {
            if (catalog == null) catalog = Resources.Load<StructureCatalog>("StructureCatalog");
        }

        private WorldGrid _grid;                 // occupancy mirror for validation
        private int       _selectedPaletteIndex;

        // Cached GUIStyles -- OnGUI runs every frame, so allocating these inline would GC every frame.
        private GUIStyle _titleStyle;
        private GUIStyle _cellStyle;
        private GUIStyle _paletteStyle;
        private GUIStyle _infoStyle;

        void OnDisable() => IsOpen = false;

        public void Open()
        {
            IsOpen = true;
            RebuildGridFromSave();
        }

        public void Close() => IsOpen = false;

        // Active loadout slot persists per level alongside encampment state, so
        // runs (BaseLayoutSpawner) spawn whichever loadout was last selected.
        private int ActiveSlot
        {
            get => SaveManager.Instance.Data.GetOrCreateEncampment(levelId).activeLoadoutSlot;
            set => SaveManager.Instance.Data.GetOrCreateEncampment(levelId).activeLoadoutSlot =
                       Mathf.Clamp(value, 0, SaveData.LoadoutSlots - 1);
        }

        private SaveData.BaseLayout Layout =>
            SaveManager.Instance.Data.GetOrCreateLayout(levelId, ActiveSlot);

        private void RebuildGridFromSave()
        {
            _grid = new WorldGrid(1f);
            _grid.Place(Vector2Int.zero, Vector2Int.one); // core reserves the center cell

            var layout = Layout;
            layout.structures.RemoveAll(p =>
            {
                var cfg = catalog.FindById(p.structureId);
                if (cfg == null) return true; // structure type no longer exists
                return _grid.Place(new Vector2Int(p.x, p.y), cfg.footprint) == -1;
            });

            // Grandfather pre-inventory saves: anything already placed counts as owned.
            var save = SaveManager.Instance;
            if (save != null)
            {
                var placedPerType = new Dictionary<string, int>();
                foreach (var p in layout.structures)
                {
                    placedPerType.TryGetValue(p.structureId, out int n);
                    placedPerType[p.structureId] = n + 1;
                }
                foreach (var kv in placedPerType)
                {
                    int owned = save.Data.GetOwnedCount(kv.Key);
                    if (owned < kv.Value) save.Data.AddOwned(kv.Key, kv.Value - owned);
                }
            }
        }

        // Units of a type currently placed in the active layout.
        private int PlacedCount(string structureId)
        {
            int n = 0;
            foreach (var p in Layout.structures)
                if (p.structureId == structureId) n++;
            return n;
        }

        // Owned units not currently placed — free to place.
        private int AvailableCount(SaveManager save, StructureConfig cfg) =>
            save.Data.GetOwnedCount(cfg.structureId) - PlacedCount(cfg.structureId);

        // Repeat purchases of the same type get progressively pricier. 1.25^n
        // keeps bulk types (walls) affordable while still punishing stacking:
        // wall #16 ≈ 85, turret #10 ≈ 75.
        public static int ScaledCost(int baseCost, int ownedCount) =>
            Mathf.RoundToInt(baseCost * Mathf.Pow(1.25f, ownedCount));

        void OnGUI()
        {
            if (!IsOpen || SaveManager.Instance == null || catalog == null) return;
            var save = SaveManager.Instance;

            GUI.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _titleStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _titleStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.045f);
            GUI.Label(new Rect(0, Screen.height * 0.01f, Screen.width, Screen.height * 0.07f), "BASE DESIGNER", _titleStyle);

            _infoStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white } };
            _infoStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.024f);
            GUI.Label(new Rect(0, Screen.height * 0.08f, Screen.width, Screen.height * 0.05f),
                      $"Resources: {save.Data.macroResources}    Turrets {PlacedCategoryCount(StructureType.Turret)}/{MaxTurretSlots(save.Data)}    Walls {PlacedCategoryCount(StructureType.Wall)}/{MaxWallSlots(save.Data)}    (Buy stocks a unit; tap empty cell to place, tap structure to return to stock)", _infoStyle);

            DrawLoadoutSwitcher(save);
            DrawPalette(save);
            DrawGrid(save);
            DrawFooter(save);
        }

        // Three concurrent loadouts per level; the active one is what runs spawn.
        // Lives in the bottom bar next to the footer buttons.
        private void DrawLoadoutSwitcher(SaveManager save)
        {
            _paletteStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };

            float w = Screen.width * 0.055f;
            float h = Screen.height * 0.06f;
            float y = Screen.height * 0.91f;

            for (int slot = 0; slot < SaveData.LoadoutSlots; slot++)
            {
                var rect = MobileUI.EnsureMinSize(new Rect(Screen.width * (0.35f + slot * 0.065f), y, w, h));
                bool active = ActiveSlot == slot;
                GUI.backgroundColor = active ? new Color(0.4f, 0.9f, 0.5f) : Color.white;
                if (GUI.Button(rect, $"L{slot + 1}", _paletteStyle) && !active)
                {
                    ActiveSlot = slot;
                    save.Save();
                    RebuildGridFromSave();
                }
                GUI.backgroundColor = Color.white;
            }
        }

        private void DrawPalette(SaveManager save)
        {
            _paletteStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };
            _paletteStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.022f);

            // Compact single-line rows — the roster is 12 types deep now.
            float x = Screen.width * 0.03f;
            float w = Screen.width * 0.15f;
            float h = Screen.height * 0.055f;

            float sideW = Screen.width * 0.062f;
            float gap   = Screen.width * 0.006f;

            int visibleRow = 0;
            for (int i = 0; i < catalog.structures.Length; i++)
            {
                var cfg = catalog.structures[i];
                // Tech-gated entries stay hidden until their tech is unlocked.
                if (!cfg.IsUnlocked(save.Data)) continue;

                float rowY = Screen.height * (0.15f + visibleRow * 0.062f);
                visibleRow++;
                var rect = new Rect(x, rowY, w, h);

                int owned     = save.Data.GetOwnedCount(cfg.structureId);
                int available = AvailableCount(save, cfg);
                int upTier    = save.Data.GetTurretUpgradeTier(cfg.structureId);

                bool selected = _selectedPaletteIndex == i;
                GUI.backgroundColor = selected ? new Color(0.4f, 0.9f, 0.5f) : Color.white;
                string size = cfg.footprint == Vector2Int.one ? "" : $" [{cfg.footprint.x}x{cfg.footprint.y}]";
                string lvl  = upTier > 0 ? $" +{upTier * 10}%" : "";
                if (GUI.Button(rect, $"{cfg.displayName}{size}{lvl}  {available}/{owned}", _paletteStyle))
                    _selectedPaletteIndex = i;
                GUI.backgroundColor = Color.white;

                int cost = ScaledCost(cfg.macroCost, owned);
                var buyRect = new Rect(x + w + gap, rowY, sideW, h);
                GUI.enabled = save.Data.macroResources >= cost;
                if (GUI.Button(buyRect, $"Buy {cost}", _paletteStyle))
                    BuyTurret(save, cfg);

                // Global per-type research: +10% HP & damage per level, all instances.
                var upRect = new Rect(x + w + gap * 2f + sideW, rowY, sideW, h);
                bool maxed = upTier >= SaveManager.MaxTurretUpgradeTier;
                GUI.enabled = save.CanPurchaseTurretUpgrade(cfg);
                if (GUI.Button(upRect, maxed ? "Up MAX" : $"Up {save.NextTurretUpgradeCost(cfg)}", _paletteStyle))
                    save.PurchaseTurretUpgrade(cfg);
                GUI.enabled = true;
            }
        }

        private void DrawGrid(SaveManager save)
        {
            _cellStyle ??= new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };

            int   cells    = GridExtent * 2 + 1;
            float gridSize = Mathf.Min(Screen.width * 0.5f, Screen.height * 0.68f);
            float cellPx   = gridSize / cells;
            float originX  = Screen.width * 0.5f - gridSize * 0.5f + Screen.width * 0.08f;
            float originY  = Screen.height * 0.16f;

            _cellStyle.fontSize = Mathf.RoundToInt(cellPx * 0.4f);

            for (int gy = GridExtent; gy >= -GridExtent; gy--)
            {
                for (int gx = -GridExtent; gx <= GridExtent; gx++)
                {
                    var cell = new Vector2Int(gx, gy);
                    // screen y grows downward; grid y grows upward
                    var rect = new Rect(originX + (gx + GridExtent) * cellPx,
                                        originY + (GridExtent - gy) * cellPx,
                                        cellPx - 2f, cellPx - 2f);

                    if (cell == Vector2Int.zero)
                    {
                        GUI.backgroundColor = new Color(0.2f, 0.7f, 0.9f);
                        GUI.enabled = false;
                        GUI.Button(rect, "C", _cellStyle);
                        GUI.enabled = true;
                        GUI.backgroundColor = Color.white;
                        continue;
                    }

                    var placed = FindPlacedAt(cell);
                    if (placed != null)
                    {
                        // Multi-cell structures draw one button spanning the whole
                        // footprint, anchored at (p.x, p.y); other covered cells skip.
                        if (cell.x != placed.x || cell.y != placed.y) continue;

                        var cfg = catalog.FindById(placed.structureId);
                        var fp  = cfg != null ? cfg.footprint : Vector2Int.one;
                        var placedRect = new Rect(
                            originX + (placed.x + GridExtent) * cellPx,
                            originY + (GridExtent - (placed.y + fp.y - 1)) * cellPx,
                            fp.x * cellPx - 2f, fp.y * cellPx - 2f);

                        if (cfg != null && cfg.type == StructureType.Turret)
                            GUI.backgroundColor = new Color(0.35f, 0.8f, 0.4f);
                        else if (IsBondedWall(cell))
                            GUI.backgroundColor = new Color(0.45f, 0.55f, 0.85f); // bonded walls read as one unit
                        else
                            GUI.backgroundColor = new Color(0.6f, 0.6f, 0.65f);
                        if (GUI.Button(placedRect, cfg != null ? cfg.displayName.Substring(0, 1) : "?", _cellStyle))
                            ReturnToInventory(save, placed);
                        GUI.backgroundColor = Color.white;
                    }
                    else
                    {
                        if (GUI.Button(rect, "", _cellStyle))
                            PlaceFromInventory(save, cell);
                    }
                }
            }
        }

        private void DrawFooter(SaveManager save)
        {
            _paletteStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };

            var clearRect = MobileUI.EnsureMinSize(new Rect(Screen.width * 0.60f, Screen.height * 0.91f,
                                                            Screen.width * 0.15f, Screen.height * 0.06f));
            if (GUI.Button(clearRect, "Clear All (to stock)", _paletteStyle))
                ClearAll(save);

            var backRect = MobileUI.EnsureMinSize(new Rect(Screen.width * 0.80f, Screen.height * 0.91f,
                                                           Screen.width * 0.12f, Screen.height * 0.06f));
            if (GUI.Button(backRect, "Back", _paletteStyle))
                Close();
        }

        // A wall bonds when any 4-neighbor cell holds another wall.
        private bool IsBondedWall(Vector2Int cell)
        {
            Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            foreach (var dir in dirs)
            {
                var neighbor = FindPlacedAt(cell + dir);
                if (neighbor == null) continue;
                var nCfg = catalog.FindById(neighbor.structureId);
                if (nCfg != null && nCfg.type == StructureType.Wall) return true;
            }
            return false;
        }

        private SaveData.PlacedStructure FindPlacedAt(Vector2Int cell)
        {
            foreach (var p in Layout.structures)
            {
                var cfg = catalog.FindById(p.structureId);
                var fp  = cfg != null ? cfg.footprint : Vector2Int.one;
                if (cell.x >= p.x && cell.x < p.x + fp.x &&
                    cell.y >= p.y && cell.y < p.y + fp.y)
                    return p;
            }
            return null;
        }

        // Buying stocks the inventory; it never places anything by itself.
        private void BuyTurret(SaveManager save, StructureConfig cfg)
        {
            if (!cfg.IsUnlocked(save.Data)) return;
            int cost = ScaledCost(cfg.macroCost, save.Data.GetOwnedCount(cfg.structureId));
            if (save.Data.macroResources < cost) return;

            save.Data.macroResources -= cost;
            save.Data.AddOwned(cfg.structureId, 1);
            save.Save();
        }

        // Placed structures of one category (turret vs wall) in the active layout.
        private int PlacedCategoryCount(StructureType type)
        {
            int n = 0;
            foreach (var p in Layout.structures)
            {
                var cfg = catalog.FindById(p.structureId);
                if (cfg != null && cfg.type == type) n++;
            }
            return n;
        }

        private bool CategoryCapReached(SaveManager save, StructureType type) =>
            type == StructureType.Turret
                ? PlacedCategoryCount(type) >= MaxTurretSlots(save.Data)
                : PlacedCategoryCount(type) >= MaxWallSlots(save.Data);

        // Placing consumes an inventory unit; no resources change hands.
        private void PlaceFromInventory(SaveManager save, Vector2Int cell)
        {
            var cfg = catalog.structures[_selectedPaletteIndex];
            if (cfg == null || !cfg.IsUnlocked(save.Data)) return;
            if (AvailableCount(save, cfg) <= 0) return;
            if (CategoryCapReached(save, cfg.type)) return;
            // Footprint must stay inside the designer grid (anchor is bottom-left).
            if (cell.x + cfg.footprint.x - 1 > GridExtent ||
                cell.y + cfg.footprint.y - 1 > GridExtent) return;
            if (!_grid.CanPlace(cell, cfg.footprint)) return;

            _grid.Place(cell, cfg.footprint);
            Layout.structures.Add(new SaveData.PlacedStructure { structureId = cfg.structureId, x = cell.x, y = cell.y });
            save.Save();
        }

        // "Selling" just lifts the unit off the grid — it stays owned.
        private void ReturnToInventory(SaveManager save, SaveData.PlacedStructure placed)
        {
            Layout.structures.Remove(placed);
            save.Save();
            RebuildGridFromSave();
        }

        private void ClearAll(SaveManager save)
        {
            Layout.structures.Clear();
            save.Save();
            RebuildGridFromSave();
        }
    }
}
