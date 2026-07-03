using System;
using System.IO;
using UnityEngine;
using BulletHeaven.Meta;
using BulletHeaven.Player;

namespace BulletHeaven.Core
{
    // Persists cross-run meta-progression to disk. Not run-scoped — DontDestroyOnLoad.
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        private static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

        public SaveData Data { get; private set; }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Load();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) Save();
        }

        void OnApplicationQuit() => Save();

        public void Load()
        {
            if (File.Exists(SavePath))
            {
                try
                {
                    Data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"SaveManager: failed to read save file, starting fresh. {e.Message}");
                }
            }
            Data ??= new SaveData();
        }

        public void Save()
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(Data, prettyPrint: true));
        }

        public bool IsNodeOwned(string nodeId) =>
            Data.passiveTreeAllocations.Exists(a => a.nodeId == nodeId);

        public bool CanPurchase(PassiveTreeData tree, string nodeId)
        {
            var node = tree.FindNode(nodeId);
            if (node == null || IsNodeOwned(nodeId)) return false;
            if (Data.macroResources < node.cost) return false;

            if (node.tier > 1)
            {
                var prevNode = tree.FindByStatTier(node.stat, node.tier - 1);
                if (prevNode == null || !IsNodeOwned(prevNode.nodeId)) return false;
            }
            return true;
        }

        public bool PurchaseNode(PassiveTreeData tree, string nodeId)
        {
            if (!CanPurchase(tree, nodeId)) return false;
            var node = tree.FindNode(nodeId);

            Data.macroResources -= node.cost;
            Data.passiveTreeAllocations.Add(new SaveData.PassiveAllocation { nodeId = nodeId, points = 1 });
            Save();
            return true;
        }

        // Free respec: refunds every spent resource and clears all allocations.
        public void ResetPassiveTree(PassiveTreeData tree)
        {
            int refund = 0;
            foreach (var alloc in Data.passiveTreeAllocations)
            {
                var node = tree.FindNode(alloc.nodeId);
                if (node != null) refund += node.cost;
            }

            Data.macroResources += refund;
            Data.passiveTreeAllocations.Clear();
            Save();
        }

        // --- Lives upgrade (hub-gated respawn) ---

        public const int MaxLives = 3;

        public int NextLifeCost => 50 * (Data.livesPurchased + 1); // 50, 100, 150

        public bool CanPurchaseLife =>
            Data.livesPurchased < MaxLives && Data.macroResources >= NextLifeCost;

        public bool PurchaseLife()
        {
            if (!CanPurchaseLife) return false;
            Data.macroResources -= NextLifeCost;
            Data.livesPurchased++;
            Save();
            return true;
        }

        // --- Hero tree (spent with heroPoints from boss first-kills) ---

        public bool IsHeroNodeOwned(string nodeId) =>
            Data.heroTreeAllocations.Exists(a => a.nodeId == nodeId);

        public bool CanPurchaseHeroNode(HeroTreeData tree, string nodeId)
        {
            var node = tree.FindNode(nodeId);
            if (node == null || IsHeroNodeOwned(nodeId)) return false;
            if (Data.heroPoints < node.costHeroPoints) return false;

            // Explicit graph: owning ANY listed prerequisite unlocks the node.
            if (node.prerequisiteNodeIds != null && node.prerequisiteNodeIds.Length > 0)
            {
                foreach (var prereq in node.prerequisiteNodeIds)
                    if (IsHeroNodeOwned(prereq)) return true;
                return false;
            }
            return true;
        }

        public bool PurchaseHeroNode(HeroTreeData tree, string nodeId)
        {
            if (!CanPurchaseHeroNode(tree, nodeId)) return false;
            var node = tree.FindNode(nodeId);

            Data.heroPoints -= node.costHeroPoints;
            Data.heroTreeAllocations.Add(new SaveData.PassiveAllocation { nodeId = nodeId, points = 1 });
            Save();
            return true;
        }

        public float GetHeroBonus(HeroTreeData tree, StatType stat)
        {
            float total = 0f;
            foreach (var alloc in Data.heroTreeAllocations)
            {
                var node = tree.FindNode(alloc.nodeId);
                if (node != null && node.stat == stat) total += node.statDelta;
            }
            return total;
        }

        // --- Base capacity upgrades (v1.1 hub sinks) ---

        public const int MaxGridExtentLevel = 6; // extent 4 → 10 (up to 21x21 cells)
        public const int MaxTurretSlotLevel = 8; // 4 → 20 turret slots
        public const int MaxWallSlotLevel   = 8; // 10 → 50 wall slots

        public int NextGridExtentCost => 75 * (Data.gridExtentLevel + 1);
        public int NextTurretSlotCost => 60 * (Data.turretSlotLevel + 1);
        public int NextWallSlotCost   => 40 * (Data.wallSlotLevel + 1);

        public bool CanPurchaseGridExtent =>
            Data.gridExtentLevel < MaxGridExtentLevel && Data.macroResources >= NextGridExtentCost;
        public bool CanPurchaseTurretSlot =>
            Data.turretSlotLevel < MaxTurretSlotLevel && Data.macroResources >= NextTurretSlotCost;
        public bool CanPurchaseWallSlot =>
            Data.wallSlotLevel < MaxWallSlotLevel && Data.macroResources >= NextWallSlotCost;

        public bool PurchaseGridExtent()
        {
            if (!CanPurchaseGridExtent) return false;
            Data.macroResources -= NextGridExtentCost;
            Data.gridExtentLevel++;
            Save();
            return true;
        }

        public bool PurchaseTurretSlot()
        {
            if (!CanPurchaseTurretSlot) return false;
            Data.macroResources -= NextTurretSlotCost;
            Data.turretSlotLevel++;
            Save();
            return true;
        }

        public bool PurchaseWallSlot()
        {
            if (!CanPurchaseWallSlot) return false;
            Data.macroResources -= NextWallSlotCost;
            Data.wallSlotLevel++;
            Save();
            return true;
        }

        // --- Turret property upgrades (global per structure-type research sink) ---

        public const int MaxTurretUpgradeTier = 5; // +10% HP & damage per tier

        public int NextTurretUpgradeCost(BulletHeaven.Structures.StructureConfig cfg) =>
            cfg.macroCost * 3 * (Data.GetTurretUpgradeTier(cfg.structureId) + 1);

        public bool CanPurchaseTurretUpgrade(BulletHeaven.Structures.StructureConfig cfg) =>
            cfg != null &&
            Data.GetTurretUpgradeTier(cfg.structureId) < MaxTurretUpgradeTier &&
            Data.macroResources >= NextTurretUpgradeCost(cfg);

        public bool PurchaseTurretUpgrade(BulletHeaven.Structures.StructureConfig cfg)
        {
            if (!CanPurchaseTurretUpgrade(cfg)) return false;
            Data.macroResources -= NextTurretUpgradeCost(cfg);
            Data.SetTurretUpgradeTier(cfg.structureId, Data.GetTurretUpgradeTier(cfg.structureId) + 1);
            Save();
            return true;
        }

        public float GetPassiveBonus(PassiveTreeData tree, StatType stat)
        {
            float total = 0f;
            foreach (var alloc in Data.passiveTreeAllocations)
            {
                var node = tree.FindNode(alloc.nodeId);
                if (node != null && node.stat == stat) total += node.statDelta;
            }
            return total;
        }
    }
}
