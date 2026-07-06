using UnityEngine;

namespace BulletHeaven.Enemies
{
    // Slow, high HP, high contact damage — siege battering ram
    public class TankEnemy : EnemyBase
    {
        protected override void Awake()
        {
            base.Awake();
            maxHP         = 100f;
            moveSpeed     = 1.2f;
            contactDamage = 20f;
            xpValue       = 15f;
            scrapValue    = 3;
            aggroMode     = EnemyAggroMode.Siege;
            deathVfxColor = new Color(0.45f, 0.08f, 0.08f);
        }
    }
}
