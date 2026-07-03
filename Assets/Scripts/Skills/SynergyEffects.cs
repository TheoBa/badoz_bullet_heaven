using UnityEngine;
using BulletHeaven.Player;
using BulletHeaven.Structures;

namespace BulletHeaven.Skills
{
    // Run-scoped state for synergy skills bridging character and base.
    // Reset by RunData.StartRun; consumed by TurretTower and EnemyBase.
    public static class SynergyEffects
    {
        // Fraction of the player's bonus damage multiplier turrets inherit (0 = off).
        public static float TurretDamageInherit;

        // HP restored to the nearest structure when an enemy dies near it (0 = off).
        public static float KillRepairAmount;
        public const  float KillRepairRadius = 4f;

        // Turrets within this radius of the player fire faster (0 = off).
        public static float RallyRadius;
        public static float RallyIntervalMult = 0.7f;

        private static PlayerStatsRuntime _player;

        public static void Reset()
        {
            TurretDamageInherit = 0f;
            KillRepairAmount    = 0f;
            RallyRadius         = 0f;
            RallyIntervalMult   = 0.7f;
            _player             = null;
        }

        private static PlayerStatsRuntime Player
        {
            get
            {
                if (_player == null)
                {
                    var go = GameObject.FindGameObjectWithTag("Player");
                    _player = go != null ? go.GetComponent<PlayerStatsRuntime>() : null;
                }
                return _player;
            }
        }

        public static float GetTurretDamage(float baseDamage)
        {
            if (TurretDamageInherit <= 0f || Player == null) return baseDamage;
            return baseDamage * (1f + TurretDamageInherit * (Player.DamageMultiplier - 1f));
        }

        public static float GetTurretInterval(float baseInterval, Vector3 turretPos)
        {
            if (RallyRadius <= 0f || Player == null) return baseInterval;
            return Vector2.Distance(turretPos, Player.transform.position) <= RallyRadius
                ? baseInterval * RallyIntervalMult
                : baseInterval;
        }

        // Called from EnemyBase.OnDeath.
        public static void NotifyKill(Vector2 position)
        {
            if (KillRepairAmount <= 0f) return;

            var nearest = StructureRegistry.NearestTo(position);
            if (nearest == null) return;
            if (Vector2.Distance(nearest.transform.position, position) > KillRepairRadius) return;

            if      (nearest is StructureBase structure) structure.Repair(KillRepairAmount);
            else if (nearest is BaseCore core)           core.Repair(KillRepairAmount);
        }
    }
}
