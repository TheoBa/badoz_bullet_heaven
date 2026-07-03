using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Structures
{
    // Grants one extra respawn for the current run when it spawns with the base
    // layout. The charge persists even if the beacon is later destroyed.
    public class RespawnBeaconStructure : StructureBase
    {
        void Start()
        {
            GameManager.Instance?.RunData.AddBonusLife();
        }
    }
}
