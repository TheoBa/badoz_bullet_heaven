using System;
using UnityEngine;
using BulletHeaven.Audio;
using BulletHeaven.Core;

namespace BulletHeaven.Structures
{
    // Placeable base building block: HP, damage intake, upgrade tiers, grid footprint.
    // Registers with StructureRegistry so siege enemies target it.
    public class StructureBase : MonoBehaviour, IDamageable
    {
        [SerializeField] protected StructureConfig config;
        [SerializeField] protected GameObject      upgradePuffPrefab;

        public StructureConfig Config      => config;
        public int             TierIndex   { get; private set; }

        // Global per-type research multiplier (hub sink into SaveData.turretUpgradeTiers):
        // +10% HP and damage per level, applied atop the per-instance TierData values.
        public int GlobalUpgradeTier =>
            config != null && SaveManager.Instance != null
                ? SaveManager.Instance.Data.GetTurretUpgradeTier(config.structureId)
                : 0;
        public float GlobalUpgradeMultiplier => 1f + 0.10f * GlobalUpgradeTier;

        public float MaxHP =>
            config != null ? config.GetTier(TierIndex).maxHP * GlobalUpgradeMultiplier : 1f;
        public float           CurrentHP   { get; private set; }
        public bool            IsDestroyed { get; private set; }

        // Grid anchor cell this structure occupies (set by whatever placed it).
        public Vector2Int GridAnchor { get; set; }

        public event Action<StructureBase> OnDamaged;
        public event Action<StructureBase> OnStructureDestroyed;

        protected virtual void Awake()
        {
            if (config != null) CurrentHP = MaxHP;
        }

        protected virtual void OnEnable()
        {
            StructureRegistry.Register(this);
            if (config != null && config.type == StructureType.Wall) WallBonds.MarkDirty();
            World.NavMeshController2D.MarkDirty(); // walkable surface changed
        }

        protected virtual void OnDisable()
        {
            StructureRegistry.Unregister(this);
            if (config != null && config.type == StructureType.Wall) WallBonds.MarkDirty();
            World.NavMeshController2D.MarkDirty();
        }

        // For runtime-spawned structures (designer layout instantiation, build phase).
        public void Init(StructureConfig cfg, int tierIndex = 0)
        {
            config    = cfg;
            TierIndex = Mathf.Clamp(tierIndex, 0, cfg.MaxTierIndex);
            CurrentHP = MaxHP;
        }

        public bool TakeDamage(float amount, HitInfo hitInfo = default)
        {
            if (IsDestroyed) return false;

            // Bonded walls share the hit: damage splits evenly across the group.
            if (config != null && config.type == StructureType.Wall)
            {
                var group = WallBonds.GroupOf(this);
                if (group != null && group.Count > 1)
                {
                    bool  anyDied = false;
                    float share   = amount / group.Count;
                    foreach (var wall in group.ToArray()) // deaths mutate the group
                        if (wall != null && !wall.IsDestroyed)
                            anyDied |= wall.ApplyDamageLocal(share);
                    return anyDied;
                }
            }

            return ApplyDamageLocal(amount);
        }

        private bool ApplyDamageLocal(float amount)
        {
            if (IsDestroyed) return false;

            CurrentHP = Mathf.Max(0f, CurrentHP - amount);
            OnDamaged?.Invoke(this);

            if (CurrentHP <= 0f)
            {
                IsDestroyed = true;
                OnStructureDestroyed?.Invoke(this);
                Destroy(gameObject);
                return true;
            }
            return false;
        }

        public void Repair(float amount)
        {
            if (IsDestroyed) return;
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        }

        public float MissingHP => MaxHP - CurrentHP;

        // --- Upgrades ---

        public bool CanUpgrade => config != null && TierIndex < config.MaxTierIndex;

        public int NextUpgradeScrapCost =>
            CanUpgrade ? config.tiers[TierIndex + 1].upgradeScrapCost : 0;

        public virtual void Upgrade()
        {
            if (!CanUpgrade) return;
            TierIndex++;
            CurrentHP = MaxHP; // upgrading rebuilds the structure to full
            transform.localScale *= 1.12f; // placeholder tier feedback
            if (upgradePuffPrefab != null) Instantiate(upgradePuffPrefab, transform.position, Quaternion.identity);
            AudioManager.Instance?.PlaySfx(SfxId.Build);
        }
    }
}
