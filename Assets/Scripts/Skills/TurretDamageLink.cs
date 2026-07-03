using UnityEngine;
using BulletHeaven.Player;

namespace BulletHeaven.Skills
{
    [CreateAssetMenu(fileName = "TurretDamageLink", menuName = "BulletHeaven/Skills/TurretDamageLink")]
    public class TurretDamageLink : SkillBase
    {
        [Tooltip("Fraction of the player's bonus damage multiplier turrets inherit")]
        [SerializeField] private float inheritFraction = 1f;

        public override void ApplyToPlayer(PlayerStatsRuntime runtime) =>
            SynergyEffects.TurretDamageInherit += inheritFraction;
    }
}
