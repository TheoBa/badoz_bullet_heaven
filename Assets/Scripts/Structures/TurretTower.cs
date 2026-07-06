using System.Collections;
using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Skills;
using BulletHeaven.Weapons;
using BulletHeaven.VFX;

namespace BulletHeaven.Structures
{
    // Auto-firing tower. Reuses the Bullet prefab/pool machinery via the
    // scene-level TurretBulletPool.
    public class TurretTower : StructureBase
    {
        private const int EnemyLayerMask = 1 << 7;

        private static GameObjectPool _sharedBulletPool;

        private readonly Collider2D[] _overlapBuffer = new Collider2D[32];
        private float _fireTimer;

        [Header("Recoil")]
        [SerializeField] private Transform      visualRoot;
        [SerializeField] private float          recoilScale    = 0.85f;
        [SerializeField] private float          recoilDuration = 0.12f;
        [SerializeField] private AnimationCurve recoilCurve    = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(0.15f, 1), new Keyframe(1, 0));

        private Vector3    _visualBaseScale = Vector3.one;
        private Coroutine  _recoilRoutine;

        void Start()
        {
            if (_sharedBulletPool == null)
            {
                var poolGO = GameObject.Find("TurretBulletPool");
                _sharedBulletPool = poolGO != null ? poolGO.GetComponent<GameObjectPool>() : null;
                if (_sharedBulletPool == null)
                    Debug.LogWarning("TurretTower: no TurretBulletPool in scene — turret will not fire.");
            }

            if (visualRoot != null) _visualBaseScale = visualRoot.localScale;
        }

        void Update()
        {
            if (IsDestroyed || config == null || _sharedBulletPool == null) return;

            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.GameOver) return;

            var tier = config.GetTier(TierIndex);
            _fireTimer += Time.deltaTime;
            if (_fireTimer < SynergyEffects.GetTurretInterval(tier.fireInterval, transform.position)) return;

            var target = FindNearestEnemy(tier.range);
            if (target == null) return;

            _fireTimer = 0f;
            Fire(target, tier);
        }

        private void Fire(Transform target, StructureConfig.TierData tier)
        {
            Vector2 dir = (target.position - transform.position).normalized;
            var go = _sharedBulletPool.Get();
            go.transform.position = transform.position;
            go.transform.rotation = Quaternion.identity;

            CombatFXService.Instance?.SpawnMuzzleFlash(transform.position, dir);

            go.GetComponent<Bullet>().Init(
                _sharedBulletPool, dir, tier.bulletSpeed,
                SynergyEffects.GetTurretDamage(tier.damage * GlobalUpgradeMultiplier),
                maxRange: tier.range + 2f,
                onHit: HandleTurretHit, onKill: HandleTurretKill);

            TriggerRecoil();
        }

        private void HandleTurretHit(float dmg, HitInfo info) => CombatFXService.Instance?.SpawnImpactSpark(info);

        private void HandleTurretKill(Vector2 position) { }

        public override void Upgrade()
        {
            base.Upgrade();
            if (visualRoot != null)
            {
                visualRoot.localScale *= 1.12f; // mirror StructureBase.Upgrade()'s root-scale growth onto the renderer-holding child
                _visualBaseScale = visualRoot.localScale;
            }
        }

        private void TriggerRecoil()
        {
            if (visualRoot == null) return;
            if (_recoilRoutine != null) StopCoroutine(_recoilRoutine);
            _recoilRoutine = StartCoroutine(RecoilRoutine());
        }

        private IEnumerator RecoilRoutine()
        {
            float t = 0f;
            while (t < recoilDuration)
            {
                t += Time.deltaTime;
                float punch = recoilCurve.Evaluate(Mathf.Clamp01(t / recoilDuration));
                visualRoot.localScale = _visualBaseScale * Mathf.Lerp(1f, recoilScale, punch);
                yield return null;
            }
            visualRoot.localScale = _visualBaseScale;
            _recoilRoutine = null;
        }

        private Transform FindNearestEnemy(float range)
        {
            int count = Physics2D.OverlapCircleNonAlloc(
                transform.position, range, _overlapBuffer, EnemyLayerMask);

            Transform nearest = null;
            float minSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float sqr = ((Vector2)_overlapBuffer[i].transform.position - (Vector2)transform.position).sqrMagnitude;
                if (sqr < minSqr) { minSqr = sqr; nearest = _overlapBuffer[i].transform; }
            }
            return nearest;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, config.GetTier(TierIndex).range);
        }
#endif
    }
}
