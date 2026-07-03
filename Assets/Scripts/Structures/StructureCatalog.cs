using UnityEngine;

namespace BulletHeaven.Structures
{
    // All placeable structures. The hub designer lists these; save data
    // resolves layouts back to configs through structureId.
    [CreateAssetMenu(fileName = "StructureCatalog", menuName = "BulletHeaven/StructureCatalog")]
    public class StructureCatalog : ScriptableObject
    {
        public StructureConfig[] structures;

        public StructureConfig FindById(string structureId)
        {
            foreach (var s in structures)
                if (s != null && s.structureId == structureId) return s;
            return null;
        }
    }
}
