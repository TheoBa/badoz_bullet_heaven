using System;
using UnityEngine;

namespace BulletHeaven.Structures
{
    // v1 roster: Turret (shoots enemies) and Wall (cheap HP blocker).
    public enum StructureType { Turret, Wall }

    [CreateAssetMenu(fileName = "StructureConfig", menuName = "BulletHeaven/StructureConfig")]
    public class StructureConfig : ScriptableObject
    {
        [Header("Identity")]
        public string structureId;           // stable id used by save data
        public string displayName;
        [TextArea] public string description;
        public StructureType type = StructureType.Turret;

        [Header("Placement")]
        public Vector2Int footprint = Vector2Int.one;
        public int macroCost = 10;           // hub designer purchase price (macro-resources)
        [Tooltip("Tech id required before this appears in the designer palette (empty = always available)")]
        public string requiresTechId;
        public GameObject prefab;
        [Tooltip("Optional low-poly model prefab (Kenney/Quaternius) to swap in once sourced. Null = keep the sprite on `prefab` untouched.")]
        public GameObject modelOverride;

        public bool IsUnlocked(Core.SaveData data) =>
            string.IsNullOrEmpty(requiresTechId) || data.unlockedTechIds.Contains(requiresTechId);

        [Serializable]
        public class TierData
        {
            public float maxHP = 100f;
            [Tooltip("Scrap cost to upgrade INTO this tier (index 0 unused)")]
            public int upgradeScrapCost = 10;

            [Header("Turret only")]
            public float damage       = 8f;
            public float fireInterval = 0.8f;
            public float range        = 6f;
            public float bulletSpeed  = 10f;
        }

        public TierData[] tiers = { new TierData() };

        public int MaxTierIndex => tiers.Length - 1;

        public TierData GetTier(int index) => tiers[Mathf.Clamp(index, 0, MaxTierIndex)];
    }
}
