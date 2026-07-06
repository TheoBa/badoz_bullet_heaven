using UnityEngine;
using BulletHeaven.Audio;
using BulletHeaven.Core;
using BulletHeaven.Player;

namespace BulletHeaven.Pickups
{
    // Shared magnet/collect logic for XPOrb/ScrapPickup. Magnet ramps speed via a
    // curve rather than Lerp-ing position directly to the player — a direct
    // position-Lerp fights the player's continuous movement every frame, whereas
    // ramping speed still always chases the player's current position.
    public abstract class PickupBehaviour : MonoBehaviour
    {
        [SerializeField] protected AnimationCurve magnetSpeedCurve = AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1f);
        [SerializeField] protected float          rampDuration     = 0.5f;
        [SerializeField] protected float          baseMagnetSpeed  = 8f;
        [SerializeField] protected float          collectDistance  = 0.2f;
        [SerializeField] protected GameObject     collectPopPrefab;

        protected GameObjectPool     _pool;
        protected Transform          _player;
        protected PlayerStatsRuntime _playerStats;

        private bool  _attracted;
        private float _attractElapsed;

        protected void InitPlayerRefs()
        {
            var playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null)
            {
                _player      = playerGO.transform;
                _playerStats = playerGO.GetComponent<PlayerStatsRuntime>();
            }
        }

        protected void ResetAttraction()
        {
            _attracted      = false;
            _attractElapsed = 0f;
        }

        // XP Collector structures flip this so the pickup flies to the player from
        // any distance, without waiting for pickup-radius proximity.
        public void ForceAttract()
        {
            if (!_attracted) _attractElapsed = 0f;
            _attracted = true;
        }

        protected virtual void Update()
        {
            if (_player == null) return;

            float dist   = Vector2.Distance(transform.position, _player.position);
            float radius = _playerStats != null ? _playerStats.PickupRadius : 2f;

            if (dist <= radius || _attracted)
            {
                if (!_attracted) _attractElapsed = 0f;
                _attracted = true;
                _attractElapsed += Time.deltaTime;

                float t     = rampDuration > 0f ? Mathf.Clamp01(_attractElapsed / rampDuration) : 1f;
                float speed = baseMagnetSpeed * magnetSpeedCurve.Evaluate(t);
                transform.position = Vector2.MoveTowards(transform.position, _player.position, speed * Time.deltaTime);
            }

            if (dist < collectDistance) CollectInternal();
        }

        private void CollectInternal()
        {
            PlayCollectPop();
            OnCollect();
            ReleaseSelf();
        }

        protected virtual void PlayCollectPop()
        {
            if (collectPopPrefab != null)
                Instantiate(collectPopPrefab, transform.position, Quaternion.identity);
            AudioManager.Instance?.PlaySfx(SfxId.Pickup);
        }

        protected abstract void OnCollect();
        protected abstract void ReleaseSelf();
    }
}
