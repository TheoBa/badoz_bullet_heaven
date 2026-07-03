using System;
using System.Collections.Generic;
using UnityEngine;

namespace BulletHeaven.Grid
{
    // Pure-logic placement grid: square cells anchored at a world-space origin.
    // Foundation for both the hub base designer and in-run structure placement.
    // No Unity scene dependencies — fully testable in edit mode.
    public class WorldGrid
    {
        public float   CellSize { get; }
        public Vector2 Origin   { get; }

        private readonly Dictionary<Vector2Int, int>       _occupancy  = new(); // cell → placement id
        private readonly Dictionary<int, GridPlacement>    _placements = new();
        private int _nextId = 1;

        public IReadOnlyDictionary<int, GridPlacement> Placements => _placements;

        public WorldGrid(float cellSize, Vector2 origin = default)
        {
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize));
            CellSize = cellSize;
            Origin   = origin;
        }

        // --- Coordinate conversion ---

        public Vector2Int WorldToCell(Vector2 world)
        {
            Vector2 local = world - Origin;
            return new Vector2Int(
                Mathf.FloorToInt(local.x / CellSize),
                Mathf.FloorToInt(local.y / CellSize));
        }

        // Center of the cell in world space.
        public Vector2 CellToWorld(Vector2Int cell) =>
            Origin + new Vector2((cell.x + 0.5f) * CellSize, (cell.y + 0.5f) * CellSize);

        // Center of a footprint (e.g. a 2x2 structure's visual position).
        public Vector2 FootprintCenter(Vector2Int anchor, Vector2Int footprint) =>
            Origin + new Vector2(
                (anchor.x + footprint.x * 0.5f) * CellSize,
                (anchor.y + footprint.y * 0.5f) * CellSize);

        // --- Occupancy & placement ---

        public bool IsOccupied(Vector2Int cell) => _occupancy.ContainsKey(cell);

        public bool TryGetOccupant(Vector2Int cell, out int placementId) =>
            _occupancy.TryGetValue(cell, out placementId);

        public bool TryGetPlacement(int placementId, out GridPlacement placement) =>
            _placements.TryGetValue(placementId, out placement);

        // A footprint is placeable when every covered cell is free.
        public bool CanPlace(Vector2Int anchor, Vector2Int footprint)
        {
            if (footprint.x < 1 || footprint.y < 1) return false;
            for (int x = 0; x < footprint.x; x++)
                for (int y = 0; y < footprint.y; y++)
                    if (IsOccupied(new Vector2Int(anchor.x + x, anchor.y + y)))
                        return false;
            return true;
        }

        // Returns the new placement id, or -1 when the area is not placeable.
        public int Place(Vector2Int anchor, Vector2Int footprint)
        {
            if (!CanPlace(anchor, footprint)) return -1;

            int id = _nextId++;
            _placements[id] = new GridPlacement(anchor, footprint);
            for (int x = 0; x < footprint.x; x++)
                for (int y = 0; y < footprint.y; y++)
                    _occupancy[new Vector2Int(anchor.x + x, anchor.y + y)] = id;
            return id;
        }

        // Distinct placements occupying any 4-neighbor cell of the given footprint
        // (the footprint's own cells never count). Basis for wall bonding.
        public HashSet<int> GetAdjacentPlacements(Vector2Int anchor, Vector2Int footprint)
        {
            var result = new HashSet<int>();
            for (int x = 0; x < footprint.x; x++)
                for (int y = 0; y < footprint.y; y++)
                {
                    var cell = new Vector2Int(anchor.x + x, anchor.y + y);
                    AddOccupantIfForeign(result, new Vector2Int(cell.x + 1, cell.y), anchor, footprint);
                    AddOccupantIfForeign(result, new Vector2Int(cell.x - 1, cell.y), anchor, footprint);
                    AddOccupantIfForeign(result, new Vector2Int(cell.x, cell.y + 1), anchor, footprint);
                    AddOccupantIfForeign(result, new Vector2Int(cell.x, cell.y - 1), anchor, footprint);
                }
            return result;
        }

        public HashSet<int> GetAdjacentPlacements(int placementId) =>
            _placements.TryGetValue(placementId, out var p)
                ? GetAdjacentPlacements(p.Anchor, p.Footprint)
                : new HashSet<int>();

        private void AddOccupantIfForeign(HashSet<int> result, Vector2Int cell, Vector2Int anchor, Vector2Int footprint)
        {
            // Cells inside the footprint belong to the querying placement itself.
            if (cell.x >= anchor.x && cell.x < anchor.x + footprint.x &&
                cell.y >= anchor.y && cell.y < anchor.y + footprint.y) return;
            if (_occupancy.TryGetValue(cell, out int id)) result.Add(id);
        }

        public bool Remove(int placementId)
        {
            if (!_placements.TryGetValue(placementId, out var p)) return false;

            _placements.Remove(placementId);
            for (int x = 0; x < p.Footprint.x; x++)
                for (int y = 0; y < p.Footprint.y; y++)
                    _occupancy.Remove(new Vector2Int(p.Anchor.x + x, p.Anchor.y + y));
            return true;
        }

        public void Clear()
        {
            _occupancy.Clear();
            _placements.Clear();
        }
    }

    public readonly struct GridPlacement
    {
        public Vector2Int Anchor    { get; }
        public Vector2Int Footprint { get; }

        public GridPlacement(Vector2Int anchor, Vector2Int footprint)
        {
            Anchor    = anchor;
            Footprint = footprint;
        }
    }
}
