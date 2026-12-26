using System;

namespace ProjectGF.PrismRicochet
{
    /// <summary>
    /// Official Google AdMob Android Test Ad Unit IDs (AGENTS.md Secret Hygiene Rule).
    /// NEVER hardcode production AdMob IDs in tracked source files.
    /// </summary>
    public static class AdMobTestIds
    {
        public const string AndroidAdaptiveBanner = "ca-app-pub-3940256099942544/6300978111";
        public const string AndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string AndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
    }

    public interface IAdService
    {
        string RewardedAdUnitId { get; }
        string InterstitialAdUnitId { get; }
        string BannerAdUnitId { get; }

        bool CanShowInterstitial(int currentWave, float currentRealtimeSec);
        void RecordRewardedShown(float currentRealtimeSec);
        void RecordInterstitialShown(float currentRealtimeSec);
    }

    /// <summary>
    /// Enforces GDD retention-safe ad pacing:
    /// - Interstitials only on Game Over -> Play Again after Wave >= 5.
    /// - Minimum 120s cooldown between interstitials.
    /// - Suppressed for the current run / cooldown window whenever the player watches a Rewarded Ad.
    /// </summary>
    public sealed class MockTestAdService : IAdService
    {
        public const int MinInterstitialWave = 5;
        public const float InterstitialCooldownSec = 120.0f;

        private float _lastInterstitialTimeSec = -999f;
        private bool _suppressedByRewardedThisRun;

        public string RewardedAdUnitId => AdMobTestIds.AndroidRewarded;
        public string InterstitialAdUnitId => AdMobTestIds.AndroidInterstitial;
        public string BannerAdUnitId => AdMobTestIds.AndroidAdaptiveBanner;

        public void ResetRunSuppression()
        {
            _suppressedByRewardedThisRun = false;
        }

        public bool CanShowInterstitial(int currentWave, float currentRealtimeSec)
        {
            if (currentWave < MinInterstitialWave) return false;
            if (_suppressedByRewardedThisRun) return false;
            if (currentRealtimeSec - _lastInterstitialTimeSec < InterstitialCooldownSec) return false;
            return true;
        }

        public void RecordRewardedShown(float currentRealtimeSec)
        {
            _suppressedByRewardedThisRun = true;
            _lastInterstitialTimeSec = currentRealtimeSec;
        }

        public void RecordInterstitialShown(float currentRealtimeSec)
        {
            _lastInterstitialTimeSec = currentRealtimeSec;
        }
    }
}
