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

- [ ] 1. **Base core entity** — `feature/base-core`
  - `BaseCore` structure in Run scene: HP, `IDamageable`, run ends on destruction (reuse `RunSummaryUI` flow). HUD shows base HP alongside player HP.
- [ ] 2. **World grid system** — `feature/grid-system`
  - Grid coordinates, cell occupancy, placement validation, grid↔world conversion. Foundation for both hub designer and run placement. Edit-mode tests.
- [ ] 3. **Enemy aggro rework** — `feature/enemy-aggro`
  - Target-selection abstraction on `EnemyBase`: siege behavior (path to base, attack structures) vs hunter behavior (current chase-player). Assign per enemy type; Walker/Tank → siege variants, Charger stays a hunter, or introduce a dedicated siege unit.
- [ ] 4. **Scrap economy + resource zones** — `feature/scrap-economy`
  - Scrap drop (pooled, like `XPOrb`), scrap counter in HUD/`RunData`, resource zone spawner placing gather nodes in outer arena rings, rare macro-resource loot in zones.

### Phase 2 — Structures & waves

- [ ] 5. **Structure framework** — `feature/structures`
  - `StructureBase` (HP, `IDamageable`, grid footprint, upgrade tiers) + data-driven `StructureConfig` (ScriptableObjects). First concrete type: **turret tower** reusing `WeaponSystem`/`Bullet` pooling. Decide v1 roster here (walls? economy? buff zones?).
- [ ] 6. **Build phase flow** — `feature/build-phase`
  - Rework `WaveSpawner`/`TierManager`: wave cleared → build phase (timed, skippable) → next wave. Boss = siege wave; tier advance kept. Next-wave preview if telegraphing is adopted.
- [ ] 7. **Build phase UI** — `feature/build-phase-ui`
  - Spend scrap: upgrade structure tiers, repair, loadout tweaks. Touch-friendly (tap structure → action sheet).

### Phase 3 — Hub & meta

- [ ] 8. **Hub base designer** — `feature/base-designer`
  - Free grid placement UI around the core, buy/sell structures with macro-resources (free respec, consistent with passive tree). Layout persisted in `SaveData` (schema supports multiple levels).
- [ ] 9. **Run instantiation of hub layout** — `feature/base-designer` (bundled)
  - Run scene spawns the saved layout around `BaseCore` at run start.
- [ ] 10. **Lives system (hub-gated)** — `feature/respawn-lives`
  - Macro-resource hub upgrade unlocks respawn-at-base + N lives. Without it, player death = run over (v0 behavior).

### Phase 4 — Integration & polish

- [ ] 11. **Synergy skills** — `feature/synergy-skills`
  - New skill category in `SkillPool` bridging character ↔ base; added to `SkillPickUI` offers.
- [ ] 12. **Boss siege waves** — `feature/boss-siege`
  - `BossEnemy` reworked as siege-wave anchor with escorts; tier rewards unchanged.
- [ ] 13. **HUD & UX pass** — `feature/hud-v1`
  - Base HP, scrap, lives, build-phase timer, wave preview; mobile layout for grid interactions.
- [ ] 14. **Balance & performance pass** — `feature/v1-balance`
  - Wave/scrap/structure cost curves; pooling audit with structures + tower bullets in play; ~50 enemies + towers at 30fps+ on Android target.

## v1 done when

- [ ] Hub: design a base on the grid with macro-resources, free respec
- [ ] Run: saved base spawns; siege enemies attack it, hunters chase player; base HP visible
- [ ] Wave → build phase (spend scrap on upgrades/repairs) → next wave loop works
- [ ] Leaving base to gather scrap in resource zones is a real, felt tradeoff
- [ ] Boss siege waves advance tiers 1→2→3; run ends on base destruction with summary
- [ ] Lives upgrade purchasable in hub; respawn-at-base works
- [ ] Synergy skills appear in level-up picks
- [ ] Save persists base layout, hub upgrades, macro-resources across restarts
