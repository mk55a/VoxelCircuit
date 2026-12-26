# 14. Chasers keep apart

Goal: the player can always see how many Chasers are coming.

## Requirements

2026-12-25 · Owner, with a marked screenshot (`media/01-noticed-in-play.png`): "noticed 9 chaser formation of 3x3 grid formation come close like
this and even saw them become 3 enemy chasers. but actually 3 stacked on top of each other perfectly. which means 9 enemies. Let the
perfect allignment never happen. We need to keep small window for them to not overlap over. like not to extent of perfect allignment atleast."

## How it was, and the cause

- Every free Chaser steers at one point: the player's ship. Nothing told them about each other.
- Three Chasers above each other fly along three lines that meet at the ship, so they end up in the same place. From then on they also steer
  exactly alike, so they never come apart again.
- **Measured** (3 x 3 grid, the same ship movement each time, three runs of 10 s, filmed by script: `media/02-before.mp4`):

| | Before | After |
|---|---|---|
| Closest two Chasers came | 2 mm | 83 cm |
| Time with at least one stack (closer than 30 cm), per run | 60%, 57%, 19% | 0%, 0%, 0% |
| Most Chasers sitting in stacks at once | 7 of 9 | 0 of 9 |

## Decisions

### 1. A design rule: what you see is what you fight
2026-12-25 · **Decided** · asked for by the owner, worded as a rule by Claude
- Nine enemies must look like nine. A stack is unfair (three hits needed for what looks like one enemy), and it makes a big formation look
  small, so the player gets no feeling of being hunted by many.
- **Some overlap is allowed**, as the owner asked: a tight pack looks threatening. Only lining up exactly is not.
- Counts for every enemy that chases the ship. Today that is only the Chaser.

### 2. They drift apart, they don't steer apart
2026-12-25 · **Built, not played by hand yet** · proposed by Claude
- A Chaser with another one closer than **1.1 m** (it is 1.45 m long) moves away from it, at most **5 m/s**, while it keeps chasing.
- **Options:**
  - *Steering away from each other:* looks natural, but two in the same place steer alike and stay together. It would also change how they
    chase, and the owner had just chosen to keep that.
  - *Each one aims at its own spot round the ship:* simple, but then most of them would miss a ship that stands still.
  - *Holding the formation for ever:* no stacks, but then they are a block and no longer hunters.
- **Only free Chasers give way.** Those still in formation keep their places, and free ones go round them.
- **To tune:** *Keep Apart* and *Keep Apart Speed* on `Tuning/Enemies/ChaserTuning`. Smaller gap = tighter pack, 0 = off.
- **Result:** the table above and `media/04-before-and-after.png`. In play: *(open)*

## How it works (technical)

- **`Separation`** (Core, plain C#, tested): add up a push away from every neighbour that is too close, limit it to the top speed, move. The push
  grows softly from zero at 1.1 m, so they settle and don't shake.
- **Exactly the same place** gives no direction to move away in. Then the one that comes first in the list goes up and the other one down.
- **Both neighbours use the same rule**, so each gives way half, and it doesn't matter which one moves first.
- **Round the ring:** distances go the short way, so it also works where the circle closes.
- **What it costs:** every Chaser looks at every enemy (100 Chasers among 150 enemies = 15,000 looks per frame). Most end after one height
  comparison, before any angle maths. Measured in the editor in that worst case: 0.45 ms per frame for all Chasers, was 0.11 ms. A frame may take 8.3 ms.
  A build should be faster, but that is not measured. *If it ever gets too much:* sort the enemies into slices of the ring and only look at the nearest ones.

## Progress

- 2026-12-25: seen in play by the owner, reproduced and measured, built, measured again. EditMode 386 of 388 (the two known failures), PlayMode 93 of 93.

## Shots

| # | Shot | File | Done |
|---|---|---|---|
| 01 | The owner's screenshot | `media/01-noticed-in-play.png` | Done |
| 02, 03 | Nine Chasers after the ship, before and after, same ship movement (by script) | `media/02-before.mp4`, `media/03-after.mp4` | Done |
| 04 | The same two moments, before (left) and after (right) | `media/04-before-and-after.png` | Done |
| 05 | **Owner:** a 3 x 3 grid chasing you in play, 15 s: turn back a few times, so that they have to swing round | `media/05-in-play.mp4` | To do |
