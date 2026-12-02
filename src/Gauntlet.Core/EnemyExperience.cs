using System;

namespace Gauntlet.Core
{
    public static class EnemyExperience
    {
        public static int For(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Crawlid: return 5;
                case EnemyKind.Vengefly: return 10;
                case EnemyKind.Hornhead: return 15;
                case EnemyKind.Aspid: return 20;
                case EnemyKind.Hopper: return 25;
                case EnemyKind.PrimalAspid: return 35;
                case EnemyKind.MantisWarrior: return 40;
                case EnemyKind.WingedSentry: return 45;
                case EnemyKind.HeavySentry: return 60;
                case EnemyKind.GreatHopper: return 60;
                case EnemyKind.GruzMother: return 100;
                case EnemyKind.BrokenVessel: return 250;
                case EnemyKind.Gruzzer: return 10;
                case EnemyKind.WanderingHusk: return 15;
                case EnemyKind.LeapingHusk: return 15;
                case EnemyKind.HuskBully: return 15;
                case EnemyKind.HuskWarrior: return 25;
                case EnemyKind.AspidMother: return 30;
                case EnemyKind.HuskGuard: return 40;
                case EnemyKind.Baldur: return 15;
                case EnemyKind.LesserMawlek: return 40;
                case EnemyKind.Mosscreep: return 10;
                case EnemyKind.Mosskin: return 15;
                case EnemyKind.MossKnight: return 50;
                case EnemyKind.Squit: return 15;
                case EnemyKind.VolatileMosskin: return 20;
                case EnemyKind.Obble: return 20;
                case EnemyKind.MossyVagabond: return 40;
                case EnemyKind.HornetProtector: return 200;
                case EnemyKind.Loodle: return 25;
                case EnemyKind.SpinyHusk: return 25;
                case EnemyKind.MossCharger: return 35;
                case EnemyKind.MassiveMossCharger: return 100;
                case EnemyKind.BroodingMawlek: return 175;
                case EnemyKind.SoulTwister: return 45;
                case EnemyKind.VoltTwister: return 45;
                case EnemyKind.Mistake: return 15;
                case EnemyKind.Folly: return 20;
                case EnemyKind.GodTamerBeast: return 225;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
