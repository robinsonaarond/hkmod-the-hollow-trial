using System;
using System.Linq;
using System.Collections.Generic;
using Gauntlet.Core;

static class Program
{
    private static int checks;
    private static void Check(bool condition, string message)
    { checks++; if (!condition) throw new Exception(message); }
    private static void Throws(Action action)
    {
        try { action(); } catch (InvalidOperationException) { checks++; return; }
        throw new Exception("Expected an invalid operation to be rejected.");
    }
    private sealed class KillCursor { public long Token = -1; public int Index; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Run, KillCursor> cursors = new System.Runtime.CompilerServices.ConditionalWeakTable<Run, KillCursor>();
    private static void Clear(Run run)
    {
        var cursor = cursors.GetOrCreateValue(run);
        while (run.IsActive && run.Phase == RunPhase.Combat)
        {
            if (cursor.Token != run.WaveToken) { cursor.Token = run.WaveToken; cursor.Index = 0; }
            if (!run.EnemyKilled(cursor.Token, cursor.Index++)) throw new Exception("Owned kill rejected by test harness");
        }
    }
    private static void VerifyLevels()
    {
        Check(CharacterLevels.ForExperience(0) == 1 && CharacterLevels.ForExperience(9) == 1
            && CharacterLevels.ForExperience(10) == 2, "Starting level threshold is incorrect");
        Check(CharacterLevels.CostToNext(11) == 110 && CharacterLevels.CostToNext(12) == 125,
            "Late XP growth changed the opening pace or began at the wrong level");
        int maximum = CharacterLevels.ForExperience(int.MaxValue);
        for (int level = 2; level <= maximum; level++)
        {
            int threshold = checked((int)CharacterLevels.Threshold(level));
            Check(CharacterLevels.ForExperience(threshold - 1) == level - 1
                && CharacterLevels.ForExperience(threshold) == level
                && CharacterLevels.ForExperience(threshold + 1) == level, "Level threshold boundary rounded incorrectly");
            Check(CharacterLevels.Threshold(level + 1) - threshold == CharacterLevels.CostToNext(level), "Level costs do not follow the functional curve");
        }
        Check(CharacterLevels.Threshold(maximum) <= int.MaxValue && CharacterLevels.Threshold(maximum + 1) > int.MaxValue,
            "Maximum integer XP overflowed level calculation");
        var run = new Run(); run.Start(3);
        int expectedXp = 0, choices = 0, kills = 0;
        var finaleLevelUps = new List<int>();
        for (int wave = 1; wave <= run.WaveCount; wave++)
        {
            int startingLevel = run.Level;
            Check(run.CurrentWave.Number == wave, "Automatic progression skipped a wave");
            long token = run.WaveToken; int count = run.CurrentWave.EnemyCount;
            for (int i = 0; i < count; i++)
            {
                Check(run.EnemyKilled(token, i), "Owned campaign kill rejected"); kills++;
                while (run.Phase == RunPhase.ChoosingCard)
                {
                    Check(run.Offer.All(c => c.Id != Upgrade.WallJump), "Starting Mantis Claw was offered as a card");
                    run.Choose(run.Offer[0].Id); choices++;
                }
            }
            expectedXp += TrialWaves.Create()[wave - 1].Enemies.Sum(e => EnemyExperience.For(e.Kind));
            Check(run.Experience == expectedXp && run.Level == CharacterLevels.ForExperience(expectedXp),
                "Campaign XP/level differs from the enemies actually defeated");
            if (wave >= 37 && run.Level > startingLevel) finaleLevelUps.Add(wave);
            if (wave == 5) Check(run.Level == 8, "The first five waves lost their early level-up pace");
        }
        Check(finaleLevelUps.SequenceEqual(new[] { 37, 39, 42, 45 }), "Unboosted late levels should stay about three waves apart");
        Check(run.Level == 27 && run.Experience == 10915 && kills == 314, "Unexpected wave roster or unboosted XP total");
        Check(choices == 26 && run.Phase == RunPhase.Victory, "Each crossed level must award a choice");
        run.Start(4); Check(run.Level == 1 && run.Experience == 0 && run.Stack(Upgrade.WallJump) == 1, "Retry failed to reset XP or grant Mantis Claw");
    }
    private static void VerifyStacking()
    {
        var run = new Run(new[] {
            new Wave(1, "One", new EncounterEnemy(EnemyKind.Crawlid), new EncounterEnemy(EnemyKind.Vengefly)),
            new Wave(2, "Two", new EncounterEnemy(EnemyKind.GreatHopper), new EncounterEnemy(EnemyKind.Crawlid)),
            new Wave(3, "Final", new EncounterEnemy(EnemyKind.BrokenVessel)) });
        run.Start(1); long first = run.WaveToken;
        Check(run.CallNextWave(), "Bell did not advance during combat"); long second = run.WaveToken;
        Check(run.TemporaryXpBonusPercent == 40 && run.KillExperience(EnemyKind.Crawlid) == 7 && run.EnemiesRemaining == 4,
            "Bell did not add a global bonus or discarded living enemies");
        Check(run.EnemyKilled(first, 0) && run.Experience == 7 && run.Phase == RunPhase.Combat, "Existing mob missed the immediate bell boost");
        Check(!run.EnemyKilled(first, 0) && run.Experience == 7, "Duplicate kill granted boosted XP");
        Check(run.EnemyKilled(second, 0) && run.Experience == 91 && run.Phase == RunPhase.ChoosingCard && run.PendingRewards == 3
            && run.EnemiesRemaining == 2, "Mid-wave multi-level kill did not pause with one reward per level");
        Check(!run.CallNextWave(), "Bell ran while selecting cards");
        run.Skip(); Check(run.PermanentXpBonusPercent == 5 && run.TemporaryXpBonusPercent == 40 && run.PendingRewards == 2,
            "Skip did not add permanent XP or cleared temporary XP prematurely");
        run.Choose(run.Offer[0].Id); run.Choose(run.Offer[0].Id);
        Check(run.Phase == RunPhase.Combat && run.CurrentWave.Number == 2 && run.EnemiesRemaining == 2,
            "Reward consumption advanced an unfinished wave");
        Check(run.EnemyKilled(first, 1) && run.Experience == 105 && run.TemporaryXpBonusPercent == 0 && run.ClearedWaveCount == 1,
            "Clearing kill missed bonus or temporary bonus survived wave clear");
        Check(run.PermanentXpBonusPercent == 5 && run.KillExperience(EnemyKind.Crawlid) == 5, "Wave clear removed permanent XP");
        while (run.Phase == RunPhase.ChoosingCard) run.Choose(run.Offer[0].Id);
        run.EnemyKilled(second, 1);
        Check(run.Experience == 110 && run.CurrentWave.Number == 3 && run.Phase == RunPhase.Combat, "Wave without a level granted a card or failed to advance");
        Check(!run.CallNextWave() && run.TemporaryXpBonusPercent == 0, "Unavailable bell granted a free bonus");
        run.EnemyKilled(run.WaveToken, 0);
        Check(run.Experience == 372 && run.Phase == RunPhase.ChoosingCard && run.PendingRewards == run.Level - 5,
            "Final kill lost queued level rewards");
        while (run.Phase == RunPhase.ChoosingCard) run.Choose(run.Offer[0].Id);
        Check(run.Phase == RunPhase.Victory && run.TemporaryXpBonusPercent == 0 && run.PermanentXpBonusPercent == 0,
            "Final choice failed to enter victory or reset bonuses");
        run.Start(2); Check(!run.EnemyKilled(first, 1) && run.Experience == 0, "Restart accepted stale boosted kills");
        run.CallNextWave(); run.CallNextWave();
        Check(run.TemporaryXpBonusPercent == 80 && run.KillExperience(EnemyKind.Hornhead) == 27, "Bell bonuses did not stack additively");
        run.Defeat(); Check(!run.EnemyKilled(first, 0) && run.TemporaryXpBonusPercent == 0 && run.PermanentXpBonusPercent == 0,
            "Defeat accepted delayed kills or leaked XP boosts");
    }
    private static void VerifyPlatformProgression()
    {
        // Nonconsecutive numbers distinguish the wave definition from clear count.
        foreach (bool newestFirst in new[] { false, true })
        {
            var run = new Run(new[] { 6, 8, 9, 25 }.Select(number =>
                new Wave(number, "Stage test", new EncounterEnemy(EnemyKind.Crawlid))));
            run.Start(1);
            long first = run.WaveToken;
            Check(run.PlatformWaveNumber == 6, "Initial stage ignored the wave number");
            run.CallNextWave(); long second = run.WaveToken;
            run.CallNextWave(); long third = run.WaveToken;
            Check(run.CurrentWave.Number == 9 && run.PlatformWaveNumber == 6,
                "Bell calls changed the stage before any enemies arrived");
            var tokens = newestFirst ? new[] { third, second, first } : new[] { first, second, third };
            for (int i = 0; i < tokens.Length; i++)
            {
                Check(run.EnemyKilled(tokens[i], 0), "Stacked stage test rejected an owned kill");
                if (i < 2 || run.Phase == RunPhase.ChoosingCard)
                    Check(run.PlatformWaveNumber == 6, "Stage changed before combat and rewards finished");
                while (run.Phase == RunPhase.ChoosingCard) run.Choose(run.Offer[0].Id);
                if (i < 2) Check(run.PlatformWaveNumber == 6, "Partial clear changed the stage");
            }
            Check(run.ClearedWaveCount == 3 && run.CurrentWave.Number == 25 && run.PlatformWaveNumber == 25,
                "Fully cleared combat did not apply the next wave's stage");
            Check(StageLayouts.ForWave(run.PlatformWaveNumber).Platforms.Count == 0,
                "Elite wave failed to restore the open stage");
            run.Defeat(); run.Start(2);
            Check(run.PlatformWaveNumber == 6, "Restart retained the previous stage wave");
        }
    }
    private static void VerifyImmediateRewards()
    {
        var run = new Run(new[] {
            new Wave(1, "Pressure", new EncounterEnemy(EnemyKind.BrokenVessel), new EncounterEnemy(EnemyKind.Crawlid), new EncounterEnemy(EnemyKind.Crawlid)),
            new Wave(2, "Reserve", new EncounterEnemy(EnemyKind.Crawlid)) });
        run.Start(1); long token = run.WaveToken;
        run.EnemyKilled(token, 0);
        Check(run.Level == 7 && run.PendingRewards == 6 && run.EnemiesRemaining == 2 && run.RewardLevel == 2,
            "Single kill did not queue all crossed levels mid-wave");
        run.Skip(); run.Skip();
        Check(run.PermanentXpBonusPercent == 10 && run.Experience == 250 && run.RewardLevel == 4,
            "Repeated skips failed to stack or changed already-earned XP");
        run.EnemyKilled(token, 1);
        Check(run.Experience == 255 && run.PendingRewards == 4 && run.Phase == RunPhase.ChoosingCard,
            "Same-frame death during reward pause was rejected or missed the new skip bonus");
        while (run.Phase == RunPhase.ChoosingCard) run.Choose(run.Offer[0].Id);
        run.EnemyKilled(token, 2);
        Check(run.Experience == 260 && run.PendingRewards == 0 && run.Phase == RunPhase.Combat
            && run.CurrentWave.Number == 2 && run.PermanentXpBonusPercent == 10,
            "Wave clear awarded a reward without a level or reset permanent bonus");
        run.Abandon(); run.Start(2);
        Check(run.TemporaryXpBonusPercent == 0 && run.PermanentXpBonusPercent == 0 && run.Level == 1,
            "Run reset retained XP boosts");
    }
    private static void VerifyWaveAnnouncements()
    {
        var notice = new WaveAnnouncement(); Check(!notice.Active, "Wave banner started unexpectedly");
        notice.Show(2, "Two"); notice.Advance(0.3f, false);
        Check(notice.Active && notice.Alpha == 1 && notice.Number == 2, "Wave banner did not become readable");
        float elapsed = notice.Elapsed; notice.Advance(5, true);
        Check(notice.Elapsed == elapsed, "Pause/card selection consumed the wave banner");
        notice.Show(6, "Stacked wave"); Check(notice.Number == 6 && notice.Elapsed == 0, "Rapid bell calls left an outdated wave banner");
        notice.Advance(WaveAnnouncement.Duration, false); Check(!notice.Active && notice.Alpha == 0, "Wave banner did not expire");
        notice.Show(7, "Seven"); notice.Cancel(); Check(!notice.Active && notice.Number == 0, "Wave banner survived run cleanup");
    }

    private static void VerifyThorns()
    {
        Check(Cards.All.Single(c => c.Id == Upgrade.Thorns).MaxStacks == 5, "Thorns must have five ranks");
        var run = new Run(new[] { new Wave(1, "Thorns ranks", Enumerable.Repeat(new EncounterEnemy(EnemyKind.BrokenVessel), 3000).ToArray()) });
        run.Start(17);
        while (run.IsActive && run.Stack(Upgrade.Thorns) < 5)
        {
            Clear(run);
            while (run.Phase == RunPhase.ChoosingCard && run.Stack(Upgrade.Thorns) < 5)
            {
                if (run.Offer.Any(c => c.Id == Upgrade.Thorns))
                {
                    run.Choose(Upgrade.Thorns);
                    Check(run.ThornsBonus == 10 * (run.Stack(Upgrade.Thorns) - 1), "Thorns rank damage is wrong");
                }
                else run.Skip();
            }
        }
        Check(run.Stack(Upgrade.Thorns) == 5 && run.ThornsBonus == 40 && 5 + run.ThornsBonus >= 35,
            "Max thorns cannot kill a 35-HP Primal Aspid with a starter nail");
        Check(!run.Offer.Any(c => c.Id == Upgrade.Thorns), "Capped thorns remained in the draft");
        run.SetCharmEnabled(12, false); Check(run.ThornsBonus == 0, "Disabled thorns retained bonus damage");
        run.SetCharmEnabled(12, true); Check(run.ThornsBonus == 40, "Reequipping thorns lost its ranks");
        run.Abandon(); Check(run.ThornsBonus == 0, "Thorns damage leaked after run end");
    }

    private static void VerifySkipCampaign()
    {
        var run = new Run(); run.Start(23); int kills = 0, skips = 0;
        for (int wave = 1; wave <= run.WaveCount; wave++)
        {
            long token = run.WaveToken; var enemies = run.CurrentWave.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                int xp = run.Experience, award = run.KillExperience(enemies[i].Kind);
                Check(run.EnemyKilled(token, i) && run.Experience == xp + award, "All-skip campaign used spawn-time or retroactive XP"); kills++;
                while (run.Phase == RunPhase.ChoosingCard)
                {
                    int priorXp = run.Experience, bonus = run.PermanentXpBonusPercent;
                    run.Skip(); skips++;
                    Check(run.Experience == priorXp && (!run.IsActive || run.PermanentXpBonusPercent == bonus + 5),
                        "Skipping granted XP directly or failed to add its permanent bonus");
                }
            }
        }
        Check(run.Phase == RunPhase.Victory && kills == 314 && skips == run.Level - 1 && run.Experience > 10915,
            "Boosted campaign lost kills, rewards or victory");
        Console.WriteLine($"ALL-SKIP CAMPAIGN: {kills} kills, {skips} choices, level {run.Level}, XP {run.Experience}.");
    }
    private static void VerifyShop()
    {
        var wave = new Wave(1, "Shop fixture", new EncounterEnemy(EnemyKind.Crawlid));
        var run = new Run(new[] { wave });
        run.Start(123);
        run.PrepareShopOffer();
        var offer = run.ShopOffer.Select(card => card.Id).ToArray();
        run.PrepareShopOffer();
        Check(offer.Length == 3 && offer.SequenceEqual(run.ShopOffer.Select(card => card.Id)) && !run.UsedShop,
            "Browsing the shop rerolled cards or forfeited the unassisted reward");
        Check(!run.TryBuyShopCard(offer[0], 99, out int charged) && charged == 0 && run.ShopCardPrice == 100,
            "An unaffordable card charged Geo or raised the price");
        Check(run.TryBuyShopCard(offer[0], 100, out charged) && charged == 100 && run.Stack(offer[0]) == 1 &&
            run.ShopCardPrice == 200 && run.UsedShop && run.Level == 1 && run.PendingRewards == 0,
            "A bought card did not apply independently of normal level rewards");
        Check(!run.TryBuyShopMask(500, false) && !run.TryBuyShopMask(499, true) && run.TryBuyShopMask(500, true) &&
            run.ShopCardPrice == 200, "Mask purchases bypassed health or price checks or raised card prices");
        foreach (int price in new[] { 200, 400, 800, 1600 })
            Check(run.TryBuyShopCard(null, price, out charged) && charged == price,
                "Paid XP option did not use the doubling card price");
        Check(run.PermanentXpBonusPercent == 40 && run.Experience == 0 && run.ShopCardPrice == 3200,
            "Paid skips did not apply the usual XP bonus");
        Check(run.EnemyKilled(run.WaveToken, 0) && run.Phase == RunPhase.Victory && run.UsedShop &&
            !run.TryBuyShopMask(500, true), "Shop eligibility failed to persist through victory or allowed a post-run purchase");
        run.Start(123);
        Check(!run.UsedShop && run.ShopCardPrice == 100 && run.PermanentXpBonusPercent == 0,
            "Restart retained the previous run's purchases");
        Check(run.TryBuyShopMask(500, true) && run.UsedShop && run.ShopCardPrice == 100,
            "Healing alone failed to mark the run as assisted");
        run.Abandon();
        run.Start(123);
        for (int purchase = 0; purchase < 25; purchase++)
            Check(run.TryBuyShopCard(null, int.MaxValue, out _), "Affordable card price overflowed");
        Check(run.ShopCardPrice == 3_355_443_200L && !run.TryBuyShopCard(null, int.MaxValue, out _),
            "Card prices wrapped after exceeding the maximum Geo balance");
    }
    private static void VerifyRankedUpgrades()
    {
        var ranks = new (Upgrade Id, int Count)[]
        {
            (Upgrade.Kingsoul, 3), (Upgrade.AcidArmour, 3), (Upgrade.SuperDash, 3),
            (Upgrade.Sprintmaster, 4), (Upgrade.Dashmaster, 3), (Upgrade.ShadowDash, 4), (Upgrade.SharpShadow, 4),
            (Upgrade.SummonDamage, 5), (Upgrade.GlowingWomb, 4), (Upgrade.Weaversong, 4), (Upgrade.Grimmchild, 3),
            (Upgrade.SporeShroom, 3), (Upgrade.DefenderCrest, 3)
        };
        foreach (var (id, count) in ranks)
            Check(RewardBuckets.All.Single(bucket => bucket.Id == id).RankCount == count, $"Wrong rank cap for {id}");
        Check(Enumerable.Range(1, 5).Select(UpgradeEffects.SummonDamagePercent).SequenceEqual(new[] { 20, 40, 60, 80, 100 }),
            "Summon damage should increase by 20 percentage points at each rank");
        Check(Enumerable.Range(1, 4).Select(UpgradeEffects.HatchRate).SequenceEqual(new[] { 1, 2, 3, 3 }) &&
            !UpgradeEffects.FreeHatchlings(3) && UpgradeEffects.FreeHatchlings(4), "Glowing Womb rank effects changed");
        Check(Enumerable.Range(1, 4).Select(UpgradeEffects.WeaverlingCount).SequenceEqual(new[] { 5, 7, 9, 11 }),
            "Weaversong did not add two Weaverlings at every rank");
        Check(Enumerable.Range(1, 3).Select(UpgradeEffects.GrimmchildFireRate).SequenceEqual(new[] { 1, 2, 3 }),
            "Grimmchild fire rate did not advance to triple speed");
        Check(Cards.All.Single(card => card.Id == Upgrade.SporeShroom).CharmId == 17 &&
            Cards.All.Single(card => card.Id == Upgrade.DefenderCrest).CharmId == 10 &&
            Enumerable.Range(0, 4).Select(UpgradeEffects.CloudRankMultiplier).SequenceEqual(new[] { 1f, 1f, 1.5f, 2f }),
            "Cloud upgrades should equip the native charms and scale from base to double strength");
        Check(Enumerable.Range(0, 4).Select(UpgradeEffects.PoisonAvoidancePercent).SequenceEqual(new[] { 0, 35, 70, 100 }),
            "Isma’s Tear must progress to total poison immunity");
        Check(UpgradeEffects.CrystalChargeMultiplier(1) > UpgradeEffects.CrystalChargeMultiplier(2) &&
            UpgradeEffects.CrystalChargeMultiplier(2) > UpgradeEffects.CrystalChargeMultiplier(3), "Crystal Dash charge must get shorter at each rank");
        foreach (int nailDamage in new[] { 5, 9, 37, 82 })
        {
            int first = UpgradeEffects.CrystalDashDamage(1, nailDamage);
            int second = UpgradeEffects.CrystalDashDamage(2, nailDamage);
            int last = UpgradeEffects.CrystalDashDamage(3, nailDamage);
            Check(first > 1 && first < second && second < last && last == nailDamage,
                "Crystal Dash damage must increase to match the current nail");
        }
        Check(UpgradeEffects.ShadeRecharge(1.5f, 1) == 1.5f &&
            UpgradeEffects.ShadeRecharge(1.5f, 4) == 0.05f, "Shade Cloak recharge endpoints changed");
        for (int rank = 2; rank <= 4; rank++)
        {
            Check(UpgradeEffects.ShadeRecharge(1.5f, rank) < UpgradeEffects.ShadeRecharge(1.5f, rank - 1), "Shade Cloak must recharge faster at each rank");
            Check(UpgradeEffects.SprintSpeedMultiplier(rank) > UpgradeEffects.SprintSpeedMultiplier(rank - 1), "Sprintmaster must get faster at each rank");
            Check(UpgradeEffects.SharpShadowDistanceMultiplier(rank) > UpgradeEffects.SharpShadowDistanceMultiplier(rank - 1) &&
                UpgradeEffects.SharpShadowDamageMultiplier(rank) > UpgradeEffects.SharpShadowDamageMultiplier(rank - 1),
                "Sharp Shadow must travel farther and hit harder at each rank");
        }
    }

    private static void Main()
    {
        var celebration = new VictoryTransition();
        Check(!celebration.Advance(10, false, true) && !celebration.Confirm(), "Inactive victory can return");
        celebration.Begin();
        Check(celebration.Active && !celebration.ShowingScreen && !celebration.CanConfirm, "Victory hid the boss death immediately");
        Check(!celebration.Advance(20, false, false) && !celebration.Confirm(), "Native boss death was skipped by time or input");
        Check(!celebration.Advance(20, true, true) && !celebration.ShowingScreen, "Pause revealed victory");
        Check(celebration.Advance(0, false, true) && celebration.ShowingScreen && !celebration.CanConfirm, "Completed native death did not reveal victory");
        Check(!celebration.Advance(0.25f, false, true) && !celebration.Confirm(), "Victory can be dismissed during its reveal");
        Check(!celebration.Advance(10, true, true) && celebration.Elapsed == 0.25f, "Pause consumed reveal time");
        celebration.Advance(0.25f, false, true);
        Check(celebration.CanConfirm && celebration.Active, "Victory never enabled confirmation");
        celebration.Advance(10000, false, true);
        Check(celebration.Active && celebration.ShowingScreen, "Victory still auto-returns on a timer");
        Check(celebration.Confirm() && !celebration.Confirm(), "Victory did not consume input once");
        celebration.Begin(); celebration.Cancel();
        Check(!celebration.Active && !celebration.Confirm(), "Exit left victory input active");
        Check(RewardBuckets.All.Count == Cards.All.Count && RewardBuckets.All.Select(b => b.Id).Distinct().Count() == Cards.All.Count, "Upgrade family has duplicate buckets");
        Check(RewardBuckets.All.Single(b => b.Id == Upgrade.Nail).RankCount == 8 && RewardBuckets.All.Single(b => b.Id == Upgrade.Hiveblood).RankCount == 1, "Rank counts were not retained inside buckets");
        VerifyRankedUpgrades();
        for (int wave = 1; wave <= 47; wave++)
        {
            var layout = StageLayouts.ForWave(wave);
            Check(layout.Platforms.All(p => p.Top >= 3.5f && p.Top <= 4.5f && Math.Abs(p.Offset) <= 7), "Layout exceeds basic-jump/central-space limits");
            if (wave <= 5 || wave % 5 == 0 || wave == 47) Check(layout.Platforms.Count == 0, "Tutorial, elite gate or boss layout blocks the open floor");
        }
        Check(Enumerable.Range(6, 5).Select(w => StageLayouts.ForWave(w).Name).Distinct().Count() == 5, "Stage layouts do not vary between waves");
        var reward = new RewardTransition();
        Check(!reward.CanChoose && !reward.ShowingLevelUp, "Inactive reward can be selected");
        Check(RewardTransition.LevelUpSeconds == 1f && RewardTransition.CardRiseSeconds == 0.5f && RewardTransition.TotalSeconds == 1.5f, "Reward transition exceeds requested timing");
        reward.Begin();
        Check(reward.ShowingLevelUp && reward.CardProgress == 0 && !reward.CanChoose, "Level-up cue missing");
        reward.Advance(0.25f, false);
        Check(reward.ShowingLevelUp && !reward.CanChoose, "Cue ended early");
        reward.Advance(10, true);
        Check(reward.Elapsed == 0.25f, "Pause advanced reward animation");
        reward.Advance(0.25f, false);
        Check(reward.ShowingLevelUp && !reward.CanChoose, "Level-up cue must remain visible for a full second");
        reward.Advance(0.5f, false);
        Check(!reward.ShowingLevelUp && reward.CardProgress == 0 && !reward.CanChoose, "Cards must begin after cue");
        reward.Advance(0.25f, false);
        Check(reward.CardProgress == 0.5f && !reward.CanChoose, "Cards selectable mid-animation");
        reward.Advance(0.25f, false);
        Check(reward.CardProgress == 1 && reward.CanChoose, "Cards not ready at 1.5 seconds");
        reward.Advance(10, false);
        Check(reward.Elapsed == 1.5f, "Transition extended past 1.5 seconds");
        reward.Cancel();
        Check(!reward.CanChoose && !reward.ShowingLevelUp && reward.CardProgress == 0, "End/exit leaked reward state");
        reward.Begin();
        Check(reward.Elapsed == 0 && !reward.CanChoose, "Next level reused unlocked input");
        var live = new Dictionary<string, object>
        {
            ["health"] = 9, ["maxHealthBase"] = 9, ["heartPieces"] = 3,
            ["nailDamage"] = 21, ["equippedCharm_32"] = true,
            ["equippedCharms"] = new List<int> { 23, 32 }, ["completionPercent"] = 112f,
            ["unrelatedQuest"] = false
        };
        var backup = new LoadoutSnapshot(live.Where(pair => pair.Key != "unrelatedQuest"));
        live["health"] = 5; live["maxHealthBase"] = 5; live["nailDamage"] = 5;
        live["equippedCharm_32"] = false; live["unrelatedQuest"] = true;
        ((List<int>)live["equippedCharms"]).Clear();
        ((List<int>)live["equippedCharms"]).Add(18);
        var saveCopy = new Dictionary<string, object>(live);
        backup.Apply((name, value) => saveCopy[name] = value);
        Check((int)saveCopy["health"] == 9 && (int)saveCopy["nailDamage"] == 21 && (int)saveCopy["heartPieces"] == 3, "Save copy lost original progression");
        Check((int)live["health"] == 5 && (int)live["nailDamage"] == 5, "Saving interrupted the active run loadout");
        Check(((List<int>)saveCopy["equippedCharms"]).SequenceEqual(new[] { 23, 32 }), "Snapshot aliased the live charm list");
        Check((bool)saveCopy["equippedCharm_32"] && (float)saveCopy["completionPercent"] == 112f, "Save copy lost original charm/completion state");
        Check((bool)saveCopy["unrelatedQuest"], "Save protection rolled back unrelated progress");
        ((List<int>)saveCopy["equippedCharms"]).Add(19);
        backup.Apply((name, value) => live[name] = value);
        Check(((List<int>)live["equippedCharms"]).SequenceEqual(new[] { 23, 32 }), "Save-copy mutation leaked into restore");
        Check((int)live["health"] == 9 && (int)live["maxHealthBase"] == 9 && (bool)live["unrelatedQuest"], "End-of-run restoration failed");
        var charms = Cards.All.Where(card => card.CharmId != 0).ToArray();
        Check(charms.Length >= 25 && charms.Any(card => card.Id == Upgrade.ShamanStone && card.MaxStacks == 5), "Invalid starter charm pool");
        Check(charms.Select(card => card.CharmId).Distinct().Count() == charms.Length, "Duplicate charm IDs");
        int totalRanks = Cards.All.Sum(card => card.MaxStacks);
        var fixtureEnemies = Enumerable.Repeat(new EncounterEnemy(EnemyKind.BrokenVessel), 40).ToArray();
        int xpPerFixtureWave = fixtureEnemies.Sum(enemy => EnemyExperience.For(enemy.Kind));
        int fixtureWaves = (int)(CharacterLevels.Threshold(totalRanks + 2) / xpPerFixtureWave) + 1;
        var progression = new Run(Enumerable.Range(1, fixtureWaves).Select(i => new Wave(i, "Reward fixture", fixtureEnemies)));
        progression.Start(22);
        Check(progression.MaximumMasks == 5 && progression.BaseNailDamage == 5 && progression.NailTier == 0 && progression.CharmIds.Count == 0, "Run did not start from a basic Knight");
        int rewardsTaken = 0;
        while (progression.IsActive)
        {
            Clear(progression);
            if (!progression.IsActive) break;
            if (progression.Offer.Count > 0)
            { progression.Choose(progression.Offer.OrderBy(c => c.Id == Upgrade.Joni ? 1 : 0).First().Id); rewardsTaken++; }
            else
            {
                Check(progression.MaximumMasks == 9 && progression.BaseNailDamage == 37 && progression.NailTier == 8, "Progression caps do not match native upgrades");
                Check(progression.CharmIds.Count == charms.Length, "Not all selected charms are active");
                Check(progression.Stack(Upgrade.MarkOfPride) == 5 && Math.Abs(progression.PrideSizeMultiplier - 1.4f) < 0.001f,
                    "Mark of Pride reach did not stack to rank five");
                Check(progression.Stack(Upgrade.ShamanStone) == 5 && Math.Abs(progression.SpellSizeMultiplier - 1.25f) < 0.001f,
                    "Shaman Stone size did not stack to rank five");
                Check(progression.QuickSlashRank == 3, "Quick Slash did not unlock rank three");
                foreach (int id in new[] { 13, 19, 32 }) progression.SetCharmEnabled(id, false);
                Check(progression.PrideSizeMultiplier == 1f && progression.SpellSizeMultiplier == 1f && progression.QuickSlashRank == 0,
                    "Unequipped charms kept their ranked effects");
                foreach (int id in new[] { 13, 19, 32 }) progression.SetCharmEnabled(id, true);
                progression.Skip();
            }
        }
        Check(rewardsTaken == totalRanks, "Drafting failed to award exactly the available ranks");
        Check(progression.CharmIds.Count == 0, "Charm boons leaked after victory");
        progression.Start(22);
        Check(progression.MaximumMasks == 5 && progression.BaseNailDamage == 5 && progression.CharmIds.Count == 0, "Restart retained prior build");
        var firstDraft = new Run(); firstDraft.Start(99); Clear(firstDraft);
        Check(firstDraft.Offer.Select(c => c.Id).SequenceEqual(new[] { Upgrade.Focus, Upgrade.Dash, Upgrade.Fireball }), "Opening needs a dependable core ability choice");
        Check(!firstDraft.CanFocus, "Baseline Knight can heal");
        firstDraft.Choose(Upgrade.Focus); Check(firstDraft.CanFocus, "Focus card did not enable healing");
        var countdown = new TrialCountdown();
        Check(!countdown.Advance(true, 10), "Inactive countdown started a run");
        countdown.Queue();
        Check(!countdown.Advance(false, 20) && countdown.Remaining == 3, "Loading or pause consumed countdown");
        Check(!countdown.Advance(true, 1) && countdown.Remaining == 2, "Countdown advanced incorrectly");
        Check(!countdown.Advance(false, 20) && countdown.Remaining == 2, "Pause consumed remaining time");
        Check(!countdown.Advance(true, 1) && countdown.Remaining == 1, "Countdown skipped a second");
        Check(countdown.Advance(true, 1) && !countdown.Pending, "Countdown did not start trial after three ready seconds");
        Check(!countdown.Advance(true, 10), "Countdown retriggered start");
        countdown.Queue(); countdown.Cancel();
        Check(!countdown.Advance(true, 10), "Cancelled/left scene countdown still started");
        countdown.Queue();
        Check(countdown.Advance(true, 4), "Retry countdown cannot complete");
        // Crowded entrances must continue emitting arrivals.
        for (int i = 0; i < 100; i++)
        {
            float x = SpawnSafety.Pick(3, 37, i);
            Check(x == (i % 2 == 0 ? 7 : 33), "Arrivals must alternate even when portals are occupied");
        }
        Check(SpawnSafety.FitHeight(29.2f, 27.2f, 31.2f, 28, 38) > 30,
            "Large enemy still intersects the floor");
        Check(SpawnSafety.FitHeight(37, 35, 39, 28, 38) < 36,
            "Flying enemy intersects the lowered roof");
        RosterExpectations.Verify(Check);
        EnemyRecoveryChecks.Verify(Check);
        VerifyStacking(); VerifyPlatformProgression(); VerifyLevels(); VerifyImmediateRewards(); VerifySkipCampaign(); VerifyShop(); VerifyThorns(); VerifyWaveAnnouncements();
        var roster = new Run();
        roster.Start(1);
        Check(roster.WaveCount == 47, "Default trial must have 47 waves");
        // Full roster progression is verified kill-by-kill in VerifyLevels.
        Check(SpawnSafety.WarningSeconds == 0.2f, "Arrival warning must match the requested 200 ms");
        var run = new Run(); run.Start(42);
        Throws(() => run.Start(42));
        Throws(() => run.Choose(Upgrade.Nail));
        Check(!run.EnemyKilled(run.WaveToken, 99), "Unknown enemy counted");
        long oldToken = run.WaveToken;
        int openingEnemyCount = run.EnemiesRemaining;
        Check(run.EnemyKilled(oldToken, 0), "First kill missing");
        Check(!run.EnemyKilled(oldToken, 0), "Duplicate kill counted");
        run.EnemyKilled(oldToken, 1);
        Check(run.Phase == RunPhase.ChoosingCard && run.EnemiesRemaining == openingEnemyCount - 2,
            "Level-up must pause before the opening wave clears");
        run.EnemyKilled(oldToken, 2);
        Check(run.Phase == RunPhase.ChoosingCard, "Expected draft");
        Check(run.Offer.Count == 3 && run.Offer.Select(c => c.Id).Distinct().Count() == 3, "Bad draft");
        var outsideOffer = Cards.All.First(c => !run.Offer.Any(o => o.Id == c.Id));
        Throws(() => run.Choose(outsideOffer.Id));
        Upgrade chosen = run.Offer[0].Id; run.Choose(chosen);
        Check(run.Stack(chosen) == 1, "Upgrade not applied");
        Check(!run.EnemyKilled(oldToken, 0), "Stale wave event counted");
        cursors.GetOrCreateValue(run).Token = oldToken;
        cursors.GetOrCreateValue(run).Index = 3;
        while (run.IsActive)
        {
            if (run.Phase == RunPhase.Combat) Clear(run);
            else run.Choose(run.Offer[0].Id);
        }
        Check(run.Phase == RunPhase.Victory, "Final wave did not win");
        Check(Cards.All.All(c => run.Stack(c.Id) == 0), "Victory leaked upgrades");
        Check(run.NailBonus(1) == 0 && run.SpellBonus == 0 && run.SoulBonus == 0, "Inactive bonuses leaked");
        long previousRunToken = run.WaveToken;
        run.Start(42);
        Check(!run.EnemyKilled(previousRunToken, 0), "Stale run event counted");
        run.Defeat(); Check(run.Phase == RunPhase.Defeat, "Death not terminal");
        run.Start(42); run.Abandon(); Check(run.Phase == RunPhase.Abandoned, "Abort not terminal");
        run.Start(42); Clear(run); run.Defeat();
        Check(run.Offer.Count == 0, "Death left a draft open");

        // Broad seeded runs exercise caps, repeatability, all effects and exhaustion.
        for (int seed = -100; seed < 100; seed++)
        {
            var a = new Run(Enumerable.Range(1, 25).Select(i => new Wave(i, "Reward fixture", new EncounterEnemy(EnemyKind.BrokenVessel))));
            var b = new Run(Enumerable.Range(1, 25).Select(i => new Wave(i, "Reward fixture", new EncounterEnemy(EnemyKind.BrokenVessel))));
            a.Start(seed); b.Start(seed);
            while (a.IsActive)
            {
                Clear(a); Clear(b);
                if (!a.IsActive) break;
                Check(a.Offer.Select(c => c.Id).SequenceEqual(b.Offer.Select(c => c.Id)), "Seed not repeatable");
                Check(a.Offer.All(c => a.Stack(c.Id) < c.MaxStacks), "Capped card offered");
                if (a.Offer.Count == 0) { a.Skip(); b.Skip(); continue; }
                var card = a.Offer[0]; a.Choose(card.Id); b.Choose(card.Id);
                if (!a.IsActive) continue;
                Check(a.BaseNailDamage == 5 + 4 * a.Stack(Upgrade.Nail) && a.NailTier == a.Stack(Upgrade.Nail), "Native nail tier stacking wrong");
                Check(a.NailBonus(3) == 0, "Nail tier is being counted twice");
                Check(a.MaximumMasks == 5 + a.Stack(Upgrade.Mask), "Mask vessel stacking wrong");
                Check(a.CharmIds.All(id => Cards.All.Any(c => c.CharmId == id && a.Stack(c.Id) >= 1)), "Unselected charm boon active");
                Check(a.NailBonus(1) == a.NailBonus(3) + 15 * a.Stack(Upgrade.LastStand), "Last stand wrong");
                Check(a.SoulBonus == 3 * a.Stack(Upgrade.Soul), "Soul stacking wrong");
                Check(a.SpellBonus == 5 * a.Stack(Upgrade.Spell) + 10 * Math.Max(0, a.Stack(Upgrade.ShamanStone) - 1), "Spell stacking wrong");
                Check(a.Recovery == a.Stack(Upgrade.Recovery), "Recovery stacking wrong");
                int shell = a.Stack(Upgrade.Shell);
                if (shell > 0)
                {
                    // Fresh run per interval so acquisition history doesn't affect the counter.
                    var shield = new Run(Enumerable.Range(1, 20).Select(i => new Wave(i, "Reward fixture", new EncounterEnemy(EnemyKind.BrokenVessel))));
                    shield.Start(seed);
                    while (shield.IsActive && shield.Stack(Upgrade.Shell) < shell)
                    {
                        Clear(shield);
                        if (shield.Phase != RunPhase.ChoosingCard) break;
                        if (shield.Offer.Any(c => c.Id == Upgrade.Shell)) shield.Choose(Upgrade.Shell);
                        else shield.Skip();
                    }
                    while (shield.Phase == RunPhase.ChoosingCard)
                    {
                        var other = shield.Offer.FirstOrDefault(c => c.Id != Upgrade.Shell);
                        if (other == null) shield.Skip(); else shield.Choose(other.Id);
                    }
                    if (shield.Phase == RunPhase.Combat && shield.Stack(Upgrade.Shell) == shell)
                    {
                        Check(shield.IncomingDamage(0) == 0, "Zero damage counted");
                        for (int hit = 1; hit <= 2 * (7 - shell); hit++)
                            Check(shield.IncomingDamage(2) == (hit % (7 - shell) == 0 ? 0 : 2), "Shell interval wrong");
                        shield.Abandon();
                        Check(shield.IncomingDamage(2) == 2, "Shell leaked after abort");
                    }
                }
            }
        }
        ProgressionBalance.Verify(Check);
        Console.WriteLine($"PASS: {checks:N0} assertions (lifecycle, drafts, caps, effects, seeded runs, roster, safe arrivals).");
    }
}
