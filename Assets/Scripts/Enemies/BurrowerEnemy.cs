using UnityEngine;

namespace BulletHeaven.Enemies
{
    // Verdant Outpost native: slow siege digger that periodically burrows,
    // teleporting a few cells toward its target — walls slow it down less
    // than they'd like.
    public class BurrowerEnemy : EnemyBase
    {
        [SerializeField] private float burrowInterval = 4f;
        [SerializeField] private float burrowDistance = 3.5f;

        private float _burrowTimer;

        protected override void Awake()
        {
            base.Awake();
            maxHP         = 40f;
            moveSpeed     = 1.8f;
            contactDamage = 10f;
            xpValue       = 9f;
            aggroMode     = EnemyAggroMode.SiegeWalls; // dedicated wall-breaker
            deathVfxColor = new Color(0.6f, 0.45f, 0.3f);
        }

        protected override void Start()
        {
            base.Start();
            _burrowTimer = burrowInterval;
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();

            _burrowTimer -= Time.fixedDeltaTime;
            if (_burrowTimer <= 0f)
            {
                _burrowTimer = burrowInterval;
                Burrow();
            }
        }

        private void Burrow()
        {
            if (TargetTransform == null) return;

            Vector2 toTarget = TargetTransform.position - transform.position;
            // Surface just short of the target, never on top of it.
            float hop = Mathf.Min(burrowDistance, Mathf.Max(0f, toTarget.magnitude - 0.8f));
            if (hop <= 0.1f) return;

            TeleportTo(Rb.position + toTarget.normalized * hop);
        }
    }
}
