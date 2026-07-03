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

            // Multi-cell structures stretch their visual/collider to cover the footprint.
            if (config.footprint != Vector2Int.one)
                go.transform.localScale = Vector3.Scale(
                    go.transform.localScale,
                    new Vector3(config.footprint.x, config.footprint.y, 1f));

            return structure;
        }
    }
}
