using System.Collections;
using UnityEngine;
using BulletHeaven.Audio;
using BulletHeaven.Core;
using BulletHeaven.Enemies;

namespace BulletHeaven.VFX
{
    // Persistent singleton coordinating hit-stop, hit-flash/knockback triggers,
    // and pooled combat VFX so Bullet/WeaponSystem/EnemyBase don't each
    // reinvent this logic. Hit-stop runs here (not on the enemy/bullet) because
    // the killing blow destroys that GameObject synchronously, which would
    // silently kill an in-flight coroutine and leave Time.timeScale stuck below 1.
    public class CombatFXService : MonoBehaviour
    {
        public static CombatFXService Instance { get; private set; }

        private const float HitStopDuration  = 0.03f;
        private const float KillStopDuration = 0.06f;

        private GameObjectPool _muzzleFlashPool;
        private GameObjectPool _impactSparkPool;
        private GameObjectPool _damageNumberPool;
        private GameObjectPool _deathBurstPool;

        private float     _hitStopEndTime = -1f;
        private Coroutine _hitStopRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("CombatFXService");
            DontDestroyOnLoad(go);
            go.AddComponent<CombatFXService>();
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            _muzzleFlashPool  = CreatePool("VFX/MuzzleFlash");
            _impactSparkPool  = CreatePool("VFX/ImpactSpark");
            _damageNumberPool = CreatePool("VFX/DamageNumber");
            _deathBurstPool   = CreatePool("VFX/DeathBurst");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private GameObjectPool CreatePool(string resourcePath)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"CombatFXService: missing VFX prefab at Resources/{resourcePath}");
                return null;
            }
            return GameObjectPool.CreateRuntime(prefab, transform);
        }

        public void RequestHitStop(float duration)
        {
            if (duration <= 0f) return;

            float endTime = Time.unscaledTime + duration;
            if (endTime > _hitStopEndTime) _hitStopEndTime = endTime;

            if (_hitStopRoutine == null) _hitStopRoutine = StartCoroutine(HitStopRoutine());
        }

        private IEnumerator HitStopRoutine()
        {
            Time.timeScale = 0f;
            while (Time.unscaledTime < _hitStopEndTime)
                yield return null;
            Time.timeScale  = 1f;
            _hitStopRoutine = null;
            _hitStopEndTime = -1f;
        }

        // Generic reaction to any damage instance on an enemy — flash, knockback,
        // hit-stop. Impact sparks/damage numbers are spawned separately by the
        // weapon-side onHit callbacks (they need to know which weapon hit, e.g.
        // turret hits skip damage numbers), not here.
        public void OnEnemyHit(EnemyBase enemy, float damage, HitInfo hitInfo)
        {
            if (enemy == null) return;
            enemy.PlayHitFlash();
            if (hitInfo.hasData) enemy.ApplyKnockback(hitInfo.direction);
            RequestHitStop(HitStopDuration);
            AudioManager.Instance?.PlaySfx(SfxId.EnemyHit);
        }

        public void OnEnemyDeath(EnemyBase enemy, Color tint)
        {
            if (enemy == null) return;
            RequestHitStop(KillStopDuration);
            AudioManager.Instance?.PlaySfx(SfxId.EnemyDeath);

            if (_deathBurstPool == null) return;
            var go = _deathBurstPool.Get();
            go.transform.SetPositionAndRotation(enemy.transform.position, Quaternion.identity);
            go.GetComponent<PooledParticle>()?.Play(_deathBurstPool, tint);
        }

        public void SpawnMuzzleFlash(Vector2 pos, Vector2 dir)
        {
            if (_muzzleFlashPool == null) return;
            var go = _muzzleFlashPool.Get();
            go.transform.position = pos;
            if (dir.sqrMagnitude > 0.0001f) go.transform.up = dir;
            go.GetComponent<PooledParticle>()?.Play(_muzzleFlashPool, Color.white);
        }

        public void SpawnImpactSpark(HitInfo hit)
        {
            if (_impactSparkPool == null || !hit.hasData) return;
            var go = _impactSparkPool.Get();
            go.transform.position = hit.point;
            if (hit.direction.sqrMagnitude > 0.0001f) go.transform.up = -hit.direction;
            go.GetComponent<PooledParticle>()?.Play(_impactSparkPool, Color.white);
        }

        public void SpawnDamageNumber(Vector2 pos, float amount)
        {
            if (_damageNumberPool == null) return;
            var go = _damageNumberPool.Get();
            go.GetComponent<DamageNumber>()?.Show(_damageNumberPool, pos, amount);
        }
    }
}
