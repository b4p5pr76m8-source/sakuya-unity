#nullable enable
namespace Sakuya.Rhythm
{
    public static class RhythmConfig
    {
        public const int FeverGaugeMax = 16;
        public const double FeverCutInBeats = 1, FeverFrozenBeats = 8;
        public const double FeverSectionBeats = FeverCutInBeats + FeverFrozenBeats;
        public const double WatchX = 960, WatchY = 480, WatchTargetRadius = 110, WatchHitRadius = 170;
        public const double WatchLeadBeats = 4, BonusLeadBeats = 2, BonusHitRadius = 130;
        public const int BonusScore = 50, BonusPerfectMultiplier = 3, BonusGoodMultiplier = 2;
        public const double SecondsPerMinute = 60;
        public const double MillisecondsPerSecond = 1000;
        public const double SongTimeMaxDrift = 0.05, SongTimeCorrectionRatio = 0.1;
        public const double TableWidth = 420, TableHeight = 260;
        public const double HalfBeat = 0.5, BeatTolerance = 0.000001, FeverRecoveryBeats = 6;
        public const double ScreenWidth = 1920, ScreenHeight = 1080;
        public const double NoteLeadBeats = 4, ApproachRadius = 270, TargetRadius = 72, HitRadius = 130;
        public const double PerfectWindow = 0.07, GoodWindow = 0.15, MissWindow = 0.25;
        public const int InitialMood = 100, DishMissPenalty = 8, CirnoMissPenalty = 25;
        public const int PerfectScore = 300, GoodScore = 200;
        public const double HoldBeats = 2, DishLeadBeats = 6, StumbleLeadBeats = 2;
        public const double FloorY = 960, WindowX = 175, WindowY = 460, TasselX = 344, TasselY = 735;
        public const double DishMinX = 300, DishMaxX = 1620, DishMinY = 250, DishMaxY = 800;
        public const double TableX = 960, TableY = 640;
        // Provisional motion values, in logical screen pixels (origin at upper left).
        public const double FairyOffscreenMargin = 120, FairyWalkY = FloorY;
        public const double FairyStumbleDistance = 240, FairyHandHeight = 180, FairyHandForward = 60;
        public const double PlateArcHeight = 240, ParabolaScale = 4;
        public const double CirnoStartX = -120, CirnoStartY = -120;
        public const double CirnoWindowOffsetX = 0, CirnoWindowOffsetY = 0, FrostBeats = 2;
        public const double DefaultBpm = 146, DefaultOffsetSeconds = 0.403;
        public const int DefaultLengthBeats = 412;
        public const double GoodAccuracyWeight = 0.6, RankS = 0.95, RankA = 0.85, RankB = 0.70;
        public const int DefaultCalibrationMs = 0, MinCalibrationMs = -200, MaxCalibrationMs = 200, CalibrationStepMs = 10;
        public const double SuccessFlashSeconds = 0.12, PunishmentSeconds = 1;
    }
}
