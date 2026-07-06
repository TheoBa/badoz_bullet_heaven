using System.Collections;
using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.VFX
{
    // Generic driver for one-shot pooled particle prefabs (muzzle flash, impact
    // spark, death burst). Clear()+Play() guards against stale state left over
    // from the previous pooled use before releasing back to the pool.
    [RequireComponent(typeof(ParticleSystem))]
    public class PooledParticle : MonoBehaviour
    {
        private ParticleSystem _ps;
        private Coroutine      _releaseRoutine;

        void Awake() => _ps = GetComponent<ParticleSystem>();

        public void Play(GameObjectPool pool, Color tint)
        {
            var main = _ps.main;
            main.startColor = tint;

            _ps.Clear(true);
            _ps.Play(true);

            if (_releaseRoutine != null) StopCoroutine(_releaseRoutine);
            _releaseRoutine = StartCoroutine(ReleaseAfter(pool, main.duration + main.startLifetime.constantMax));
        }

        private IEnumerator ReleaseAfter(GameObjectPool pool, float delay)
        {
            yield return new WaitForSeconds(delay);
            _releaseRoutine = null;
            pool.Release(gameObject);
        }
    }
}
