using UnityEngine;

namespace BulletHeaven.Structures
{
    // Poll-based (not OnDamaged-subscribed): StructureBase.OnDamaged never fires from
    // Repair(), so an event-only design would leave smoke stuck on after a repair
    // crosses back above the threshold with no subsequent damage tick.
    [RequireComponent(typeof(StructureBase))]
    public class StructureDamageVFX : MonoBehaviour
    {
        private const float LowHpFraction = 0.4f;

        [SerializeField] private ParticleSystem smokeParticles;

        private StructureBase _structure;
        private bool          _smokeActive;

        void Awake() => _structure = GetComponent<StructureBase>();

        void Update()
        {
            if (smokeParticles == null) return;

            bool shouldBeActive = _structure.CurrentHP < _structure.MaxHP * LowHpFraction;
            if (shouldBeActive == _smokeActive) return;

            _smokeActive = shouldBeActive;
            if (_smokeActive) smokeParticles.Play(true);
            else smokeParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void OnDisable()
        {
            if (!_smokeActive) return;
            smokeParticles?.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            _smokeActive = false;
        }
    }
}
