using UnityEngine;

namespace BulletHeaven.Core
{
    // Optional hit-location payload for IDamageable.TakeDamage. default(HitInfo)
    // signals "no data" via hasData=false — callers fall back to transform.position.
    public readonly struct HitInfo
    {
        public readonly Vector2 point;
        public readonly Vector2 direction;
        public readonly bool    hasData;

        public HitInfo(Vector2 point, Vector2 direction)
        {
            this.point     = point;
            this.direction = direction;
            hasData        = true;
        }
    }
}
