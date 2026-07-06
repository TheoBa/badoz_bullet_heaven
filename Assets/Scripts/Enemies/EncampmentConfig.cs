using UnityEngine;

namespace BulletHeaven.Enemies
{
    // A place to campaign from: its own base layout keying, tier ladder, and
    // bestiary additions. v1.1 ships two.
    [CreateAssetMenu(menuName = "BulletHeaven/EncampmentConfig")]
    public class EncampmentConfig : ScriptableObject
    {
        public string encampmentId = "arena1";
        public string displayName  = "Encampment";

        [Tooltip("Tier ladder this encampment runs (encampments may share one or bring their own)")]
        public TierConfig tierConfig;

        [Tooltip("Encampment-specific enemies mixed into every wave on top of the WaveConfig shared pool")]
        public WaveConfig.EnemyEntry[] encampmentEnemies;

        [Header("Environment (Phase 3 — data only, not consumed yet)")]
        public Color groundTint   = new Color(0.07f, 0.08f, 0.11f); // matches BackgroundGrid's current default
        public Color gridLineTint = new Color(0.22f, 0.25f, 0.35f); // matches BackgroundGrid's current default
        public Color skyboxTint   = Color.white;
        [Tooltip("Kenney nature-kit (or similar) props to scatter once sourced; empty = none spawn")]
        public GameObject[] biomePropPrefabs;
    }
}
