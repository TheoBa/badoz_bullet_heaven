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
    }
}
