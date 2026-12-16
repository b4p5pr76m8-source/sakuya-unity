#nullable enable
using System;

namespace Sakuya.Rhythm
{
    [Serializable]
    public class ChartData
    {
        public TempoPoint[] tempos = Array.Empty<TempoPoint>();
        public double offsetSeconds;
        public int lengthBeats;
        public FeverSection[] fevers = Array.Empty<FeverSection>();
        public TowerSection[]? towers;
        public MeilingFinaleSection? meilingFinale;
        public ChartEvent[] events = Array.Empty<ChartEvent>();
    }

    [Serializable]
    public class TowerSection
    {
        public double beat;
        public int plates;
        public bool fromLeft;
    }

    [Serializable]
    public class MeilingFinaleSection
    {
        public double beat;
    }

    [Serializable]
    public class FeverSection
    {
        public double beat;
    }

    [Serializable]
    public class TempoPoint
    {
        public double beat;
        public double bpm;
    }

    [Serializable]
    public class ChartEvent
    {
        public double beat;
        public string kind = "";
        public double x;
        public double y;
    }
}
