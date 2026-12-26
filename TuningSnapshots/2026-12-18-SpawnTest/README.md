# Snapshot: Level_SpawnTest, 2026-12-18

Taken before the first tuning pass, right after spawns were moved just off-screen (case study decision 24).

The `.asset` files here are exact copies of:

- `Assets/Tuning/Director/SpawnTest/` (level, wave, the four stages, both enemies, the cost table)
- `Assets/Tuning/Director/SpawnPlacement.asset`

The `.meta` files were **not** copied on purpose. The originals keep their IDs, so after a restore every reference
(Level Manager, wave, stages) still points at them.

## How to restore

1. Close Unity (or at least save nothing while copying).
2. Copy the `.asset` files from this folder back over the ones in `Assets/Tuning/Director/SpawnTest/`
   (and `SpawnPlacement.asset` into `Assets/Tuning/Director/`). Replace when Windows asks.
3. Open Unity. It reimports the changed files and the old values are back.

Restore a single stage the same way: copy only that one file back.

## The values in this snapshot

Run order: WarmUp, Mines, Peak, Rest (`Wave_SpawnTest`). Costs: Chaser 1, Bomber 2.

| Setting | ST_WarmUp | ST_Mines | ST_Peak | ST_Rest |
|---|---|---|---|---|
| End Mode | Time Up | Time Up | Time Up Then Cleared | Time Up |
| Duration / Max Duration (s) | 25 / 25 | 30 / 30 | 35 / 70 | 12 / 12 |
| Starting Credits | 6 | 8 | 20 | 0 |
| Credits Per Second | 1.5 | 3 | 8 | 0.8 |
| Credit Cap | 15 | 24 | 50 | 8 |
| Group Size | 0.3 | 0.5 | 0.8 | 0.1 |
| Patience (s) | 6 | 6 | 5 | 8 |
| Cooldown (s) | 2 | 2 | 1 | 3 |
| Max Alive | 25 | 40 | 120 | 10 |
| Chaser: on, weight, max | on, 1, - | on, 1, 20 | on, 3, - | on, 1, - |
| Bomber: on, weight, max | **off**, 1, - | on, 3, - | on, 2, 40 | not listed |
| Sides | Ahead | Either | Either | Behind |
| Lane Focus | 0.3 | 0.6 | 0.7 | 0 |
| Allow Pincer | off | off | **on** | off |

`-` = 0 = no limit of its own (only the stage's Max Alive).

Level (`Level_SpawnTest`): Max Enemies Alive 150, Variety Dip 0.3, Variety Recovery 8 s, Group Size Spread 0.2,
Lane Memory 8 s, Pincer Window 6 s, Streak Kills 20, Streak Window 8 s, Streak Bonus 1.5.

Placement (`SpawnPlacement`): Viewport Margin 0.02, Hide From Boost View off, Hidden Beyond Distance 102,
Search Steps 256, Group Spacing 12.
