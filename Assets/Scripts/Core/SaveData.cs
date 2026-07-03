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
            public List<PlacedStructure> structures = new();
        }

        [Serializable]
        public class PlacedStructure
        {
            public string structureId;
            public int    x; // grid anchor cell, core at (0,0)
            public int    y;
        }

        public BaseLayout GetOrCreateLayout(string levelId)
        {
            var layout = baseLayouts.Find(l => l.levelId == levelId);
            if (layout == null)
            {
                layout = new BaseLayout { levelId = levelId };
                baseLayouts.Add(layout);
            }
            return layout;
        }
    }
}
