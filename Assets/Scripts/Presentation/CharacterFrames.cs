#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Game;
namespace Sakuya.Presentation
{
    // Available texture names are supplied by the view; missing sequences retain the original art.
    public sealed class CharacterFrames
    {
        private readonly Dictionary<string,int> counts=new Dictionary<string,int>();
        public CharacterFrames(IEnumerable<string> names)
        {
            var available=new HashSet<string>(names);
            foreach(string name in available)
            {
                if(!name.EndsWith("-1",StringComparison.Ordinal)) continue;
                string basis=name.Substring(0,name.Length-2); int count=1;
                while(available.Contains(basis+"-"+(count+1))) count++;
                counts[basis]=count;
            }
        }
        public string Select(string name,double elapsed,bool loop,double frameTime)
        {
            if(!counts.TryGetValue(name,out int count) || frameTime<=0) return name;
            double tick=Math.Floor(Math.Max(0,elapsed)/frameTime);
            int index=loop?(int)(tick%count):(int)Math.Min(count-1,tick);
            return name+"-"+(index+1);
        }
        public static bool Loops(string name) => name!="fairy-stumble" && name!="fairy-fall" && name!="meiling-trip" && name!="remilia-eat";
        public static string FairyArt(GameState s,int index)
        {
            foreach(var t in s.Troubles)
                if(t is DishTrouble d && d.MaidIndex==index && d.Source==DishSource.Fairy)
                {
                    if(d.Status==TroubleStatus.Warning) return "fairy-stumble";
                    if(d.Status==TroubleStatus.Active) return "fairy-fall";
                }
            return Acting.MaidFrame(s.Maids[index]);
        }
    }
    public sealed class CharacterClocks
    {
        private readonly Dictionary<string,(string name,double start)> clocks=new Dictionary<string,(string,double)>();
        public void Clear() => clocks.Clear();
        public double Elapsed(string actor,string name,double worldTime)
        {
            if(!clocks.TryGetValue(actor,out var clock) || clock.name!=name)
                clocks[actor]=clock=(name,worldTime);
            return Math.Max(0,worldTime-clock.start);
        }
    }
}
