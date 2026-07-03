using UnityEngine;
using BulletHeaven.Enemies;

namespace BulletHeaven.Structures
{
    // Utility aura: enemies inside TierData.range move at half speed. The slow
    // is a short-lived debuff re-applied every tick, so leaving the zone (or
    // the zone dying) restores full speed within a third of a second.
    public class SlowZoneStructure : StructureBase
    {
        private const int   EnemyLayerMask = 1 << 7;
        private const float TickInterval   = 0.25f;
        private const float SlowMultiplier = 0.5f;
        private const float SlowDuration   = 0.35f;

        private readonly Collider2D[] _overlapBuffer = new Collider2D[64];
        private float _tick;

        void Update()
        {
            if (IsDestroyed || config == null) return;

            _tick += Time.deltaTime;
            if (_tick < TickInterval) return;
            _tick = 0f;

            float range = config.GetTier(TierIndex).range;
            int count = Physics2D.OverlapCircleNonAlloc(
                transform.position, range, _overlapBuffer, EnemyLayerMask);
            for (int i = 0; i < count; i++)
                _overlapBuffer[i].GetComponent<EnemyBase>()?.ApplySlow(SlowMultiplier, SlowDuration);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, config.GetTier(TierIndex).range);
        }
#endif
    }
}
