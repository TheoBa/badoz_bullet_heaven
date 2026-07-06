using UnityEngine;
using Unity.Cinemachine;

namespace BulletHeaven.VFX
{
    // Persistent singleton driving Cinemachine Impulse screen shake. Runtime-added
    // CinemachineImpulseSource components default ImpulseType to Legacy (which needs
    // a SignalSourceAsset we don't have) and never run their Editor-only Reset(), so
    // every field below must be set explicitly rather than relying on defaults.
    public class CameraShakeService : MonoBehaviour
    {
        public static CameraShakeService Instance { get; private set; }

        private CinemachineImpulseSource _lightSource;
        private CinemachineImpulseSource _heavySource;
        private CinemachineImpulseSource _explosionSource;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("CameraShakeService");
            DontDestroyOnLoad(go);
            go.AddComponent<CameraShakeService>();
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            _lightSource     = CreateSource(CinemachineImpulseDefinition.ImpulseShapes.Recoil, 0.15f, Vector3.down * 0.25f);
            _heavySource     = CreateSource(CinemachineImpulseDefinition.ImpulseShapes.Recoil, 0.25f, Vector3.down * 0.55f);
            _explosionSource = CreateSource(CinemachineImpulseDefinition.ImpulseShapes.Explosion, 0.45f, Vector3.down * 0.9f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private CinemachineImpulseSource CreateSource(
            CinemachineImpulseDefinition.ImpulseShapes shape, float duration, Vector3 defaultVelocity)
        {
            var source = gameObject.AddComponent<CinemachineImpulseSource>();
            source.ImpulseDefinition.ImpulseChannel  = 1;
            source.ImpulseDefinition.ImpulseType     = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            source.ImpulseDefinition.ImpulseShape    = shape;
            source.ImpulseDefinition.ImpulseDuration = duration;
            source.DefaultVelocity = defaultVelocity;
            return source;
        }

        public void ShakeLight() => _lightSource?.GenerateImpulse();

        public void ShakeHeavy() => _heavySource?.GenerateImpulse();

        public void ShakeExplosion(Vector3 worldPos) =>
            _explosionSource?.GenerateImpulseAtPositionWithVelocity(worldPos, _explosionSource.DefaultVelocity);
    }
}
