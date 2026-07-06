using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Enemies
{
    // Ashen Frontier boss: instead of the shockwave pattern (disabled via a
    // huge interval on the prefab), it periodically calls Swarmer packs to
    // its side while marching on the base. Inherits BossEnemy's first-kill
    // hero-point grant and tier advancement.
    public class SummonerBoss : BossEnemy
    {
        [Header("Summoning")]
        [SerializeField] private GameObject minionPrefab;
        [SerializeField] private int        minionsPerSummon = 3;
        [SerializeField] private float      summonInterval   = 7f;

        private float _summonTimer;

        protected override void Awake()
        {
            base.Awake();
            deathVfxColor = new Color(0.65f, 0.25f, 0.75f);
        }

        protected override void Start()
        {
            base.Start();
            _summonTimer = summonInterval;
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();

            _summonTimer -= Time.fixedDeltaTime;
            if (_summonTimer <= 0f)
            {
                _summonTimer = summonInterval;
                Summon();
            }
        }

        private void Summon()
        {
            if (minionPrefab == null) return;

            for (int i = 0; i < minionsPerSummon; i++)
            {
                Vector2 offset = Random.insideUnitCircle.normalized * 1.5f;
                var go = Instantiate(minionPrefab, (Vector2)transform.position + offset, Quaternion.identity);
                var minion = go.GetComponent<EnemyBase>();
                if (minion != null) TierManager.Instance?.ApplyTierScaling(minion);
            }
        }
    }
}
