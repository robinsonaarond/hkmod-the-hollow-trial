# Wave roster

The 47-wave trial contains 314 roster enemies. Each row lists groups in their
arrival order. The finale contains two Broken Vessels.

Names are normalized to the game's journal: “Vengfly” → Vengefly, “Horned Husk”
→ Husk Hornhead, “Squint” → Squit, and “Protector Hornet” → Hornet Protector
(the first Hornet encounter, not Hornet Sentinel).

| Wave | Title | Enemies |
| ---: | --- | --- |
| 1 | Dust and Wings | 3× Crawlid, 2× Vengefly |
| 2 | Crossroads Swarm | 2× Crawlid, 2× Vengefly, 2× Gruzzer |
| 3 | The Hollow Procession | 1× Wandering Husk, 1× Leaping Husk, 1× Husk Hornhead, 1× Husk Bully |
| 4 | Venom in the Air | 2× Aspid Hunter, 2× Vengefly, 2× Gruzzer |
| 5 | The Restless Dead | 2× Wandering Husk, 2× Leaping Husk, 2× Husk Hornhead, 2× Husk Bully |
| 6 | Shields and Wings | 2× Husk Warrior, 3× Vengefly |
| 7 | The Broken Patrol | 1× Leaping Husk, 1× Husk Hornhead, 1× Husk Bully, 1× Husk Warrior, 2× Aspid Hunter |
| 8 | The Brood Awakens | 2× Aspid Mother, 2× Aspid Hunter |
| 9 | Venomguard | 2× Husk Warrior, 2× Aspid Hunter |
| 10 | The Watchman's Escort | 1× Husk Guard, 2× Aspid Hunter |
| 11 | Twin Watchmen | 2× Husk Guard |
| 12 | The Shielded Swarm | 4× Husk Warrior, 4× Vengefly, 2× Aspid Hunter |
| 13 | Mothers of Venom | 3× Aspid Mother, 4× Aspid Hunter |
| 14 | Wings and Shells | 9× Vengefly, 3× Baldur |
| 15 | The Forgotten Garrison | 2× Husk Guard, 1× Wandering Husk, 1× Leaping Husk, 1× Husk Hornhead, 1× Husk Bully |
| 16 | Claws Beneath the Brood | 2× Lesser Mawlek, 1× Aspid Mother |
| 17 | Restless Ground | 4× Hopper, 2× Aspid Hunter |
| 18 | Fangs and Fury | 2× Lesser Mawlek, 3× Hopper |
| 19 | Primal Vanguard | 2× Husk Warrior, 2× Primal Aspid |
| 20 | The Watchman's Beasts | 1× Husk Guard, 2× Lesser Mawlek |
| 21 | Ancient Venom | 2× Lesser Mawlek, 2× Primal Aspid |
| 22 | The Gnashing Host | 2× Husk Warrior, 4× Hopper, 2× Primal Aspid, 1× Lesser Mawlek |
| 23 | The Leaping Colossus | 6× Hopper, 1× Primal Aspid, 1× Great Hopper |
| 24 | A Sky of Teeth | 12× Gruzzer, 3× Aspid Mother |
| 25 | The Mothers' Court | 3× Gruz Mother |
| 26 | Into the Overgrowth | 2× Mosscreep, 3× Mosskin |
| 27 | The Verdant Watch | 2× Moss Knight, 3× Squit |
| 28 | Seeds of Ruin | 3× Volatile Mosskin, 2× Obble, 1× Moss Knight, 2× Moss Charger |
| 29 | Pilgrims of the Green | 2× Mossy Vagabond, 1× Moss Knight, 1× Massive Moss Charger |
| 30 | Needle in the Thicket | 1× Hornet Protector, 2× Volatile Mosskin |
| 31 | Wildwood Skirmish | 2× Loodle, 4× Squit |
| 32 | The Bramble March | 2× Spiny Husk, 5× Mosskin, 1× Brooding Mawlek |
| 33 | Thornbound Knights | 2× Moss Knight, 3× Spiny Husk, 2× Soul Twister |
| 34 | The Seething Grove | 3× Loodle, 2× Spiny Husk, 2× Volatile Mosskin, 2× Volt Twister |
| 35 | The Protector's Guard | 1× Hornet Protector, 2× Moss Knight |
| 36 | No Safe Quarter | 2 groups of Mantis Warrior, Winged Sentry, Heavy Sentry and Primal Aspid, then 5× Mistake, 5× Folly |
| 40 | The Crushing Gate | Great Hopper, Heavy Sentry, Great Hopper, Winged Sentry, Primal Aspid, Heavy Sentry, Mantis Warrior, Great Hopper, God Tamer’s Beast |

## Native behavior and arena integration

All roster entries use native health (`Health = 0` means no override).
Flying arrivals spawn above the floor; all bodies are fitted within the arena.
The three Gruz Mothers move to wave 25. Waves 25, 30 and 35 use an open floor;
wave 26 now uses the ordinary rotating platform layout.

Aspid Mothers use the game's `Hatcher NP` animation and timing. Each spawns
native Hatcher Babies directly, with the original live hatchling cap. A
hatchling gives no XP or Geo and does not count toward wave completion. Surviving
hatchlings disappear when their mother dies or the trial ends.

Hornet retains her native attacks, stun and flourish. Her movement and dive
bounds are adapted to the trial walls, floor and ceiling. Her initialization
bypasses save-dependent refight gating and the original elevated entrance.
Her copied death animation cannot broadcast `HORNET KILLED`, end the Godhome
fight, find/destroy another Hornet's needle, or change room music. After a brief
wounded pose, Hornet uses her native jump and harpoon animations to exit past
the nearer arena wall. The departure removes her defeated body.

Moss Knights ignore their lakeside/dormant setup. Mossy Vagabonds have their
separate Check/Destroy room-deletion FSM stripped of actions and transitions
before activation; their
Attack FSM remains enabled. Checking only the action's save-variable Value was
not reliable before PlayMaker bound its named variable and led to the wave-29
abort in 0.15.1.

A missing roster object now gets a half-second grace period, then a replacement
in the same slot with its last observed HP. Disappearance grants no kill/XP.
Two replacements are allowed per slot; another failure returns to the hall
instead of leaving the player in an aborted arena. Native boss HP scaling is
capped back to retained health after Start when recovering a damaged boss. Persistent room-state components are
removed from spawned copies. Existing enemy HP, attack range and damage remain
native; the trial extends awareness rather than attack range.

## Verified preload paths

These paths were read from the installed 1.5.78.11833 scene assets. Moss Charger
uses animated collision geometry when it emerges. Journal names were checked
against the installed English localization resource.

| Enemy | Scene | Object path |
| --- | --- | --- |
| Gruzzer | `Crossroads_04` | `_Enemies/Fly Spawn/Fly` |
| Wandering Husk | `Crossroads_01` | `_Enemies/Zombie Runner` |
| Leaping Husk | `Crossroads_19` | `_Enemies/Zombie Leaper` |
| Husk Bully | `Crossroads_04` | `UnInfected Parent/Zombie Barger` |
| Husk Warrior | `Crossroads_15` | `_Enemies/Zombie Shield` |
| Aspid Mother | `Crossroads_22` | `Battle Scene/Wave 4/Hatcher Summon (3)/Hatcher NP` |
| Husk Guard | `Crossroads_21` | `non_infected_event/Zombie Guard` |
| Baldur | `Crossroads_ShamanTemple` | `_Enemies/Roller` |
| Lesser Mawlek | `Abyss_17` | `Lesser Mawlek` |
| Mosscreep | `Fungus1_01` | `Moss Walker` |
| Mosskin | `Fungus1_01` | `Mossman_Runner` |
| Moss Knight | `Fungus1_21` | `Moss Knight` |
| Squit | `Fungus1_02` | `Mosquito` |
| Volatile Mosskin | `Fungus1_01` | `Mossman_Shaker` |
| Obble | `Fungus1_19` | `_Enemies/Fat Fly` |
| Mossy Vagabond | `Fungus3_39` | `Moss Knight Fat` |
| Hornet Protector | `GG_Hornet_1` | `Boss Holder/Hornet Boss 1` |
| Loodle | `Fungus1_23` | `Grass Hopper` |
| Spiny Husk | `Fungus3_22` | `Garden Zombie (2)` |
| Moss Charger | `Fungus1_21` | `Moss Charger` |
| Massive Moss Charger | `GG_Mega_Moss_Charger` | `Mega Moss Charger` |
| Brooding Mawlek | `GG_Brooding_Mawlek` | `Battle Scene/Mawlek Body` |
| Soul Twister | `Ruins1_23` | `Mage` |
| Volt Twister | `Room_Colosseum_Gold` | `Colosseum Manager/Waves/Wave 47/Electric Mage New` |
| Mistake | `Ruins1_23` | `Mage Blob 1` |
| Folly | `Ruins1_32` | `Mage Balloon` |
| God Tamer’s Beast | `GG_God_Tamer` | `Entry Object/Lobster` |

## Validation limits

Automated checks lock the exact 47-wave roster, native-health policy, distinct
titles, XP coverage, full-run progression, hornet arena/death adaptation and
mother/offspring cleanup. The macOS build uses matching legacy game/API references.
This does not establish live combat behavior: the expanded preload set, hatchling
pooling, new enemy attacks and the two Hornet encounters still need playtesting.
See [the current checklist](playtest.md) and [XP checkpoints](experience-levels.md).
