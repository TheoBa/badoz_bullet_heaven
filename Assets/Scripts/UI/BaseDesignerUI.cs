using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Grid;
using BulletHeaven.Structures;

namespace BulletHeaven.UI
{
    // Hub base designer: tap-a-cell grid placement around the core, purchased
    // with macro-resources. Selling refunds the full price (free respec, same
    // philosophy as the passive tree). Layout persists in SaveData per level.
    public class BaseDesignerUI : MonoBehaviour
    {
        // Cells from -Extent..+Extent on both axes; core sits at (0,0).
        private const int GridExtent = 4;

        [SerializeField] private StructureCatalog catalog;
        [SerializeField] private string levelId = SaveData.DefaultLevelId;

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

        private SaveData.BaseLayout Layout => SaveManager.Instance.Data.GetOrCreateLayout(levelId);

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
        }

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
                      $"Resources: {save.Data.macroResources}    (tap empty cell to place, tap structure to sell)", _infoStyle);

            DrawPalette(save);
            DrawGrid(save);
            DrawFooter(save);
        }

        private void DrawPalette(SaveManager save)
        {
            _paletteStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };
            _paletteStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.022f);

            float x = Screen.width * 0.03f;
            float w = Screen.width * 0.18f;
            float h = Screen.height * 0.09f;

            for (int i = 0; i < catalog.structures.Length; i++)
            {
                var cfg = catalog.structures[i];
                var rect = MobileUI.EnsureMinSize(new Rect(x, Screen.height * (0.16f + i * 0.105f), w, h));

                bool selected = _selectedPaletteIndex == i;
                GUI.backgroundColor = selected ? new Color(0.4f, 0.9f, 0.5f) : Color.white;
                string size = cfg.footprint == Vector2Int.one ? "" : $"  [{cfg.footprint.x}x{cfg.footprint.y}]";
                if (GUI.Button(rect, $"{cfg.displayName}{size}\ncost {cfg.macroCost}", _paletteStyle))
                    _selectedPaletteIndex = i;
                GUI.backgroundColor = Color.white;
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

                        GUI.backgroundColor = cfg != null && cfg.type == StructureType.Turret
                            ? new Color(0.35f, 0.8f, 0.4f)
                            : new Color(0.6f, 0.6f, 0.65f);
                        if (GUI.Button(placedRect, cfg != null ? cfg.displayName.Substring(0, 1) : "?", _cellStyle))
                            Sell(save, placed);
                        GUI.backgroundColor = Color.white;
                    }
                    else
                    {
                        if (GUI.Button(rect, "", _cellStyle))
                            TryPlace(save, cell);
                    }
                }
            }
        }

        private void DrawFooter(SaveManager save)
        {
            _paletteStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };

            var clearRect = MobileUI.EnsureMinSize(new Rect(Screen.width * 0.03f, Screen.height * 0.75f,
                                                            Screen.width * 0.18f, Screen.height * 0.08f));
            if (GUI.Button(clearRect, "Clear All\n(full refund)", _paletteStyle))
                ClearAll(save);

            var backRect = MobileUI.EnsureMinSize(new Rect(Screen.width * 0.03f, Screen.height * 0.87f,
                                                           Screen.width * 0.18f, Screen.height * 0.08f));
            if (GUI.Button(backRect, "Back", _paletteStyle))
                Close();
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

        private void TryPlace(SaveManager save, Vector2Int cell)
        {
            var cfg = catalog.structures[_selectedPaletteIndex];
            if (cfg == null) return;
            if (save.Data.macroResources < cfg.macroCost) return;
            // Footprint must stay inside the designer grid (anchor is bottom-left).
            if (cell.x + cfg.footprint.x - 1 > GridExtent ||
                cell.y + cfg.footprint.y - 1 > GridExtent) return;
            if (!_grid.CanPlace(cell, cfg.footprint)) return;

            _grid.Place(cell, cfg.footprint);
            save.Data.macroResources -= cfg.macroCost;
            Layout.structures.Add(new SaveData.PlacedStructure { structureId = cfg.structureId, x = cell.x, y = cell.y });
            save.Save();
        }

        private void Sell(SaveManager save, SaveData.PlacedStructure placed)
        {
            var cfg = catalog.FindById(placed.structureId);
            if (cfg != null) save.Data.macroResources += cfg.macroCost; // full refund
            Layout.structures.Remove(placed);
            save.Save();
            RebuildGridFromSave();
        }

        private void ClearAll(SaveManager save)
        {
            foreach (var p in Layout.structures)
            {
                var cfg = catalog.FindById(p.structureId);
                if (cfg != null) save.Data.macroResources += cfg.macroCost;
            }
            Layout.structures.Clear();
            save.Save();
            RebuildGridFromSave();
        }
    }
}
