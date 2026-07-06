using UnityEngine;
using UnityEngine.Pool;

namespace BulletHeaven.Core
{
    public class GameObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int defaultCapacity = 20;
        [SerializeField] private int maxSize         = 100;

        private ObjectPool<GameObject> _pool;

        public GameObject Prefab => prefab;

        void Awake() => BuildPool();

        private void BuildPool()
        {
            _pool = new ObjectPool<GameObject>(
                createFunc:      CreateObj,
                actionOnGet:     obj => obj.SetActive(true),
                actionOnRelease: obj => obj.SetActive(false),
                actionOnDestroy: obj => Destroy(obj),
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize:         maxSize
            );
        }

        public GameObject Get()                   => _pool.Get();
        public void       Release(GameObject obj) => _pool.Release(obj);

        private GameObject CreateObj()
        {
            var obj = Instantiate(prefab);
            // Parent to the pool itself so pooled instances inherit its scene/lifetime —
            // otherwise a DontDestroyOnLoad pool's own instances stay scene-scoped and get
            // destroyed on scene unload while the pool's free-list still references them.
            obj.transform.SetParent(transform, false);
            obj.SetActive(false);
            return obj;
        }

        // Additive factory for pools created at runtime with no scene wiring
        // (e.g. CombatFXService's VFX pools) — fully separate from scene-authored pools.
        public static GameObjectPool CreateRuntime(GameObject prefab, Transform parent = null,
            int defaultCapacity = 20, int maxSize = 100)
        {
            var go = new GameObject($"Pool_{prefab.name}");
            if (parent != null) go.transform.SetParent(parent, false);

            var pool = go.AddComponent<GameObjectPool>();
            pool.prefab          = prefab;
            pool.defaultCapacity = defaultCapacity;
            pool.maxSize         = maxSize;
            pool.BuildPool();
            return pool;
        }
    }
}
