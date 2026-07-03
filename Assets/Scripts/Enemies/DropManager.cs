using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Economy;

namespace BulletHeaven.Enemies
{
    // Singleton that handles XP orb, scrap and macro resource spawning on enemy death
    // (and scrap/macro bursts from resource zones).
    public class DropManager : MonoBehaviour
    {
        public static DropManager Instance { get; private set; }

        [Header("Pools")]
        [SerializeField] private GameObjectPool xpOrbPool;
        [SerializeField] private GameObjectPool macroResourcePool;
        [SerializeField] private GameObjectPool scrapPool;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void OnEnemyDied(EnemyBase enemy)
        {
            SpawnXPOrb(enemy.transform.position, enemy.XPValue);

            if (Random.value < enemy.ResourceDropChance)
                SpawnMacroResourceAt(enemy.transform.position);

            if (Random.value < enemy.ScrapDropChance)
                SpawnScrapBurst(enemy.transform.position, enemy.ScrapValue);
        }

        private void SpawnXPOrb(Vector3 pos, float xpValue)
        {
            if (xpOrbPool == null) return;
            var go  = xpOrbPool.Get();
            go.transform.position = pos;
            go.GetComponent<XPOrb>()?.Init(xpOrbPool, xpValue);
        }

        public void SpawnMacroResourceAt(Vector3 pos)
        {
            if (macroResourcePool == null) return;
            var go = macroResourcePool.Get();
            go.transform.position = pos;
            go.GetComponent<MacroResourcePickup>()?.Init(macroResourcePool);
        }

        // Spawns `count` single-value scrap pickups scattered around `pos`.
        public void SpawnScrapBurst(Vector3 pos, int count)
        {
            if (scrapPool == null) return;
            for (int i = 0; i < count; i++)
            {
                var go = scrapPool.Get();
                go.transform.position = pos + (Vector3)(Random.insideUnitCircle * 0.6f);
                go.GetComponent<ScrapPickup>()?.Init(scrapPool);
            }
        }
    }
}
