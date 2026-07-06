# Visual Upgrade — Phase 1 (Game Feel & VFX) Implementation Plan

## Context

`VISUAL_UPGRADE_PLAN.md` lays out a 5-phase visual upgrade (v1.1 → v2.0): game feel/VFX, models & animation, environment & lighting, UI overhaul, audio. Phase 1 is the only phase doable purely in code today — Phases 2–5 need externally-sourced assets first (Kenney/Quaternius model packs, AI-generated icons, audio packs) before an implementation agent can wire anything in, so they're intentionally left as a lighter roadmap below rather than detailed now (avoids stale/wasted planning before assets exist).

The original doc listed 8 separate one-branch-per-item tasks for Phase 1. To cut down on the number of agents launched (and the user's per-launch cost) while keeping each agent's context bounded, this plan groups them into **3 PRs by shared touchpoint**, verified against the actual codebase (not guessed — every file/line reference below was read directly or confirmed by a research pass). Each group is designed to be handed to a fresh agent with no other context needed beyond this file.

**Locked decisions:**
- No new package dependencies. No DOTween — all easing/punch/fade uses hand-rolled `AnimationCurve`-driven coroutines.
- Cinemachine 3.1.7 (already installed, already wired in `Run.unity`) drives screen shake via `CinemachineImpulseSource`/`CinemachineImpulseListener` — no manual camera jitter.
- Death dissolve uses a MaterialPropertyBlock alpha-fade + scale-down "ghost" object, not a new Shader Graph dissolve shader — avoids reassigning every enemy's material in a Phase-1 PR.
- Reuse `Assets/Scripts/Core/GameObjectPool.cs` for all new pooled VFX/damage-numbers (the project's established pooling pattern) rather than inventing a second one.
- Groups are file-disjoint by design (see Coordination Notes) so all 3 can be built in parallel branches without merge conflicts, except two single-line touch points called out explicitly.

**Recommended launch order:** Group C (post-processing) has zero code overlap with A/B and can run fully in parallel. Groups A and B touch two shared files (`WeaponSystem.cs`, `TurretTower.cs`) at disjoint methods — safe to run in parallel too, as long as each agent is told to touch only its assigned methods (see Coordination Notes in each section).

---

## Group A — Combat feedback core
**Branch:** `feature/combat-feedback-vfx`

Hit-stop, hit-flash, knockback, and floating damage numbers on every hit; pooled death VFX + dissolve on enemy death; muzzle flash, bullet trail, and impact sparks for weapon fire. All coordinated through one new singleton so `Bullet`/`WeaponSystem`/`EnemyBase` don't each reinvent flash/knockback/pool logic.

### Design decisions
- Extend `IDamageable.TakeDamage` with an optional `HitInfo` struct param (`= default`) rather than a parallel interface — every call site invokes through the static `IDamageable` type, so C#'s interface default-parameter resolution applies uniformly with zero changes needed at untouched call sites.
- Death-VFX color: new serialized `Color deathVfxColor` field directly on `EnemyBase` (not a reuse of `EnemyAggroMode` — aggro mode is targeting behavior, not visual identity; e.g. `TankEnemy` and `WalkerEnemy` are both `Siege` but should look different).
- `EnemyBase.Die()` (`EnemyBase.cs:197-206`) calls `Destroy(gameObject)` synchronously — spawn the pooled death-burst/ghost VFX **before** that `Destroy` call, as a fully separate pooled GameObject. Do not try to animate the dying enemy's own renderer post-destroy.
- Hit-stop must run on a persistent `DontDestroyOnLoad` singleton (`CombatFXService`), never on the enemy/bullet that triggered it — the killing blow destroys that GameObject synchronously, which would silently kill an in-flight coroutine and leave `Time.timeScale` stuck below 1.
- Knockback must work for both NavMeshAgent-driven enemies (kinematic `Rigidbody2D`, `EnemyBase.cs:86`) and non-agent ones (`ChargerEnemy`, dynamic body) — use one unified coroutine: disable `Agent` if present, lerp a manual position offset via `AnimationCurve`, re-enable and `Agent.Warp(transform.position)` to resync. No physics impulse (won't work on kinematic bodies).
- Damage numbers: plain `TextMesh` (legacy 3D Text) component, not TMP/uGUI — project has no TMP reference anywhere, and `TextMesh` renders correctly in world space via the existing orthographic camera with zero new dependencies.
- New pools created at runtime via a small additive factory on `GameObjectPool` (`CreateRuntime(...)`) so `CombatFXService` needs no scene wiring in `Run.unity` — avoids touching the same scene file Group B/C edit.

### New files
- `Assets/Scripts/Core/HitInfo.cs` — `readonly struct HitInfo { Vector2 point; Vector2 direction; bool hasData; }`, ctor sets `hasData = true`; `default(HitInfo)` signals "no data" (callers fall back to `transform.position`).
- `Assets/Scripts/VFX/CombatFXService.cs` — `DontDestroyOnLoad` singleton, bootstrapped via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` (same pattern as `Assets/Scripts/Core/DevModeController.cs:16-25`). API:
  ```csharp
  public class CombatFXService : MonoBehaviour {
      public static CombatFXService Instance { get; private set; }
      public void RequestHitStop(float duration);
      public void OnEnemyHit(EnemyBase enemy, float damage, HitInfo hitInfo);
      public void OnEnemyDeath(EnemyBase enemy, Color tint);
      public void SpawnMuzzleFlash(Vector2 pos, Vector2 dir);
      public void SpawnImpactSpark(HitInfo hit);
      public void SpawnDamageNumber(Vector2 pos, float amount);
  }
  ```
- `Assets/Scripts/VFX/DamageNumber.cs` — pooled: `public void Show(GameObjectPool pool, Vector2 worldPos, float amount)`; coroutine lerps position up + fades alpha via `AnimationCurve`, then `pool.Release(gameObject)`.
- `Assets/Scripts/VFX/PooledParticle.cs` — generic helper for muzzle-flash/impact-spark/death-burst prefabs: `public void Play(GameObjectPool pool, Color tint)` — sets `ParticleSystem.MainModule.startColor`, `Clear()`+`Play()` (guards stale pooled state), releases to pool after `duration + startLifetime.constantMax`.
- Prefabs (author via MCP `gameobject-create` + `assets-prefab-create`, not C#): `Assets/Resources/VFX/MuzzleFlash.prefab`, `ImpactSpark.prefab`, `DamageNumber.prefab`, `DeathBurst.prefab` — built-in `Sprites-Default`/Particle shader, no new shader dependency.

### Existing files to modify
- **`Assets/Scripts/Core/IDamageable.cs`** — `bool TakeDamage(float amount, HitInfo hitInfo = default);`
- **`Assets/Scripts/Enemies/EnemyBase.cs`**:
  - Add `[SerializeField] protected Color deathVfxColor = Color.white;` near `[Header("Stats")]` (~line 20-27).
  - Cache `protected SpriteRenderer SpriteRenderer;` in `Awake()` (64-89).
  - `TakeDamage` (189-195): new signature; after `CurrentHP -= amount;`, before the death check, call `CombatFXService.Instance?.OnEnemyHit(this, amount, hitInfo);`.
  - Add `public void PlayHitFlash()` (coroutine flashing `SpriteRenderer.color` white-tint, ~0.08s via `AnimationCurve`).
  - Add `public void ApplyKnockback(Vector2 direction, float distance = 0.25f, float duration = 0.12f)`.
  - `Die()` (197-206): **before** `Destroy(gameObject)`, call `CombatFXService.Instance?.OnEnemyDeath(this, deathVfxColor);`.
- **`Assets/Scripts/Structures/StructureBase.cs`** — signature-only change at line 62: `public bool TakeDamage(float amount, HitInfo hitInfo = default)`; body unchanged.
- **`Assets/Scripts/Structures/BaseCore.cs`** — same signature-only change at line 37.
- **`Assets/Scripts/Weapons/Bullet.cs`**:
  - Line 18: `Action<float> _onHit` → `Action<float, HitInfo> _onHit`.
  - `Init` (33-47): `onHit` param type updated to match.
  - `OnTriggerEnter2D` (61-75): build `var hitInfo = new HitInfo(hitPos, _direction);`, call `TakeDamage(_damage, hitInfo)`, `_onHit?.Invoke(_damage, hitInfo)`.
  - Add `[SerializeField] private TrailRenderer trail;` (null-safe); in `OnEnable()` (49-53) add `trail?.Clear();`.
- **`Assets/Scripts/Weapons/WeaponSystem.cs`** *(shared with Group B — this group owns `SpawnBullet` + `HandleBulletHit` only)*:
  - `SpawnBullet` (63-74): after computing `dir`, call `CombatFXService.Instance?.SpawnMuzzleFlash(transform.position, direction);`; update `Init(...)`'s `onHit` arg to the new delegate type.
  - `HandleBulletHit` (76-80): new signature `(float damageDealt, HitInfo hitInfo)`; keep lifesteal, add impact-spark + damage-number spawn calls.
- **`Assets/Scripts/Structures/TurretTower.cs`** *(shared with Group B — this group owns the body of `Fire()` + two new private methods only)*:
  - `Fire()` (48-58): add muzzle-flash call, add `onHit: HandleTurretHit, onKill: HandleTurretKill` to the `Init(...)` call.
  - Add `private void HandleTurretHit(float dmg, HitInfo info) => CombatFXService.Instance?.SpawnImpactSpark(info);` and a no-op `HandleTurretKill` placeholder.
- **`Assets/Scripts/Core/GameObjectPool.cs`** — additive only: extract pool construction from `Awake()` (16-27) into `private void BuildPool()`; add `public static GameObjectPool CreateRuntime(GameObject prefab, Transform parent = null, int defaultCapacity = 20, int maxSize = 100)`. Fully backward compatible with every existing scene-wired pool.

### Verification
- `console-get-logs` after compile (interface signature change ripples to `EnemyBase`, `StructureBase`, `BaseCore`).
- `script-execute`: kill an enemy via `TakeDamage`, confirm `Time.timeScale` returns to `1` afterward (proves hit-stop doesn't stick if the killing hit overlaps `Die()`'s synchronous `Destroy`). Kill 5+ enemies in one frame (explosion) and re-check it settles to exactly `1`, no compounding.
- Play mode + `screenshot-game-view` during combat: flash-white on hit, floating damage numbers, muzzle flash, bullet trail, impact spark, colored death burst.

---

## Group B — Screen shake + pickup juice + structure feedback
**Branch:** `feature/pickup-camera-structure-juice`, cut from `main` **after PR #54 (Group A) merges** — not from `feature/combat-feedback-vfx` directly.

Cinemachine Impulse screen shake on player damage/explosions; curve-driven pickup magnet + collect pop for XP/scrap; structure low-HP smoke + turret recoil.

*Revised after Group A landed (PR #54) — re-verified against the actual merged code plus Cinemachine's own source (`CinemachineImpulseDefinition.cs`/`CinemachineImpulseSource.cs`) and the `TurretTower.prefab` file. Two corrections from the original draft below are load-bearing, not cosmetic: the Cinemachine impulse API and the structure-smoke gating mechanism.*

### Design decisions
- **Cinemachine Impulse API — corrected.** `ImpulseDefinition.AmplitudeGain`/`FrequencyGain` are **Legacy-mode-only** fields, and `ImpulseType` defaults to `Legacy` (which needs a `SignalSourceAsset` we don't have) — using them as originally drafted would silently fire nothing. `Reset()` (which sets sane non-legacy defaults) is Editor-only and never runs for a runtime `AddComponent<CinemachineImpulseSource>()`, so every field must be set explicitly. The real amplitude knob is `DefaultVelocity` (`Vector3`, magnitude = strength), fired via `GenerateImpulse()`/`GenerateImpulseAtPositionWithVelocity(pos, velocity)`. Use `ImpulseType = Uniform` (no distance falloff — matches this top-down game and `Use2DDistance = true`), `ImpulseShape = Recoil` for light/heavy, `Explosion` for the AoE preset.
- `CameraShakeService`: self-bootstrapping singleton (same `[RuntimeInitializeOnLoadMethod]` pattern as Group A's `CombatFXService`), creates 3 `CinemachineImpulseSource` components at runtime, each fully explicit-configured per the corrected API above. Zero scene wiring needed on the source side.
- The **listener** is the one unavoidable scene edit: add `CinemachineImpulseListener` to the existing `CinemachineCamera` GameObject in `Run.unity` (fileID `1573820028`). Its `ChannelMask`/`Gain` both default to `0` — must be set explicitly (`ChannelMask = 1`, `Gain = 1`) or shake silently does nothing. Set `Use2DDistance = true`.
- **Shake gates on `mitigated` (post-armor) damage, not raw `amount`**, in `PlayerStatsRuntime.ApplyDamage` — matches "how hard did this hit feel" and rewards armor investment (accepted tradeoff: a heavily-armored player tanking a boss hit down to a few HP only gets a light shake; trivial to flip later).
- **Shake debounce is required** — `EnemyBase.OnCollisionStay2D` calls `ApplyDamage` every `FixedUpdate` tick (~50/sec) during sustained contact. Gate **light** shakes to at most once per `LightShakeCooldown = 0.15f` via a new cooldown field on `PlayerStatsRuntime` (same idiom as its existing `_shieldCooldownRemaining`/`_invulnRemaining`). **Heavy** shakes always fire and reset the cooldown.
- Extract a shared `PickupBehaviour` base class in a **new** `BulletHeaven.Pickups` namespace/folder (`Assets/Scripts/Pickups/`). `XPOrb`/`ScrapPickup` become thin subclasses. `ForceAttract()` keeps the same public parameterless contract so `XPCollectorStructure.cs:26`'s `orb.ForceAttract()` call site needs zero edits.
- Replace the flat `MoveTowards(..., 8f * Time.deltaTime)` with a **speed-multiplier curve over an acceleration ramp**, not a direct position-Lerp (ramping *speed* preserves "always chase current player position" while still feeling accelerating).
- Collect "pop": non-pooled one-shot particle prefab, ParticleSystem **Stop Action = Destroy** — no `GameObjectPool.cs` changes (stays exclusively Group A's).
- **`StructureDamageVFX` is poll-based in `Update()`, not event-subscribed to `OnDamaged`.** `StructureBase.OnDamaged` never fires from `Repair()` (reachable via `BuildPhaseUI`'s repair button and `SynergyEffects`'s small on-kill repair) — an event-only design would leave smoke stuck on after a repair crosses back above 40% HP with no subsequent damage tick. A plain per-frame `CurrentHP < MaxHP * 0.4f` check against a cached `bool` is negligible cost and strictly more correct.
- **Turret recoil requires prefab surgery.** `TurretTower.prefab` is currently a single GameObject with `SpriteRenderer` + `BoxCollider2D` directly on the root (confirmed, no children) — and that root scale is already load-bearing (`StructureFactory.Spawn` stretches it per non-uniform footprint across 4 different `StructureConfig`s: 1×1/3×1/2×2/2×1 sharing this one prefab; `StructureBase.Upgrade()` permanently multiplies it by `1.12f` per tier). Recoiling the root directly would fight footprint stretch or go stale after upgrades. Fix: move the `SpriteRenderer` onto a new child `VisualRoot` Transform (root keeps `BoxCollider2D`/`StructureBase`/`TurretTower`); `TurretTower.cs` caches `visualRoot`'s baseline scale in `Start()` and re-syncs it via a new `TurretTower.Upgrade()` override so recoil always punches relative to the *current* baseline. `LaserTurret.prefab` (separate beam-based class) is out of scope.
- Build-puff wiring generalizes into `StructureBase.Upgrade()` itself (shared by all 9 structure prefabs), not just `TurretTower`. `BaseCore.cs` (non-`StructureBase`) is out of scope for this pass.
- Turret rotate-toward-target: explicitly **deferred**, not in scope (cosmetic-only, not in the original wishlist item).

### New files
- `Assets/Scripts/VFX/CameraShakeService.cs` — namespace `BulletHeaven.VFX` (resolves under `WeaponSystem.cs`'s existing `using BulletHeaven.VFX;`, no new using needed there). API: `ShakeLight()`, `ShakeHeavy()`, `ShakeExplosion(Vector3 worldPos)`. 3 `CinemachineImpulseSource` presets, `ImpulseChannel = 1` (matches camera's `OutputChannel: 1`):

  | Preset | `ImpulseType` | `ImpulseShape` | `ImpulseDuration` | `DefaultVelocity` |
  |---|---|---|---|---|
  | Light | `Uniform` | `Recoil` | `0.15f` | `Vector3.down * 0.25f` |
  | Heavy | `Uniform` | `Recoil` | `0.25f` | `Vector3.down * 0.55f` |
  | Explosion | `Uniform` | `Explosion` | `0.45f` | `Vector3.down * 0.9f` |

- `Assets/Scripts/Pickups/PickupBehaviour.cs` — abstract base: `AnimationCurve magnetSpeedCurve`, `float rampDuration`, `float baseMagnetSpeed` (default `8f`), `float collectDistance` (default `0.2f`), `GameObject collectPopPrefab`; `virtual Update()` implements curve-driven magnet + collect check; `public void ForceAttract()`; `protected virtual void PlayCollectPop()`; `protected abstract void OnCollect()`; `protected abstract void ReleaseSelf()`.
- `Assets/Scripts/Structures/StructureDamageVFX.cs` — `[RequireComponent(typeof(StructureBase))]`; poll-based per-frame `CurrentHP < MaxHP * 0.4f` check against cached `bool _smokeActive`, toggling child `ParticleSystem smokeParticles` only on the flip. No `OnDamaged` subscription.
- Prefabs: `Assets/Resources/VFX/XPPop.prefab`, `ScrapPop.prefab`, `BuildPuff.prefab` (Stop Action = Destroy) — same `Assets/Resources/VFX/` folder Group A created, purely additive.
- Per-structure-prefab additive authoring on all 9 `StructureBase`-derived prefabs (`TurretTower`, `LaserTurret`, `Wall`, `ScrapForge`, `XPCollector`, `FrostPylon`, `MedicPost`, `RespawnBeacon`, `Trap`): a looping, `Play On Awake = false` `"SmokeVFX"` child ParticleSystem + a `StructureDamageVFX` component on the root.

### Existing files to modify
- **`Assets/Scripts/Enemies/XPOrb.cs`** — `class XPOrb : PickupBehaviour`; `Init(GameObjectPool pool, float xpValue)` slimmed (base class handles player lookup); `OnCollect()` calls `XPManager.Instance?.AddXP(...)`; `ReleaseSelf()` calls `_pool?.Release(gameObject)`.
- **`Assets/Scripts/Economy/ScrapPickup.cs`** — same transformation: `class ScrapPickup : PickupBehaviour`, `OnCollect()` calls `GameManager.Instance?.RunData.AddScrap(scrapValue)`.
- **`Assets/Scripts/Structures/XPCollectorStructure.cs`** — no edit needed; `orb.ForceAttract()` (line 26) resolves unchanged against the inherited method.
- **`Assets/Scripts/Player/PlayerStatsRuntime.cs`** (new `using BulletHeaven.VFX;`) — `ApplyDamage` (101-114): after the HP-reduction line, add the gated shake call (heavy if `mitigated >= HeavyDamageThreshold`, else light if the cooldown has elapsed; both reset the cooldown). New consts `HeavyDamageThreshold = 15f`, `LightShakeCooldown = 0.15f`, field `_shakeCooldownRemaining` decremented in the existing `Update()` alongside `_shieldCooldownRemaining`/`_invulnRemaining`. Boss hits (`BossEnemy.DoShockwave`, 25 dmg) route through this method automatically — no `BossEnemy.cs` edit needed.
- **`Assets/Scripts/Weapons/WeaponSystem.cs`** — `HandleBulletKill` (currently lines 89-99, post-Group-A; drifted from the original 82-92): inside the existing `ExplosionRadius > 0` guard, after the AoE loop, add `CameraShakeService.Instance?.ShakeExplosion(position);`. Do not touch `SpawnBullet`/`HandleBulletHit`.
- **`Assets/Scripts/Structures/TurretTower.cs`** — `Fire()` (currently lines 49-63, post-Group-A; drifted from the original 48-58) gets exactly one new trailing statement, `TriggerRecoil();`, as its last line. New fields (`visualRoot`, `recoilScale = 0.85f`, `recoilDuration = 0.12f`, `recoilCurve`, `_visualBaseScale`, `_recoilRoutine`); base-scale caching in `Start()` (20-29); a new `public override void Upgrade()`, `TriggerRecoil()`, `RecoilRoutine()` inserted **after** Group A's `HandleTurretHit`/`HandleTurretKill` (lines 65/67), before `FindNearestEnemy` — not immediately after `Fire()`'s closing brace, since Group A's two methods now sit there.
- **`Assets/Scripts/Structures/StructureBase.cs`** — `Upgrade()` (116-122): new `[SerializeField] protected GameObject upgradePuffPrefab;`, one new line after `transform.localScale *= 1.12f;`: `if (upgradePuffPrefab != null) Instantiate(upgradePuffPrefab, transform.position, Quaternion.identity);`.
- **`Assets/Scenes/Run.unity`** — add `CinemachineImpulseListener` to the existing `CinemachineCamera` GameObject (fileID `1573820028`) via `gameobject-component-add`/`gameobject-component-modify`: `ChannelMask = 1`, `Gain = 1`, `Use2DDistance = true`.

### Coordination notes
Cut from `main` after PR #54 merges, so Group A's code is simply "already there" — these are insertion-point notes, not cross-branch merge risk:
1. `TurretTower.cs`: append new methods after Group A's `HandleTurretHit`/`HandleTurretKill`; the only edit inside `Fire()`'s existing body is the single trailing `TriggerRecoil();` call.
2. `Run.unity`: this group adds a component to the existing `CinemachineCamera` GameObject; Group C (below) adds an unrelated new top-level GameObject. Disjoint regions of the same file — flag to whoever merges last, but no semantic overlap.
3. `StructureBase.cs`: the only edit here (`upgradePuffPrefab` field + one line) is purely additive, doesn't touch Group A's `TakeDamage` signature change.

### Verification
- `console-get-logs` after compile.
- `script-execute`: force-attract an XP orb from outside pickup radius via `XPCollectorStructure`, confirm accelerating pull + correct totals.
- `script-execute`: simulate sustained contact damage (tight loop matching `Time.fixedDeltaTime` cadence) for >1s; confirm light shakes fire at most once per `LightShakeCooldown`, not 50×/sec.
- Play mode + `screenshot-game-view`: distinct light vs. heavy shake on player damage; explosion kill shake reads stronger/longer than either.
- Pick up several XP/scrap (proximity and force-attract), confirm accelerating pull + pop + correct totals via `script-execute`.
- Damage a structure below 40% HP, confirm smoke starts exactly once; repair it back above 40% (via `BuildPhaseUI` or a kill-triggered `SynergyEffects` repair), confirm smoke stops — validates the poll-based fix over pure `OnDamaged` subscription.
- Fire a non-1×1-footprint turret variant (e.g. `BastionBattery`) repeatedly, confirm `visualRoot.localScale` returns to baseline between shots (no compounding/distortion); upgrade mid-run, confirm recoil settles to the new post-upgrade baseline.
- `scene-get-data` on `Run.unity` confirming `CinemachineImpulseListener` present with `ChannelMask = 1`, `Gain = 1`, `Use2DDistance = true`.

---

## Group C — Post-processing
**Branch:** `feature/post-processing`

Activates the already-authored `Assets/Settings/SampleSceneProfile.asset` (Bloom 0.25, Vignette 0.2, Tonemapping Neutral — already referenced by both `PC_RPAsset.asset` and `Mobile_RPAsset.asset`) in the real gameplay scenes. Today it only renders in the unused `SampleScene.unity`.

**Important correction found during design:** `SampleScene.unity`'s Main Camera has a `UniversalAdditionalCameraData` component with `m_RenderPostProcessing: 1`. This component is **entirely absent** from the Main Camera in `Run.unity`, `Hub.unity`, and `MainMenu.unity`. Adding only a Global Volume GameObject would have **no visible effect** — URP's per-camera "Post Processing" toggle gates whether Volumes are evaluated at all. Both steps below are required together.

No C# script changes — pure scene/asset graph work via MCP tools.

### Steps (per scene: `Run.unity`, `Hub.unity`, `MainMenu.unity`)
1. `assets-find` to confirm `Assets/Settings/SampleSceneProfile.asset` (guid `10fc4df2da32a41aaa32d77bc913491c`).
2. `gameobject-create` a new `Global Volume` GameObject at scene root.
3. `gameobject-component-add` a `Volume` component (`UnityEngine.Rendering.Volume`).
4. `object-modify` the `Volume`: `isGlobal = true`, `priority = 0`, `blendDistance = 0`, `weight = 1`, `sharedProfile` → `SampleSceneProfile.asset` (reuse directly, don't clone — keeps tuning centralized; no scene currently wants divergent atmosphere).
5. On the scene's Main Camera: check via `gameobject-component-get` whether `UniversalAdditionalCameraData` is already present; if not, `gameobject-component-add` it, then set `m_RenderPostProcessing = true` and `m_VolumeLayerMask` to bit `1` (Default layer, matching the new Global Volume's layer).
6. `scene-save`.

### Mobile-safe check
Bloom 0.25 / Vignette 0.2 are already conservative and shared identically by `PC_RPAsset.asset` and `Mobile_RPAsset.asset`. `Mobile_Renderer.asset` has `postProcessData` wired, confirming the mobile renderer supports the required shaders. Motion Blur in the profile is present but inactive — leave it off (not part of the requirement, comparatively expensive). No second mobile-specific profile needed unless a future perf pass proves otherwise.

### Verification
- `scene-get-data` after edits to confirm the `Global Volume` GameObject + `UniversalAdditionalCameraData` component are present in each scene.
- Enter Play Mode in `Run.unity`, `screenshot-game-view` — visually confirm bloom/vignette versus a before-screenshot.
- `console-get-logs` for errors from the Volume/profile wiring.
- Spot-check `Hub.unity`/`MainMenu.unity` similarly.

---

## Roadmap — Phases 2–5 (not detailed yet, needs external assets first)

- **Phase 2 (Models & animation):** Note the game currently renders via `SpriteRenderer` + `Physics2D` + a NavMesh constrained to a 2D plane — "low-poly 3D models" per the original doc would layer 3D meshes purely as a visual replacement on top of the existing 2D gameplay/collision simulation (a common "2.5D" approach), not a physics/architecture rewrite. Needs Kenney/Quaternius packs sourced and imported under `Assets/Art/Models/<Category>/` before any wiring agent can start. Revisit detailed planning once assets are in hand.
- **Phase 3 (Environment & lighting):** Per-biome ground/prop replacement, skybox — needs source art/skybox decision first.
- **Phase 4 (UI overhaul):** Confirmed the entire UI today is `OnGUI()` IMGUI (`HUDUI`, `SkillPickUI`, `BaseDesignerUI`, `HubUI`, etc. in `Assets/Scripts/UI/`), no Canvas content anywhere except a single fade-only Canvas in `Run.unity`. TextMeshPro is bundled inside `com.unity.ugui` in Unity 6 (no new package needed) but isn't imported/used yet. A real UI overhaul is a from-IMGUI-to-uGUI rewrite, substantially bigger than Phase 1 — plan this as its own multi-PR effort once icon art exists; `SkillBase.cs` already has an unused `Sprite icon` field ready to receive AI-generated art, but `StructureConfig`/`EncampmentConfig`/`HeroTreeData` have no icon fields yet and would need one added first.
- **Phase 5 (Audio):** Needs Kenney/freesound SFX sourced first; otherwise a straightforward AudioSource/AudioManager wiring task once files exist.

## Overall verification (after all 3 Phase-1 groups land)
Play a full run in `Run.unity` end-to-end: fire the weapon, kill several enemies of different types, take player damage, pick up XP/scrap, damage a structure to low HP, place/upgrade a turret — confirm no `Time.timeScale` stuck below 1, no compile errors (`console-get-logs`), and take a `screenshot-game-view` to sanity-check the combined effect (bloom + shake + flashes + numbers + trails all firing together without visual clutter/overlap issues).
