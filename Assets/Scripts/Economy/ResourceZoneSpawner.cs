using System.Collections.Generic;
using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Economy
{
    // Keeps gather nodes alive in a ring away from the central base, so leaving
    // the base to gather scrap is a real spatial tradeoff.
    public class ResourceZoneSpawner : MonoBehaviour
    {
        [SerializeField] private GameObjectPool nodePool;
        [SerializeField] private int   maxAliveNodes   = 3;
        [SerializeField] private float respawnInterval = 8f;
        [Tooltip("Ring around the base (world units) where nodes appear")]
        [SerializeField] private float minRadius = 15f;
        [SerializeField] private float maxRadius = 25f;

        private readonly List<GameObject> _alive = new();
        private float _timer;

        void Start() => _timer = 2f; // first node appears shortly after the run starts

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.GameOver) return;

            _alive.RemoveAll(n => n == null || !n.activeInHierarchy);
            if (_alive.Count >= maxAliveNodes) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = respawnInterval;

            SpawnNode();
        }

        private void SpawnNode()
        {
            if (nodePool == null) return;

            float angle  = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(minRadius, maxRadius);
            var   pos    = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);

            var go = nodePool.Get();
            go.transform.position = pos;
            go.GetComponent<ResourceNode>()?.Init(nodePool);
            _alive.Add(go);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.35f);
            Gizmos.DrawWireSphere(Vector3.zero, minRadius);
            Gizmos.DrawWireSphere(Vector3.zero, maxRadius);
        }
#endif
    }
}
