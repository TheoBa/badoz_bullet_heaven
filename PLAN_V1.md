# Badoz Bullet Heaven — v1: Tower Defense Hybrid

Design agreed 2026-07-03. This doc captures the mechanical design and the phased feature plan. Live status tracked here, same convention as `TODO.md` (v0).

## Design summary

**Pitch:** Bullet-heaven survivor gameplay fused with tower defense. You permanently design a base in the hub; each run, that base is sieged by escalating waves while your auto-fire character fights alongside it.

### Locked design decisions

**Lose condition — base only.** The run ends when the base core falls. Initially, player death also ends the run (you're the last line of defense). A macro-resource-gated hub upgrade unlocks a **lives system**: on death you respawn at the base and lose one remaining life.

**Player role — fights + builds.** Current v0 auto-fire/movement gameplay is kept. The player is an active combat unit and manages the base during build phases.

**Map — open arena, base at center, resource zones at the edges.** Enemies swarm toward the central base from all directions. In-run resources (scrap, macro-resource loot) spawn in zones away from the base — leaving to gather vs. staying to defend is the core spatial tension.

**Enemy aggro — mixed types.** Siege units beeline the base and attack structures; hunter units chase the player (existing v0 behaviors). Forces split attention.

**Pacing — build phases between waves.** Wave clears → timed calm window to adjust the base → next wave. Bosses are siege waves (boss unit + escort); surviving one advances the tier, keeping v0's 3-tier structure.

**Base design lives in the hub.** The hub gains a **base designer**: free grid placement of structures around the core, purchased with macro-resources, saved per level. In-run build phases are for *adjusting* that design — upgrading, repairing, tweaking the loadout with scrap — not for designing from scratch. In-run changes reset when the run ends.

**Economy — three currencies:**

| Currency | Earned | Spent | Persists? |
|---|---|---|---|
| XP | Enemy kills (existing orbs) | Character level-ups → skill picks | No |
| Scrap | Enemy drops + resource zones | Build phases: upgrades, repairs, loadout tweaks | No |
| Macro-resources | Boss kills, rare in-run loot | Hub: base designer structures, hub upgrades (lives, etc.) | Yes |

**Skills — v0's 9 character skills stay, plus a new synergy category** bridging character and base (e.g. "towers inherit your crit chance", "kills near towers repair them"). Offered in the same `SkillPickUI` flow.

### Open questions (decide during implementation)

- "Saved per level" implies multiple maps/levels eventually — v1 scope is one arena; layout save format should support several.
- Are next-wave compositions telegraphed during build phase? (Recommended: yes, cheap and makes build phase meaningful.)
- Can structures be moved during build phases, or only upgraded/repaired?
- Does unspent scrap convert to anything at run end, or vanish?
- Structure roster for v1: towers are core; walls, economy buildings, player-buff zones are candidates — pick during `feature/structures`.

## Feature plan

Branch-per-feature per `CLAUDE.md`. Ordered so each phase is playable/testable.

### Phase 1 — Foundations

- [x] 1. **Base core entity** — `feature/base-core` (PR #23)
  - `BaseCore` structure in Run scene: HP, `IDamageable`, run ends on destruction (reuse `RunSummaryUI` flow). HUD shows base HP alongside player HP.
- [x] 2. **World grid system** — `feature/grid-system` (PR #24)
  - Grid coordinates, cell occupancy, placement validation, grid↔world conversion. Foundation for both hub designer and run placement. 17 edit-mode tests passing.
- [x] 3. **Enemy aggro rework** — `feature/enemy-aggro` (PR #25)
  - Target-selection abstraction on `EnemyBase`: siege behavior (path to base, attack structures) vs hunter behavior (current chase-player). Walker/Tank → siege, Charger stays a hunter; siege falls back to hunting when no structure lives.
- [x] 4. **Scrap economy + resource zones** — `feature/scrap-economy` (PR #26)
  - Scrap drop (pooled, like `XPOrb`), scrap counter in HUD/`RunData`, resource zone spawner placing gather nodes in outer arena rings, rare macro-resource loot in zones.

### Phase 2 — Structures & waves

- [x] 5. **Structure framework** — `feature/structures` (PR #27)
  - `StructureBase` (HP, `IDamageable`, grid footprint, upgrade tiers) + data-driven `StructureConfig` (ScriptableObjects). Turret tower reuses `Bullet` pooling. **v1 roster decided: Turret Tower + Wall** (economy/buff zones deferred past v1).
- [x] 6. **Build phase flow** — `feature/build-phase` (PR #28)
  - `WaveSpawner` reworked: wave cleared → build phase (timed, skippable) → next wave. Boss = siege wave; tier advance kept. **Telegraphing adopted**: next-wave composition pre-rolled and previewed.
- [x] 7. **Build phase UI** — `feature/build-phase-ui` (PR #29)
  - Spend scrap: upgrade structure tiers, repair (core repairable too, partial repairs allowed). Touch-friendly (tap structure → action sheet); Start Next Wave button skips.

### Phase 3 — Hub & meta

- [x] 8. **Hub base designer** — `feature/base-designer` (PR #30)
  - 9×9 tap-a-cell grid placement UI around the core, buy/sell structures with macro-resources (full-refund sell + Clear All, consistent with passive tree). Layout persisted in `SaveData` (schema supports multiple levels via `levelId`).
- [x] 9. **Run instantiation of hub layout** — `feature/base-designer` (bundled, PR #30)
  - `BaseLayoutSpawner` spawns the saved layout around `BaseCore` at run start (cell (0,0) = core, 1.5u cells).
- [x] 10. **Lives system (hub-gated)** — `feature/respawn-lives` (PR #31)
  - Hub upgrade: up to 3 lives at 50/100/150 macro-resources. Respawn at base with full HP + 2s invulnerability, only while the core stands. Without it, player death = run over (v0 behavior).

### Phase 4 — Integration & polish

- [x] 11. **Synergy skills** — `feature/synergy-skills` (PR #32)
  - New Synergy category in `SkillPool`: Targeting Uplink (turrets inherit player damage mult), Salvage Protocol (kills near structures repair them), Rally Beacon (turrets near player fire faster). Offered natively by `SkillPickUI`.
- [x] 12. **Boss siege waves** — `feature/boss-siege` (PR #33)
  - `BossEnemy` reworked as siege-wave anchor with a half-size escort pack (telegraphed); tier rewards unchanged.
- [x] 13. **HUD & UX pass** — `feature/hud-v1` (PR #34)
  - Base HP (urgency color), scrap, lives, build-phase timer, wave preview, mini HP bars over damaged structures, WAVE INCOMING flash; designer grid cells ≥60px on portrait Android.
- [x] 14. **Balance & performance pass** — `feature/v1-balance` (PR #35)
  - Structure macro costs tuned (turret 10, wall 3 — a starter base ≈ 2–3 boss kills). Pooling audit: turret bullets pooled (shared 200-cap pool), scrap/orbs pooled, **fixed v0 corpse leak** (dead enemies now destroyed instead of accumulating deactivated). On-device Android FPS validation remains manual — this environment has no Android Build Support (same limitation as v0 item 27) and unfocused-editor frame timing is throttle-bound, not load-bound.

## v1 done when

- [x] Hub: design a base on the grid with macro-resources, free respec
  - Verified in play mode: placements spend resources, sell/Clear All refund fully, invalid cells rejected
- [x] Run: saved base spawns; siege enemies attack it, hunters chase player; base HP visible
  - Verified: 5-structure layout materialized at exact grid positions; walkers/tanks/boss beeline structures, charger dashes the player; base bar top-center
- [x] Wave → build phase (spend scrap on upgrades/repairs) → next wave loop works
  - Verified across multiple loops incl. skip; upgrade (tier scrap cost) and repair (1 scrap / 10 HP, partial) exercised
- [x] Leaving base to gather scrap in resource zones is a real, felt tradeoff
  - Nodes live 15–25u out vs 14u enemy spawn ring; while testing gathering away from base, the undefended core was destroyed — the tension is real
- [x] Boss siege waves advance tiers 1→2→3; run ends on base destruction with summary
  - Verified: boss + escort telegraph, boss kill → tier 2 (+10 resources); BASE DESTROYED summary flow verified repeatedly
- [x] Lives upgrade purchasable in hub; respawn-at-base works
  - Verified: 50/100/150 gating, death → respawn at core with full HP + 2s invuln, second death ends run
- [x] Synergy skills appear in level-up picks
  - Pool-driven (12 skills incl. 3 Synergy); effects verified numerically (turret dmg inherit, rally interval, kill-repair)
- [x] Save persists base layout, hub upgrades, macro-resources across restarts
  - `save.json` on disk carries `baseLayouts`, `livesPurchased`, `macroResources`; layout reloaded from disk into designer and run

**Status: all 14 features implemented and runtime-verified (PRs #23–#35, stacked in order). Outstanding manual step: on-device Android FPS validation (no Android Build Support in the dev environment).**
