using System.Collections.Generic;
using UnityEngine;

namespace BulletHeaven.Structures
{
    // Grid-adjacent walls bond into a group: incoming damage splits evenly
    // across the group (a shared HP pool, v1.1 scope) and members render a
    // connector sprite between them. Groups recompute lazily after any wall
    // spawns or dies (MarkDirty) so mid-run destruction never desyncs them.
    public static class WallBonds
    {
        private static readonly Dictionary<StructureBase, List<StructureBase>> _groupOf = new();
        private static readonly List<GameObject> _connectors = new();
        private static bool _dirty;

        public static void MarkDirty() => _dirty = true;

        public static List<StructureBase> GroupOf(StructureBase wall)
        {
            if (_dirty) Rebuild();
            return _groupOf.TryGetValue(wall, out var group) ? group : null;
        }

        public static void Rebuild()
        {
            _dirty = false;
            _groupOf.Clear();
            foreach (var c in _connectors)
                if (c != null) Object.Destroy(c);
            _connectors.Clear();

            // Collect live walls; bond by grid anchor 4-adjacency (walls are 1x1).
            var walls = new List<StructureBase>();
            var byCell = new Dictionary<Vector2Int, StructureBase>();
            foreach (var c in StructureRegistry.All)
            {
                if (c is not StructureBase s || s == null || s.IsDestroyed) continue;
                if (s.Config == null || s.Config.type != StructureType.Wall) continue;
                walls.Add(s);
                byCell[s.GridAnchor] = s;
            }

            var visited = new HashSet<StructureBase>();
            foreach (var wall in walls)
            {
                if (visited.Contains(wall)) continue;

                // Flood-fill one bonded group.
                var group = new List<StructureBase>();
                var queue = new Queue<StructureBase>();
                queue.Enqueue(wall);
                visited.Add(wall);
                while (queue.Count > 0)
                {
                    var w = queue.Dequeue();
                    group.Add(w);
                    foreach (var dir in Neighbors)
                    {
                        if (!byCell.TryGetValue(w.GridAnchor + dir, out var n) || visited.Contains(n)) continue;
                        visited.Add(n);
                        queue.Enqueue(n);
                    }
                }

                if (group.Count > 1)
                    foreach (var w in group)
                        _groupOf[w] = group;
            }

            // Connectors for EVERY adjacent pair (not just traversal edges), so
            // loops of walls render fully bonded. Right/up only avoids doubles.
            foreach (var wall in walls)
            {
                if (byCell.TryGetValue(wall.GridAnchor + Vector2Int.right, out var r)) SpawnConnector(wall, r);
                if (byCell.TryGetValue(wall.GridAnchor + Vector2Int.up,    out var u)) SpawnConnector(wall, u);
            }
        }

        private static readonly Vector2Int[] Neighbors =
            { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        // Thin bar spanning the gap between two bonded walls' centers.
        private static void SpawnConnector(StructureBase a, StructureBase b)
        {
            var srcSr = a.GetComponentInChildren<SpriteRenderer>();
            if (srcSr == null || srcSr.sprite == null) return;

            Vector3 pa = a.transform.position, pb = b.transform.position;
            var go = new GameObject("WallBondConnector");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite       = srcSr.sprite;
            sr.color        = new Color(0.5f, 0.55f, 0.65f, 1f);
            sr.sortingOrder = srcSr.sortingOrder - 1;

            go.transform.position = (pa + pb) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.right, (pb - pa).normalized);

            // Scale so the bar spans the full center distance at ~35% wall thickness.
            Vector2 spriteSize = srcSr.sprite.bounds.size;
            float   len        = (pb - pa).magnitude;
            float   thickness  = srcSr.bounds.size.y * 0.35f;
            go.transform.localScale = new Vector3(len / spriteSize.x, thickness / spriteSize.y, 1f);

            _connectors.Add(go);
        }
    }
}
