using BulletHeaven.Core;
using BulletHeaven.Pickups;

namespace BulletHeaven.Enemies
{
    public class XPOrb : PickupBehaviour
    {
        private float _xpValue;

        public void Init(GameObjectPool pool, float xpValue)
        {
            _pool    = pool;
            _xpValue = xpValue;
            ResetAttraction();
            InitPlayerRefs();
        }

        protected override void OnCollect()
        {
            float gain = _xpValue * (_playerStats != null ? _playerStats.XPGainMultiplier : 1f);
            XPManager.Instance?.AddXP(gain);
        }

        protected override void ReleaseSelf() => _pool?.Release(gameObject);
    }
}
