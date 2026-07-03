using NUnit.Framework;
using UnityEngine;
using BulletHeaven.Grid;

namespace BulletHeaven.Grid.Tests
{
    public class WorldGridTests
    {
        // --- Construction ---

        [Test]
        public void Constructor_RejectsNonPositiveCellSize()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldGrid(0f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldGrid(-1f));
        }

        // --- Coordinate conversion ---

        [Test]
        public void WorldToCell_MapsPositionsToCells()
        {
            var grid = new WorldGrid(1f);
            Assert.AreEqual(new Vector2Int(0, 0),  grid.WorldToCell(new Vector2(0.5f, 0.5f)));
            Assert.AreEqual(new Vector2Int(2, 3),  grid.WorldToCell(new Vector2(2.9f, 3.1f)));
        }

        [Test]
        public void WorldToCell_HandlesNegativeCoordinates()
        {
            var grid = new WorldGrid(1f);
            Assert.AreEqual(new Vector2Int(-1, -1), grid.WorldToCell(new Vector2(-0.1f, -0.9f)));
            Assert.AreEqual(new Vector2Int(-2, -2), grid.WorldToCell(new Vector2(-1.5f, -2f)));
        }

        [Test]
        public void WorldToCell_RespectsOrigin()
        {
            var grid = new WorldGrid(2f, new Vector2(10f, -10f));
            Assert.AreEqual(new Vector2Int(0, 0), grid.WorldToCell(new Vector2(11f, -9f)));
            Assert.AreEqual(new Vector2Int(-1, 5), grid.WorldToCell(new Vector2(9f, 0f)));
        }

        [Test]
        public void CellToWorld_ReturnsCellCenter()
        {
            var grid = new WorldGrid(2f);
            Assert.AreEqual(new Vector2(1f, 1f), grid.CellToWorld(new Vector2Int(0, 0)));
            Assert.AreEqual(new Vector2(-3f, 5f), grid.CellToWorld(new Vector2Int(-2, 2)));
        }

        [Test]
        public void CellToWorld_RoundTripsThroughWorldToCell()
        {
            var grid = new WorldGrid(1.5f, new Vector2(3f, 7f));
            var cell = new Vector2Int(4, -6);
            Assert.AreEqual(cell, grid.WorldToCell(grid.CellToWorld(cell)));
        }

        [Test]
        public void FootprintCenter_CentersMultiCellFootprints()
        {
            var grid = new WorldGrid(1f);
            // 2x2 at (0,0) covers cells (0,0)-(1,1) → center (1,1)
            Assert.AreEqual(new Vector2(1f, 1f), grid.FootprintCenter(new Vector2Int(0, 0), new Vector2Int(2, 2)));
        }

        // --- Placement & occupancy ---

        [Test]
        public void Place_OccupiesEveryCoveredCell()
        {
            var grid = new WorldGrid(1f);
            int id = grid.Place(new Vector2Int(1, 1), new Vector2Int(2, 3));

            Assert.Greater(id, 0);
            for (int x = 1; x <= 2; x++)
                for (int y = 1; y <= 3; y++)
                    Assert.IsTrue(grid.IsOccupied(new Vector2Int(x, y)), $"cell ({x},{y}) should be occupied");

            Assert.IsFalse(grid.IsOccupied(new Vector2Int(0, 0)));
            Assert.IsFalse(grid.IsOccupied(new Vector2Int(3, 1)));
        }

        [Test]
        public void Place_RejectsOverlap()
        {
            var grid = new WorldGrid(1f);
            grid.Place(new Vector2Int(0, 0), new Vector2Int(2, 2));

            Assert.IsFalse(grid.CanPlace(new Vector2Int(1, 1), new Vector2Int(1, 1)));
            Assert.AreEqual(-1, grid.Place(new Vector2Int(1, 1), new Vector2Int(2, 2)));
            Assert.AreEqual(1, grid.Placements.Count);
        }

        [Test]
        public void Place_AllowsAdjacentPlacements()
        {
            var grid = new WorldGrid(1f);
            grid.Place(new Vector2Int(0, 0), new Vector2Int(2, 2));
            Assert.AreNotEqual(-1, grid.Place(new Vector2Int(2, 0), new Vector2Int(1, 1)));
        }

        [Test]
        public void CanPlace_RejectsInvalidFootprints()
        {
            var grid = new WorldGrid(1f);
            Assert.IsFalse(grid.CanPlace(Vector2Int.zero, new Vector2Int(0, 1)));
            Assert.IsFalse(grid.CanPlace(Vector2Int.zero, new Vector2Int(1, -1)));
        }

        [Test]
        public void TryGetOccupant_ReturnsPlacementId()
        {
            var grid = new WorldGrid(1f);
            int id = grid.Place(new Vector2Int(5, 5), new Vector2Int(1, 2));

            Assert.IsTrue(grid.TryGetOccupant(new Vector2Int(5, 6), out int found));
            Assert.AreEqual(id, found);
            Assert.IsFalse(grid.TryGetOccupant(new Vector2Int(4, 5), out _));
        }

        [Test]
        public void Remove_FreesAllCoveredCells()
        {
            var grid = new WorldGrid(1f);
            int id = grid.Place(new Vector2Int(0, 0), new Vector2Int(2, 2));

            Assert.IsTrue(grid.Remove(id));
            Assert.IsFalse(grid.IsOccupied(new Vector2Int(0, 0)));
            Assert.IsFalse(grid.IsOccupied(new Vector2Int(1, 1)));
            Assert.IsTrue(grid.CanPlace(new Vector2Int(0, 0), new Vector2Int(2, 2)));
            Assert.AreEqual(0, grid.Placements.Count);
        }

        [Test]
        public void Remove_UnknownIdReturnsFalse()
        {
            var grid = new WorldGrid(1f);
            Assert.IsFalse(grid.Remove(42));
        }

        [Test]
        public void PlacementIds_AreUniqueAndNotReused()
        {
            var grid = new WorldGrid(1f);
            int a = grid.Place(new Vector2Int(0, 0), Vector2Int.one);
            grid.Remove(a);
            int b = grid.Place(new Vector2Int(0, 0), Vector2Int.one);
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void Clear_RemovesEverything()
        {
            var grid = new WorldGrid(1f);
            grid.Place(new Vector2Int(0, 0), new Vector2Int(3, 3));
            grid.Clear();
            Assert.AreEqual(0, grid.Placements.Count);
            Assert.IsFalse(grid.IsOccupied(new Vector2Int(1, 1)));
        }

        [Test]
        public void TryGetPlacement_ReturnsStoredData()
        {
            var grid = new WorldGrid(1f);
            var anchor = new Vector2Int(2, 3);
            var size   = new Vector2Int(2, 1);
            int id = grid.Place(anchor, size);

            Assert.IsTrue(grid.TryGetPlacement(id, out var p));
            Assert.AreEqual(anchor, p.Anchor);
            Assert.AreEqual(size, p.Footprint);
        }

        // --- Adjacency (wall bonding) ---

        [Test]
        public void GetAdjacentPlacements_FindsOrthogonalNeighbors()
        {
            var grid = new WorldGrid(1f);
            int center = grid.Place(new Vector2Int(0, 0), Vector2Int.one);
            int right  = grid.Place(new Vector2Int(1, 0), Vector2Int.one);
            int above  = grid.Place(new Vector2Int(0, 1), Vector2Int.one);

            var adjacent = grid.GetAdjacentPlacements(center);
            CollectionAssert.AreEquivalent(new[] { right, above }, adjacent);
        }

        [Test]
        public void GetAdjacentPlacements_IgnoresDiagonalsAndDistant()
        {
            var grid = new WorldGrid(1f);
            int center = grid.Place(new Vector2Int(0, 0), Vector2Int.one);
            grid.Place(new Vector2Int(1, 1), Vector2Int.one);  // diagonal
            grid.Place(new Vector2Int(3, 0), Vector2Int.one);  // distant

            Assert.IsEmpty(grid.GetAdjacentPlacements(center));
        }

        [Test]
        public void GetAdjacentPlacements_MultiCellFootprintTouchesAlongEdge()
        {
            var grid = new WorldGrid(1f);
            int wide = grid.Place(new Vector2Int(0, 0), new Vector2Int(3, 1));
            int atEnd = grid.Place(new Vector2Int(3, 0), Vector2Int.one);
            int onTop = grid.Place(new Vector2Int(2, 1), Vector2Int.one);

            var adjacent = grid.GetAdjacentPlacements(wide);
            CollectionAssert.AreEquivalent(new[] { atEnd, onTop }, adjacent);

            // Symmetric from the 1x1 side, and never contains the querying id.
            CollectionAssert.AreEquivalent(new[] { wide }, grid.GetAdjacentPlacements(atEnd));
        }

        [Test]
        public void GetAdjacentPlacements_UnknownIdReturnsEmpty()
        {
            var grid = new WorldGrid(1f);
            Assert.IsEmpty(grid.GetAdjacentPlacements(1234));
        }
    }
}
