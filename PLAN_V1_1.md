# Badoz Bullet Heaven — v1.1: Encampments, Bosses & Hero Tree, Base Overhaul, Pathfinding, Dev Mode

Design drafted 2026-07-03, sourced from `idea_list.md`. Builds on `PLAN_V1.md` (shipped, PRs #23–#35, all merged to `main`). This doc captures the mechanical design and phased feature plan for v1.1, same convention as `PLAN_V1.md`/`TODO.md`: locked decisions upfront, phased PR-sized branches, live status tracked here as work lands.

Three parallel codebase audits (grid/economy/designer, bosses/skills/lore, pathfinding/dev-mode) plus a synthesis pass verified every claim below against actual source — file:line references are accurate as of drafting, not guessed. This doc is written so future subagents can pick up a single `feature/<name>` branch and implement it from this file alone.

## Design summary

**Pitch:** v1.1 turns the proven siege loop into a **campaign**. A moving hero rebuilds a base at 2 encampments, each with its own bestiary and idle macro-resource generator; bosses grant a *second*, denser progression currency (hero points) spent in a Path-of-Exile-style hero tree; the base designer becomes a real inventory/loadout system with rectangular multi-cell footprints, wall bonding, and per-type cost scaling; a full 7-type turret roster arrives via tech unlocks; enemies get real NavMesh pathfinding instead of straight-line beelining; and a dev-mode gives fast iteration for balancing all of the above.

**Real interdependencies (drives phase ordering):**

- **Multi-cell footprints before wall bonding.** `WorldGrid` already supports arbitrary footprints (`WorldGrid.cs:59-80`); `StructureConfig.footprint` exists (`StructureConfig.cs:19`) but every asset hardcodes `{1,1}`. Wall-to-wall bonding is a layer on top of placement and an adjacency query — build once the designer already renders non-1x1 shapes.
- **Encampment concept before per-encampment bestiary or idle income.** `SaveData.DefaultLevelId` (`SaveData.cs:9`) is a single hardcoded string; `TierConfig`/`WaveConfig` are per-tier, not per-place. Idle income and encampment-bound bestiaries both need an `encampmentId`-keyed model first, extending the *already-multi-entry* `SaveData.baseLayouts` keying pattern.
- **Boss identity before "first kill" hero points.** `BossEnemy` has no type/identity field; `TierManager.OnBossDefeated()` (`TierManager.cs:39-52`) has no first-kill tracking. Small, foundational, and unlocks the hero-tree funding mechanism, so it lands early.
- **NavMesh baking must respect the build-phase placement flow.** Structures are placed/upgraded/sold in the hub designer and die mid-run (`StructureBase.cs:41-56`) — both change the walkable surface. A one-time bake will desync; rebake must be wired to structure add/remove events.
- **Dev-mode lands last**, since its value is fast-forwarding/inspecting the systems built in earlier phases.
- **Turret roster expansion (Phase 3) depends on the inventory model (Phase 2)** existing, since new turret types are bought/placed through the same flow.

## Locked decisions

Grounded in the audit plus the user's scope choices — safe to implement without further sign-off.

- **Scope locks:** v1.1 targets **2 encampments**; the **full 7-type turret roster** from the idea list ships (extra-respawn, XP-collector, laser, trap, economy, player-booster, slow-utility); multi-cell footprints are **rectangular only** (2x1/2x2/3x1) — true L-shapes are deferred, `StructureConfig.footprint` stays a single `Vector2Int`; dev-mode ships with a **simple in-game debug panel** (`DevModeUI`, OnGUI, same pattern as `BaseDesignerUI`'s cached-`GUIStyle` approach).
- **Hero points are a distinct currency** from macro-resources and passive-tree points, funding a new, denser hero tree (`HeroTreeData`, structurally cloned from `PassiveTreeData.cs`). Earned *only* from a boss's first kill — subsequent kills of an already-beaten boss type grant zero. Not a reuse of `SkillPool`/`SkillPickUI` (those are in-run/XP-triggered/random-roll; hero tree is hub-side/deliberate/node-graph).
- **Boss identity is a stable string `bossId` on `BossEnemy`**, analogous to `StructureConfig.structureId`, tracked in a new `SaveData.defeatedBossIds : List<string>`. Any boss reused across encampments only grants points once, ever.
- **New turret types are pure data + prefab additions to `StructureCatalog`** — no code changes to catalog/registry/factory needed, they're already fully data-driven. Tech-unlock gates *which* `StructureConfig` entries are visible/purchasable in `BaseDesignerUI`'s palette (`BaseDesignerUI.cs:84-104`), not catalog membership itself. Economy and player-booster turrets need new lightweight tick-behavior scripts (new files) since `StructureBase` today only models HP/damage-dealing.
- **Tech unlocks are their own new small system**: `List<string> unlockedTechIds` in `SaveData`, populated by a new NPC-interaction trigger (no NPC system exists today) — not folded into `SkillPickUI`'s level-up flow.
- **Turret-property upgrades apply globally per structure-type, not per-instance** — a new sink raising a multiplier baked into `StructureConfig`/`StructureBase` tier resolution for that `structureId`, mirroring the existing `TierData` shape. Keeps `SaveData.PlacedStructure` free of new per-instance upgrade fields; treated as a hub-wide research sink.
- **Turret buy and place are decoupled: an inventory model.** Buying (spends macro-resources, cost scales with count-owned-of-that-type) adds a unit to `SaveData.ownedTurrets`; placing/removing in the designer moves units between inventory and placed, spending no additional resource. Changes `BaseDesignerUI.TryPlace()`/`Sell()` (`BaseDesignerUI.cs:186-206`) — sell becomes "return to inventory," not a resource refund.
- **Base designer supports 3 concurrent named loadouts per encampment**, extending the *already-existing* `SaveData.baseLayouts : List<BaseLayout>` schema (keyed by `levelId`) with a second key, `loadoutSlot : int` (0-2). No new persistence primitive needed.
- **Grid extent, turret-slot count, and wall-slot count become purchasable hub upgrades** — new `int` fields in `SaveData` (`gridExtentLevel`, `turretSlotLevel`, `wallSlotLevel`), consumed by `BaseDesignerUI.GridExtent` (`BaseDesignerUI.cs:14`), which becomes a computed property capping toward "up to 20x20 around a 4x4 base."
- **Wall footprint stays 1x1** per the idea doc; "bonding when adjacent" is a rendering/HP-linkage feature, not a footprint change.
- **Pathfinding: adopt NavMesh.** `com.unity.ai.navigation` 2.0.13 is already a declared package dependency and entirely unused. `EnemyBase.MoveTowardTarget()` (`EnemyBase.cs:89-93`, currently pure `Rb.linearVelocity = dir * moveSpeed`) is rewritten to use `NavMeshAgent.SetDestination()`. `WorldGrid` stays placement-validation-only; the walkable surface comes from baked/rebaked colliders on structures.
- **Special-aggro (nearest wall/tower) is an additive extension of existing code** — `EnemyBase.AcquireTarget()`'s Siege branch (`EnemyBase.cs:76-87`) already calls `StructureRegistry.NearestTo()`; exact enum shape is an implementation detail for the branch.
- **Dev-mode is fast-forward/jump-to plus direct debug levers, not true state-accurate rewind.** No checkpoint/snapshot mechanism exists anywhere (`RunData` is transient, `SaveData` is hub-only meta); rewind's cost/benefit doesn't justify full per-wave state+RNG snapshotting. Gated behind an explicit unlock flag or `Debug.isDebugBuild`, not player-reachable by default.

## Open questions (decide during implementation)

- Exact macro-resource cost-scaling formula for repeat turret purchases (linear +N vs exponential x1.5 vs tiered breakpoints).
- Exact hero-tree shape: node count/categories, and whether it's a true prerequisite graph or `PassiveTreeData`'s tier-gated model at higher density.
- Exact idle-income curve: base rate, scaling with max-wave/max-tier per encampment, offline-accrual cap.
- Whether the 2 encampments share one 3-tier ladder or each gets its own.
- Which specific turret properties are upgradeable per type (HP only vs HP+damage vs utility-intensity for utility turrets) and that sink's cost curve.
- NavMesh rebake granularity: rebake on every placement/death vs batched once per build-phase-end (profile against up-to-20x20 bases once built).

## Feature plan

Branch-per-feature per `CLAUDE.md`. Ordered so each phase is playable/testable and foundational items land before heavier systems.

### Phase 1 — Data-model foundations (low risk, no new gameplay systems)

- [x] 1. **Multi-cell structure footprints (rectangular)** — `feature/multi-cell-footprints`
  - Author non-1x1 `StructureConfig` assets (2x1, 2x2, 3x1). `BaseDesignerUI.DrawGrid()` (`BaseDesignerUI.cs:106-156`) currently draws one button per single cell assuming 1x1 — rework to draw one button spanning the full footprint rect per placement (using `WorldGrid`'s existing anchor+footprint data). `TryPlace`/`FindPlacedAt` (`BaseDesignerUI.cs:173-197`) already iterate footprint cells correctly; the gap is purely rendering. `BaseLayoutSpawner.cs:30-39` needs no change.
  - *Verified:* 3 new configs (Twin Turret 2x1, Heavy Turret 2x2, Bastion Battery 3x1) load through `StructureCatalog` with correct footprints/prefabs (checked via `script-execute`); designer draws one footprint-spanning button per placement, `TryPlace` rejects footprints crossing the grid edge, `StructureFactory` stretches visuals/colliders to the footprint; 17/17 edit-mode tests pass, no compile errors.
- [x] 2. **Boss identity + first-kill hero points ledger** — `feature/boss-identity`
  - Add `bossId : string` to `BossEnemy.cs`. Add `List<string> defeatedBossIds` and `int heroPoints` to `SaveData.cs`. `BossEnemy`'s death path checks first-kill before granting `heroPoints`, then proceeds into `TierManager.OnBossDefeated()` (`TierManager.cs:39-52`) unchanged. No hero-tree UI yet — just the ledger, testable via save-file inspection.
  - *Verified:* `bossId` defaults to `boss_shockwave` (existing prefab picks it up via field-initializer default), `GrantFirstKillHeroPoints()` runs before `OnBossDefeated()`; ledger semantics (grant once, no-op on repeat, JsonUtility round-trip incl. `heroPoints`) exercised via `script-execute`; no compile errors, 17/17 edit-mode tests pass.
- [x] 3. **SaveData schema extensions for v1.1** — `feature/save-schema-v1-1`
  - One consolidated branch for the rest of the new persisted fields (avoids 5 branches each doing schema surgery on `SaveData.cs`): `heroTreeAllocations` (reuse the nested-class pattern at `SaveData.cs:24-29`), `unlockedTechIds : List<string>`, `gridExtentLevel`/`turretSlotLevel`/`wallSlotLevel` (int), `ownedTurrets : List<OwnedTurret>` (new nested class: `structureId`, `count`), `turretUpgradeTiers : List<TurretUpgradeTier>` (new nested class: `structureId`, `tierLevel`), extend `BaseLayout` (`SaveData.cs:31-36`) with `loadoutSlot : int`, add `List<EncampmentState>` (new nested class: `encampmentId`, `maxWaveCleared`, `lastIdleCollectionUtcTicks`).
  - *Verified:* all new fields + accessor helpers (`GetOwnedCount`/`AddOwned` clamped at 0, `Get/SetTurretUpgradeTier`, `GetOrCreateEncampment`) round-trip through JsonUtility incl. `long` idle ticks, exercised via `script-execute`; no compile errors, 17/17 edit-mode tests pass.

### Phase 2 — Base designer overhaul (depends on Phase 1)

- [x] 4. **Turret inventory (buy/place decoupling) + per-type cost scaling** — `feature/turret-inventory`
  - Split `TryPlace()` (`BaseDesignerUI.cs:186-197`) into `BuyTurret(cfg)` (spends resources scaled by `ownedTurrets` count for that `structureId`, increments inventory) and `PlaceFromInventory(cfg, cell)` (decrements inventory, no spend, fails at 0). `Sell()` (`BaseDesignerUI.cs:199-206`) becomes "return to inventory," replacing full-refund-on-sell. `DrawPalette()` (`BaseDesignerUI.cs:84-104`) needs a Buy affordance separate from place, plus inventory counts.
  - *Resolved open question:* cost formula = `round(baseCost * 1.25^owned)` — 1.5^n made wall #16 cost 1314 (observed live), 1.25^n keeps bulk types affordable. `ownedTurrets.count` = total units owned (placed or not); available = owned − placed-in-layout, so "sell" is just removal.
  - *Verified in play mode:* palette shows stock available/owned + Buy button with scaled cost (screenshots); pre-inventory saves grandfathered (18 placed structures → owned counts); invalid multi-cell placement pruned back to stock on rebuild; 2x2/3x1 placements render as single spanning buttons. 17/17 tests, clean compile.
- [x] 5. **Purchasable grid size + turret/wall slot caps** — `feature/base-upgrades`
  - `GridExtent` (`BaseDesignerUI.cs:14`) becomes a computed property off `gridExtentLevel`, growing from 4 toward ~10 (20x20 total). New hub upgrade-purchase UI spending macro-resources to increment `gridExtentLevel`/`turretSlotLevel`/`wallSlotLevel`. `TryPlace`/`PlaceFromInventory` gain a slot-count cap check.
  - *Shipped:* extent 4+level (max 10 → 21x21); turret slots 4+2/level (max 20), wall slots 10+5/level (max 50); costs 75/60/40 × (level+1), purchase buttons in the hub resource panel (lives pattern). Designer header shows live `Turrets n/cap  Walls n/cap`.
  - *Verified in play mode:* bought 2 grid levels (1000→775 res), grid visibly grew 9x9→13x13 with existing layout intact (screenshot); slot caps render 3/4 and 15/10 for the pre-upgrade save. 17/17 tests, clean compile.
- [x] 6. **3 concurrent base loadouts** — `feature/base-loadouts`
  - Extend `GetOrCreateLayout()` (`SaveData.cs:46-55`) to key by `(levelId, loadoutSlot)`. `BaseDesignerUI.Layout` (`BaseDesignerUI.cs:45`) gains an `_activeSlot` field with a slot-switcher UI. `BaseLayoutSpawner.cs:13,20` reads the active slot per encampment at run start.
  - *Shipped:* active slot persists in `EncampmentState.activeLoadoutSlot` (not a transient field) so the designer selection is exactly what runs spawn; legacy 1-arg `GetOrCreateLayout` resolves slot 0 (old saves untouched); L1/L2/L3 switcher in the designer's left column. Loadouts draw from the shared turret inventory independently.
  - *Verified:* (levelId, slot) lookup keeps 3 distinct layouts that JsonUtility round-trips, legacy overload resolves slot 0 — via `script-execute`; clean compile, 17/17 tests.
- [x] 7. **Wall adjacency bonding** — `feature/wall-bonding`
  - New adjacency query (`WorldGrid` gains `GetAdjacentPlacements(cell)`, or a `WallBondQuery` helper mirroring `StructureRegistry`) checking 4 neighbor cells for other Wall-type structures. Bonding = connector-sprite rendering + (simplest v1.1 scope) shared HP pool for bonded runs. Lands after #1 since it's conceptually similar multi-cell-unit rendering.
  - *Shipped:* `WorldGrid.GetAdjacentPlacements` (+4 edit-mode tests); `WallBonds` static registry flood-fills bonded groups by grid anchor, spawns connector sprites for every adjacent pair (not just traversal edges, so wall loops render fully), lazily rebuilds via `MarkDirty` on wall enable/disable; `StructureBase.TakeDamage` splits damage evenly across a bonded group; designer tints bonded walls steel-blue.
  - *Verified in play mode:* 15-wall layout formed one group with connectors spawned; 60 damage to one wall drained every member by exactly 4 (60/15). 21/21 edit-mode tests, clean compile.
- [x] 8. **Turret property upgrade sink (global per-type)** — `feature/turret-property-upgrades`
  - New hub UI sink (palette per-type "Upgrade" button or new panel) spending macro-resources into `SaveData.turretUpgradeTiers`. `StructureConfig.GetTier()` (`StructureConfig.cs:41`)/`StructureBase`'s stat resolution needs a multiplier layer reading the global upgrade tier for that `structureId`, applied atop the existing per-tier `TierData` values.
  - *Resolved open question:* upgradeable properties = HP + damage, +10%/level, max 5 levels; cost = `macroCost * 3 * (level+1)`. Multiplier lives in `StructureBase.GlobalUpgradeMultiplier` (feeds `MaxHP` and `TurretTower.Fire`), leaving `TierData`/`PlacedStructure` untouched.
  - *Verified in play mode:* setting tier 3 on the turret type raised a live tower's MaxHP 80→104 instantly (global, no respawn) and reverted cleanly. Palette shows `+n0%` badge and per-type Up button. 21/21 tests, clean compile.

### Phase 3 — New turret types & tech unlocks (depends on Phase 2's inventory model)

- [x] 9. **Full 7-type turret roster (data-driven additions)** — `feature/turret-roster-expansion`
  - Add `StructureConfig` assets + prefabs to `StructureCatalog.structures` for all 7: extra-respawn, XP-collector, laser (reuses `Bullet` pooling, beam visual), trap (on-trigger burst), slow-utility (new small `SlowZone` component), economy (scrap/macro-resource-per-wave tick), player-booster (buff-radius tick). Economy and player-booster need new lightweight tick-behavior scripts under `Assets/Scripts/Structures/` (e.g. `EconomyStructure.cs`, `PlayerBoosterStructure.cs`) since existing `StructureBase` only models HP/damage-dealing via the Turret Tower's bullet-fire component.
  - *Shipped:* Respawn Beacon (+1 run life via new `RunData.AddBonusLife`), XP Collector (new `XPOrb.ForceAttract`), Laser Turret (LineRenderer beam, `damage`=DPS), Trap (trigger collider, AoE burst + rearm), Frost Pylon (new `EnemyBase.ApplySlow` debuff, half speed), Scrap Forge (2/4/6 scrap per build phase via `OnBuildPhaseStarted`), Medic Post (heal aura, `damage`=HP/s). Palette compacted to single-line rows (12 types); footer/loadout switcher moved to a bottom bar.
  - *Verified in play mode:* all 7 spawn from the layout; beacon raised lives 0→1; Scrap Forge paid on the opening and a forced build phase (2→4); laser owns a beam renderer; 21/21 tests, no compile errors (fixed 2 new deprecation warnings).
- [x] 10. **Tech-unlock system + NPC interaction trigger** — `feature/tech-unlocks`
  - New `NpcInteractable` component (new file, `Assets/Scripts/World/NpcInteractable.cs`), trigger-collider-based (reuse `EnemyBase.OnCollisionStay2D`, `EnemyBase.cs:129-143`, as a reference pattern). On interact: adds an `unlockedTechId`, unlocking a specific `StructureConfig`. `DrawPalette()` filters `catalog.structures` to tech-unlocked entries (plus always-available Turret Tower/Wall). New optional `requiresTechId` field on `StructureConfig`.
  - *Shipped:* `StructureConfig.requiresTechId` + `IsUnlocked(SaveData)`; palette hides locked entries (Buy/Place also guard); Laser Turret gated behind `tech_laser`; `TechVendorNpc` placed in the Run scene at (9,9) — gold diamond visual generated at runtime, walk-up trigger unlocks + saves + shows a banner, hides itself once known.
  - *Verified in play mode:* teleporting the player onto the vendor added `tech_laser` to `unlockedTechIds` and persisted via Save; NPC renders in-world. 21/21 tests, clean compile.

### Phase 4 — Encampments & bosses (depends on Phase 1's boss-identity ledger; independent of Phase 2/3 details but benefits from the turret roster existing)

- [x] 11. **2-encampment data model + bestiary generalization** — `feature/encampment-system`
  - New `EncampmentConfig` ScriptableObject (mirrors `TierConfig`/`WaveConfig` authoring), holding `encampmentId` + tier/enemy-pool references. Generalize `WaveConfig.enemies` (`WaveConfig.cs:16-17`) to merge a shared/common pool with an encampment-specific pool. `TierManager`/`WaveSpawner` take an `encampmentId` parameter instead of assuming one global ladder. `SaveData.DefaultLevelId` stops being the only level; `baseLayouts`/`levelId` keying extends naturally to the second encampment.
  - *Resolved open question:* each encampment references its own `TierConfig` (both point at the shared ladder for now — item 14 can diverge them). Selection persists in `SaveData.selectedEncampmentId`; `EncampmentCatalog.Current` (Resources-loaded, like `StructureCatalog`) resolves it everywhere — designer, layout spawner, `TierManager` ladder, `WaveSpawner` merged bestiary pool (shared `WaveConfig.enemies` + `encampmentEnemies`).
  - *Shipped:* `Encampment_Arena1` "Verdant Outpost" / `Encampment_Arena2` "Ashen Frontier" assets + hub selector buttons (top-right).
  - *Verified in play mode:* selector renders; switching to arena2 flips `EncampmentCatalog.Current` and resolves an empty arena2 layout while arena1 keeps its 18 structures. 21/21 tests, clean compile.
- [x] 12. **Idle macro-resource generation per encampment** — `feature/idle-income`
  - Uses `SaveData.EncampmentState` from Phase 1 branch #3. New `IdleIncomeManager` (hub-side, `Assets/Scripts/Meta/IdleIncomeManager.cs`) computes elapsed real-time since `lastIdleCollectionUtcTicks` on hub load, awards macro-resources per the resolved rate curve, resets the timestamp. `WaveSpawner`/`TierManager` update `maxWaveCleared` on the relevant `EncampmentState` as waves clear.
  - *Resolved open question:* rate = 1 resource/hour × maxWaveCleared per encampment, accrual capped at 8 hours; first hub visit arms the timer; the clock only resets when a payout lands (sub-1 accruals aren't floored away by short visits). Toast on hub load reports the collected total. `WaveSpawner.RecordWaveCleared` updates `maxWaveCleared` on wave clear and tier advance.
  - *Verified in play mode:* simulated 2h absence at maxWave 10 paid exactly +20 on hub load and reset the timestamp; manager lives in the Hub scene. 21/21 tests, clean compile.
- [x] 13. **Hero tree (Path-of-Exile-style dense tree)** — `feature/hero-tree`
  - New `HeroTreeData` ScriptableObject (structurally cloned from `PassiveTreeData.cs:1-36`, likely needing `string[] prerequisiteNodeIds` for true graph branching vs `PassiveTreeData`'s implicit tier-gating). New `HeroTreeUI` (hub-side, clone of the passive-tree renderer) spends `SaveData.heroPoints` into `heroTreeAllocations`.
  - *Resolved open question:* 20 nodes across the 5 stats (chains of 3-5, mostly 1pt with 2pt capstones); true prerequisite graph — owning ANY listed prerequisite unlocks a node, with two convergent cross-links (Bulwark ← Hardened|Deadly, Brutal ← Deadly|Sprinter). Asset lives in `Resources/HeroTreeData` so `PlayerStatsRuntime` can fall back without prefab edits; hero bonuses stack with passive-tree bonuses in `Initialize()`.
  - *Verified in play mode:* full-screen tree renders 5 stat rows with owned/purchasable/locked states (screenshot); prereq gating, purchase spend (5→3 pts), convergent unlock, and +20 MaxHP aggregation all exercised live. 21/21 tests, clean compile.
- [x] 14. **Encampment-bound bestiary content + boss variety pass** — `feature/encampment-bestiary`
  - Content branch: author encampment-specific enemy prefabs/`WaveConfig` entries for both encampments, plus distinct boss mechanics beyond the current single shockwave-AoE pattern (`BossEnemy.cs:11-47`) — new subclasses or a data-driven attack-pattern list.
  - *Shipped:* Verdant Outpost gets the **Burrower** (siege digger that teleports up to 3.5u toward its target every 4s, w2 in the pool); Ashen Frontier gets the **Swarmer** (tiny fast pack hunter, w4) and its own tier ladder `TierConfig_Ashen` (hotter multipliers, richer rewards) anchored by the **Summoner Boss** (`boss_summoner`, shockwave disabled via prefab interval, summons 3 tier-scaled Swarmers every 7s; inherits the first-kill hero-point grant).
  - *Verified in play mode (arena2 run):* TierManager resolved `TierConfig_Ashen` with `SummonerBoss` as boss prefab; merged wave pool = Walker/Charger/Tank + Swarmer w4; `Summon()` spawned 3 Swarmers live. 21/21 tests, clean compile. Known quirk: leftover summons after a boss dies roam until killed (they don't block wave-clear).

### Phase 5 — Pathfinding (land after Phase 2 so NavMesh rebake cost can be profiled against up-to-20x20 bases)

- [x] 15. **NavMesh adoption for enemy movement** — `feature/navmesh-pathfinding`
  - Add `NavMeshSurface` to the Run scene (`com.unity.ai.navigation` package already installed). Add `NavMeshAgent` to enemy prefabs (Walker/Tank/Charger/Boss). Rewrite `EnemyBase.MoveTowardTarget()` (`EnemyBase.cs:89-93`) to call `agent.SetDestination(TargetTransform.position)`. Reconcile with existing `Rigidbody2D`/`CircleCollider2D` requirements (`EnemyBase.cs:10-11`) — needs a 2D-projected `NavMeshAgent` setup (`updateRotation`/`updateUpAxis` disabled) or equivalent; resolve as an implementation detail during the branch.
  - *Resolved implementation detail:* stock `NavMeshSurface` can't collect 2D geometry, so `NavMeshController2D` (Run scene) builds the mesh by hand — `NavMeshData` added rotated −90° about X (bake-space XZ ↔ world XY) with manual `NavMeshBuildSource` boxes: one walkable ground plane + a not-walkable box per registered structure collider (triggers like traps excluded). Agents are added at runtime in `EnemyBase.Awake` (`updateRotation`/`updateUpAxis` off, body → kinematic with full contacts); `MoveTowardTarget` uses `SetDestination` with a straight-line velocity fallback while the mesh bakes; Charger opts out (`UsesNavAgent=false`, dash physics). Agents halt at carve boundaries, so siege damage moved to a proximity grind (`SiegeGrind`); Burrower teleports via `Agent.Warp`.
  - *Verified in play mode:* mesh baked (233 verts) with the core area carved out; spawned agents on-mesh/kinematic; a hunter targeting a player inside the wall ring computed a 5-corner path around the structures and moved along it; turret bullets still kill kinematic enemies. (Debug detour: a level-up `timeScale=0` pause masqueraded as a pathing failure.) 21/21 tests, clean compile.
- [x] 16. **NavMesh rebake wiring for build-phase placement changes** — `feature/navmesh-rebake`
  - Wire rebake to fire on structure placement/removal — `StructureBase.OnStructureDestroyed` (`StructureBase.cs:23`) and placement via `StructureFactory.Spawn()`/`BaseLayoutSpawner.Start()`. Add a rebake trigger at run-start (after `BaseLayoutSpawner` finishes) and on structure destruction, batched per the resolved granularity (e.g. once per build-phase-end via `WaveSpawner`'s build-phase-end hook rather than per-individual-change).
  - *Resolved granularity:* `StructureBase.OnEnable/OnDisable` → `NavMeshController2D.MarkDirty()` (mirrors `WallBonds`); the controller debounces to at most one rebake per 0.5s, so a wave chewing through a wall line costs one bake, not one per segment. Run-start bake unchanged (1-frame-delayed Start). The bake itself is async and tiny (≤ ~40 box sources at 20x20), so per-change dirtying needed no build-phase batching.
  - *Verified in play mode:* killing a bonded wall (999999 dmg → group-split killed the whole 15-wall line, bonding double-checked) rebaked the mesh (233→116 verts) and the wall's cell at (0,-3) sampled walkable again. 21/21 tests, clean compile.
- [x] 17. **Special-aggro nearest-wall/tower targeting extension** — `feature/aggro-nearest-structure`
  - Small additive change to `EnemyBase.AcquireTarget()` (`EnemyBase.cs:76-87`) — confirm/adjust which enemy types use nearest-wall/tower vs nearest-any-structure targeting now that real pathfinding exists. Lands after #15 so "clear path to base" is an actual verified pathfinding property.
  - *Resolved enum shape:* `EnemyAggroMode` gains `SiegeWalls`/`SiegeTurrets`; `StructureRegistry.NearestOfType(pos, StructureType)` filters by category (core excluded — it's not a `StructureBase`); special-aggro falls back to nearest-any, then player. Contact/proximity grind gates on the new `IsSiege` helper. The **Burrower** is the demonstrating type (`SiegeWalls`, a dedicated wall-breaker).
  - *Verified in play mode:* a Burrower spawned 1.0u from a turret acquired the farther wall as its target and moved to grind it. 21/21 tests, clean compile.

### Phase 6 — Dev mode (last: tooling over the systems built in Phases 1-5)

- [x] 18. **Dev-mode toggle + fast-forward/jump levers + debug panel** — `feature/dev-mode`
  - New `DevModeController` (`Assets/Scripts/Core/DevModeController.cs`), gated behind an explicit unlock flag or `Debug.isDebugBuild`. New InputAction in `Assets/InputSystem_Actions.inputactions` wired through `InputReader` (new `OnDevModeTogglePressed` event mirroring the existing `OnPausePressed` pattern). `DevModeUI` (OnGUI panel, same cached-`GUIStyle` pattern as `BaseDesignerUI.cs:29-33`) exposes: jump to wave N, grant macro-resources/scrap/XP/hero-points directly, set player level. No rewind/snapshot.
  - *Shipped:* `DevModeToggle` action (F10) added to the Player map (wrapper regenerated); `DevModeController` self-bootstraps via `RuntimeInitializeOnLoadMethod` only when `Debug.isDebugBuild` (no scene wiring, unreachable in release); panel levers: +100 resources, +3 hero points, +50 scrap, +100 XP, level-up, jump +5/+10 waves via new `WaveSpawner.DevJumpToWave` (clears the field, re-enters build phase, syncs `RunData` HUD wave).
  - *Verified in play mode:* controller bootstrapped and toggled; all levers exercised — res 34→134, hero 0→3, scrap +51, level 1→2 (skill pick fired), wave 1→10 with HUD synced (screenshot). 21/21 tests, clean compile.

## v1.1 done when

All shipped and verified across PRs #36–#53 (all merged to `main`):

- [x] Base designer: turrets bought into an inventory separately from placement; per-type repeat-purchase cost scales up; grid/turret-slot/wall-slot sizes are purchasable and reflected live (PRs #39, #40)
- [x] Rectangular multi-cell turret footprints (2x1/2x2/3x1) place, render, and save/load correctly; adjacent walls visually/mechanically bond (PRs #36, #42)
- [x] 3 concurrent base loadouts can be saved, slotted, and switched between per encampment (PR #41)
- [x] 2 encampments exist, each with its own bestiary (encampment-bound + shared-pool enemies) and its own idle macro-resource generator scaled by that encampment's max wave cleared (PRs #46, #47, #49)
- [x] Killing a boss for the first time (and only the first time) grants hero points; hero points spend into a dense hero tree distinct from the existing passive tree (PRs #37, #48)
- [x] At least one NPC interaction unlocks a new turret type in the base designer palette that was previously hidden (PR #45 — Laser Turret via the Run-scene tech vendor)
- [x] All 7 new turret types are placeable and functionally distinct (damage, utility, economy archetypes represented) (PR #44)
- [x] Turret-property upgrade sink purchasable in the hub, applies globally to all placed instances of that turret type (PR #43)
- [x] Enemies pathfind via NavMesh around placed structures to reach the base when a clear path exists; NavMesh rebakes correctly after structures are added/removed/destroyed without desyncing (PRs #50, #51)
- [x] At least one enemy type demonstrates special aggro (nearest wall/tower rather than base) distinct from default siege behavior (PR #52 — Burrower is a dedicated wall-breaker)
- [x] Dev-mode debug panel can fast-forward/jump to a target wave and grant arbitrary resources/XP/hero-points for balancing, gated from normal play (PR #53)
- [x] Save persists all new v1.1 state across restarts: hero points/tree, tech unlocks, turret inventory, base upgrade levels, per-encampment idle timers/max-wave, defeated-boss ledger (PRs #37, #38 + consumers)

## Verification

- Run `mcp__ai-game-developer__tests-run` (or Unity Test Runner) after each branch — extend edit-mode coverage for pure-logic pieces (`WorldGrid` footprint reservation, cost-scaling formulas, `GetOrCreateLayout` multi-key lookup) the way `WorldGridTests.cs` already covers the grid.
- For each phase, enter Play Mode via the MCP tools (`editor-application-set-state`) and manually exercise the "done when" bullet for that phase's features — e.g. after Phase 2, open the hub designer, buy 3 of the same turret and confirm cost scaling, place/sell to confirm inventory round-trips, purchase a grid-size upgrade and confirm the grid visibly grows.
- After Phase 5, specifically verify NavMesh rebake by placing a wall mid-build-phase that blocks the only path to the base, entering the next wave, and confirming siege enemies route around it rather than grinding against it.
- Check `console-get-logs` after every `script-execute`/compile per `CLAUDE.md`'s existing convention.
- Before opening each PR, update this file's checkboxes to `[x]` and append verification notes, matching `PLAN_V1.md`'s convention of recording what was actually confirmed in play mode.
