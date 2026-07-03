using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Enemies;

namespace BulletHeaven.Economy
{
    // Gather node in the outer arena rings. The player channels it by standing
    // nearby; when the channel completes it bursts scrap (and rarely a macro
    // resource), then returns to its pool.
    public class ResourceNode : MonoBehaviour
    {
        [Header("Gathering")]
        [SerializeField] private float gatherRadius = 2f;
        [SerializeField] private float gatherTime   = 2.5f;

        [Header("Yield")]
        [SerializeField] private int   scrapYieldMin = 4;
        [SerializeField] private int   scrapYieldMax = 8;
        [Range(0f, 1f)]
        [SerializeField] private float macroResourceChance = 0.15f;

        private static readonly Color IdleColor   = new(0.6f, 0.45f, 0.2f);
        private static readonly Color ActiveColor = new(1f, 0.85f, 0.3f);

        private GameObjectPool _pool;
        private Transform      _player;
        private SpriteRenderer _renderer;
        private float          _progress;

        public float Progress01 => Mathf.Clamp01(_progress / gatherTime);

        void Awake() => _renderer = GetComponent<SpriteRenderer>();

        public void Init(GameObjectPool pool)
        {
            _pool     = pool;
            _progress = 0f;
            if (_renderer != null) _renderer.color = IdleColor;

            var playerGO = GameObject.FindGameObjectWithTag("Player");
            _player = playerGO != null ? playerGO.transform : null;
        }

        void Update()
        {
            if (_player == null) return;

            if (Vector2.Distance(transform.position, _player.position) <= gatherRadius)
            {
                _progress += Time.deltaTime;
                if (_renderer != null) _renderer.color = Color.Lerp(IdleColor, ActiveColor, Progress01);
                if (_progress >= gatherTime) CompleteGather();
            }
        }

        private void CompleteGather()
        {
            int yield = Random.Range(scrapYieldMin, scrapYieldMax + 1);
            DropManager.Instance?.SpawnScrapBurst(transform.position, yield);

            if (Random.value < macroResourceChance)
                DropManager.Instance?.SpawnMacroResourceAt(transform.position);

            _pool?.Release(gameObject);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, gatherRadius);
        }
#endif
    }
}
