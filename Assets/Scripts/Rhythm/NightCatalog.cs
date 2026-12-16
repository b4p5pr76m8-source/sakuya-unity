#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    public sealed class NightDefinition
    {
        public string StoryKey { get; }
        public string StoryLastLineKey { get; }
        public double AppetizerStartBeat { get; }
        public double SoupStartBeat { get; }
        public double MainStartBeat { get; }
        public double DessertStartBeat { get; }
        public double BowBeats { get; }
        public bool UsesComboCharge { get; }
        public int Number { get; }
        public int ChargeCombo { get; }
        public string NumberKey { get; }
        public string SynopsisKey { get; }
        public bool Playable { get; }
        public string Id { get; }
        internal NightDefinition(int number, string id, string numberKey, string synopsisKey, bool playable, int chargeCombo = RhythmConfig.DefaultChargeCombo,
            string storyKey = "night1Synopsis", string storyLastLineKey = "ch1-n1StoryLast",
            double appetizer = RhythmConfig.AppetizerStartBeat, double soup = RhythmConfig.SoupStartBeat,
            double main = RhythmConfig.MainStartBeat, double dessert = RhythmConfig.DessertStartBeat,
            double bowBeats = RhythmConfig.BowBeats, bool usesComboCharge = true)
        { StoryKey = storyKey; StoryLastLineKey = storyLastLineKey;
            AppetizerStartBeat = appetizer; SoupStartBeat = soup; MainStartBeat = main; DessertStartBeat = dessert;
            BowBeats = bowBeats; UsesComboCharge = usesComboCharge; ChargeCombo = chargeCombo; Number = number; Id = id; NumberKey = numberKey; SynopsisKey = synopsisKey; Playable = playable; }
    }
    public static class NightCatalog
    {
        // Unreleased nights have no synopsis or song. The first two nights are bound in Unity.
        public static IReadOnlyList<NightDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            new NightDefinition(1,"ch1-n1","night1","night1Synopsis",true),
            new NightDefinition(2,"ch1-n2","night2","night2Synopsis",true,
                storyKey: "night2Synopsis", storyLastLineKey: "ch1-n2StoryLast",
                soup: RhythmConfig.MeilingSoupStartBeat, main: RhythmConfig.MeilingMainStartBeat,
                dessert: RhythmConfig.MeilingDessertStartBeat, bowBeats: RhythmConfig.MeilingBowBeats, usesComboCharge: false),
            new NightDefinition(3,"ch1-n3","night3","",false),
            new NightDefinition(4,"ch1-n4","night4","",false),
            new NightDefinition(5,"ch1-n5","night5","",false)
        });
    }
}
