using UnityEngine;
using BulletHeaven.Enemies;

namespace BulletHeaven.Structures
{
    // Funnels XP to the player: any orb inside range gets force-attracted so it
    // flies to the player without needing pickup-radius proximity.
    public class XPCollectorStructure : StructureBase
    {
        private const float TickInterval = 0.5f;
        private float _tick;

        void Update()
        {
            if (IsDestroyed || config == null) return;

            _tick += Time.deltaTime;
            if (_tick < TickInterval) return;
            _tick = 0f;

            float range   = config.GetTier(TierIndex).range;
            float rangeSq = range * range;
            // Orbs carry no collider, so scan components; live orb counts stay small.
            foreach (var orb in Object.FindObjectsByType<XPOrb>())
                if (((Vector2)orb.transform.position - (Vector2)transform.position).sqrMagnitude <= rangeSq)
                    orb.ForceAttract();
        }
    }
}
