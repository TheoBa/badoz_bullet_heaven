using UnityEngine;

namespace BulletHeaven.Enemies
{
    // Ashen Frontier native: tiny, fast pack hunter. Individually harmless,
    // deadly in the swarms the encampment pool (and its boss) produces.
    public class SwarmerEnemy : EnemyBase
    {
        protected override void Awake()
        {
            base.Awake();
            maxHP           = 10f;
            moveSpeed       = 4.2f;
            contactDamage   = 5f;
            xpValue         = 3f;
            scrapDropChance = 0.15f;
            aggroMode       = EnemyAggroMode.Hunter;
            deathVfxColor   = new Color(0.85f, 0.45f, 0.4f);
        }
    }
}
