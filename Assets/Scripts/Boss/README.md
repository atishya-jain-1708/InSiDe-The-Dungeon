# Hollow King - final boss

## How to see the boss fight in Unity
1. Open the project and wait for it to finish loading.
2. Menu: **Tools > Inside The Dungeon > Boss > 1. Import + Slice Boss Art**
3. **File > New Scene** (Basic 2D), save it as `Assets/Scenes/Boss/HollowThrone`
4. Menu: **Tools > Inside The Dungeon > Boss > 3. Build Boss Scene for GitHub (open scene)**, then Ctrl+S

This builds the arena ("HollowThrone" object) and the boss. Whoever builds the map can drag the
whole HollowThrone object wherever the boss room should be.

## Folders
| Folder | What it does |
|---|---|
| `Scripts/Boss/Core` | Boss brain (attack choice, phases, barrier, death) + `HollowKingConfig` (all tuning numbers) |
| `Scripts/Boss/Attacks` | Teleport, soul orb, fire patterns, projectiles, barrier |
| `Scripts/Boss/Summons` | Summon points + summoner (**skeleton slots are EMPTY**) |
| `Scripts/Boss/Arena` | Gates, jump-through bridges, crumbling perches, soul-fire grates, fight start/reset |
| `Scripts/Boss/UI` | Boss health bar + title card |
| `Scripts/Shared` | `DamageSource` (marks an attack as Fire) + a small sprite animator |
| `Scripts/Editor/Boss` | The menu tools above |

Uses the team's `Health` and `ContactDamage` scripts. No existing files were changed.

## For the summons team
The **BossSummoner** component on the **HollowKing** object has two empty slots: **Sword Skeleton** and
**Bow Skeleton**. Drag your skeleton prefab into each slot. The prefab needs a `Health` component
(Destroy On Death ticked) and must be on the **Enemy** layer. Until then the boss simply doesn't summon.

## Needs a team decision
- **Player size:** the arena is built for the player at scale 1 (about 1.5 units tall). SampleScene uses 3.5.
- **Breaking the barrier:** only Fire damage breaks it. Add the `DamageSource` component to the player's
  fireball and set Type = Fire.
- `Health` has no revive/reset; `BossArena.ResetArena()` is ready for when we add respawning.
