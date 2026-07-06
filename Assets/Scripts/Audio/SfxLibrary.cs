using System;
using UnityEngine;

namespace BulletHeaven.Audio
{
    // Array-based (not one field per SfxId) so adding a new SfxId later never
    // breaks an already-authored asset — an id with no matching entry simply
    // resolves to "no clip," which AudioManager treats as a silent no-op.
    [CreateAssetMenu(menuName = "BulletHeaven/SfxLibrary")]
    public class SfxLibrary : ScriptableObject
    {
        [Serializable]
        public class SfxEntry
        {
            public SfxId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        [Serializable]
        public class MusicEntry
        {
            public string sceneName;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        public SfxEntry[]   sfxEntries   = Array.Empty<SfxEntry>();
        public MusicEntry[] musicEntries = Array.Empty<MusicEntry>();

        public bool TryGetSfx(SfxId id, out AudioClip clip, out float volume)
        {
            for (int i = 0; i < sfxEntries.Length; i++)
            {
                if (sfxEntries[i].id != id) continue;
                clip   = sfxEntries[i].clip;
                volume = sfxEntries[i].volume;
                return clip != null;
            }
            clip   = null;
            volume = 1f;
            return false;
        }

        public bool TryGetMusic(string sceneName, out AudioClip clip, out float volume)
        {
            for (int i = 0; i < musicEntries.Length; i++)
            {
                if (musicEntries[i].sceneName != sceneName) continue;
                clip   = musicEntries[i].clip;
                volume = musicEntries[i].volume;
                return clip != null;
            }
            clip   = null;
            volume = 1f;
            return false;
        }
    }
}
