using UnityEngine;
using BulletHeaven.Player;

namespace BulletHeaven.Skills
{
    [CreateAssetMenu(fileName = "KillRepair", menuName = "BulletHeaven/Skills/KillRepair")]
    public class KillRepair : SkillBase
    {
        [SerializeField] private float repairPerKill = 5f;

        public override void ApplyToPlayer(PlayerStatsRuntime runtime) =>
            SynergyEffects.KillRepairAmount += repairPerKill;
    }
}
