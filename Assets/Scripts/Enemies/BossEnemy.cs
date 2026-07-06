using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Player;

namespace BulletHeaven.Enemies
{
    // v1: the boss anchors a siege wave — it marches on the base with an escort
    // pack and grinds structures down on contact like other siege units.
    public class BossEnemy : EnemyBase
    {
        [Header("Identity")]
        [Tooltip("Stable id for the first-kill hero-point ledger (SaveData.defeatedBossIds), analogous to StructureConfig.structureId")]
        [SerializeField] private string bossId = "boss_shockwave";
        [SerializeField] private int    heroPointsFirstKill = 3;

        public string BossId => bossId;

        [Header("Shockwave Attack")]
        [SerializeField] private float shockwaveInterval = 8f;
        [SerializeField] private float shockwaveRadius   = 4f;
        [SerializeField] private float shockwaveDamage   = 25f;

        private float _shockwaveTimer;

        protected override void Awake()
        {
            base.Awake();
            aggroMode     = EnemyAggroMode.Siege;
            deathVfxColor = new Color(0.6f, 0f, 0.6f);
        }

        protected override void Start()
        {
            base.Start();
            _shockwaveTimer = shockwaveInterval;
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();

            _shockwaveTimer -= Time.fixedDeltaTime;
            if (_shockwaveTimer <= 0f)
            {
                _shockwaveTimer = shockwaveInterval;
                DoShockwave();
            }
        }

        private void DoShockwave()
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, shockwaveRadius, 1 << 6);
            foreach (var hit in hits)
                hit.GetComponent<PlayerStatsRuntime>()?.ApplyDamage(shockwaveDamage);
        }

        protected override void OnDeath()
        {
            base.OnDeath();
            GrantFirstKillHeroPoints();
            TierManager.Instance?.OnBossDefeated();
        }

        // First kill of this boss type (ever, across runs and encampments)
        // funds the hero tree; repeat kills grant nothing.
        private void GrantFirstKillHeroPoints()
        {
            var save = SaveManager.Instance;
            if (save == null || string.IsNullOrEmpty(bossId)) return;
            if (save.Data.defeatedBossIds.Contains(bossId)) return;

            save.Data.defeatedBossIds.Add(bossId);
            save.Data.heroPoints += heroPointsFirstKill;
            save.Save();
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, shockwaveRadius);
        }
#endif
    }
}
