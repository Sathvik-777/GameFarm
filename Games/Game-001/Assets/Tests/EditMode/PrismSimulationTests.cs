using NUnit.Framework;
using UnityEngine;

namespace ProjectGF.PrismRicochet.Tests
{
    public sealed class PrismSimulationTests
    {
        [Test]
        public void WaveHpFormula_MatchesGddScalingCurve()
        {
            Assert.AreEqual(1, PrismConfig.CalculateBaseBlockHp(1));
            Assert.AreEqual(3, PrismConfig.CalculateBaseBlockHp(3));
            // Wave 4: round(4 * (1 + 0.08 * 1)) = round(4.32) = 4
            Assert.AreEqual(4, PrismConfig.CalculateBaseBlockHp(4));
            // Wave 8: round(8 * (1 + 0.08 * 2)) = round(9.28) = 9
            Assert.AreEqual(9, PrismConfig.CalculateBaseBlockHp(8));
            // Wave 12: round(12 * (1 + 0.08 * 3)) = round(14.88) = 15
            Assert.AreEqual(15, PrismConfig.CalculateBaseBlockHp(12));
        }

        [Test]
        public void AimAngleClamp_PreventsNearHorizontalBounceLoops()
        {
            float minExpected = PrismConfig.MinLaunchElevationDeg * Mathf.Deg2Rad;
            float maxExpected = Mathf.PI - minExpected;

            // Flat right (0 rad) clamps up to +10 deg
            Assert.AreEqual(minExpected, PrismConfig.ClampAimAngleRadians(0f), 0.0001f);
            // Flat left (pi rad) clamps down to 170 deg
            Assert.AreEqual(maxExpected, PrismConfig.ClampAimAngleRadians(Mathf.PI), 0.0001f);
            // Below horizon right (-0.2 rad) snaps to +10 deg
            Assert.AreEqual(minExpected, PrismConfig.ClampAimAngleRadians(-0.2f), 0.0001f);
            // Below horizon left (-2.8 rad) snaps to 170 deg
            Assert.AreEqual(maxExpected, PrismConfig.ClampAimAngleRadians(-2.8f), 0.0001f);
        }

        [Test]
        public void StartNewRun_SpawnsGuaranteedPickupAndLogsTelemetry()
        {
            var analytics = new MockAnalyticsService();
            var sim = new ArenaSimulation(analytics, seed: 42);
            sim.StartNewRun();

            Assert.AreEqual(GamePhase.Aim, sim.Phase);
            Assert.AreEqual(1, sim.Wave);
            Assert.AreEqual(1, sim.OrbCount);
            Assert.GreaterOrEqual(analytics.TotalEventsLogged, 1);

            int pickupCount = 0;
            int crystalCount = 0;
            for (int i = 0; i < sim.Blocks.Length; i++)
            {
                if (!sim.Blocks[i].Active) continue;
                if (sim.Blocks[i].Kind == BlockKind.Pickup) pickupCount++;
                else crystalCount++;
            }

            Assert.AreEqual(1, pickupCount, "Every wave must spawn exactly one guaranteed +1 Orb pickup.");
            Assert.GreaterOrEqual(crystalCount, 2, "Wave 1 must spawn at least 2 crystal blocks.");
        }

        [Test]
        public void FiringVolley_ShattersCrystalAndCollectsPickupIntoNextWave()
        {
            var sim = new ArenaSimulation(null, seed: 7);
            sim.StartNewRun();

            // Clear procedural wave blocks so we test deterministic straight-up trajectory
            for (int i = 0; i < sim.Blocks.Length; i++) sim.Blocks[i].Active = false;

            // Col 3 is centered at X = 0.0 (directly above LaunchX = 0.0)
            sim.SpawnCustomBlock(col: 3, row: 5, hp: 1, kind: BlockKind.Pickup);
            int targetIdx = sim.SpawnCustomBlock(col: 3, row: 3, hp: 1, kind: BlockKind.Normal);

            sim.SetAimAngle(Mathf.PI * 0.5f); // Straight vertical shot
            Assert.IsTrue(sim.FireVolley());
            Assert.AreEqual(GamePhase.Firing, sim.Phase);

            // Step simulation until volley completes and returns to launch line.
            // Pool slots are recycled by the next wave spawn, so detect the shatter while still firing.
            bool shatteredDuringVolley = false;
            for (int step = 0; step < 240 && sim.Phase == GamePhase.Firing; step++)
            {
                sim.Step(1f / 60f);
                if (sim.Phase == GamePhase.Firing && !sim.Blocks[targetIdx].Active)
                {
                    shatteredDuringVolley = true;
                }
            }

            Assert.IsTrue(shatteredDuringVolley, "1-HP crystal directly in line of fire should shatter.");
            Assert.Greater(sim.Score, 0, "Shattering crystal must award score.");
            Assert.AreEqual(2, sim.OrbCount, "Collected +1 Orb pickup must increase OrbCount on turn end.");
            Assert.AreEqual(2, sim.Wave, "Completing volley must advance to Wave 2.");
        }

        [Test]
        public void NovaCoreShatter_DealsSplashDamageToAdjacentBlocks()
        {
            var sim = new ArenaSimulation(null, seed: 99);
            sim.StartNewRun();
            for (int i = 0; i < sim.Blocks.Length; i++) sim.Blocks[i].Active = false;

            int novaIdx = sim.SpawnCustomBlock(col: 3, row: 4, hp: 1, kind: BlockKind.Nova);
            int neighborIdx = sim.SpawnCustomBlock(col: 4, row: 4, hp: 5, kind: BlockKind.Normal);

            sim.SetAimAngle(Mathf.PI * 0.5f);
            sim.FireVolley();

            for (int step = 0; step < 60 && sim.Blocks[novaIdx].Active; step++)
            {
                sim.Step(1f / 60f);
            }

            Assert.IsFalse(sim.Blocks[novaIdx].Active, "Nova core should shatter on impact.");
            Assert.Less(sim.Blocks[neighborIdx].Hp, 5, "Adjacent crystal must take Nova splash damage.");
        }

        [Test]
        public void PerkDraft_OpensOnWaveFive_AndPrismVolleyAddsThreePermanentOrbs()
        {
            var sim = new ArenaSimulation(null, seed: 123);
            sim.StartNewRun();

            // Advance 4 turns (Wave 1 -> 2 -> 3 -> 4 -> 5) using RecallOrbs
            for (int turn = 0; turn < 4; turn++)
            {
                for (int i = 0; i < sim.Blocks.Length; i++) sim.Blocks[i].Active = false;
                sim.FireVolley();
                sim.RecallOrbs();
            }

            Assert.AreEqual(5, sim.Wave);
            Assert.AreEqual(GamePhase.PerkDraft, sim.Phase, "Synergy Draft must trigger at Wave 5 (every 4 cleared waves).");

            int orbsBefore = sim.OrbCount;
            sim.ApplyPerk(PerkId.PrismVolley);
            Assert.AreEqual(orbsBefore + 3, sim.OrbCount, "Prism Volley must grant +3 permanent orbs.");
            Assert.AreEqual(GamePhase.Aim, sim.Phase);
        }

        [Test]
        public void DangerBreach_TriggersGameOver_AndEmergencyReviveClearsBottomThreeRows()
        {
            var sim = new ArenaSimulation(null, seed: 55);
            sim.StartNewRun();
            for (int i = 0; i < sim.Blocks.Length; i++) sim.Blocks[i].Active = false;

            int topSafeIdx = sim.SpawnCustomBlock(col: 1, row: 3, hp: 10, kind: BlockKind.Normal);
            int dangerIdx = sim.SpawnCustomBlock(col: 2, row: PrismConfig.Rows - 1, hp: 10, kind: BlockKind.Normal);

            // End turn so blocks drop 1 row: row 8 -> row 9 (breach!)
            sim.FireVolley();
            sim.RecallOrbs();

            Assert.AreEqual(GamePhase.GameOver, sim.Phase);
            Assert.IsFalse(sim.ReviveUsed);

            bool revived = sim.ExecuteEmergencyPushBackRevive();
            Assert.IsTrue(revived);
            Assert.IsTrue(sim.ReviveUsed);
            Assert.AreEqual(GamePhase.Aim, sim.Phase);
            Assert.IsFalse(sim.Blocks[dangerIdx].Active, "Breached block in bottom 3 rows must be cleared by Revive.");
            Assert.IsTrue(sim.Blocks[topSafeIdx].Active, "Upper blocks outside bottom 3 rows must remain intact.");
        }

        [Test]
        public void AdMobPacing_UsesOfficialTestIds_AndEnforcesCooldownAndRewardedSuppression()
        {
            var ads = new MockTestAdService();

            // Secret Hygiene check: only Google's official public test Ad Unit IDs allowed
            StringAssert.StartsWith("ca-app-pub-3940256099942544/", ads.RewardedAdUnitId);
            StringAssert.StartsWith("ca-app-pub-3940256099942544/", ads.InterstitialAdUnitId);
            StringAssert.StartsWith("ca-app-pub-3940256099942544/", ads.BannerAdUnitId);

            // Wave < 5 never shows interstitial
            Assert.IsFalse(ads.CanShowInterstitial(currentWave: 4, currentRealtimeSec: 300f));
            // Wave >= 5 with no prior ad allows interstitial
            Assert.IsTrue(ads.CanShowInterstitial(currentWave: 6, currentRealtimeSec: 300f));

            // Cooldown blocks interstitial within 120s
            ads.RecordInterstitialShown(300f);
            Assert.IsFalse(ads.CanShowInterstitial(currentWave: 7, currentRealtimeSec: 380f));
            Assert.IsTrue(ads.CanShowInterstitial(currentWave: 7, currentRealtimeSec: 425f));

            // Watching a Rewarded Ad suppresses interstitial for the run
            ads.RecordRewardedShown(430f);
            Assert.IsFalse(ads.CanShowInterstitial(currentWave: 10, currentRealtimeSec: 600f));
        }
    }
}
