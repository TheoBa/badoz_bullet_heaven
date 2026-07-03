using UnityEngine;

namespace BulletHeaven.Structures
{
    // Spawns structure prefabs at world positions. Used by the run-start layout
    // instantiation and (later) build-phase placement.
    public static class StructureFactory
    {
        public static StructureBase Spawn(StructureConfig config, Vector3 worldPos, int tierIndex = 0, Transform parent = null)
        {
            if (config == null || config.prefab == null) return null;

            var go = Object.Instantiate(config.prefab, worldPos, Quaternion.identity, parent);
            var structure = go.GetComponent<StructureBase>();
            if (structure == null)
            {
                Object.Destroy(go);
                return null;
            }
            structure.Init(config, tierIndex);
            return structure;
        }
    }
}
