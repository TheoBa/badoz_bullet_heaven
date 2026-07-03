using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Grid;

namespace BulletHeaven.Structures
{
    // Spawns the hub-designed base layout around the core at run start.
    // Grid cell (0,0) is centered on the core; in-run changes never write back.
    public class BaseLayoutSpawner : MonoBehaviour
    {
        [SerializeField] private StructureCatalog catalog;
        [SerializeField] private float cellSize = 1.5f;

        // Runs spawn the layout of whichever encampment the hub selected.
        private string levelId =>
            SaveManager.Instance != null
                ? SaveManager.Instance.Data.selectedEncampmentId
                : SaveData.DefaultLevelId;

        void Start()
        {
            if (catalog == null) catalog = Resources.Load<StructureCatalog>("StructureCatalog");
            if (catalog == null || SaveManager.Instance == null) return;

            var data   = SaveManager.Instance.Data;
            int slot   = data.GetOrCreateEncampment(levelId).activeLoadoutSlot;
            var layout = data.GetOrCreateLayout(levelId, slot);
            if (layout.structures.Count == 0) return;

            Vector2 corePos = BaseCore.Instance != null
                ? (Vector2)BaseCore.Instance.transform.position
                : Vector2.zero;

            // Origin chosen so cell (0,0)'s center lands exactly on the core.
            var grid = new WorldGrid(cellSize, corePos - new Vector2(cellSize * 0.5f, cellSize * 0.5f));

            foreach (var placed in layout.structures)
            {
                var cfg = catalog.FindById(placed.structureId);
                if (cfg == null) continue;

                var anchor = new Vector2Int(placed.x, placed.y);
                var pos    = grid.FootprintCenter(anchor, cfg.footprint);
                var s      = StructureFactory.Spawn(cfg, pos, tierIndex: 0, parent: transform);
                if (s != null) s.GridAnchor = anchor;
            }

            WallBonds.Rebuild(); // bond adjacent walls + spawn connector visuals
        }
    }
}
