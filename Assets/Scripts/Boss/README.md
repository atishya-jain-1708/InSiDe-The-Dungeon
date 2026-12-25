# Hollow King - final boss (v2: "open floor" remake)

## How to see the boss fight in Unity
1. Open the project and wait for it to finish loading.
2. Menu: **Tools > Inside The Dungeon > Boss > 1. Import Boss Art**
   (also creates `Assets/Data/Boss/HollowKingConfig` and `HollowKingAnimSet`)
3. **File > New Scene** (Basic 2D), save it as `Assets/Scenes/Boss/HollowThrone`
4. Menu: **Tools > Inside The Dungeon > Boss > 2. Build Boss Scene (open scene)**, then Ctrl+S

This builds the arena ("HollowThrone" object) and the boss. Whoever builds the map can drag the
whole HollowThrone object wherever the boss room should be. Both doors are at floor level.

## How the fight works
- Every move has three beats: a readable **tell**, the **attack**, then a **recovery** where he stays put and can be hit.
- Phase 1 opens with a fixed order (soul orb, grave slam, summon), then picks by weight, never the same move twice.
- He mostly **glides** between attacks; he teleports at most 30% of the time and never twice in a row (a rune shows where).
- Moves: soul orb, grave slam (rises above you, slams, shockwaves - jump them, then he is open), summon skeletons,
  and in phase 2 also fire barrage (from high up) and scythe sweep (floor wave - jump it).
- Phase 2 (half HP): soul-fire eruptions glow under you, then burst 1 second later. Keep moving.
- His barrier only breaks to **Fire** damage (DamageSource type = Fire); breaking it stuns him.
- All tuning numbers: `Assets/Data/Boss/HollowKingConfig` (click it, change values in the Inspector).
- His animations play with their own per-frame timing from `HollowKingAnimSet` (no Animator controller).

## Folders
| Folder | What it does |
|---|---|
| `Scripts/Boss/Core` | Brain (move choice, phases, stagger, death), config, animation data + player, motor (hover/glide/squash), feel (hit-stop) |
| `Scripts/Boss/Attacks` | Teleport, soul orb, fire barrage, grave slam, scythe sweep, floor waves, projectiles, barrier |
| `Scripts/Boss/Summons` | Summon points + summoner (**skeleton slots are EMPTY**) |
| `Scripts/Boss/Arena` | Arena controller, camera framing, gates, jump-through bridges, phase-2 eruptions |
| `Scripts/Boss/UI` | Boss health bar + title card |
| `Scripts/Shared` | `DamageSource` (marks an attack as Fire) + a small sprite animator |
| `Scripts/Editor/Boss` | The menu tools above + the generated animation timing table |

Uses the team's `Health` and `ContactDamage` scripts. No team files were changed.

## For the summons team
The **BossSummoner** component on the **HollowKing** object has two slots: **Sword Skeleton** (graves) and
**Bow Skeleton** (on the bone bridges, phase 2). Drag your skeleton prefab into each slot. Needed:
- the object is **destroyed** when it dies (the boss counts it as alive until then, max 3 at once)
- it finds the player by the `Player` tag and works when spawned mid-fight
The summoner stands the skeleton on the spawn point by its collider (any pivot works) and raises it out of
the ground over 0.8 s with its scripts and physics paused, so no rise animation is required.

## Needs a team decision
- **Player size:** the arena and all enemies are sized for the player at scale 1 (about 1.5 units tall). SampleScene uses 3.5.
- **Breaking the barrier:** only Fire damage breaks it. Add the `DamageSource` component to the player's
  fireball and set Type = Fire.
- **Skeleton 2's bow** looks for a child of the player named exactly `AimPoint` (LatestScene has `aimpoint`).
- `Health` has no revive/reset; `BossArena.ResetArena()` already resets the fight when the player dies.
- `Assets/Data/Boss` is created by step 2 on each computer. Commit it once from the final level so tuning is shared.
