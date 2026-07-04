using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Structures;

namespace BulletHeaven.Enemies
{
    // v1 flow: build phase (timed, skippable) → spawn wave → fight until cleared →
    // build phase → … Boss waves gate tier advancement (handled via TierManager).
    public class WaveSpawner : MonoBehaviour
    {
        [Tooltip("Fallback config used when TierManager is not present (solo testing)")]
        [SerializeField] private WaveConfig fallbackConfig;
        [SerializeField] private float buildPhaseDuration = 20f;

        public event Action        OnBossWaveStarted;
        public event Action<float> OnBuildPhaseStarted; // duration in seconds
        public event Action        OnBuildPhaseEnded;

        public bool        InBuildPhase        { get; private set; }
        public float       BuildPhaseRemaining { get; private set; }
        public WavePreview NextWavePreview     { get; private set; }

        private int   _wave;        // total waves across all tiers
        private int   _waveInTier;  // waves completed within the current tier
        private bool  _spawning;
        private bool  _waitingForBoss;

        private readonly List<EnemyBase>  _aliveEnemies  = new();
        private readonly List<GameObject> _plannedSpawns = new();
        private readonly List<WaveConfig.EnemyEntry> _mergedPool = new();
        private          bool             _nextIsBossWave;

        // Telegraphed composition of the upcoming wave, shown during build phase.
        public class WavePreview
        {
            public int  waveNumber;
            public bool isBossWave;
            public readonly List<Entry> entries = new();

            public class Entry
            {
                public string enemyName;
                public int    count;
            }
        }

        private WaveConfig ActiveConfig =>
            TierManager.Instance != null ? TierManager.Instance.CurrentWaveConfig : fallbackConfig;

        void Start()
        {
            if (TierManager.Instance != null)
                TierManager.Instance.OnTierAdvanced += OnTierAdvanced;

            // The run opens with a short build phase so the base can be adjusted
            // before the first wave hits.
            float initial = ActiveConfig != null ? Mathf.Max(ActiveConfig.initialDelay, 5f) : 5f;
            EnterBuildPhase(initial);
        }

        void OnDestroy()
        {
            if (TierManager.Instance != null)
                TierManager.Instance.OnTierAdvanced -= OnTierAdvanced;
        }

        void Update()
        {
            if (ActiveConfig == null) return;

            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.GameOver) return;

            if (InBuildPhase)
            {
                BuildPhaseRemaining -= Time.deltaTime;
                if (BuildPhaseRemaining <= 0f) EndBuildPhase();
                return;
            }

            if (_spawning || _waitingForBoss) return;

            // Fighting: wave ends when every spawned enemy is dead.
            _aliveEnemies.RemoveAll(e => e == null || !e.gameObject.activeSelf);
            if (_aliveEnemies.Count == 0)
            {
                RecordWaveCleared();
                EnterBuildPhase(buildPhaseDuration);
            }
        }

        private void EnterBuildPhase(float duration)
        {
            InBuildPhase        = true;
            BuildPhaseRemaining = duration;
            PlanNextWave();
            OnBuildPhaseStarted?.Invoke(duration);
        }

        // Called from build-phase UI ("Start next wave" button).
        public void SkipBuildPhase()
        {
            if (InBuildPhase) EndBuildPhase();
        }

        public int CurrentWaveNumber => _wave;

        // Dev-mode lever: fast-forward wave progression for balancing. Clears
        // the field and re-enters a short build phase at the target wave.
        public void DevJumpToWave(int targetWave)
        {
            foreach (var e in _aliveEnemies)
                if (e != null) Destroy(e.gameObject);
            _aliveEnemies.Clear();
            StopAllCoroutines();
            _spawning       = false;
            _waitingForBoss = false;

            _wave = Mathf.Max(0, targetWave - 1); // next spawned wave IS targetWave
            int bossEvery = TierManager.Instance != null
                ? TierManager.Instance.CurrentTierData.bossEveryNWaves
                : int.MaxValue;
            _waveInTier = bossEvery == int.MaxValue ? _wave : _wave % bossEvery;

            GameManager.Instance?.RunData.DevSetWave(_wave);
            EnterBuildPhase(5f);
        }

        private void EndBuildPhase()
        {
            InBuildPhase = false;
            OnBuildPhaseEnded?.Invoke();
            StartCoroutine(SpawnWave());
        }

        // Rolls the next wave's exact composition up front so the build phase
        // can telegraph what is coming.
        private void PlanNextWave()
        {
            var cfg     = ActiveConfig;
            var tierMgr = TierManager.Instance;
            int nextWave       = _wave + 1;
            int nextWaveInTier = _waveInTier + 1;
            int bossEvery      = tierMgr != null ? tierMgr.CurrentTierData.bossEveryNWaves : int.MaxValue;

            _nextIsBossWave = tierMgr != null && nextWaveInTier % bossEvery == 0;
            _plannedSpawns.Clear();

            var preview = new WavePreview { waveNumber = nextWave, isBossWave = _nextIsBossWave };

            if (_nextIsBossWave)
                preview.entries.Add(new WavePreview.Entry { enemyName = "BOSS", count = 1 });

            if (cfg != null)
            {
                RefreshMergedPool(cfg);

                // Boss waves bring a half-size escort pack alongside the anchor.
                int count = cfg.GetEnemyCount(nextWave);
                if (_nextIsBossWave) count = Mathf.Max(1, count / 2);

                var tally = new Dictionary<GameObject, int>();
                for (int i = 0; i < count; i++)
                {
                    var entry = PickWeightedRandom(_mergedPool);
                    if (entry?.prefab == null) continue;
                    _plannedSpawns.Add(entry.prefab);
                    tally.TryGetValue(entry.prefab, out int c);
                    tally[entry.prefab] = c + 1;
                }
                foreach (var kv in tally)
                    preview.entries.Add(new WavePreview.Entry { enemyName = kv.Key.name, count = kv.Value });
            }

            NextWavePreview = preview;
        }

        private IEnumerator SpawnWave()
        {
            _spawning = true;
            _wave++;
            _waveInTier++;

            var cfg     = ActiveConfig;
            var tierMgr = TierManager.Instance;

            if (_nextIsBossWave)
            {
                SpawnBoss(tierMgr);
                _waitingForBoss = true;
                OnBossWaveStarted?.Invoke();
            }

            var spawnDelay = new WaitForSeconds(cfg.spawnInterval); // reused across the loop, not reallocated per-enemy
            foreach (var prefab in _plannedSpawns)
            {
                SpawnOneEnemy(prefab, cfg, tierMgr); // boss-wave plans hold the escort pack
                yield return spawnDelay;
            }

            if (!_nextIsBossWave)
                GameManager.Instance?.RunData.IncrementWave();

            _spawning = false;
        }

        private void SpawnBoss(TierManager tierMgr)
        {
            var bossPrefab = tierMgr?.CurrentTierData.bossPrefab;
            if (bossPrefab == null) { _waitingForBoss = false; return; }

            Vector2 pos = GetSpawnPosition(ActiveConfig.spawnRadius);
            var go = Instantiate(bossPrefab, pos, Quaternion.identity);

            // Tier scaling applies to boss too
            var boss = go.GetComponent<EnemyBase>();
            if (boss != null)
            {
                tierMgr.ApplyTierScaling(boss);
                _aliveEnemies.Add(boss);
            }
        }

        private void SpawnOneEnemy(GameObject prefab, WaveConfig cfg, TierManager tierMgr)
        {
            Vector2 pos = GetSpawnPosition(cfg.spawnRadius);
            var go      = Instantiate(prefab, pos, Quaternion.identity);

            var enemy = go.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                if (tierMgr != null) tierMgr.ApplyTierScaling(enemy);
                _aliveEnemies.Add(enemy);
            }
        }

        // Waves converge on the base, so they spawn in a ring around the arena
        // center (falling back to the player when no base exists).
        private Vector2 GetSpawnPosition(float radius)
        {
            Vector2 center = GetArenaCenter();
            float   angle  = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private Vector2 GetArenaCenter()
        {
            if (BaseCore.Instance != null) return BaseCore.Instance.transform.position;
            var p = GameObject.FindGameObjectWithTag("Player");
            return p != null ? (Vector2)p.transform.position : Vector2.zero;
        }

        // Every wave draws from the shared WaveConfig pool merged with the
        // current encampment's bestiary additions.
        private void RefreshMergedPool(WaveConfig cfg)
        {
            _mergedPool.Clear();
            if (cfg.enemies != null) _mergedPool.AddRange(cfg.enemies);

            var encampment = EncampmentCatalog.Current;
            if (encampment != null && encampment.encampmentEnemies != null)
                _mergedPool.AddRange(encampment.encampmentEnemies);
        }

        private WaveConfig.EnemyEntry PickWeightedRandom(List<WaveConfig.EnemyEntry> pool)
        {
            if (pool == null || pool.Count == 0) return null;

            int total = 0;
            foreach (var e in pool) total += e.weight;

            int roll = UnityEngine.Random.Range(0, total);
            int cum  = 0;
            foreach (var e in pool)
            {
                cum += e.weight;
                if (roll < cum) return e;
            }
            return pool[0];
        }

        // Called by TierManager when boss dies and tier advances
        private void OnTierAdvanced()
        {
            _waitingForBoss = false;
            _waveInTier     = 0;
            _aliveEnemies.Clear();
            RecordWaveCleared();
            EnterBuildPhase(buildPhaseDuration);
        }

        // Deepest wave cleared feeds this encampment's idle income rate.
        private void RecordWaveCleared()
        {
            if (_wave <= 0 || SaveManager.Instance == null) return;
            var encampment = EncampmentCatalog.Current;
            if (encampment == null) return;

            var state = SaveManager.Instance.Data.GetOrCreateEncampment(encampment.encampmentId);
            if (_wave > state.maxWaveCleared) state.maxWaveCleared = _wave;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            var cfg = ActiveConfig;
            if (cfg == null) return;
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawWireSphere(GetArenaCenter(), cfg.spawnRadius);
        }
#endif
    }
}
