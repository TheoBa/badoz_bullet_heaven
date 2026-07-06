using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Pickups;

namespace BulletHeaven.Economy
{
    // Pooled scrap drop. Magnet-attracts to the player like XPOrb, adds run-scoped scrap.
    public class ScrapPickup : PickupBehaviour
    {
        [SerializeField] private int scrapValue = 1;

        public void Init(GameObjectPool pool, int value = 1)
        {
            _pool      = pool;
            scrapValue = value;
            ResetAttraction();
            InitPlayerRefs();
        }

        protected override void OnCollect() => GameManager.Instance?.RunData.AddScrap(scrapValue);

        protected override void ReleaseSelf() => _pool?.Release(gameObject);
    }
}
