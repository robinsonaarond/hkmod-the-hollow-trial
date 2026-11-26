# Character level balance — 0.16.0

Level 1 starts at 0 XP. Each level advance costs `10 * currentLevel` XP.
Cumulative XP to reach level L is `5 * L * (L - 1)`. These formulas apply to
every level; there is no per-level or per-wave threshold table in the rules.

The revised roster awards **9,990 XP** from **295 roster kills**, ending at
**level 45** with **44 card choices** when no bonuses are used. Existing enemy
XP values and the level formula are unchanged. New enemies receive provisional
XP values in `EnemyExperience`; the full table is in the README. Balancing those
values against the new combat difficulty remains a playtest task. The old claim
that 43/47 waves grant exactly one level no longer applies.

| Cleared wave | Level | Total XP | Cost from current level to next |
| ---: | ---: | ---: | ---: |
| 1 | 3 | 35 | 30 |
| 5 | 8 | 345 | 80 |
| 10 | 13 | 805 | 130 |
| 15 | 17 | 1510 | 170 |
| 20 | 21 | 2155 | 210 |
| 25 | 26 | 3320 | 260 |
| 30 | 28 | 4050 | 280 |
| 35 | 31 | 4925 | 310 |
| 40 | 37 | 6815 | 370 |
| 45 | 42 | 8990 | 420 |
| 47 | 45 | 9990 | 450 |

The cost column is the entire level's cost, before subtracting XP already earned
within the current level. HUD XP remains the cumulative total.

Implementation: CharacterLevels derives level from integer XP and verifies
boundary comparisons against integer thresholds. Tests exercise thresholds for
levels 2–20,000, maximum integer XP, the full campaign, retry reset, stale kills
and bell calls. Levels add no automatic stat bonuses. Each gained level now awards one card
choice immediately; level 2 retains the Focus/dash/fireball starter offer. A
kill crossing several thresholds queues every earned choice, including on the
final boss. Victory follows resolution of those final choices.

Bell calls add 40 percentage points of temporary XP. Skips add 10 percentage
points of run-long XP. These bonuses add together and apply to base enemy XP
when the kill callback is accepted, including already-spawned enemies. A wave's
last kill receives its bonus before temporary XP resets; permanent XP remains
until the run ends. Fractional kill awards round down. Baseline checkpoints above apply without either bonus.

HUD: Level x=90, XP x=205, both y=115 in the 960×540 logical canvas. Old XP was
x=90, y=89. Bonus labels sit at y=140. Live visual acceptance remains pending.
