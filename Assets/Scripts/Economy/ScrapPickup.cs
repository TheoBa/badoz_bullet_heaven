using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Player;

namespace BulletHeaven.Economy
{
    // Pooled scrap drop. Magnet-attracts to the player like XPOrb, adds run-scoped scrap.
    public class ScrapPickup : MonoBehaviour
    {
        [SerializeField] private int scrapValue = 1;

        private const float MagnetSpeed = 8f;

        private GameObjectPool     _pool;
        private Transform          _player;
        private PlayerStatsRuntime _playerStats;
        private bool               _attracted;

        public void Init(GameObjectPool pool, int value = 1)
        {
            _pool       = pool;
            scrapValue  = value;
            _attracted  = false;

            var playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null)
            {
                _player      = playerGO.transform;
                _playerStats = playerGO.GetComponent<PlayerStatsRuntime>();
            }
        }

        void Update()
        {
            if (_player == null) return;

            float dist   = Vector2.Distance(transform.position, _player.position);
            float radius = _playerStats != null ? _playerStats.PickupRadius : 2f;

            if (dist <= radius || _attracted)
            {
                _attracted = true;
                transform.position = Vector2.MoveTowards(
                    transform.position, _player.position, MagnetSpeed * Time.deltaTime);
            }

            if (dist < 0.2f) Collect();
        }

        private void Collect()
        {
            GameManager.Instance?.RunData.AddScrap(scrapValue);
            _pool?.Release(gameObject);
        }
    }
}
