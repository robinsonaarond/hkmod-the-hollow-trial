using System.Collections.Generic;
using System.Linq;

namespace Gauntlet.Core
{
    public static class TrialWaves
    {
        private static EncounterEnemy M() => new EncounterEnemy(EnemyKind.MantisWarrior);
        private static EncounterEnemy R() => new EncounterEnemy(EnemyKind.WingedSentry);
        private static EncounterEnemy S() => new EncounterEnemy(EnemyKind.HeavySentry);
        private static EncounterEnemy V() => new EncounterEnemy(EnemyKind.PrimalAspid);
        private static EncounterEnemy G() => new EncounterEnemy(EnemyKind.GreatHopper);

        // Counts are literal: no reinforcement multiplier or automatic substitutions.
        private static Wave Formation(int number, string title, params (EnemyKind kind, int count)[] groups)
            => new Wave(number, title, groups.SelectMany(group =>
                Enumerable.Range(0, group.count).Select(_ => new EncounterEnemy(group.kind))).ToArray());

        public static IReadOnlyList<Wave> Create() => new[]
        {
            Formation(1, "Dust and Wings", (EnemyKind.Crawlid, 3), (EnemyKind.Vengefly, 2)),
            Formation(2, "Crossroads Swarm", (EnemyKind.Crawlid, 2), (EnemyKind.Vengefly, 2), (EnemyKind.Gruzzer, 2)),
            Formation(3, "The Hollow Procession", (EnemyKind.WanderingHusk, 1), (EnemyKind.LeapingHusk, 1), (EnemyKind.Hornhead, 1), (EnemyKind.HuskBully, 1)),
            Formation(4, "Venom in the Air", (EnemyKind.Aspid, 2), (EnemyKind.Vengefly, 2), (EnemyKind.Gruzzer, 2)),
            Formation(5, "The Restless Dead", (EnemyKind.WanderingHusk, 2), (EnemyKind.LeapingHusk, 2), (EnemyKind.Hornhead, 2), (EnemyKind.HuskBully, 2)),
            Formation(6, "Shields and Wings", (EnemyKind.HuskWarrior, 2), (EnemyKind.Vengefly, 3)),
            Formation(7, "The Broken Patrol", (EnemyKind.LeapingHusk, 1), (EnemyKind.Hornhead, 1), (EnemyKind.HuskBully, 1), (EnemyKind.HuskWarrior, 1), (EnemyKind.Aspid, 2)),
            Formation(8, "The Brood Awakens", (EnemyKind.AspidMother, 2), (EnemyKind.Aspid, 2)),
            Formation(9, "Venomguard", (EnemyKind.HuskWarrior, 2), (EnemyKind.Aspid, 2)),
            Formation(10, "The Watchman's Escort", (EnemyKind.HuskGuard, 1), (EnemyKind.Aspid, 2)),
            Formation(11, "Twin Watchmen", (EnemyKind.HuskGuard, 2)),
            Formation(12, "The Shielded Swarm", (EnemyKind.HuskWarrior, 4), (EnemyKind.Vengefly, 4), (EnemyKind.Aspid, 2)),
            Formation(13, "Mothers of Venom", (EnemyKind.AspidMother, 3), (EnemyKind.Aspid, 4)),
            Formation(14, "Wings and Shells", (EnemyKind.Vengefly, 9), (EnemyKind.Baldur, 3)),
            Formation(15, "The Forgotten Garrison", (EnemyKind.HuskGuard, 2), (EnemyKind.WanderingHusk, 1), (EnemyKind.LeapingHusk, 1), (EnemyKind.Hornhead, 1), (EnemyKind.HuskBully, 1)),
            Formation(16, "Claws Beneath the Brood", (EnemyKind.LesserMawlek, 2), (EnemyKind.AspidMother, 1)),
            Formation(17, "Restless Ground", (EnemyKind.Hopper, 4), (EnemyKind.Aspid, 2)),
            Formation(18, "Fangs and Fury", (EnemyKind.LesserMawlek, 2), (EnemyKind.Hopper, 3)),
            Formation(19, "Primal Vanguard", (EnemyKind.HuskWarrior, 2), (EnemyKind.PrimalAspid, 2)),
            Formation(20, "The Watchman's Beasts", (EnemyKind.HuskGuard, 1), (EnemyKind.LesserMawlek, 2)),
            Formation(21, "Ancient Venom", (EnemyKind.LesserMawlek, 2), (EnemyKind.PrimalAspid, 2)),
            Formation(22, "The Gnashing Host", (EnemyKind.HuskWarrior, 2), (EnemyKind.Hopper, 4), (EnemyKind.PrimalAspid, 2), (EnemyKind.LesserMawlek, 1)),
            Formation(23, "The Leaping Colossus", (EnemyKind.Hopper, 6), (EnemyKind.PrimalAspid, 1), (EnemyKind.GreatHopper, 1)),
            Formation(24, "A Sky of Teeth", (EnemyKind.Gruzzer, 12), (EnemyKind.AspidMother, 3)),
            Formation(25, "The Mothers' Court", (EnemyKind.GruzMother, 3)),
            Formation(26, "Into the Overgrowth", (EnemyKind.Mosscreep, 2), (EnemyKind.Mosskin, 3)),
            Formation(27, "The Verdant Watch", (EnemyKind.MossKnight, 2), (EnemyKind.Squit, 3)),
            Formation(28, "Seeds of Ruin", (EnemyKind.VolatileMosskin, 3), (EnemyKind.Obble, 2), (EnemyKind.MossKnight, 1), (EnemyKind.MossCharger, 2)),
            Formation(29, "Pilgrims of the Green", (EnemyKind.MossyVagabond, 2), (EnemyKind.MossKnight, 1), (EnemyKind.MassiveMossCharger, 1)),
            Formation(30, "Needle in the Thicket", (EnemyKind.HornetProtector, 1), (EnemyKind.VolatileMosskin, 2)),
            Formation(31, "Wildwood Skirmish", (EnemyKind.Loodle, 2), (EnemyKind.Squit, 4)),
            Formation(32, "The Bramble March", (EnemyKind.SpinyHusk, 2), (EnemyKind.Mosskin, 5), (EnemyKind.BroodingMawlek, 1)),
            Formation(33, "Thornbound Knights", (EnemyKind.MossKnight, 2), (EnemyKind.SpinyHusk, 3), (EnemyKind.SoulTwister, 2)),
            Formation(34, "The Seething Grove", (EnemyKind.Loodle, 3), (EnemyKind.SpinyHusk, 2), (EnemyKind.VolatileMosskin, 2), (EnemyKind.VoltTwister, 2)),
            Formation(35, "The Protector's Guard", (EnemyKind.HornetProtector, 1), (EnemyKind.MossKnight, 2)),
            Formation(36, "No Safe Quarter", (EnemyKind.MantisWarrior, 1), (EnemyKind.WingedSentry, 1), (EnemyKind.HeavySentry, 1), (EnemyKind.PrimalAspid, 1),
                (EnemyKind.MantisWarrior, 1), (EnemyKind.WingedSentry, 1), (EnemyKind.HeavySentry, 1), (EnemyKind.PrimalAspid, 1), (EnemyKind.Mistake, 5), (EnemyKind.Folly, 5)),
            new Wave(37, "The Cutting Wind", R(), V(), R(), M(), S(), R(), V(), M()),
            new Wave(38, "Steel Procession", S(), M(), S(), R(), V(), S(), M(), R()),
            new Wave(39, "The Thorn Crown", G(), R(), V(), S(), M(), R(), V(), S()),
            new Wave(40, "The Crushing Gate", G(), S(), G(), R(), V(), S(), M(), G(), new EncounterEnemy(EnemyKind.GodTamerBeast)),
            new Wave(41, "The Last Legion", S(), M(), R(), V(), S(), M(), R(), V(), S()),
            new Wave(42, "Storm of Blades", R(), V(), M(), R(), S(), V(), R(), M(), S()),
            new Wave(43, "The Closing Vice", S(), G(), R(), M(), V(), S(), R(), G(), M()),
            new Wave(44, "A Field of Thorns", R(), S(), V(), G(), M(), R(), S(), V(), G()),
            new Wave(45, "The Final Gate", G(), S(), R(), V(), G(), S(), M(), R(), G()),
            new Wave(46, "Before the Fallen", S(), R(), G(), V(), M(), S(), R(), G(), V(), S()),
            new Wave(47, "The Broken Court", new EncounterEnemy(EnemyKind.BrokenVessel), new EncounterEnemy(EnemyKind.BrokenVessel))
        };
    }
}
