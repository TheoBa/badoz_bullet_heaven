using UnityEngine;

namespace BulletHeaven.Core
{
    // Dev-mode gate: only exists in debug builds / the editor. Bootstraps
    // itself (no scene wiring), listens for the F10 toggle through
    // InputReader, and exposes the panel state DevModeUI renders.
    public class DevModeController : MonoBehaviour
    {
        public static DevModeController Instance { get; private set; }

        public bool PanelOpen { get; private set; }

        private bool _subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Debug.isDebugBuild) return; // never reachable in release builds

            var go = new GameObject("DevMode");
            DontDestroyOnLoad(go);
            go.AddComponent<DevModeController>();
            go.AddComponent<BulletHeaven.UI.DevModeUI>();
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Update()
        {
            // InputReader may spawn after us — subscribe lazily.
            if (!_subscribed && InputReader.Instance != null)
            {
                InputReader.Instance.OnDevModeTogglePressed += Toggle;
                _subscribed = true;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_subscribed && InputReader.Instance != null)
                InputReader.Instance.OnDevModeTogglePressed -= Toggle;
        }

        private void Toggle() => PanelOpen = !PanelOpen;
    }
}
