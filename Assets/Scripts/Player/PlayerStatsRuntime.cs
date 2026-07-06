using System.Collections.Generic;
using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Meta;
using BulletHeaven.Structures;
using BulletHeaven.VFX;

namespace BulletHeaven.Player
{
    public class PlayerStatsRuntime : MonoBehaviour
    {
        [SerializeField] private PlayerStats      baseStats;
        [SerializeField] private PassiveTreeData  passiveTree;
        [SerializeField] private HeroTreeData     heroTree; // falls back to Resources/HeroTreeData

        // Current HP
        public float CurrentHP  { get; private set; }

        // Merged stat values (base + hub bonuses + run skill bonuses)
        public float MaxHP            => baseStats.maxHP            + GetBonus(StatType.MaxHP);
        public float Speed            => baseStats.speed            + GetBonus(StatType.Speed);
        public float DamageMultiplier => baseStats.damageMultiplier + GetBonus(StatType.DamageMultiplier);
        public float XPGainMultiplier => baseStats.xpGainMultiplier + GetBonus(StatType.XPGainMultiplier);
        public float PickupRadius     => baseStats.pickupRadius     + GetBonus(StatType.PickupRadius);

        public bool  IsDead           { get; private set; }

        // Bespoke skill hooks that don't fit the base+hub+run StatType bonus system.
        public float ArmorFlat     { get; private set; }
        public bool  ShieldEnabled { get; private set; }

        private const float ShieldCooldownDuration = 8f;
        private const float RespawnInvulnDuration  = 2f;
        private const float HeavyDamageThreshold   = 15f;
        private const float LightShakeCooldown     = 0.15f;

        private float _shieldCooldownRemaining;
        private float _invulnRemaining;
        private float _shakeCooldownRemaining;

        public bool IsInvulnerable => _invulnRemaining > 0f;

        private readonly Dictionary<StatType, float> _runBonuses = new();

        void Start() => Initialize();

        void Update()
        {
            if (_shieldCooldownRemaining > 0f)
                _shieldCooldownRemaining -= Time.deltaTime;
            if (_invulnRemaining > 0f)
                _invulnRemaining -= Time.deltaTime;
            if (_shakeCooldownRemaining > 0f)
                _shakeCooldownRemaining -= Time.deltaTime;
        }

        public void Initialize()
        {
            _runBonuses.Clear();
            IsDead = false;

            if (heroTree == null) heroTree = Resources.Load<HeroTreeData>("HeroTreeData");

            if (SaveManager.Instance != null)
            {
                foreach (StatType stat in System.Enum.GetValues(typeof(StatType)))
                {
                    float hubBonus = 0f;
                    if (passiveTree != null) hubBonus += SaveManager.Instance.GetPassiveBonus(passiveTree, stat);
                    if (heroTree != null)    hubBonus += SaveManager.Instance.GetHeroBonus(heroTree, stat);
                    if (hubBonus != 0f) AddRunBonus(stat, hubBonus);
                }
            }

            CurrentHP = MaxHP;
        }

        public void AddRunBonus(StatType stat, float value)
        {
            _runBonuses.TryGetValue(stat, out float current);
            _runBonuses[stat] = current + value;
        }

        // Convenience for skills expressed as "+N% of base X" (e.g. +50% pickup radius).
        public void AddPercentBonus(StatType stat, float percent)
        {
            float baseValue = stat switch
            {
                StatType.MaxHP            => baseStats.maxHP,
                StatType.Speed            => baseStats.speed,
                StatType.DamageMultiplier => baseStats.damageMultiplier,
                StatType.XPGainMultiplier => baseStats.xpGainMultiplier,
                StatType.PickupRadius     => baseStats.pickupRadius,
                _                         => 0f
            };
            AddRunBonus(stat, baseValue * percent);
        }

        public void AddArmor(float amount) => ArmorFlat += amount;

        public void EnableShield()
        {
            ShieldEnabled            = true;
            _shieldCooldownRemaining = 0f; // ready immediately on pickup
        }

        public void ApplyDamage(float amount)
        {
            if (IsDead || IsInvulnerable) return;

            if (ShieldEnabled && _shieldCooldownRemaining <= 0f)
            {
                _shieldCooldownRemaining = ShieldCooldownDuration;
                return; // fully absorbed
            }

            float mitigated = Mathf.Max(0f, amount - ArmorFlat);
            CurrentHP = Mathf.Max(0f, CurrentHP - mitigated);

            if (mitigated >= HeavyDamageThreshold)
            {
                CameraShakeService.Instance?.ShakeHeavy();
                _shakeCooldownRemaining = LightShakeCooldown; // absorb into the same window, avoid an immediate double-shake
            }
            else if (_shakeCooldownRemaining <= 0f)
            {
                CameraShakeService.Instance?.ShakeLight();
                _shakeCooldownRemaining = LightShakeCooldown;
            }

            if (CurrentHP <= 0f) Die();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
        }

        private float GetBonus(StatType stat)
        {
            _runBonuses.TryGetValue(stat, out float val);
            return val;
        }

        // Death consumes a life (hub-gated upgrade) and respawns at the base
        // while it still stands; otherwise the run ends (v0 behavior).
        private void Die()
        {
            var runData = GameManager.Instance != null ? GameManager.Instance.RunData : null;
            if (runData != null && BaseCore.Instance != null && !BaseCore.Instance.IsDestroyed && runData.UseLife())
            {
                RespawnAtBase();
                return;
            }

            IsDead = true;
            GameManager.Instance?.EndRun(RunResult.Death);
        }

        private void RespawnAtBase()
        {
            transform.position = BaseCore.Instance.transform.position + new Vector3(0f, -2f, 0f);
            CurrentHP          = MaxHP;
            _invulnRemaining   = RespawnInvulnDuration;
        }
    }
}
