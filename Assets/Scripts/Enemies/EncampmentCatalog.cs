using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.Enemies
{
    // All campaign encampments; lives in Resources so run-scene systems can
    // resolve the hub's selection without scene references.
    [CreateAssetMenu(menuName = "BulletHeaven/EncampmentCatalog")]
    public class EncampmentCatalog : ScriptableObject
    {
        public EncampmentConfig[] encampments;

        public EncampmentConfig FindById(string encampmentId)
        {
            foreach (var e in encampments)
                if (e != null && e.encampmentId == encampmentId) return e;
            return null;
        }

        // The encampment selected in the hub, falling back to the first entry.
        public static EncampmentConfig Current
        {
            get
            {
                var catalog = Resources.Load<EncampmentCatalog>("EncampmentCatalog");
                if (catalog == null || catalog.encampments == null || catalog.encampments.Length == 0)
                    return null;

                string id = SaveManager.Instance != null
                    ? SaveManager.Instance.Data.selectedEncampmentId
                    : SaveData.DefaultLevelId;
                var found = catalog.FindById(id);
                return found != null ? found : catalog.encampments[0];
            }
        }
    }
}
