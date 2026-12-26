namespace ProjectGF.PrismRicochet
{
    public readonly struct AnalyticsEntry
    {
        public readonly string EventName;
        public readonly string PayloadSummary;

        public AnalyticsEntry(string eventName, string payloadSummary)
        {
            EventName = eventName;
            PayloadSummary = payloadSummary;
        }
    }

    /// <summary>
    /// Decoupled analytics interface covering all 7 GDD telemetry events:
    /// session_start, run_start, wave_reached, perk_selected,
    /// ad_offer_shown, ad_rewarded_completed, run_end.
    /// Ready for drop-in Firebase Analytics SDK adapter in Week 3.
    /// </summary>
    public interface IAnalyticsService
    {
        int TotalEventsLogged { get; }
        void LogSessionStart(string version);
        void LogRunStart(int bestScore);
        void LogWaveReached(int wave, int orbs, int score);
        void LogPerkSelected(string perkKey, int stack, int wave);
        void LogAdOfferShown(string placement, int wave);
        void LogAdRewardedCompleted(string placement, int wave);
        void LogRunEnd(int wave, int score, int durationSec, bool revived);
        int CopyRecentEntries(AnalyticsEntry[] destination);
    }

    public sealed class MockAnalyticsService : IAnalyticsService
    {
        private const int RingCapacity = 24;
        private readonly AnalyticsEntry[] _ring = new AnalyticsEntry[RingCapacity];
        private int _writeIndex;
        private int _count;

        public int TotalEventsLogged { get; private set; }

        public void LogSessionStart(string version)
        {
            Push("session_start", $"ver={version}");
        }

        public void LogRunStart(int bestScore)
        {
            Push("run_start", $"best={bestScore}");
        }

        public void LogWaveReached(int wave, int orbs, int score)
        {
            Push("wave_reached", $"w={wave} orbs={orbs} score={score}");
        }

        public void LogPerkSelected(string perkKey, int stack, int wave)
        {
            Push("perk_selected", $"perk={perkKey} lv={stack} w={wave}");
        }

        public void LogAdOfferShown(string placement, int wave)
        {
            Push("ad_offer_shown", $"slot={placement} w={wave}");
        }

        public void LogAdRewardedCompleted(string placement, int wave)
        {
            Push("ad_rewarded_completed", $"slot={placement} w={wave}");
        }

        public void LogRunEnd(int wave, int score, int durationSec, bool revived)
        {
            Push("run_end", $"w={wave} score={score} t={durationSec}s rev={revived}");
        }

        public int CopyRecentEntries(AnalyticsEntry[] destination)
        {
            int n = _count < destination.Length ? _count : destination.Length;
            for (int i = 0; i < n; i++)
            {
                int idx = (_writeIndex - 1 - i + RingCapacity) % RingCapacity;
                destination[i] = _ring[idx];
            }
            return n;
        }

        private void Push(string eventName, string summary)
        {
            _ring[_writeIndex] = new AnalyticsEntry(eventName, summary);
            _writeIndex = (_writeIndex + 1) % RingCapacity;
            if (_count < RingCapacity) _count++;
            TotalEventsLogged++;
        }
    }
}
