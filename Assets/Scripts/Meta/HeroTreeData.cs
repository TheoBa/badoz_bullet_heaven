using System;
using UnityEngine;
using BulletHeaven.Player;

namespace BulletHeaven.Meta
{
    // Hero tree: denser sibling of PassiveTreeData, funded exclusively by
    // hero points (boss first-kills). Uses an explicit prerequisite graph
    // instead of the passive tree's implicit stat-tier gating — owning ANY
    // listed prerequisite unlocks a node, so paths can converge.
    [CreateAssetMenu(fileName = "HeroTreeData", menuName = "BulletHeaven/HeroTreeData")]
    public class HeroTreeData : ScriptableObject
    {
        [Serializable]
        public class TreeNode
        {
            public string   nodeId;
            public string   displayName;
            public StatType stat;
            public float    statDelta;
            [Min(1)] public int costHeroPoints = 1;
            public string[] prerequisiteNodeIds; // empty = root node
        }

        public TreeNode[] nodes;

        public TreeNode FindNode(string nodeId)
        {
            foreach (var n in nodes)
                if (n.nodeId == nodeId) return n;
            return null;
        }
    }
}
