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
        public string SynopsisKey { get; }
        public bool Playable { get; }
        public string Id { get; }
        internal NightDefinition(int number, string id, string numberKey, string synopsisKey, bool playable, int chargeCombo = RhythmConfig.DefaultChargeCombo)
        { ChargeCombo = chargeCombo; Number = number; Id = id; NumberKey = numberKey; SynopsisKey = synopsisKey; Playable = playable; }
    }
    public static class NightCatalog
    {
        // Unreleased nights have no synopsis or song. Only the first night is bound in Unity.
        public static IReadOnlyList<NightDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            new NightDefinition(1,"ch1-n1","night1","night1Synopsis",true),
            new NightDefinition(2,"ch1-n2","night2","",false),
            new NightDefinition(3,"ch1-n3","night3","",false),
            new NightDefinition(4,"ch1-n4","night4","",false),
            new NightDefinition(5,"ch1-n5","night5","",false)
        });
    }
}
