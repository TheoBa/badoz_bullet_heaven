using System;
using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Structures
{
    // The heart of the player's base. Run-scoped singleton — the run ends when it falls.
    public class BaseCore : MonoBehaviour, IDamageable
    {
        public static BaseCore Instance { get; private set; }

        [Header("Stats")]
        [SerializeField] private float maxHP = 500f;

        public float MaxHP     => maxHP;
        public float CurrentHP { get; private set; }
        public bool  IsDestroyed { get; private set; }

        // (currentHP, maxHP) — fired on damage and repair
        public event Action<float, float> OnHPChanged;
        public event Action OnCoreDestroyed;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance  = this;
            CurrentHP = maxHP;
            StructureRegistry.Register(this);
        }

        void OnDestroy()
        {
            StructureRegistry.Unregister(this);
            if (Instance == this) Instance = null;
        }

        public bool TakeDamage(float amount, HitInfo hitInfo = default)
        {
            if (IsDestroyed) return false;

            CurrentHP = Mathf.Max(0f, CurrentHP - amount);
            OnHPChanged?.Invoke(CurrentHP, maxHP);

            if (CurrentHP <= 0f)
            {
                Fall();
                return true;
            }
            return false;
        }

        public void Repair(float amount)
        {
            if (IsDestroyed) return;
            CurrentHP = Mathf.Min(maxHP, CurrentHP + amount);
            OnHPChanged?.Invoke(CurrentHP, maxHP);
        }

        private void Fall()
        {
            IsDestroyed = true;
            OnCoreDestroyed?.Invoke();
            GameManager.Instance?.EndRun(RunResult.BaseDestroyed);
        }
    }
}
