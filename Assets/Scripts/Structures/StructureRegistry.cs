using System.Collections.Generic;
using UnityEngine;

namespace BulletHeaven.Structures
{
    // Registry of attackable structures (base core, towers, walls…).
    // Siege enemies query it to pick their nearest target.
    public static class StructureRegistry
    {
        private static readonly List<Component> _structures = new();

        public static IReadOnlyList<Component> All => _structures;

        public static void Register(Component structure)
        {
            if (structure != null && !_structures.Contains(structure))
                _structures.Add(structure);
        }

        public static void Unregister(Component structure) => _structures.Remove(structure);

        public static Component NearestTo(Vector2 position)
        {
            Component nearest = null;
            float best = float.MaxValue;

            for (int i = _structures.Count - 1; i >= 0; i--)
            {
                var s = _structures[i];
                if (s == null) { _structures.RemoveAt(i); continue; } // destroyed without unregistering

                float d = ((Vector2)s.transform.position - position).sqrMagnitude;
                if (d < best) { best = d; nearest = s; }
            }
            return nearest;
        }
    }
}
