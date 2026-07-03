using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Structures
{
    // Pressure trap: enemies walking over it (trigger collider) set off an AoE
    // burst of TierData.damage, then it rearms after TierData.fireInterval.
    public class TrapStructure : StructureBase
    {
        private const int   EnemyLayer      = 7;
        private const int   EnemyLayerMask  = 1 << EnemyLayer;
        private const float BurstRadius     = 1.3f;

        private float _cooldown;

        void Update() => _cooldown -= Time.deltaTime;

        void OnTriggerStay2D(Collider2D col)
        {
            if (IsDestroyed || config == null) return;
            if (_cooldown > 0f || col.gameObject.layer != EnemyLayer) return;

            var tier = config.GetTier(TierIndex);
            _cooldown = tier.fireInterval;

            foreach (var hit in Physics2D.OverlapCircleAll(transform.position, BurstRadius, EnemyLayerMask))
                hit.GetComponent<IDamageable>()?.TakeDamage(tier.damage * GlobalUpgradeMultiplier);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, BurstRadius);
        }
#endif
    }
}
