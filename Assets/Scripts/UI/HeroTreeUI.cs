using System.Collections.Generic;
using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Meta;
using BulletHeaven.Player;

namespace BulletHeaven.UI
{
    // Hub hero tree: dense node graph spent with hero points (boss first-kills).
    // Rows group by stat; chains run left to right, gated by prerequisites.
    public class HeroTreeUI : MonoBehaviour
    {
        [SerializeField] private HeroTreeData tree; // falls back to Resources/HeroTreeData

        public static bool IsOpen { get; private set; }

        private GUIStyle _titleStyle;
        private GUIStyle _nodeStyle;
        private GUIStyle _rowLabelStyle;

        void Awake()
        {
            if (tree == null) tree = Resources.Load<HeroTreeData>("HeroTreeData");
        }

        void OnDisable() => IsOpen = false;

        public void Open()  => IsOpen = true;
        public void Close() => IsOpen = false;

        void OnGUI()
        {
            if (!IsOpen || SaveManager.Instance == null || tree == null || tree.nodes == null) return;
            var save = SaveManager.Instance;

            GUI.color = new Color(0.07f, 0.07f, 0.11f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _titleStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _titleStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.045f);
            GUI.Label(new Rect(0, Screen.height * 0.01f, Screen.width, Screen.height * 0.07f),
                      $"HERO TREE — {save.Data.heroPoints} hero points", _titleStyle);

            _nodeStyle ??= new GUIStyle(GUI.skin.button) { wordWrap = true };
            _nodeStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.016f);
            _rowLabelStyle ??= new GUIStyle(GUI.skin.label) { normal = { textColor = Color.white } };
            _rowLabelStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.024f);

            DrawRows(save);

            var backRect = MobileUI.EnsureMinSize(new Rect(Screen.width * 0.03f, Screen.height * 0.90f,
                                                           Screen.width * 0.12f, Screen.height * 0.07f));
            if (GUI.Button(backRect, "Back", _nodeStyle)) Close();
        }

        private void DrawRows(SaveManager save)
        {
            // One row per stat, chains laid out in authoring order.
            var byStat = new Dictionary<StatType, List<HeroTreeData.TreeNode>>();
            foreach (var node in tree.nodes)
            {
                if (!byStat.TryGetValue(node.stat, out var list))
                    byStat[node.stat] = list = new List<HeroTreeData.TreeNode>();
                list.Add(node);
            }

            float rowY    = Screen.height * 0.12f;
            float rowH    = Screen.height * 0.145f;
            float nodeW   = Screen.width * 0.135f;
            float nodeH   = rowH * 0.72f;
            float startX  = Screen.width * 0.17f;
            float stepX   = Screen.width * 0.155f;

            foreach (var kv in byStat)
            {
                GUI.Label(new Rect(Screen.width * 0.02f, rowY + rowH * 0.3f, startX - Screen.width * 0.03f, rowH * 0.4f),
                          kv.Key.ToString(), _rowLabelStyle);

                for (int i = 0; i < kv.Value.Count; i++)
                {
                    var node   = kv.Value[i];
                    bool owned = save.IsHeroNodeOwned(node.nodeId);
                    bool can   = save.CanPurchaseHeroNode(tree, node.nodeId);

                    var rect = new Rect(startX + i * stepX, rowY + rowH * 0.1f, nodeW, nodeH);
                    GUI.backgroundColor = owned ? new Color(0.35f, 0.8f, 0.4f)
                                        : can   ? Color.white
                                                : new Color(0.45f, 0.45f, 0.5f);
                    GUI.enabled = !owned && can;
                    string label = owned
                        ? $"{node.displayName}\nOWNED"
                        : $"{node.displayName}\n+{node.statDelta}  ({node.costHeroPoints} pt)";
                    if (GUI.Button(rect, label, _nodeStyle))
                        save.PurchaseHeroNode(tree, node.nodeId);
                    GUI.enabled = true;
                    GUI.backgroundColor = Color.white;
                }

                rowY += rowH;
            }
        }
    }
}
