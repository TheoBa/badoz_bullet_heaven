using UnityEngine;
using BulletHeaven.Player;

namespace BulletHeaven.Skills
{
    [CreateAssetMenu(fileName = "RallyProtocol", menuName = "BulletHeaven/Skills/RallyProtocol")]
    public class RallyProtocol : SkillBase
    {
        [SerializeField] private float radius       = 5f;
        [SerializeField] private float intervalMult = 0.7f; // -30% fire interval

        public override void ApplyToPlayer(PlayerStatsRuntime runtime)
        {
            SynergyEffects.RallyRadius       = Mathf.Max(SynergyEffects.RallyRadius, radius);
            SynergyEffects.RallyIntervalMult = intervalMult;
        }
    }
}
