using System;
using System.Collections.Generic;
using Gauntlet.Core;
using UnityEngine;

namespace Gauntlet.Mod
{
    internal static class EnemyCatalog
    {
        // Paths verified against the user's 1.5.78.11833 scene assets.
        private static readonly (EnemyKind kind, string scene, string path)[] Entries =
        {
            (EnemyKind.Gruzzer, "Crossroads_04", "_Enemies/Fly Spawn/Fly"),
            (EnemyKind.WanderingHusk, "Crossroads_01", "_Enemies/Zombie Runner"),
            (EnemyKind.LeapingHusk, "Crossroads_19", "_Enemies/Zombie Leaper"),
            (EnemyKind.HuskBully, "Crossroads_04", "UnInfected Parent/Zombie Barger"),
            (EnemyKind.HuskWarrior, "Crossroads_15", "_Enemies/Zombie Shield"),
            (EnemyKind.AspidMother, "Crossroads_22", "Battle Scene/Wave 4/Hatcher Summon (3)/Hatcher NP"),
            (EnemyKind.HuskGuard, "Crossroads_21", "non_infected_event/Zombie Guard"),
            (EnemyKind.Baldur, "Crossroads_ShamanTemple", "_Enemies/Roller"),
            (EnemyKind.LesserMawlek, "Abyss_17", "Lesser Mawlek"),
            (EnemyKind.Mosscreep, "Fungus1_01", "Moss Walker"),
            (EnemyKind.Mosskin, "Fungus1_01", "Mossman_Runner"),
            (EnemyKind.MossKnight, "Fungus1_21", "Moss Knight"),
            (EnemyKind.Squit, "Fungus1_02", "Mosquito"),
            (EnemyKind.VolatileMosskin, "Fungus1_01", "Mossman_Shaker"),
            (EnemyKind.Obble, "Fungus1_19", "_Enemies/Fat Fly"),
            (EnemyKind.MossyVagabond, "Fungus3_39", "Moss Knight Fat"),
            (EnemyKind.HornetProtector, "GG_Hornet_1", "Boss Holder/Hornet Boss 1"),
            (EnemyKind.Loodle, "Fungus1_23", "Grass Hopper"),
            (EnemyKind.SpinyHusk, "Fungus3_22", "Garden Zombie (2)"),
            (EnemyKind.Crawlid, "Tutorial_01", "_Enemies/Crawler 1"),
            (EnemyKind.Vengefly, "Tutorial_01", "_Enemies/Buzzer"),
            (EnemyKind.Hornhead, "Crossroads_04", "_Enemies/Zombie Hornhead"),
            (EnemyKind.Aspid, "Crossroads_03", "Spitter"),
            (EnemyKind.PrimalAspid, "Deepnest_East_06", "Super Spitter"),
            (EnemyKind.Hopper, "Deepnest_East_06", "Hopper"),
            (EnemyKind.GreatHopper, "Deepnest_East_14b", "Giant Hopper"),
            (EnemyKind.GruzMother, "GG_Gruz_Mother", "_Enemies/Giant Fly"),
            (EnemyKind.MantisWarrior, "Fungus2_14", "Mantis (1)"),
            (EnemyKind.WingedSentry, "Ruins1_05", "Ruins Flying Sentry"),
            (EnemyKind.HeavySentry, "Ruins1_05", "Battle Scene v2/Wave 1/Ruins Sentry FatB"),
            (EnemyKind.BrokenVessel, "GG_Broken_Vessel", "Infected Knight"),
            (EnemyKind.MossCharger, "Fungus1_21", "Moss Charger"),
            (EnemyKind.MassiveMossCharger, "GG_Mega_Moss_Charger", "Mega Moss Charger"),
            (EnemyKind.BroodingMawlek, "GG_Brooding_Mawlek", "Battle Scene/Mawlek Body"),
            (EnemyKind.SoulTwister, "Ruins1_23", "Mage"),
            (EnemyKind.VoltTwister, "Room_Colosseum_Gold", "Colosseum Manager/Waves/Wave 47/Electric Mage New"),
            (EnemyKind.Mistake, "Ruins1_23", "Mage Blob 1"),
            (EnemyKind.Folly, "Ruins1_32", "Mage Balloon"),
            (EnemyKind.GodTamerBeast, "GG_God_Tamer", "Entry Object/Lobster")
        };
        internal static List<(string, string)> Preloads()
        {
            var result = new List<(string, string)>();
            foreach (var entry in Entries) result.Add((entry.scene, entry.path));
            result.AddRange(ArenaLayouts.Preloads());
            return result;
        }
        internal static Dictionary<EnemyKind, GameObject> Resolve(Dictionary<string, Dictionary<string, GameObject>> preloads)
        {
            var result = new Dictionary<EnemyKind, GameObject>();
            foreach (var entry in Entries)
            {
                if (!preloads.TryGetValue(entry.scene, out var scene) ||
                    !scene.TryGetValue(entry.path, out var prefab) || prefab == null) return null;
                if (entry.kind == EnemyKind.GruzMother) NativeBoss.Validate(prefab);
                if (entry.kind == EnemyKind.BrokenVessel) BrokenVessel.Validate(prefab);
                if (entry.kind == EnemyKind.HornetProtector) HornetProtector.Validate(prefab);
                if (entry.kind == EnemyKind.AspidMother) AspidBrood.Validate(prefab);
                result.Add(entry.kind, prefab);
            }
            return result;
        }
        internal static bool IsFlying(EnemyKind kind) => kind == EnemyKind.GruzMother
            || kind == EnemyKind.Vengefly || kind == EnemyKind.Aspid || kind == EnemyKind.PrimalAspid
            || kind == EnemyKind.WingedSentry || kind == EnemyKind.Gruzzer || kind == EnemyKind.AspidMother
            || kind == EnemyKind.Squit || kind == EnemyKind.Obble || kind == EnemyKind.Folly
            || kind == EnemyKind.SoulTwister || kind == EnemyKind.VoltTwister;

        internal static string Name(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.MantisWarrior: return "Mantis Warrior";
                case EnemyKind.WingedSentry: return "Winged Sentry";
                case EnemyKind.HeavySentry: return "Heavy Sentry";
                case EnemyKind.BrokenVessel: return "Broken Vessel";
                case EnemyKind.GruzMother: return "Gruz Mother";
                case EnemyKind.Crawlid: return "Crawlid";
                case EnemyKind.Vengefly: return "Vengefly";
                case EnemyKind.Hopper: return "Hopper";
                case EnemyKind.GreatHopper: return "Great Hopper";
                case EnemyKind.Aspid: return "Aspid Hunter";
                case EnemyKind.PrimalAspid: return "Primal Aspid";
                case EnemyKind.Gruzzer: return "Gruzzer";
                case EnemyKind.WanderingHusk: return "Wandering Husk";
                case EnemyKind.LeapingHusk: return "Leaping Husk";
                case EnemyKind.HuskBully: return "Husk Bully";
                case EnemyKind.HuskWarrior: return "Husk Warrior";
                case EnemyKind.AspidMother: return "Aspid Mother";
                case EnemyKind.HuskGuard: return "Husk Guard";
                case EnemyKind.Baldur: return "Baldur";
                case EnemyKind.LesserMawlek: return "Lesser Mawlek";
                case EnemyKind.Mosscreep: return "Mosscreep";
                case EnemyKind.Mosskin: return "Mosskin";
                case EnemyKind.MossKnight: return "Moss Knight";
                case EnemyKind.Squit: return "Squit";
                case EnemyKind.VolatileMosskin: return "Volatile Mosskin";
                case EnemyKind.Obble: return "Obble";
                case EnemyKind.MossyVagabond: return "Mossy Vagabond";
                case EnemyKind.HornetProtector: return "Hornet Protector";
                case EnemyKind.Loodle: return "Loodle";
                case EnemyKind.SpinyHusk: return "Spiny Husk";
                case EnemyKind.Hornhead: return "Husk Hornhead";
                case EnemyKind.MossCharger: return "Moss Charger";
                case EnemyKind.MassiveMossCharger: return "Massive Moss Charger";
                case EnemyKind.BroodingMawlek: return "Brooding Mawlek";
                case EnemyKind.SoulTwister: return "Soul Twister";
                case EnemyKind.VoltTwister: return "Volt Twister";
                case EnemyKind.Mistake: return "Mistake";
                case EnemyKind.Folly: return "Folly";
                case EnemyKind.GodTamerBeast: return "God Tamer’s Beast";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
