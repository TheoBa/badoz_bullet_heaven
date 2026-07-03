using System;
using System.Collections.Generic;

namespace BulletHeaven.Core
{
    [Serializable]
    public class SaveData
    {
        public const string DefaultLevelId = "arena1";

        public int macroResources;
        public int passiveTreePoints;
        public int unlockedTiers = 1;
        // Hub lives upgrade: 0 = locked (v0 behavior — death ends the run).
        // Each level bought = one respawn-at-base per run.
        public int livesPurchased;
        public List<PassiveAllocation> passiveTreeAllocations = new();

        // v1.1: hero points are a second, denser meta currency funding the hero
        // tree. Earned only on the FIRST kill of each boss type, ever — the
        // ledger below prevents repeat grants across runs and encampments.
        public int heroPoints;
        public List<string> defeatedBossIds = new();

        // v1.1: hero-tree spends (same shape as the passive tree allocations).
        public List<PassiveAllocation> heroTreeAllocations = new();

        // v1.1: tech unlocks gate which StructureConfigs the designer palette shows.
        public List<string> unlockedTechIds = new();

        // v1.1: purchasable base-designer capacity upgrades (hub sinks).
        public int gridExtentLevel;
        public int turretSlotLevel;
        public int wallSlotLevel;

        // v1.1: turret inventory — buying and placing are decoupled. Units live
        // here until placed into a layout; selling returns them here.
        public List<OwnedTurret> ownedTurrets = new();

        // v1.1: global per-structure-type property upgrades (hub research sink).
        public List<TurretUpgradeTier> turretUpgradeTiers = new();

        // v1.1: per-encampment campaign state (idle income + progression).
        public List<EncampmentState> encampments = new();

        // v1.1: which encampment the hub currently targets — drives the base
        // designer, layout spawner, and the run's tier/bestiary resolution.
        public string selectedEncampmentId = DefaultLevelId;

        // Base layouts designed in the hub, keyed by level. v1 ships one arena,
        // but the schema supports several.
        public List<BaseLayout> baseLayouts = new();

        // JsonUtility can't serialize Dictionary directly, hence the list-of-pairs shape.
        [Serializable]
        public class PassiveAllocation
        {
            public string nodeId;
            public int    points;
        }

        [Serializable]
        public class BaseLayout
        {
            public string levelId = DefaultLevelId;
            public int    loadoutSlot; // 0-2: three concurrent loadouts per level
            public List<PlacedStructure> structures = new();
        }

        [Serializable]
        public class OwnedTurret
        {
            public string structureId;
            public int    count;
        }

        [Serializable]
        public class TurretUpgradeTier
        {
            public string structureId;
            public int    tierLevel;
        }

        [Serializable]
        public class EncampmentState
        {
            public string encampmentId;
            public int    maxWaveCleared;
            public long   lastIdleCollectionUtcTicks;
            public int    activeLoadoutSlot; // which of the 3 loadouts runs use
        }

        [Serializable]
        public class PlacedStructure
        {
            public string structureId;
            public int    x; // grid anchor cell, core at (0,0)
            public int    y;
        }

        public const int LoadoutSlots = 3;

        // Old saves carry slot-0 layouts only, which this resolves fine.
        public BaseLayout GetOrCreateLayout(string levelId) => GetOrCreateLayout(levelId, 0);

        public BaseLayout GetOrCreateLayout(string levelId, int loadoutSlot)
        {
            var layout = baseLayouts.Find(l => l.levelId == levelId && l.loadoutSlot == loadoutSlot);
            if (layout == null)
            {
                layout = new BaseLayout { levelId = levelId, loadoutSlot = loadoutSlot };
                baseLayouts.Add(layout);
            }
            return layout;
        }

        // --- v1.1 accessors (list-of-pairs lookups, same JsonUtility-friendly shape) ---

        public int GetOwnedCount(string structureId)
        {
            var entry = ownedTurrets.Find(o => o.structureId == structureId);
            return entry?.count ?? 0;
        }

        public void AddOwned(string structureId, int delta)
        {
            var entry = ownedTurrets.Find(o => o.structureId == structureId);
            if (entry == null)
            {
                entry = new OwnedTurret { structureId = structureId };
                ownedTurrets.Add(entry);
            }
            entry.count = Math.Max(0, entry.count + delta);
        }

        public int GetTurretUpgradeTier(string structureId)
        {
            var entry = turretUpgradeTiers.Find(t => t.structureId == structureId);
            return entry?.tierLevel ?? 0;
        }

        public void SetTurretUpgradeTier(string structureId, int tierLevel)
        {
            var entry = turretUpgradeTiers.Find(t => t.structureId == structureId);
            if (entry == null)
            {
                entry = new TurretUpgradeTier { structureId = structureId };
                turretUpgradeTiers.Add(entry);
            }
            entry.tierLevel = tierLevel;
        }

        public EncampmentState GetOrCreateEncampment(string encampmentId)
        {
            var state = encampments.Find(e => e.encampmentId == encampmentId);
            if (state == null)
            {
                state = new EncampmentState { encampmentId = encampmentId };
                encampments.Add(state);
            }
            return state;
        }
    }
}
