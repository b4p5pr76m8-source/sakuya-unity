#nullable enable
namespace Sakuya.Rhythm
{
    public static partial class RhythmConfig
    {
        public const double TowerServeX = 400, TowerServeY = 620;
        public const double TowerCaptionGap = 16, TowerCallTop = 450, TowerCrashCallTop = 610;
        // Visible regions of punish/meiling.png in its 1024px source canvas.
        public const double TowerRubblePlateLeft = 294, TowerRubblePlateRight = 754;
        public const double TowerRubbleFaceLeft = 80, TowerRubbleFaceTop = 620;
        public const double TowerRubbleFaceRight = 460, TowerRubbleFaceBottom = 950;
        public const double TowerShardLeftX = -420, TowerShardLeftY = 945;
        public const double TowerShardRightX = 420, TowerShardRightY = 945;
        public const double TowerShardFeetX = 150, TowerShardFeetY = 970;
        public const int TowerLongSurpriseIndex = 2;
        public const int TowerNoteCount = 4, TowerCollapseMisses = 2, TowerCollapsePenalty = 5, TowerPlateScore = 100;
        public const double TowerLeadBeats = 4, TowerReservedEndBeats = 18;
        public const double TowerTraceStartBeat = 2;
        public static readonly System.Collections.Generic.IReadOnlyList<double> TowerNoteBeats =
            System.Array.AsReadOnly(new[] { TowerTraceStartBeat, 4.0, 5.0, TowerSlowBeat });
        public const double TowerTraceBeats = TowerSlowBeat-TowerTraceStartBeat;
        public const double TowerPathLeadBeats = NoteLeadBeats;
        public static int TowerSampleCount => (int)System.Math.Round(TowerTraceBeats/TowerSampleBeats);
        public static int TowerSectionSamples(int index) =>
            (int)System.Math.Round((TowerNoteBeats[index]-TowerNoteBeats[index-1])/TowerSampleBeats);
        public const double TowerSlowBeat = 6, TowerStopBeat = 8, TowerResumeBeat = 12;
        public const double TowerCatchBeat = 9, TowerTransferBeat = 10, TowerServeTailBeats = 2;
        public const double TowerSurpriseBeats = 4, TowerThirdSurpriseBeats = 12, TowerCallBeats = 1;
        public const double TowerStartX = 400, TowerSpeed = 277.5, TowerEndX = 1600, TowerHopsPerBeat = 2;
        public const double TowerBaseTilt = 0.4, TowerLostTiltBeats = 1, TowerReturnTiltBeats = 0.5;
        public const double MeilingFinaleLeadBeats = 16;
        public const double MeilingSoupStartBeat = 58, MeilingMainStartBeat = 126, MeilingDessertStartBeat = 192;
        public const double TowerPathY = 330, TowerSampleBeats = 0.125, TowerTrackRadius = 170;
        public const double TowerPerfectRatio = 0.8, TowerGoodRatio = 0.5, TowerPathTailSeconds = 0.25;
        public const double TowerDistanceToleranceSquared = 1e-8;
        public const int TowerPathSegments = 192, TowerFoodKinds = 4;
        public const double TowerPlateGap = 40, TowerPlateSpan = 360;
        public static double TowerGap(int count) => count <= 1 ? 0 : System.Math.Min(TowerPlateGap,TowerPlateSpan/(count-1));
        public static (double height,double period) TowerWave(int plates) => plates == 5 ? (60,4) : plates == 8 ? (90,8.0/3) : (110,2);
        public static (double x,double y) TowerPathPosition(int plates,double relativeBeat,bool fromLeft)
        {
            var wave = TowerWave(plates);
            double x = TowerStartX+TowerSpeed*relativeBeat;
            return (fromLeft ? x : ScreenWidth-x,TowerPathY-wave.height*System.Math.Sin(2*System.Math.PI*relativeBeat/wave.period));
        }

        public const int MenuNightCount = 5;
        public const double MenuNightRadius = 724, MenuNightWidth = 925, MenuNightTop = 160, MenuNightBottom = 890;
        // Playable rows grow while the needle points at them; locked rows only lean toward it.
        public const double MenuNightIdleHeight = 132, MenuNightSelectedHeight = 236, MenuNightLockedHeight = 100, MenuNightLockedSelectedHeight = 124;
        public const double MenuNightGapMin = 14, MenuNightGapMax = 22;
        public const double MenuNightRowStep = 0.04, MenuNightEnterSeconds = 0.4, MenuNightNeedleTitleAt = 1.2;
        public const double MenuNightNeedleSeconds = 0.5, MenuNightArrivalSeconds = 0.25;
        public const double MenuAdvanceLimit = 1.0/30, MenuClockSeconds = 1.5, MenuClockSwapAt = 0.2, MenuClockRevealAt = 0.95;
        public const double MenuClockSweepEnd = 1.4, MenuClockEnterAt = 1.1, MenuFullTurn = 360;
        public const double MenuKnifeSeconds = 0.5, MenuKnifeStart = 0.02, MenuKnifeSwapAt = 0.15;
        public const double MenuKnifeExitAt = 0.32, MenuStoryRowAt = 0.28, MenuStoryRowStep = 0.04;
        public const double MenuStoryRowSeconds = 0.12, MenuStoryButtonsAt = 0.48, MenuStoryButtonsEnd = 0.6;
        public const double MenuCurtainSeconds = 0.8, MenuCurtainStart = 0.05, MenuCurtainClosedAt = 0.4;
        public const double MenuCurtainSwapAt = 0.42, MenuCurtainOpenAt = 0.45, MenuFadeSeconds = 0.25;
        public const double MenuButtonFlashSeconds = 0.15, MenuTileFlashSeconds = 0.1;
        public const double MenuKnifeFromX = 1250, MenuKnifeFromY = 195, MenuKnifeToX = -60, MenuKnifeToY = 350;
        public const double MenuCutWidth = 1320, MenuCutHeight = 1080, MenuCutUpperX = -330, MenuCutUpperY = -120;
        public const double MenuCutLowerX = -260, MenuCutLowerY = 170, MenuStoryTravel = 40;
        public const double MenuRimStartDegrees = 5, MenuRimTravelDegrees = 300, MenuRimArcDegrees = 47;
        public const double NowWindowBeats = 2, NowLeadBeats = 2, BeatsPerBar = 4, SmallStopBeats = 4;
        public const int SmallTimeStopMoodRecovery = 15, TidyScore = 150, TidyPlateCount = 4;
        public const double TidyLeadBeats = 2, TidyLaunchSpacingBeats = 0.5, TidyLaunchBeats = 0.5;
        public const double TidyAutoLeadBeats = 1, TidyAutoSpacingBeats = 0.25;
        public const double TidyCatchSeconds = 0.1, TidyTravelSeconds = 0.15, TidyStayBeats = 4, TidyFadeSeconds = 0.2;
        public const double RemovedPlateTravelSeconds = 0.3, RemovedPlateArc = 100;
        public const double TidyDriftPixels = 8, TidyDriftBeats = 4, TidyLaunchArc = 90;
        public const double TidyLeftFairyX = 330, TidyRightFairyX = 1600;
        public static readonly System.Collections.Generic.IReadOnlyList<(double x, double y)> TidyAirPlaces =
            System.Array.AsReadOnly(new[] { (430.0,430.0), (690.0,270.0), (1230.0,270.0), (1500.0,470.0) });
        public static readonly System.Collections.Generic.IReadOnlyList<(double x, double y)> TidyTablePlaces =
            System.Array.AsReadOnly(new[] { (690.0,800.0), (845.0,800.0), (1075.0,800.0), (1230.0,800.0) });
        public const double BowBeats = 6, FinaleTitleBeats = 4, FinaleFairyDelaySeconds = 0.4;
        public const int ConfettiBurstCount = 80, ConfettiContinuousCount = 100;
        public const int ConfettiCount = ConfettiBurstCount+ConfettiContinuousCount, ConfettiColorCount = 5;
        public const int ConfettiPhaseStride = 61; // Coprime to 100: visit every stratum without adjacent phases.
        public const double ConfettiFallMin = 260, ConfettiFallRange = 200, ConfettiCyclePadding = 40;
        public const double ConfettiDelaySeconds = 1.2, ConfettiSway = 28, ConfettiSwaySpeed = 0.8;
        public const double ConfettiTurnSpeed = 65, ConfettiFullTurn = 360;
        public const uint ConfettiSeed = 7, ConfettiSeedStep = 2654435761u;
        public const uint ConfettiHashMultiplier1 = 0x85ebca6bu, ConfettiHashMultiplier2 = 0xc2b2ae35u;
        public const double ConfettiUnit = 4294967296.0;
        public const int FinaleKnifeBonus = 100;
        public const int MaxKnives = 16, KnifeScore = 150, FinaleBonusMultiplier = 2;
        public const int FeastPlateCount = 12;
        public const double FeastLeadBeats = 2, FeastLaunchSpacingBeats = 0.125;
        public const double FeastTravelSeconds = 0.3, FeastServeBeats = 2;
        public const double FeastLeftFairyX = 190, FeastRightFairyX = 1730;
        public const double FeastLeftFallenX = 400, FeastRightFallenX = 1520;
        public const double FeastArcLift = 60;
        public const double ThrowCenterX = 960, ThrowCenterY = 520, ThrowHeight = 470;
        public const double ThrowArtSize = 1024, ThrowHandX = 900, ThrowHandY = 530;
        public const double KnifeOriginX = ThrowCenterX + (ThrowHandX-ThrowArtSize/2)*ThrowHeight/ThrowArtSize;
        public const double KnifeOriginY = ThrowCenterY + (ThrowHandY-ThrowArtSize/2)*ThrowHeight/ThrowArtSize;
        public const double KnifeThrowSeconds = 0.1, FeastKnifeBackoff = 62;
        public static readonly System.Collections.Generic.IReadOnlyList<(double x, double y)> FeastAirPlaces =
            System.Array.AsReadOnly(new[] { (250.0,400.0),(430.0,270.0),(610.0,400.0),(330.0,570.0),(700.0,240.0),(540.0,600.0),
                (1220.0,240.0),(1310.0,420.0),(1490.0,270.0),(1670.0,400.0),(1390.0,600.0),(1590.0,580.0) });
        public static readonly System.Collections.Generic.IReadOnlyList<(double x, double y)> FeastTablePlaces =
            System.Array.AsReadOnly(new[] { (580.0,772.0),(590.0,838.0),(735.0,838.0),(680.0,772.0),(780.0,772.0),(885.0,842.0),
                (1035.0,842.0),(1140.0,772.0),(1185.0,838.0),(1340.0,772.0),(1240.0,772.0),(1330.0,838.0) });
        public static readonly System.Collections.Generic.IReadOnlyList<double> FeastAutoBeats =
            System.Array.AsReadOnly(new[] { 1.0,2,3,4,5,6,6.25,6.5,6.75,7,7.25,7.5 });
        public static readonly System.Collections.Generic.IReadOnlyList<int> FeastAutoOrder =
            System.Array.AsReadOnly(new[] { 0,6,1,7,2,8,3,9,4,10,5,11 });
        public const double FinaleKnifeExitMargin = 180, FinaleKnifeFlightSeconds = 0.3;
        public const double MenuWidth = 2340, MenuHeight = 1080, MenuSafePadding = 24;
        public const double ResultInputDelaySeconds = 0.5;
        public const double StoryInputDelaySeconds = 0.3;
        public const int HowToPageCount = 3;
        public const int AchievementTimeStopCount = 2;
        public const int DefaultChargeCombo = 6;
        public const int HappyMood = 80;
        public const double WatchRiseSeconds = 0.2, WatchDrainSeconds = 0.3, WatchSettleSeconds = 0.5;
        public const double WatchIdleWave = 2, WatchRiseWave = 6, WatchWaveSpeed = 2, WatchRearWaveOffset = 3;
        public const double WatchLiquidRadius = 58, WatchParticleTravel = 100, WatchParticleSpeed = 12, WatchParticleSpacing = 17;
        public const double WatchBurstExpansion = 0.5;
        public const double WatchGlowBeats = 2, WatchGlowMinimum = 0.65, WatchChargeFlashSeconds = 0.3;
        public const int PinchMood = 30, TimeStopMoodRecovery = 30;
        public const double AnticipationBeats = 8, RecoverySmileBeats = 1;
        public const double FeverCutInBeats = 1, FeverFrozenBeats = 8;
        public const double FeverSectionBeats = FeverCutInBeats + FeverFrozenBeats;
        public const double WatchX = 960, WatchY = 480, WatchTargetRadius = 110, WatchHitRadius = 170;
        public const double WatchLeadBeats = 4, BonusLeadBeats = 2;
        public const double SecondsPerMinute = 60;
        public const double MillisecondsPerSecond = 1000;
        public const double SongTimeMaxDrift = 0.05, SongTimeCorrectionRatio = 0.1;
        public const double TableWidth = 420, TableHeight = 260;
        public const double HalfBeat = 0.5, BeatTolerance = 0.000001, FeverRecoveryBeats = 6;
        public const double ScreenWidth = 1920, ScreenHeight = 1080;
        public const double NoteLeadBeats = 4, ApproachRadius = 270, TargetRadius = 72, HitRadius = 130;
        public const double PerfectWindow = 0.08, GoodWindow = 0.18, MissWindow = 0.25;
        public const int InitialMood = 100, DishMissPenalty = 5, CirnoMissPenalty = 15;
        public const int PerfectScore = 300, GoodScore = 200;
        public const double HoldBeats = 2, DishLeadBeats = 6, StumbleLeadBeats = 2;
        public const double FloorY = 960, WindowX = 175, WindowY = 460, TasselX = 344, TasselY = 735;
        public const double DishMinX = 300, DishMaxX = 1620, DishMinY = 250, DishMaxY = 800;
        public const double TableX = 960, TableY = 640;
        // Chart drafting only: these do not change judgment or gameplay rules.
        public const int DraftSamplesPerBeat = 4, DraftBonusCount = 10, DraftBonusMinCount = 8;
        public const int DraftFlowMinNotes = 3, DraftFlowSteps = 4;
        public const double DraftStrongAccent = 0.6, DraftMinTravel = 300, DraftMaxTravel = 700;
        public const double DraftFlowRadius = 250, DraftLeftCircleX = 550, DraftRightCircleX = 1370, DraftCircleY = 500;
        public const double DraftBonusRadius = 240;
        public const double DraftOnBeatBonus = 0.1;
        // Provisional motion values, in logical screen pixels (origin at upper left).
        public const double FairyOffscreenMargin = 120, FairyWalkY = FloorY;
        public const double FairyStumbleOffset = 260, FairyStumbleMinX = 120, FairyStumbleMaxX = 1800;
        // Walk art: canvas 1024, foot line y=960, palm (700,520), rendered height 300.
        // Relative to the centered foot anchor: (700-512)*300/1024, (960-520)*300/1024.
        public const double FairyHandHeight = 128.90625, FairyHandForward = 55.078125;
        public const double WalkHopsPerBeat = 2, WalkFramesPerBeat = 2;
        public const int WalkFrameCount = 2;
        public const double AppetizerStartBeat = 16, SoupStartBeat = 64, MainStartBeat = 160, DessertStartBeat = 256;
        public const double PlateArcHeight = 240, ParabolaScale = 4;
        public const double CirnoStartX = -120, CirnoStartY = -120;
        public const double CirnoWindowOffsetX = 0, CirnoWindowOffsetY = 0, FrostBeats = 2;
        public const double DefaultBpm = 146, DefaultOffsetSeconds = 0.403;
        public const int DefaultLengthBeats = 284;
        public const int ResumeCountdownCount = 3;
        public const double ResumeCountdownStepSeconds = 0.8;
        public const double CountdownToleranceSeconds = 1e-9;
        public const double GoodAccuracyWeight = 0.6, RankS = 0.95, RankA = 0.85, RankB = 0.70;
        public const int DefaultCalibrationMs = 0, MinCalibrationMs = -300, MaxCalibrationMs = 300, CalibrationStepMs = 10;
        public const double CalibrationBpm = 146, CalibrationMaxDistanceBeats = 0.5;
        public const int CalibrationTapCount = 8;
        public const double SuccessFlashSeconds = 0.12, PunishmentSeconds = 1;
    }
}
