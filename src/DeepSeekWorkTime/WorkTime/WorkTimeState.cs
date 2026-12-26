using System;

namespace DeepSeekWorkTime.WorkTime
{
    /// <summary>
    /// Снимок состояния виджета для одного момента в UTC.
    /// </summary>
    public sealed class WorkTimeState
    {
        public TariffPeriod Period { get; private set; }
        public bool IsCheapTime { get { return Period == TariffPeriod.CheapTime; } }
        public DateTimeOffset NextSwitchUtc { get; private set; }
        public long CountdownSeconds { get; private set; }
        public string ClockText { get; private set; }
        public string ZoneLabel { get; private set; }
        public string PeriodLabel { get; private set; }
        public string CountdownLabel { get; private set; }
        public string CountdownText { get; private set; }

        internal WorkTimeState(
            TariffPeriod period,
            DateTimeOffset nextSwitchUtc,
            long countdownSeconds,
            string clockText,
            string zoneLabel,
            string periodLabel,
            string countdownLabel,
            string countdownText)
        {
            Period = period;
            NextSwitchUtc = nextSwitchUtc;
            CountdownSeconds = countdownSeconds;
            ClockText = clockText;
            ZoneLabel = zoneLabel;
            PeriodLabel = periodLabel;
            CountdownLabel = countdownLabel;
            CountdownText = countdownText;
        }
    }
}
