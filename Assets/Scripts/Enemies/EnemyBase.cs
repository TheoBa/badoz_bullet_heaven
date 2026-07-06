using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using BulletHeaven.Core;
using BulletHeaven.Structures;
using BulletHeaven.VFX;

namespace BulletHeaven.Enemies
{
    // Hunters chase the player; siege units path to the nearest structure and
    // attack it. The special-aggro variants prioritize one structure category
    // (wall-breakers, turret-snipers), falling back to any structure.
    public enum EnemyAggroMode { Hunter, Siege, SiegeWalls, SiegeTurrets }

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

        [Header("Visual")]
        [SerializeField] protected Color deathVfxColor = Color.white;
        [Tooltip("Optional low-poly model prefab to instantiate as a child once Phase 2 art is sourced. Null = keep the current SpriteRenderer visual.")]
        [SerializeField] protected GameObject modelOverride;

        [Header("Aggro")]
        [SerializeField] protected EnemyAggroMode aggroMode = EnemyAggroMode.Hunter;

        public float MaxHP           => maxHP;
        public float XPValue         => xpValue;
        public float ResourceDropChance => resourceDropChance;
        public float ScrapDropChance => scrapDropChance;
        public int   ScrapValue      => scrapValue;
        public EnemyAggroMode AggroMode => aggroMode;

        protected float         CurrentHP;
        protected Transform     PlayerTransform;
        protected Transform     TargetTransform;
        protected Rigidbody2D   Rb;
        private   FlashableRenderer _flashTarget;
        private   bool          _isDead;
        private   float         _targetRefreshTimer;
        private   bool          _knockedBack;

        private static readonly AnimationCurve HitFlashCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        private static readonly AnimationCurve KnockbackCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        private const float HitFlashDuration = 0.08f;

        private Coroutine _hitFlashRoutine;
        private Coroutine _knockbackRoutine;

        // NavMesh pathfinding (v1.1): agents route around placed structures.
        // Subclasses that steer with raw velocity (Charger) opt out.
        protected NavMeshAgent Agent;
        protected virtual bool UsesNavAgent => true;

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
            Rb           = GetComponent<Rigidbody2D>();
            // Phase 2 hook: once model prefabs carry an Animator (idle/hit/death states),
            // cache it here too and drive triggers from PlayHitFlash()/Die() — deferred
            // until a real AnimatorController exists so trigger names aren't guessed blind.
            _flashTarget = new FlashableRenderer(gameObject);
            Rb.gravityScale   = 0f;
            Rb.freezeRotation = true;
            Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (UsesNavAgent)
            {
                // Agent-driven movement: the agent moves the transform, so the
                // body goes kinematic (full contacts keep structure/player
                // collision callbacks alive).
                Agent = gameObject.AddComponent<NavMeshAgent>();
                Agent.updateRotation   = false;
                Agent.updateUpAxis     = false; // mesh lies on the XY plane
                Agent.radius           = 0.35f;
                Agent.height           = 1f;
                Agent.acceleration     = 999f;
                Agent.angularSpeed     = 0f;
                Agent.stoppingDistance = 0.05f;
                Agent.autoBraking      = false;

                Rb.bodyType                 = RigidbodyType2D.Kinematic;
                Rb.useFullKinematicContacts = true;
            }
        }

        private bool AgentReady => Agent != null && Agent.enabled && Agent.isOnNavMesh;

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
            if (!_knockedBack) MoveTowardTarget();
            SiegeGrind();
        }

        // Agents halt at the carve boundary around structures, so their
        // colliders may never touch — grind the target by proximity instead
        // of relying on OnCollisionStay2D alone.
        private void SiegeGrind()
        {
            if (!IsSiege || TargetTransform == null) return;
            if (TargetTransform.gameObject.layer != StructureLayer) return;

            var damageable = TargetTransform.GetComponent<IDamageable>();
            if (damageable == null) return;

            var scale = TargetTransform.localScale;
            float reach = 0.9f + 0.7f * Mathf.Max(scale.x, scale.y); // multi-cell structures are wider
            if (((Vector2)TargetTransform.position - (Vector2)transform.position).sqrMagnitude <= reach * reach)
                damageable.TakeDamage(contactDamage * Time.fixedDeltaTime);
        }

        protected bool IsSiege => aggroMode != EnemyAggroMode.Hunter;

        // Hunter → player. Siege → nearest structure (special-aggro variants
        // prefer their category first), falling back to the player so units
        // are never idle if no structure is alive.
        protected virtual void AcquireTarget()
        {
            if (!IsSiege)
            {
                TargetTransform = PlayerTransform;
                return;
            }

            Component structure = aggroMode switch
            {
                EnemyAggroMode.SiegeWalls   => StructureRegistry.NearestOfType(transform.position, StructureType.Wall),
                EnemyAggroMode.SiegeTurrets => StructureRegistry.NearestOfType(transform.position, StructureType.Turret),
                _                           => null,
            };
            structure ??= StructureRegistry.NearestTo(transform.position);

            TargetTransform = structure != null ? structure.transform : PlayerTransform;
        }

        protected virtual void MoveTowardTarget()
        {
            if (AgentReady)
            {
                Rb.linearVelocity = Vector2.zero;
                Agent.speed = EffectiveMoveSpeed;
                Agent.SetDestination(TargetTransform.position);
            }
            else
            {
                // Mesh still baking (or agent-less subclass): straight-line fallback.
                Vector2 dir = (TargetTransform.position - transform.position).normalized;
                Rb.linearVelocity = dir * EffectiveMoveSpeed;
            }
        }

        // Blink helper (Burrower): keeps the agent's internal position in sync.
        protected void TeleportTo(Vector2 position)
        {
            if (AgentReady) Agent.Warp(position);
            else            Rb.position = position;
        }

        // Kept for hunter-style subclasses (Charger) that steer at the player directly.
        protected virtual void MoveTowardPlayer()
        {
            if (PlayerTransform == null) return;
            Vector2 dir = (PlayerTransform.position - transform.position).normalized;
            Rb.linearVelocity = dir * EffectiveMoveSpeed;
        }

        public virtual bool TakeDamage(float amount, HitInfo hitInfo = default)
        {
            if (_isDead) return false;
            CurrentHP -= amount;
            CombatFXService.Instance?.OnEnemyHit(this, amount, hitInfo);
            if (CurrentHP <= 0f) { Die(); return true; }
            return false;
        }

        public void PlayHitFlash()
        {
            if (!_flashTarget.HasTarget) return;

            if (_hitFlashRoutine != null) StopCoroutine(_hitFlashRoutine);
            _hitFlashRoutine = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            float t = 0f;
            while (t < HitFlashDuration)
            {
                t += Time.deltaTime;
                float flashAmount = HitFlashCurve.Evaluate(t / HitFlashDuration);
                _flashTarget.SetColor(Color.Lerp(_flashTarget.BaseColor, Color.white, flashAmount));
                yield return null;
            }
            _flashTarget.ResetColor();
            _hitFlashRoutine = null;
        }

        public void ApplyKnockback(Vector2 direction, float distance = 0.25f, float duration = 0.12f)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            if (_knockbackRoutine != null) StopCoroutine(_knockbackRoutine);
            _knockbackRoutine = StartCoroutine(KnockbackRoutine(direction.normalized, distance, duration));
        }

        // Unified for both NavMeshAgent-driven enemies (kinematic body) and
        // agent-less ones (dynamic body, e.g. ChargerEnemy): disable the agent
        // so FixedUpdate's fallback steering doesn't fight the manual lerp, then
        // re-sync via Agent.Warp. No physics impulse — it won't move kinematic bodies.
        private IEnumerator KnockbackRoutine(Vector2 direction, float distance, float duration)
        {
            _knockedBack = true;
            bool hadAgent = AgentReady;
            if (hadAgent) Agent.enabled = false;

            Vector2 startPos = Rb.position;
            Vector2 endPos   = startPos + direction * distance;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float n = KnockbackCurve.Evaluate(Mathf.Clamp01(t / duration));
                Rb.MovePosition(Vector2.Lerp(startPos, endPos, n));
                yield return null;
            }
            Rb.MovePosition(endPos);

            if (hadAgent)
            {
                Agent.enabled = true;
                Agent.Warp(Rb.position);
            }
            _knockedBack      = false;
            _knockbackRoutine = null;
        }

        protected virtual void Die()
        {
            _isDead           = true;
            Rb.linearVelocity = Vector2.zero;
            if (AgentReady) Agent.isStopped = true;
            CombatFXService.Instance?.OnEnemyDeath(this, deathVfxColor);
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
            if (IsSiege && col.gameObject.layer == StructureLayer)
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
