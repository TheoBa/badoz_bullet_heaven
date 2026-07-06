# Visual Upgrade Plan — v1.1 → v2.0

**Direction:** stylized low-poly 3D. **Sourcing:** free packs (Kenney, Unity Asset Store) + AI-generated (textures, icons, UI art). **Order chosen for impact-per-hour:** game feel first, models later.

---

## Phase 1 — Game feel & VFX (biggest win, no external assets needed)

All doable via Claude Code + Unity MCP with Shader Graph / Particle System / code. One feature branch per item.

| Item | What | Branch |
|---|---|---|
| Hit feedback | Enemy flash-white on hit, hit-stop (2–3 frames), knockback impulse | `feature/hit-feedback` |
| Death VFX | Particle burst per enemy type (color-coded), corpse dissolve shader | `feature/death-vfx` |
| Weapon VFX | Muzzle flash, bullet trails (TrailRenderer), laser beam glow, impact sparks | `feature/weapon-vfx` |
| Damage numbers | Pooled floating text, crit emphasis (scale + color) | `feature/damage-numbers` |
| Screen shake | Cinemachine impulse on boss hits, explosions, player damage | `feature/screen-shake` |
| Pickup juice | XP orbs magnetize with ease-in curve, sparkle trail, satisfying collect pop | `feature/pickup-juice` |
| Structure feedback | Build placement puff, turret recoil, damaged-state smoke | `feature/structure-vfx` |
| Post-processing | Bloom (for emissives), vignette, slight color grading — per-scene Volume profiles, mobile-safe settings | `feature/post-processing` |

Prereqs: add **Cinemachine** and consider **DOTween** (free) for tweening. Verify bloom cost on the Mobile RP asset.

## Phase 2 — Models & animation

Replace primitives with low-poly models. Keep a consistent palette (one gradient/palette texture shared across models keeps free packs coherent).

- **Sources:** Kenney (kenney.nl — CC0: characters, towers, nature kits), Quaternius (quaternius.com — CC0 low-poly, animated), Unity Asset Store free low-poly packs.
- **Player:** low-poly character + Animator (idle/run/shoot). Root-motion off; drive by controller.
- **Enemies (7):** distinct silhouettes per type — Swarmer small/fast, Tank bulky, Charger pointed, Burrower emerges from ground (dig VFX), Walker generic, Bosses = scaled + emissive accents.
- **Structures (9+):** tower/turret kits; keep footprint sizes identical to current colliders so NavMesh rebake logic is untouched.
- **Import pipeline:** put all under `Assets/Art/Models/<Category>/`, material remap to a single shared URP Lit palette material where possible (draw-call friendly on mobile).

## Phase 3 — Environment & lighting

- Replace grid ground with terrain-ish tiles/props per encampment biome (2 encampments → 2 palettes).
- Directional light + baked or no shadows on mobile; slight color tint per biome.
- Skybox: simple gradient skybox (AI-generated or procedural).
- Hub scene deserves the most set dressing — it's where players idle.

## Phase 4 — UI overhaul

- Define a mini style guide first: font (Google Fonts → TMP), 4–5 color palette, corner radius, spacing.
- AI-generate: skill icons, structure icons, resource icons, backgrounds (consistent prompt style, then batch).
- Rework in order: HUD → SkillPickUI → MainMenu/Hub → the rest.
- Add transitions (fade/slide via DOTween) and button press feedback.

## Phase 5 — Audio (flagging it — nothing beats VFX + SFX together)

- Kenney audio packs / freesound.org (CC0). SFX for: shoot, hit, death, pickup, level-up, build, UI. One music loop per scene.

---

## Workflow per item

1. `git checkout main && git pull && git checkout -b feature/<name>`
2. Implement via Unity MCP (`script-update-or-create`, prefab edits, `assets-*`)
3. `console-get-logs` + `screenshot-game-view` to verify, test on Mobile RP asset
4. Conventional-commit PR

## Suggested milestones

- **v1.2** = Phase 1 complete (game suddenly feels 10× better, zero assets bought)
- **v1.3** = Phase 2 (models)
- **v1.4** = Phases 3–4
- **v2.0** = Phase 5 + polish pass
