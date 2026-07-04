using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using BulletHeaven.Structures;

namespace BulletHeaven.World
{
    // Runtime 2D navmesh for the run arena. Unity's NavMesh bakes on the XZ
    // plane, so we bake in a local XZ "bake space" and add the data rotated
    // -90° about X, laying the mesh flat on the world XY plane the game uses
    // (world (x, y) ↔ bake-local (x, 0, y)). Sources are built by hand: one
    // big walkable ground box plus a not-walkable box per registered
    // structure collider — sprite/2D-collider scenes have nothing the stock
    // NavMeshSurface source collectors could pick up.
    public class NavMeshController2D : MonoBehaviour
    {
        public static NavMeshController2D Instance { get; private set; }

        private const float GroundExtent = 80f; // walkable square side length
        private const int   AreaWalkable = 0;
        private const int   AreaBlocked  = 1;   // builtin "Not Walkable"

        private static readonly Quaternion BakeToWorld = Quaternion.Euler(-90f, 0f, 0f);

        private NavMeshData         _data;
        private NavMeshDataInstance _instance;
        private readonly List<NavMeshBuildSource> _sources = new();

        // Structures mark the mesh dirty as they spawn/die; rebakes batch at
        // most twice a second so a wave chewing through a wall line doesn't
        // trigger one bake per destroyed segment. Static so StructureBase can
        // signal without a scene lookup (no-op outside runs — the flag just
        // waits for the next controller).
        private static bool _dirty;
        private float _rebakeCooldown;

        public static void MarkDirty() => _dirty = true;

        void Update()
        {
            _rebakeCooldown -= Time.unscaledDeltaTime;
            if (_dirty && _rebakeCooldown <= 0f)
            {
                _dirty          = false;
                _rebakeCooldown = 0.5f;
                Rebake();
            }
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            _data     = new NavMeshData();
            _instance = NavMesh.AddNavMeshData(_data, Vector3.zero, BakeToWorld);
        }

        IEnumerator Start()
        {
            // One frame late so BaseLayoutSpawner has placed the base first.
            yield return null;
            Rebake();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _instance.Remove();
        }

        public void Rebake()
        {
            _sources.Clear();
            _sources.Add(BoxSource(Vector2.zero, new Vector2(GroundExtent, GroundExtent), 0.1f, AreaWalkable));

            // Every registered structure (walls, turrets, the core) blocks paths.
            foreach (var c in StructureRegistry.All)
            {
                if (c == null) continue;
                var col = c.GetComponent<Collider2D>();
                if (col == null || col.isTrigger) continue; // traps are walk-over
                var b = col.bounds;
                _sources.Add(BoxSource(b.center, b.size, 2f, AreaBlocked));
            }

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.35f; // matches enemy colliders (0.5 * 0.9 scale, minus slack)
            var bounds = new Bounds(Vector3.zero, new Vector3(GroundExtent + 20f, 20f, GroundExtent + 20f));
            NavMeshBuilder.UpdateNavMeshDataAsync(_data, settings, _sources, bounds);
        }

        // World-XY box → bake-space source lying on the local XZ plane.
        private static NavMeshBuildSource BoxSource(Vector2 worldCenter, Vector2 worldSize, float height, int area)
        {
            return new NavMeshBuildSource
            {
                shape     = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.TRS(new Vector3(worldCenter.x, 0f, worldCenter.y), Quaternion.identity, Vector3.one),
                size      = new Vector3(worldSize.x, height, worldSize.y),
                area      = area,
            };
        }
    }
}
