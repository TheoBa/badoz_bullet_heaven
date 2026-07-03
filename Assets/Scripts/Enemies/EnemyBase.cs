using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Structures;

namespace BulletHeaven.Enemies
{
    // Hunters chase the player; siege units beeline the nearest structure and attack it.
    public enum EnemyAggroMode { Hunter, Siege }

    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class EnemyBase : MonoBehaviour, IDamageable
    {
        private const int   StructureLayer        = 9;
        private const float TargetRefreshInterval = 1f; // siege targets can be destroyed/added mid-wave

        [Header("Stats")]
        [SerializeField] protected float maxHP           = 30f;
        [SerializeField] protected float moveSpeed       = 2.5f;
        [SerializeField] protected float contactDamage   = 10f;
        [SerializeField] protected float xpValue         = 5f;
        [SerializeField] protected float resourceDropChance = 0.02f;
        [SerializeField] protected float scrapDropChance = 0.25f;
        [SerializeField] protected int   scrapValue      = 1;

        [Header("Aggro")]
        [SerializeField] protected EnemyAggroMode aggroMode = EnemyAggroMode.Hunter;

        public float MaxHP           => maxHP;
        public float XPValue         => xpValue;
        public float ResourceDropChance => resourceDropChance;
        public float ScrapDropChance => scrapDropChance;
        public int   ScrapValue      => scrapValue;
        public EnemyAggroMode AggroMode => aggroMode;

        protected float       CurrentHP;
        protected Transform   PlayerTransform;
        protected Transform   TargetTransform;
        protected Rigidbody2D Rb;
        private   bool        _isDead;
        private   float       _targetRefreshTimer;

        // Slow debuff (SlowZone structures re-apply every tick, so short durations).
        private float _slowMultiplier = 1f;
        private float _slowExpiry;

        public void ApplySlow(float multiplier, float duration)
        {
            _slowMultiplier = Mathf.Clamp01(multiplier);
            _slowExpiry     = Time.time + duration;
        }

        protected float EffectiveMoveSpeed =>
            moveSpeed * (Time.time < _slowExpiry ? _slowMultiplier : 1f);

        protected virtual void Awake()
        {
            Rb         = GetComponent<Rigidbody2D>();
            Rb.gravityScale   = 0f;
            Rb.freezeRotation = true;
            Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        protected virtual void Start()
        {
            CurrentHP = maxHP;
            var playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null) PlayerTransform = playerGO.transform;
            AcquireTarget();
        }

        protected virtual void FixedUpdate()
        {
            if (_isDead) return;

            _targetRefreshTimer -= Time.fixedDeltaTime;
            if (TargetTransform == null || _targetRefreshTimer <= 0f)
            {
                AcquireTarget();
                _targetRefreshTimer = TargetRefreshInterval;
            }

            if (TargetTransform == null) return;
            MoveTowardTarget();
        }

        // Hunter → player. Siege → nearest structure, falling back to the player
        // so units are never idle if no structure is alive.
        protected virtual void AcquireTarget()
        {
            if (aggroMode == EnemyAggroMode.Siege)
            {
                var structure = StructureRegistry.NearestTo(transform.position);
                TargetTransform = structure != null ? structure.transform : PlayerTransform;
            }
            else
            {
                TargetTransform = PlayerTransform;
            }
        }

        protected virtual void MoveTowardTarget()
        {
            Vector2 dir = (TargetTransform.position - transform.position).normalized;
            Rb.linearVelocity = dir * EffectiveMoveSpeed;
        }

        // Kept for hunter-style subclasses (Charger) that steer at the player directly.
        protected virtual void MoveTowardPlayer()
        {
            if (PlayerTransform == null) return;
            Vector2 dir = (PlayerTransform.position - transform.position).normalized;
            Rb.linearVelocity = dir * EffectiveMoveSpeed;
        }

        public virtual bool TakeDamage(float amount)
        {
            if (_isDead) return false;
            CurrentHP -= amount;
            if (CurrentHP <= 0f) { Die(); return true; }
            return false;
        }

        protected virtual void Die()
        {
            _isDead           = true;
            Rb.linearVelocity = Vector2.zero;
            OnDeath();
            // Destroy rather than deactivate: inactive corpses accumulated for the
            // whole run (v0 leak). WaveSpawner's alive-tracking handles null fine.
            Destroy(gameObject);
        }

        // Override in subclasses for special death FX; base notifies managers
        protected virtual void OnDeath()
        {
            GameManager.Instance?.RunData.AddKill();
            DropManager.Instance?.OnEnemyDied(this);
            BulletHeaven.Skills.SynergyEffects.NotifyKill(transform.position);
        }

        void OnCollisionStay2D(Collision2D col)
        {
            if (_isDead) return;

            var player = col.gameObject.GetComponent<BulletHeaven.Player.PlayerStatsRuntime>();
            if (player != null)
            {
                player.ApplyDamage(contactDamage * Time.fixedDeltaTime);
                return;
            }

            // Siege units grind down structures on contact (damage-per-second, like player contact)
            if (aggroMode == EnemyAggroMode.Siege && col.gameObject.layer == StructureLayer)
                col.gameObject.GetComponent<IDamageable>()?.TakeDamage(contactDamage * Time.fixedDeltaTime);
        }

        // Scale stats for higher tiers (called by WaveSpawner)
        public virtual void ApplyTierScaling(float hpMult, float speedMult, float dmgMult)
        {
            maxHP         *= hpMult;
            moveSpeed     *= speedMult;
            contactDamage *= dmgMult;
            CurrentHP      = maxHP;
        }
    }
}
