#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    public sealed class NightDefinition
    {
        public int Number { get; }
        public int ChargeCombo { get; }
        public string NumberKey { get; }
        public string TitleKey { get; }
        public string SynopsisKey { get; }
        public bool Playable { get; }
        public string Id { get; }
        internal NightDefinition(int number, string id, string numberKey, string titleKey, string synopsisKey, bool playable, int chargeCombo = RhythmConfig.DefaultChargeCombo)
        { ChargeCombo = chargeCombo; Number = number; Id = id; NumberKey = numberKey; TitleKey = titleKey; SynopsisKey = synopsisKey; Playable = playable; }
    }
    public static class NightCatalog
    {
        // Unreleased nights have no synopsis or song. Only the first night is bound in Unity.
        public static IReadOnlyList<NightDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            new NightDefinition(1,"ch1-n1","night1","episodeTitle","night1Synopsis",true),
            new NightDefinition(2,"ch1-n2","night2","nightLocked","",false),
            new NightDefinition(3,"ch1-n3","night3","nightLocked","",false),
            new NightDefinition(4,"ch1-n4","night4","nightLocked","",false),
            new NightDefinition(5,"ch1-n5","night5","nightLocked","",false)
        });
    }
}
