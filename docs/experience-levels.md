# Character level balance

Level 1 starts at 0 XP. Each level advance costs
`10 * currentLevel + 5 * max(0, currentLevel - 11)^2` XP. The threshold
for a level is the sum of the preceding advances.

The roster awards **9,990 XP** from **295 roster kills**, ending at
**level 27** with **26 card choices** without XP bonuses. The finale awards one
choice every three waves from wave 38 through wave 47. With every offer
skipped and zero bells or shop purchases, the run ends at **level 32**
with **21,814 XP**.

| Cleared wave | Level | Total XP | Cost from current level to next |
| ---: | ---: | ---: | ---: |
| 1 | 3 | 35 | 30 |
| 5 | 8 | 345 | 80 |
| 10 | 13 | 805 | 150 |
| 15 | 16 | 1510 | 285 |
| 20 | 18 | 2155 | 425 |
| 25 | 20 | 3320 | 605 |
| 30 | 21 | 4050 | 710 |
| 35 | 22 | 4925 | 825 |
| 38 | 24 | 6015 | 1085 |
| 41 | 25 | 7235 | 1230 |
| 44 | 26 | 8525 | 1385 |
| 47 | 27 | 9990 | 1550 |

The cost column is the entire level's cost, before subtracting XP already earned
within the current level. HUD XP remains the cumulative total.

`CharacterLevels` finds the highest level whose integer threshold is at or
below the current XP. Tests cover all thresholds reachable with integer XP
and the full campaign. Level 2 offers Focus, dash, or fireball. A kill crossing
several thresholds queues every earned choice. Victory follows after the
final choices are resolved.

Bell calls add 40 percentage points of temporary XP. Skips add 5 percentage
points of run-long XP. Sly’s paid XP choice adds 10 percentage points.
These bonuses add together and apply to base enemy XP
when the kill callback is accepted, including already-spawned enemies. A wave's
last kill receives its bonus before temporary XP resets; permanent XP remains
until the run ends. Fractional kill awards round down. Baseline checkpoints above apply without either bonus.

HUD: Level x=90, XP x=205, both y=115 in the 960×540 logical canvas. Old XP was
x=90, y=89. Bonus labels sit at y=140. Live visual acceptance remains pending.
