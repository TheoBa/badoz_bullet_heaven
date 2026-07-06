using UnityEngine;
using UnityEngine.SceneManagement;

namespace BulletHeaven.Audio
{
    // Persistent singleton, same bootstrap pattern as CombatFXService/CameraShakeService.
    // Resolves an SfxLibrary from Resources once; every lookup is null-safe, so this is a
    // silent no-op until SfxLibrary.asset actually has clips assigned.
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private SfxLibrary  _library;
        private AudioSource _sfxSource;
        private AudioSource _musicSource;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            _library = Resources.Load<SfxLibrary>("Audio/SfxLibrary");

            _sfxSource   = gameObject.AddComponent<AudioSource>();
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;

            PlayMusicForScene(SceneManager.GetActiveScene().name);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlaySfx(SfxId id)
        {
            if (_library == null) return;
            if (_library.TryGetSfx(id, out var clip, out var volume) && clip != null)
                _sfxSource.PlayOneShot(clip, volume);
        }

        public void PlayMusicForScene(string sceneName)
        {
            if (_library == null) return;
            if (!_library.TryGetMusic(sceneName, out var clip, out var volume) || clip == null) return;
            if (_musicSource.clip == clip && _musicSource.isPlaying) return;

            _musicSource.clip   = clip;
            _musicSource.volume = volume;
            _musicSource.Play();
        }
    }
}
