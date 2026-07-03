using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Structures
{
    // Continuous-beam turret: locks the nearest enemy in range and applies
    // TierData.damage as damage-per-second through a LineRenderer beam.
    public class LaserTurret : StructureBase
    {
        private const int EnemyLayerMask = 1 << 7;

        private readonly Collider2D[] _overlapBuffer = new Collider2D[32];
        private LineRenderer _beam;

        protected override void Awake()
        {
            base.Awake();
            _beam = gameObject.AddComponent<LineRenderer>();
            _beam.positionCount   = 2;
            _beam.startWidth      = 0.09f;
            _beam.endWidth        = 0.05f;
            _beam.material        = new Material(Shader.Find("Sprites/Default"));
            _beam.startColor      = new Color(1f, 0.25f, 0.25f, 0.9f);
            _beam.endColor        = new Color(1f, 0.6f, 0.3f, 0.5f);
            _beam.sortingOrder    = 5;
            _beam.useWorldSpace   = true;
            _beam.enabled         = false;
        }

        void Update()
        {
            if (IsDestroyed || config == null) return;

            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.GameOver) { _beam.enabled = false; return; }

            var tier   = config.GetTier(TierIndex);
            var target = FindNearestEnemy(tier.range);
            if (target == null)
            {
                _beam.enabled = false;
                return;
            }

            _beam.enabled = true;
            _beam.SetPosition(0, transform.position);
            _beam.SetPosition(1, target.transform.position);
            target.GetComponent<Core.IDamageable>()?.TakeDamage(
                tier.damage * GlobalUpgradeMultiplier * Time.deltaTime);
        }

        private Collider2D FindNearestEnemy(float range)
        {
            int count = Physics2D.OverlapCircleNonAlloc(
                transform.position, range, _overlapBuffer, EnemyLayerMask);

            Collider2D nearest = null;
            float minSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float sqr = ((Vector2)_overlapBuffer[i].transform.position - (Vector2)transform.position).sqrMagnitude;
                if (sqr < minSqr) { minSqr = sqr; nearest = _overlapBuffer[i]; }
            }
            return nearest;
        }
    }
}
