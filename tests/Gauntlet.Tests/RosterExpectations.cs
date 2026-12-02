using System;
using System.Linq;
using Gauntlet.Core;

internal static class RosterExpectations
{
    // Acceptance roster: the requested first 35 waves, followed by the unchanged finale chapter.
    internal static readonly string[] Groups =
    {
        "Crawlid:3,Vengefly:2", // 1
        "Crawlid:2,Vengefly:2,Gruzzer:2", // 2
        "WanderingHusk:1,LeapingHusk:1,Hornhead:1,HuskBully:1", // 3
        "Aspid:2,Vengefly:2,Gruzzer:2", // 4
        "WanderingHusk:2,LeapingHusk:2,Hornhead:2,HuskBully:2", // 5
        "HuskWarrior:2,Vengefly:3", // 6
        "LeapingHusk:1,Hornhead:1,HuskBully:1,HuskWarrior:1,Aspid:2", // 7
        "AspidMother:2,Aspid:2", // 8
        "HuskWarrior:2,Aspid:2", // 9
        "HuskGuard:1,Aspid:2", // 10
        "HuskGuard:2", // 11
        "HuskWarrior:4,Vengefly:4,Aspid:2", // 12
        "AspidMother:3,Aspid:4", // 13
        "Vengefly:9,Baldur:3", // 14
        "HuskGuard:2,WanderingHusk:1,LeapingHusk:1,Hornhead:1,HuskBully:1", // 15
        "LesserMawlek:2,AspidMother:1", // 16
        "Hopper:4,Aspid:2", // 17
        "LesserMawlek:2,Hopper:3", // 18
        "HuskWarrior:2,PrimalAspid:2", // 19
        "HuskGuard:1,LesserMawlek:2", // 20
        "LesserMawlek:2,PrimalAspid:2", // 21
        "HuskWarrior:2,Hopper:4,PrimalAspid:2,LesserMawlek:1", // 22
        "Hopper:6,PrimalAspid:1,GreatHopper:1", // 23
        "Gruzzer:12,AspidMother:3", // 24
        "GruzMother:3", // 25
        "Mosscreep:2,Mosskin:3", // 26
        "MossKnight:2,Squit:3", // 27
        "VolatileMosskin:3,Obble:2,MossKnight:1,MossCharger:2", // 28
        "MossyVagabond:2,MossKnight:1,MassiveMossCharger:1", // 29
        "HornetProtector:1,VolatileMosskin:2", // 30
        "Loodle:2,Squit:4", // 31
        "SpinyHusk:2,Mosskin:5,BroodingMawlek:1", // 32
        "MossKnight:2,SpinyHusk:3,SoulTwister:2", // 33
        "Loodle:3,SpinyHusk:2,VolatileMosskin:2,VoltTwister:2", // 34
        "HornetProtector:1,MossKnight:2", // 35
        "MantisWarrior:1,WingedSentry:1,HeavySentry:1,PrimalAspid:1,MantisWarrior:1,WingedSentry:1,HeavySentry:1,PrimalAspid:1,Mistake:5,Folly:5", // 36
        "WingedSentry:1,PrimalAspid:1,WingedSentry:1,MantisWarrior:1,HeavySentry:1,WingedSentry:1,PrimalAspid:1,MantisWarrior:1", // 37
        "HeavySentry:1,MantisWarrior:1,HeavySentry:1,WingedSentry:1,PrimalAspid:1,HeavySentry:1,MantisWarrior:1,WingedSentry:1", // 38
        "GreatHopper:1,WingedSentry:1,PrimalAspid:1,HeavySentry:1,MantisWarrior:1,WingedSentry:1,PrimalAspid:1,HeavySentry:1", // 39
        "GreatHopper:1,HeavySentry:1,GreatHopper:1,WingedSentry:1,PrimalAspid:1,HeavySentry:1,MantisWarrior:1,GreatHopper:1,GodTamerBeast:1", // 40
        "HeavySentry:1,MantisWarrior:1,WingedSentry:1,PrimalAspid:1,HeavySentry:1,MantisWarrior:1,WingedSentry:1,PrimalAspid:1,HeavySentry:1", // 41
        "WingedSentry:1,PrimalAspid:1,MantisWarrior:1,WingedSentry:1,HeavySentry:1,PrimalAspid:1,WingedSentry:1,MantisWarrior:1,HeavySentry:1", // 42
        "HeavySentry:1,GreatHopper:1,WingedSentry:1,MantisWarrior:1,PrimalAspid:1,HeavySentry:1,WingedSentry:1,GreatHopper:1,MantisWarrior:1", // 43
        "WingedSentry:1,HeavySentry:1,PrimalAspid:1,GreatHopper:1,MantisWarrior:1,WingedSentry:1,HeavySentry:1,PrimalAspid:1,GreatHopper:1", // 44
        "GreatHopper:1,HeavySentry:1,WingedSentry:1,PrimalAspid:1,GreatHopper:1,HeavySentry:1,MantisWarrior:1,WingedSentry:1,GreatHopper:1", // 45
        "HeavySentry:1,WingedSentry:1,GreatHopper:1,PrimalAspid:1,MantisWarrior:1,HeavySentry:1,WingedSentry:1,GreatHopper:1,PrimalAspid:1,HeavySentry:1", // 46
        "BrokenVessel:1,BrokenVessel:1", // 47
    };
    internal static void Verify(Action<bool, string> check)
    {
        var waves = TrialWaves.Create();
        check(waves.Count == 47, "The campaign must still contain 47 waves");
        check(waves.Select(w => w.Title).Distinct().Count() == 47, "Wave titles must be distinct");
        for (int i = 0; i < Groups.Length; i++)
        {
            var expected = Groups[i].Split(',').SelectMany(group => {
                var pair = group.Split(':');
                return Enumerable.Repeat(Enum.Parse<EnemyKind>(pair[0]), int.Parse(pair[1]));
            });
            check(waves[i].Number == i + 1 && waves[i].Enemies.Select(e => e.Kind).SequenceEqual(expected),
                "Wave " + (i + 1) + " differs from the approved roster/arrival order");
            check(waves[i].Enemies.All(e => e.Health == 0), "Roster overrides native enemy HP");
            check(!string.IsNullOrWhiteSpace(waves[i].Title), "Wave title is missing");
        }
        foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            check(EnemyExperience.For(kind) > 0, "Enemy has no XP: " + kind);
    }
}
