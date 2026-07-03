using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Enemies;

namespace BulletHeaven.Structures
{
    // Scrap Forge: pays out scrap at the start of every build phase while it
    // stands. Payout scales with its upgrade tier.
    public class EconomyStructure : StructureBase
    {
        private WaveSpawner _spawner;

        private int ScrapPerWave => 2 * (TierIndex + 1);

        void Start()
        {
            _spawner = Object.FindAnyObjectByType<WaveSpawner>();
            if (_spawner != null) _spawner.OnBuildPhaseStarted += OnBuildPhaseStarted;
        }

        void OnDestroy()
        {
            if (_spawner != null) _spawner.OnBuildPhaseStarted -= OnBuildPhaseStarted;
        }

        private void OnBuildPhaseStarted(float duration)
        {
            if (IsDestroyed) return;
            GameManager.Instance?.RunData.AddScrap(ScrapPerWave);
        }
    }
}
