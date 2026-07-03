using UnityEngine;
using BulletHeaven.Player;

namespace BulletHeaven.Structures
{
    // Medic Post: heals the player while they stand inside TierData.range.
    // TierData.damage is reinterpreted as HP restored per second.
    public class PlayerBoosterStructure : StructureBase
    {
        private PlayerStatsRuntime _player;

        void Start()
        {
            var playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null) _player = playerGO.GetComponent<PlayerStatsRuntime>();
        }

        void Update()
        {
            if (IsDestroyed || config == null || _player == null || _player.IsDead) return;

            var tier = config.GetTier(TierIndex);
            float distSq = ((Vector2)_player.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (distSq <= tier.range * tier.range)
                _player.Heal(tier.damage * GlobalUpgradeMultiplier * Time.deltaTime);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = new Color(1f, 0.4f, 0.7f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, config.GetTier(TierIndex).range);
        }
#endif
    }
}
