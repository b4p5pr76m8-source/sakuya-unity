#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public static class Lines
    {
        public static string GetResultLine(GameState state)
        {
            if (state.Mood == Config.Zero) return "……咲夜、今夜はもう下がっていいわ";
            if (state.Mood >= Config.ResultLineMood && state.Log.Judges[Judge.Perfect] >= Config.ResultLinePerfectCount) return "今夜も完璧ね、咲夜";
            if (state.Mood >= Config.ResultLineMood) return "悪くない夜だったわ";
            if (state.Log.BrokenDishes >= Config.ResultLineBrokenDishes) return "今夜はずいぶん割れる音がしたわね";
            return "……なんだか騒がしくなかった？";
        }
    }
}
