#nullable enable
using System;
using System.Collections.Generic;

namespace Sakuya.Game
{
    // reference/web/src/config.ts の全 export。単位は秒・仮想 px。
    // TypeScript のオブジェクトは入れ子のクラス、配列は読み取り専用で表す。
    // 計算用の数値は double。個数・添字・回数とループ用の Zero / One だけ int。
    // 乱数の初期シードは32ビットのビット演算に合わせて uint。
    public static class Config
    {
        public const int Zero = 0;
        public const int One = 1;
        public const double MillisecondsPerSecond = 1000d;
        public const double FullCircle = Math.PI * 2d;
        public const double ClockStartAngle = -Math.PI / 2d;
        public const double VirtualWidth = 360d;
        public const double VirtualHeight = 640d;
        public const double FixedStep = 1d / 60d;
        public const int MaxStepsPerFrame = 5;
        public const double TapSlop = 10d;
        public const double LongPressSeconds = 0.25d;
        public const double GaugeMax = 100d;
        public const double GaugeStart = 60d;
        // 旧停止方式の値。一筆書きでは時間による消費に使わない。
        public const double GaugeStopDrain = 12d;
        public const double GaugeMinToStop = 10d;
        public const double NormalScale = 0.7d;
        public const double NightDuration = 90d;
        public const double MoodStart = 100d;
        public const double MoodMax = 100d;
        public const uint DefaultRngSeed = 1u;
        public static class Layout
        {
            public static class Hud
            {
                public const double X = 0d;
                public const double Y = 0d;
                public const double Width = 360d;
                public const double Height = 56d;
            }
            public static class Room
            {
                public const double X = 0d;
                public const double Y = 56d;
                public const double Width = 360d;
                public const double Height = 464d;
            }
            public static class Window
            {
                public const double X = 30d;
                public const double Y = 93d;
                public const double Width = 80d;
                public const double Height = 208d;
            }
            public static class WindowPane
            {
                public const double X = 35d;
                public const double Y = 98d;
                public const double Width = 70d;
                public const double Height = 198d;
            }
            public static class Mistress
            {
                public const double X = 180d;
                public const double Y = 300d;
                public const double Radius = 36d;
                public const double LabelY = 303d;
            }
            public static class Chair
            {
                public const double X = 139d;
                public const double Y = 255d;
                public const double Width = 82d;
                public const double Height = 92d;
            }
            public static class Cupboard
            {
                public const double X = 235d;
                public const double Y = 125d;
                public const double Width = 105d;
                public const double Height = 100d;
            }
            public static readonly IReadOnlyList<LayoutSlotsEntry> Slots = Array.AsReadOnly(new LayoutSlotsEntry[]
            {
                new LayoutSlotsEntry(265d, 165d),
                new LayoutSlotsEntry(309d, 165d),
                new LayoutSlotsEntry(265d, 195d),
                new LayoutSlotsEntry(309d, 195d),
            });
            public const double SlotRadius = 14d;
            public static class Shelf
            {
                public const double X = 235d;
                public const double Y = 180d;
                public const double Width = 105d;
                public const double Height = 4d;
            }
            public const double FloorY = 500d;
            public static class Clock
            {
                public const double X = 302d;
                public const double Y = 574d;
                public const double Radius = 44d;
                public const double GaugeRadius = 48d;
            }
            public static class ClockCrown
            {
                public const double X = 294d;
                public const double Y = 521d;
                public const double Width = 16d;
                public const double Height = 9d;
            }
            public static readonly IReadOnlyList<LayoutClockHandsEntry> ClockHands = Array.AsReadOnly(new LayoutClockHandsEntry[]
            {
                new LayoutClockHandsEntry(302d, 550d),
                new LayoutClockHandsEntry(302d, 574d),
                new LayoutClockHandsEntry(318d, 583d),
            });
            public static class Credit
            {
                public const double X = 131d;
                public const double Y = 632d;
            }
            public static class NightProgress
            {
                public const double X = 0d;
                public const double Y = 52d;
                public const double Width = 360d;
                public const double Height = 4d;
            }
        }
        public static class Draw
        {
            public const double LineWidth = 2d;
            public const double ClockLineWidth = 4d;
            public const double LabelFontSize = 13d;
            public const double CreditFontSize = 9d;
        }
        public static class Colors
        {
            public const string Black = "#000000";
            public const string Room = "#35131e";
            public const string Hud = "#160e15";
            public const string Controls = "#1c111b";
            public const string WindowFrame = "#bb9467";
            public const string Window = "#b8bacc";
            public const string Curtain = "#8b2239";
            public const string Chair = "#643148";
            public const string Mistress = "#d6b6d7";
            public const string Text = "#f4e5e9";
            public const string PanelFallback = "#cbd2d5";
            public const string Cupboard = "#654133";
            public const string Slot = "#b48e75";
            public const string Floor = "#b37c69";
            public const string Clock = "#302b38";
            public const string Gold = "#d4b37a";
            public const string ClockStopped = "#547a91";
            public const string ClockDisabled = "#777777";
        }
        public const double DishWarning = 0.8d;
        public const double DishBreakMood = 8d;
        public const double Gravity = 900d;
        public const double DishUpMin = 150d;
        public const double DishUpMax = 650d;
        public const double DishSpreadX = 240d;
        public const double DishSpreadJitter = 50d;
        public const double DishRadius = 14d;
        public const double DishStorageTime = 2d;
        public const double FlickSampleTime = 0.1d;
        public const double FlickGlideTime = 0.18d;
        public const double Half = 0.5d;
        public const double DishApexMinY = 70d;
        public static class MaidRoute
        {
            public const double LeftX = -40d;
            public const double RightX = 400d;
            public const double MinY = 120d;
            public const double MaxY = 440d;
            public const double MinVisibleX = 20d;
            public const double MaxVisibleX = 340d;
        }
        public const double MaidRestMin = 1d;
        public const double MaidRestMax = 3d;
        public const double MaidServeTime = 0.6d;
        public const double MaidSpillTime = 1d;
        public static class HeadSeat
        {
            public const double X = 180d;
            public const double Y = 346d;
        }
        public const double RemiliaEatTime = 4d;
        public const double MaidServeOffset = 34d;
        public const double TableBackY = 331d;
        public const double MaidFlySpeed = 70d;
        public const double MaidTargetReach = 6d;
        public static class Maid
        {
            public const double Radius = 12d;
            public const double FallenHeight = 6d;
            public const double WarningOffset = 30d;
            public const double Wobble = 0.25d;
            public const double WobbleSpeed = 18d;
        }
        public static class Rng
        {
            public const double Multiplier = 1664525d;
            public const double Increment = 1013904223d;
            public const double Range = 4294967296d;
        }
        public static class DebugDish
        {
            public const int Count = 3;
            public const int Taps = 3;
            public const double Width = 80d;
            public const double Height = 56d;
        }
        public const double SunWarning = 1d;
        public const double SunOpenTime = 3d;
        public const double SunFailMood = 25d;
        public static class SunDraw
        {
            public const double Wobble = 3d;
            public const double WobbleSpeed = 18d;
            public const double WarningFont = 24d;
            public const double WarningOffset = 12d;
            public static class Aya
            {
                public const double X = 30d;
                public const double Y = 218d;
                public const double Width = 80d;
                public const double Height = 80d;
            }
            public static class Glass
            {
                public const double X = 35d;
                public const double Y = 98d;
                public const double Width = 70d;
                public const double Height = 198d;
            }
            public static class Focus
            {
                public const double X = 70d;
                public const double Y = 250d;
                public const double Start = 70d;
                public const double End = 30d;
                public const double Corner = 0.25d;
                public const double LineWidth = 2d;
                public const string Color = "#fff";
            }
            public const double FlashTime = 1.2d;
            public const double FadeTime = 0.4d;
            public const double OverlayTime = 0.25d;
            public const double OverlayAlpha = 0.8d;
            public static class Scoop
            {
                public const double X = 70d;
                public const double Y = 82d;
                public const double Font = 18d;
            }
            public const double NoiseTime = 0.05d;
            public const double ClickHz = 3000d;
            public const double ClickTime = 0.02d;
        }
        public const double PerfectThreshold = 0.35d;
        public const double ShoshaThreshold = 0.9d;
        public static class JudgeMultipliers
        {
            public const double Perfect = 3d;
            public const double Shosha = 2d;
            public const double Normal = 1d;
        }
        public static class TroubleScores
        {
            public const double Dish = 100d;
            public const double Sun = 120d;
            public const double Marisa = 150d;
            public const double Chandelier = 150d;
        }
        public const double ComboIncrement = 0.5d;
        public const double WindHintDuration = 5d;
        public static readonly IReadOnlyList<TroubleScheduleEntry> TroubleSchedule = Array.AsReadOnly(new TroubleScheduleEntry[]
        {
            new TroubleScheduleEntry(10d, "dish", 2, 0, null),
            new TroubleScheduleEntry(18d, "sun", null, null, null),
            new TroubleScheduleEntry(20d, "dish", 3, 1, null),
            new TroubleScheduleEntry(23d, "visitor", null, null, 0),
            new TroubleScheduleEntry(28d, "sun", null, null, null),
            new TroubleScheduleEntry(30d, "dish", 3, 2, null),
            new TroubleScheduleEntry(33d, "reimu", null, null, null),
            new TroubleScheduleEntry(36d, "dish", 3, 0, null),
            new TroubleScheduleEntry(36d, "dish", 2, 1, null),
            new TroubleScheduleEntry(39d, "visitor", null, null, 1),
            new TroubleScheduleEntry(44d, "sun", null, null, null),
            new TroubleScheduleEntry(46d, "dish", 4, 2, null),
            new TroubleScheduleEntry(52d, "dish", 3, 0, null),
            new TroubleScheduleEntry(52d, "dish", 3, 2, null),
            new TroubleScheduleEntry(55d, "visitor", null, null, 2),
            new TroubleScheduleEntry(60d, "sun", null, null, null),
            new TroubleScheduleEntry(62d, "dish", 4, 1, null),
            new TroubleScheduleEntry(64d, "reimu", null, null, null),
            new TroubleScheduleEntry(66d, "dish", 4, 0, null),
            new TroubleScheduleEntry(66d, "dish", 3, 2, null),
            new TroubleScheduleEntry(70d, "visitor", null, null, 3),
            new TroubleScheduleEntry(74d, "sun", null, null, null),
            new TroubleScheduleEntry(76d, "dish", 5, 1, null),
            new TroubleScheduleEntry(79d, "dish", 4, 0, null),
            new TroubleScheduleEntry(79d, "dish", 3, 2, null),
        });
        public const double ScoreMessageTime = 0.8d;
        public static class HudDraw
        {
            public static class Mood
            {
                public const double X = 35d;
                public const double Y = 22d;
                public const double Width = 136d;
                public const double Height = 12d;
            }
            public static class Score
            {
                public const double X = 292d;
                public const double Y = 26.5d;
            }
            public static class Message
            {
                public const double X = 180d;
                public const double Y = 76d;
            }
        }
        public const double ResultInputDelay = 0.8d;
        public const double ResultLineMood = 80d;
        public const int ResultLinePerfectCount = 3;
        public const int ResultLineBrokenDishes = 10;
        public static class ScreenButtons
        {
            public static class Start
            {
                public const double X = 90d;
                public const double Y = 548d;
                public const double Width = 180d;
                public const double Height = 59d;
            }
            public static class Retry
            {
                public const double X = 20d;
                public const double Y = 562d;
                public const double Width = 154d;
                public const double Height = 51d;
            }
            public static class Title
            {
                public const double X = 186d;
                public const double Y = 562d;
                public const double Width = 154d;
                public const double Height = 51d;
            }
        }
        public static class ScreenDraw
        {
            public const double CenterX = 180d;
            public const double TitleFont = 26d;
            public const double SubtitleFont = 15d;
            public const double HeadingY = 170d;
            public const double HeadingFont = 22d;
            public const double ScoreY = 204d;
            public const double ScoreFont = 28d;
            public const double CreditY = 632d;
            public const double RowY = 236d;
            public const double RowHeight = 21d;
            public const double LabelX = 58d;
            public const double ValueX = 302d;
            public const double BodyFont = 14d;
            public const double LineFont = 15d;
            public const double ButtonFont = 20d;
        }
        public static class Font
        {
            public const string Heading = "\"Shippori Mincho B1\", \"Hiragino Mincho ProN\", \"Yu Mincho\", serif";
            public const string Body = "\"Zen Kaku Gothic New\", \"Hiragino Sans\", \"Yu Gothic\", sans-serif";
            public const string HeadingFallback = "\"Hiragino Mincho ProN\", \"Yu Mincho\", serif";
            public const string BodyFallback = "\"Hiragino Sans\", \"Yu Gothic\", sans-serif";
            public const double HeadingWeight = 800d;
            public const double BodyWeight = 700d;
            public const string HeadingLoad = "800 27px \"Shippori Mincho B1\"";
            public const string BodyLoad = "700 14px \"Zen Kaku Gothic New\"";
            public const double Timeout = 3d;
        }
        public static class TextStyle
        {
            public const string Ink = "#4a0f1c";
            public static class Gold
            {
                public const string Shadow = "rgba(0, 0, 0, 0.55)";
                public const double ShadowOffsetY = 2d;
                public const double ShadowBlur = 3d;
                public const string Outline = "#2a1608";
                public const double OutlineRatio = 0.18d;
                public static readonly IReadOnlyList<TextStyleGoldStopsEntry> Stops = Array.AsReadOnly(new TextStyleGoldStopsEntry[]
                {
                    new TextStyleGoldStopsEntry(0d, "#fff3c4"),
                    new TextStyleGoldStopsEntry(0.45d, "#f6dc8e"),
                    new TextStyleGoldStopsEntry(1d, "#c9962f"),
                });
            }
            public static class Button
            {
                public const string Fill = "#fbf4e6";
                public const string Outline = "#4a0f1c";
                public const double OutlineRatio = 0.15d;
            }
        }
        public static class Art
        {
            public static class Background
            {
                public const double X = 0d;
                public const double Y = 0d;
                public const double Width = 360d;
                public const double Height = 540d;
            }
            public static class Mistress
            {
                public const double X = 105d;
                public const double Y = 188d;
                public const double Width = 150d;
                public const double Height = 150d;
            }
            public const double FairySize = 72d;
            public const double FairyBob = 2d;
            public const double FairyBobSpeed = 8d;
            public static class Curtain
            {
                public const double Right = 114d;
                public const double Y = 86d;
                public const double Width = 88d;
                public const double Height = 218d;
                public const double MinWidth = 14d;
            }
            public const double PlateSize = 28d;
            public const double ShelfPlateSize = 22d;
            public const double BrokenSize = 36d;
            public const double WarningSize = 28d;
            public const double DishWarningOffset = 44d;
            public static class SunWarning
            {
                public const double X = 70d;
                public const double Y = 100d;
            }
            public static class Watch
            {
                public const double X = 234d;
                public const double Y = 500d;
                public const double Width = 137d;
                public const double Height = 125d;
            }
            public static class Mood
            {
                public const double X = 10d;
                public const double Y = 10d;
                public const double Width = 170d;
                public const double Height = 36d;
            }
            public static class Score
            {
                public const double X = 236d;
                public const double Y = 8d;
                public const double Width = 112d;
                public const double Height = 37d;
            }
            public static class Controls
            {
                public const double X = 0d;
                public const double Y = 520d;
                public const double Width = 360d;
                public const double Height = 120d;
            }
            public static class Night
            {
                public const double X = 17d;
                public const double Y = 552d;
                public const double Width = 228d;
                public const double Height = 29d;
            }
            public static class Ribbon
            {
                public const double Width = 104d;
                public const double Height = 33d;
                public const double Rise = 16d;
                public const double Offset = 32d;
            }
            public static class Combo
            {
                public const double X = 55d;
                public const double Y = 51.5d;
                public const double Width = 250d;
                public const double Height = 81d;
            }
            public static class TitleBand
            {
                public const double X = 0d;
                public const double Y = 44d;
                public const double Width = 360d;
                public const double Height = 96d;
                public const string Clear = "rgba(12,4,12,0)";
                public const string Middle = "rgba(12,4,12,0.6)";
            }
            public static class TitleCenter
            {
                public const double X = 180d;
                public const double Y = 80d;
            }
            public static class SubtitleCenter
            {
                public const double X = 180d;
                public const double Y = 116d;
            }
            public static class Result
            {
                public const double X = 24d;
                public const double Y = 96d;
                public const double Width = 312d;
                public const double Height = 306d;
            }
            public static class ResultMistress
            {
                public const double X = 0d;
                public const double Y = 404d;
                public const double Width = 120d;
                public const double Height = 120d;
            }
            public static class ResultLine
            {
                public const double X = 112d;
                public const double Y = 432d;
                public const double Width = 180d;
                public const double Height = 76d;
                public const double Radius = 14d;
            }
            public static class ResultLineCenter
            {
                public const double X = 202d;
                public const double Y = 470d;
            }
            public const double ResultLineWidth = 156d;
            public const double ResultLineHeight = 21d;
            public const string ResultLineFill = "#fbf4e6";
            public const string ResultLineBorder = "#d4a548";
            public const double ResultLineBorderWidth = 2d;
            public static class ResultSakuya
            {
                public const double X = 322d;
                public const double Y = 540d;
                public const double Height = 130d;
            }
            public const string ResultLineInk = "#4a0f1c";
            public static class Loading
            {
                public const double X = 180d;
                public const double Y = 300d;
                public const double ProgressY = 330d;
            }
        }
        public static class Fx
        {
            public static class Brink
            {
                public const double ShadowRadius = 16d;
                public const double ShadowHeight = 5d;
                public const double ShadowPerfectRadius = 22d;
                public const string ShadowBlack = "rgba(0,0,0,0.35)";
                public const string ShadowRed = "rgba(226,69,106,0.6)";
                public const string Red = "#e2456a";
                public const double BlinkHz = 8d;
                public const double BlinkLow = 0.4d;
                public const double BlinkHigh = 0.9d;
                public const string White = "#fff";
                public const double ClockRadius = 54d;
                public const double ClockWidth = 4d;
                public const string Platinum = "#fff3c4";
                public const double RingWidthStart = 12d;
                public const double RingWidthEnd = 2d;
                public const double FlashTime = 0.12d;
                public const double FlashAlpha = 0.5d;
                public const double MessageX = 180d;
                public const double MessageY = 250d;
                public const double MessageFont = 34d;
                public const double MessageTime = 0.7d;
                public const double ShrinkTime = 0.1d;
                public const double MessageScale = 1.3d;
                public const double RibbonScale = 1.4d;
                public const double RibbonTime = 1.2d;
            }
            public const double StopFadeTime = 0.2d;
            public const double ResumeFadeTime = 0.15d;
            public const double RingTime = 0.35d;
            public const double RingRadius = 420d;
            public const double RingWidthStart = 6d;
            public const double RingWidthEnd = 1d;
            public const double RingAlpha = 0.8d;
            public const int ParticleCount = 8;
            public const double ParticleSpeed = 120d;
            public const double ParticleTime = 0.4d;
            public const double ParticleRadius = 2.5d;
            public const double ScoreTime = 0.4d;
            public const double GainTime = 0.8d;
            public const double GainRise = 16d;
            public const double GainX = 292d;
            public const double GainY = 58d;
            public const double GainFont = 20d;
            public const double BrokenTime = 0.6d;
            public const double ShakeTime = 0.2d;
            public const double ShakeSize = 4d;
            public const double ShakeSpeed = 95d;
            public const double ClockTime = 0.3d;
            public const double ClockSize = 3d;
            public const double ClockSpeed = 70d;
            public const double HotTime = 1d;
            public const double JumpTime = 0.4d;
            public const double JumpHeight = 12d;
            public const double GrumpyMood = 40d;
            public const double ComboTime = 1.2d;
            public const double HappyTime = 1.2d;
            public const int HappyCount = 2;
            public const string Dim = "rgba(20, 10, 30, 0.35)";
            public const string Hud = "rgba(28, 10, 16, 0.88)";
            public const string Panel = "#1c0a10";
            public const string Border = "#b8862f";
            public const string Gold = "#f6dc8e";
            public const string Blue = "#9fc3e6";
            public const string Mood = "#e2456a";
            public const string Ink = "#39201c";
            public const double ResultDim = 0.35d;
            public const double FailureDim = 0.6d;
            public static readonly IReadOnlyList<double> GrayWeights = Array.AsReadOnly(new double[]
            {
                0.299d,
                0.587d,
                0.114d,
            });
            public static readonly IReadOnlyList<double> BlueTint = Array.AsReadOnly(new double[]
            {
                0.68d,
                0.84d,
                1d,
            });
            public const int RgbaStride = 4;
            public const int GreenChannel = 1;
            public const int BlueChannel = 2;
        }
        public static class Sound
        {
            public const string StopTickPath = "audio/stop-tick.wav";
            public const double StopTickVolume = 0.6d;
            public const double StopTickFadeTime = 0.15d;
            public const double CutinHz = 80d;
            public const double CutinTime = 0.25d;
            public static readonly IReadOnlyList<double> WarningNotes = Array.AsReadOnly(new double[]
            {
                880d,
                660d,
            });
            public const double WarningTime = 0.08d;
            public const double PerfectHz = 1568d;
            public const double PerfectTime = 0.25d;
            public static readonly IReadOnlyList<double> PlateNotes = Array.AsReadOnly(new double[]
            {
                1320d,
                1760d,
            });
            public const double PlateTime = 0.06d;
            public const double PlateGap = 0.04d;
            public const double Semitones = 12d;
            public const double MaxPitchStep = 12d;
            public const double CurtainTime = 0.18d;
            public const double CurtainHz = 1800d;
            public const double CurtainQ = 0.8d;
            public static readonly IReadOnlyList<double> FanfareNotes = Array.AsReadOnly(new double[]
            {
                523d,
                659d,
                784d,
                1047d,
            });
            public const double FanfareTime = 0.09d;
            public const double FanfareGap = 0.08d;
            public static class Button
            {
                public static readonly IReadOnlyList<double> Notes = Array.AsReadOnly(new double[]
                {
                    1568d,
                    2093d,
                });
                public const double Gap = 0.03d;
                public const double Time = 0.35d;
                public const double Volume = 0.25d;
                public const double UpperVolumeRatio = 0.6d;
            }
            public static class BundleTwo
            {
                public const int Count = 2;
                public static readonly IReadOnlyList<double> Notes = Array.AsReadOnly(new double[]
                {
                    784d,
                    988d,
                    1175d,
                });
                public const double Gap = 0.07d;
                public const double Time = 0.35d;
                public const double Volume = 0.22d;
                public const double AccentHz = 2349d;
                public const double AccentDelay = 0.21d;
                public const double AccentTime = 0.4d;
                public const double AccentVolume = 0.12d;
            }
            public static class BundleMany
            {
                public static readonly IReadOnlyList<double> Notes = Array.AsReadOnly(new double[]
                {
                    523d,
                    587d,
                    659d,
                    698d,
                    784d,
                    880d,
                    988d,
                    1047d,
                    1175d,
                    1319d,
                    1397d,
                    1568d,
                    1760d,
                    1976d,
                    2093d,
                });
                public const double Gap = 0.035d;
                public const double Time = 0.25d;
                public const double Volume = 0.18d;
                public static readonly IReadOnlyList<double> Chord = Array.AsReadOnly(new double[]
                {
                    1047d,
                    1319d,
                    1568d,
                    2093d,
                });
                public const double ChordDelay = 0.55d;
                public const double ChordTime = 0.9d;
                public const double ChordVolume = 0.1d;
                public const double TremoloHz = 6d;
                public const double TremoloDepth = 0.25d;
            }
            public static class ResultSuccess
            {
                public static readonly IReadOnlyList<double> Notes = Array.AsReadOnly(new double[]
                {
                    784d,
                    659d,
                    1047d,
                    1175d,
                    988d,
                    784d,
                    1047d,
                });
                public const double Beat = 0.18d;
                public const double LastBeats = 2d;
                public const double Volume = 0.2d;
                public const double OvertoneRatio = 2d;
                public const double OvertoneVolume = 0.06d;
                public static readonly IReadOnlyList<double> Chord = Array.AsReadOnly(new double[]
                {
                    1319d,
                    1568d,
                });
            }
            public static class ResultFailure
            {
                public static readonly IReadOnlyList<double> Notes = Array.AsReadOnly(new double[]
                {
                    659d,
                    622d,
                    587d,
                    554d,
                });
                public const double Time = 0.32d;
                public const double Volume = 0.14d;
                public const double LowpassHz = 1200d;
                public const double VibratoHz = 5d;
                public const double VibratoDepth = 8d;
                public const double BassGap = 0.1d;
                public const double BassHz = 131d;
                public const double BassTime = 0.8d;
                public const double BassVolume = 0.25d;
            }
            public const double Volume = 0.055d;
            public const double Floor = 0.0001d;
            public const double ClickTime = 0.025d;
            public const double StopHz = 1800d;
            public const double ResumeHz = 1200d;
            public const double NoiseTime = 0.12d;
            public const double NoiseHz = 2400d;
            public const double NoiseQ = 0.8d;
            public const double NoiseSeed = 19d;
            public const double NoteTime = 0.12d;
            public const double NoteGap = 0.09d;
            public static readonly IReadOnlyList<double> Notes = Array.AsReadOnly(new double[]
            {
                660d,
                990d,
            });
        }
        public const double StrokeInkPerPx = 0.1d;
        public const double StrokeReach = 28d;
        public const double StopPlanTime = 3d;
        public const double DashSpeed = 700d;
        public const double DashMinTime = 0.45d;
        public const double DashMaxTime = 1.4d;
        public static class StrokeBounds
        {
            public const double MinX = 20d;
            public const double MaxX = 340d;
            public const double MinY = 90d;
            public const double MaxY = 500d;
        }
        public const double CutinTime = 0.9d;
        public static class Cutin
        {
            public const double EnterTime = 0.2d;
            public const double ExitTime = 0.7d;
            public const double Drift = 12d;
            public const double Travel = 600d;
            public const double X = 180d;
            public const double Y = 300d;
            public const double Angle = -12d;
            public const double Degrees = 180d;
            public const double Width = 720d;
            public const double Height = 210d;
            public const double Border = 3d;
            public const string Color = "#4a0f1c";
            public const string Gold = "#d4a548";
            public const double FigureX = 95d;
            public const double FigureY = 105d;
            public const double FigureHeight = 330d;
            public const double FigureWidth = 220d;
            public const double TextX = -92d;
            public const double TextY = 40d;
            public const double Font = 28d;
        }
        public static class StrokeCurtain
        {
            public const double MinX = 26d;
            public const double MaxX = 114d;
            public const double MinY = 86d;
            public const double MaxY = 304d;
        }
        public static class StrokeDraw
        {
            public const string Color = "#f6dc8e";
            public const double Width = 4d;
            public const string White = "#ffffff";
            public const double RingWidth = 2d;
            public const double RingRadius = 22d;
            public const double WarningTime = 1d;
            public const string WarningColor = "#e2456a";
            public const double BlinkHz = 8d;
            public const double SparkInterval = 0.03d;
            public const int SparkCount = 2;
            public const double SparkTime = 0.3d;
            public const double SparkSpeed = 90d;
            public const double SparkRadius = 2d;
            public const double OrbRadius = 7d;
            public const string OrbColor = "#fff3c4";
            public const double Glow = 18d;
            public const double BarY = 58d;
            public const double BarHeight = 4d;
        }
        public static class StrokeSound
        {
            public const double Interval = 0.05d;
            public const double PenTime = 0.025d;
            public const double PenHz = 2400d;
            public const double PenVolume = 0.12d;
            public const double Q = 0.8d;
            public const double DashTime = 0.25d;
            public const double DashHz = 700d;
            public const double DashEndHz = 5000d;
        }
        public static class SakuyaDraw
        {
            public const double Width = 96d;
            public const double Height = 132d;
            public const double FrameTime = 0.07d;
            public const double TrailInterval = 0.05d;
            public const double TrailTime = 0.25d;
            public const double TrailAlpha = 0.45d;
        }
        public const double DegreesPerTurn = 360d;
        public const double HalfTurnDegrees = 180d;
        public const double WindStartRadius = 60d;
        public const double WindDeadRadius = 12d;
        public const double WindPerTurn = 8d;
        public const double WindMaxTurnsPerSec = 3d;
        public const double WindClickDegrees = 30d;
        public const double WindTapCancelDegrees = 30d;
        public static class WindDraw
        {
            public const double Radius = 52d;
            public const int Teeth = 12;
            public const double ToothDepth = 3d;
            public const double ToothWidth = 0.25d;
            public const double LineWidth = 1d;
            public const int ParticleCount = 2;
            public const double ParticleTime = 0.3d;
            public const double ParticleSpeed = 45d;
            public const double ParticleRadius = 1.5d;
            public const double ParticleSpread = 0.3d;
        }
        public static class WindSound
        {
            public const double ClickHz = 2200d;
            public const double ClickTime = 0.02d;
            public const double ClickVolume = 0.25d;
            public const double FullHz = 1760d;
            public const double FullTime = 0.15d;
        }
        public static readonly IReadOnlyList<MaidStartsEntry> MaidStarts = Array.AsReadOnly(new MaidStartsEntry[]
        {
            new MaidStartsEntry(-40d, 380d, 1d, MaidPhase.Carry, 0d, EntrySide.Left),
            new MaidStartsEntry(400d, 285d, -1d, MaidPhase.Rest, 1.5d, EntrySide.Right),
            new MaidStartsEntry(-40d, 285d, 1d, MaidPhase.Rest, 3d, EntrySide.Left),
        });
        public static readonly IReadOnlyList<Visitor> Visitors = Array.AsReadOnly(new Visitor[]
        {
            Visitor.Meiling,
            Visitor.Flandre,
            Visitor.Marisa,
        });
        public const double MeilingWalkTime = 2d;
        public const int MeilingDishes = 8;
        public const double MeilingSpreadX = 300d;
        public const double MeilingSpeedUpMin = 360d;
        public const double MeilingSpeedUpMax = 540d;
        public const double MeilingScore = 200d;
        public static class Meiling
        {
            public const double DishY = 440d;
            public const double StartX = 400d;
            public const double MinX = 120d;
            public const double MaxX = 240d;
            public const double FeetY = 476d;
            public const double WarningY = 372d;
            public const double CarryWidth = 80d;
            public const double CarryHeight = 101d;
            public const double TripSize = 100d;
            public const double TripTime = 1.2d;
            public const double FadeTime = 0.4d;
        }
        public const double MarisaWarning = 1d;
        public const double MarisaSpeed = 140d;
        public const double MarisaReach = 36d;
        public const double MarisaEscapeMood = 12d;
        public static class Marisa
        {
            public const double StartX = 70d;
            public const double StartY = 200d;
            public const double EndX = 400d;
            public const double EndY = 150d;
            public const double EscapeX = 380d;
            public const double Amplitude = 18d;
            public const double Period = 0.8d;
            public const double Size = 84d;
            public const double CaughtTime = 0.6d;
            public const double StarSize = 16d;
            public static readonly IReadOnlyList<MarisaStarsEntry> Stars = Array.AsReadOnly(new MarisaStarsEntry[]
            {
                new MarisaStarsEntry(42d, 140d),
                new MarisaStarsEntry(100d, 180d),
                new MarisaStarsEntry(50d, 250d),
            });
            public const int RecoveredCount = 2;
        }
        public const double FlanWarning = 1.6d;
        public const double ChandelierGravity = 160d;
        public const double ChandelierFailMood = 20d;
        public const double ChandelierLoopDegrees = 300d;
        public const double ChandelierRehangTime = 8d;
        public static class Chandelier
        {
            public const double X = 180d;
            public const double Y = 108d;
            public const double Size = 84d;
            public const double ChainY = 56d;
            public const double FailY = 250d;
            public const double DeadRadius = 8d;
            public const double ReturnTime = 0.4d;
            public const double RingRadius = 48d;
            public const int BrokenCount = 3;
            public const double BrokenSpread = 24d;
        }
        public static class Flan
        {
            public const double StartX = -40d;
            public const double TargetX = 140d;
            public const double EndX = 400d;
            public const double Y = 120d;
            public const double Size = 72d;
            public const double ExitTime = 1d;
            public const double WarningY = 66d;
        }
        public const double ReimuWarning = 1.2d;
        public const double ReimuTime = 14d;
        public static class Reimu
        {
            public const double X = 52d;
            public const double FeetY = 500d;
            public const double Width = 60d;
            public const double Height = 90d;
            public const double FadeTime = 0.5d;
            public const int Count = 2;
            public const double StopGap = 4d;
            public const string Color = "#d23a3a";
            public const double Alpha = 0.5d;
            public const double LineWidth = 6d;
            public const double Glow = 12d;
            public const double OfudaGap = 36d;
            public const double OfudaWidth = 12d;
            public const double OfudaHeight = 29d;
            public const string BubbleColor = "#fbf4e6";
            public const double BubbleX = 20d;
            public const double BubbleY = 378d;
            public const double BubbleWidth = 180d;
            public const double BubbleHeight = 26d;
            public const double Font = 12d;
            public const int SparkCount = 6;
            public const double SparkTime = 0.3d;
            public const double SparkSpeed = 100d;
            public const double SparkRadius = 2d;
            public const double HitHz = 1200d;
            public const double HitTime = 0.05d;
        }
        public static readonly IReadOnlyList<BarrierCandidatesEntry> BarrierCandidates = Array.AsReadOnly(new BarrierCandidatesEntry[]
        {
            new BarrierCandidatesEntry(new Point(140d, 90d), new Point(140d, 330d)),
            new BarrierCandidatesEntry(new Point(220d, 250d), new Point(360d, 250d)),
            new BarrierCandidatesEntry(new Point(20d, 380d), new Point(200d, 380d)),
            new BarrierCandidatesEntry(new Point(250d, 330d), new Point(250d, 500d)),
        });
        public static readonly IReadOnlyList<FoodKind> FoodKinds = Array.AsReadOnly(new FoodKind[]
        {
            FoodKind.Steak,
            FoodKind.Cake,
            FoodKind.Soup,
            FoodKind.Salad,
        });
        public static class FoodDraw
        {
            public const double Width = 36d;
            public const double PlateHeight = 16d;
        }
        public static class Candelabra
        {
            public const double SourceWidth = 99d;
            public const double SourceHeight = 160d;
            public static readonly IReadOnlyList<CandelabraPlacementsEntry> Placements = Array.AsReadOnly(new CandelabraPlacementsEntry[]
            {
                new CandelabraPlacementsEntry(128d, 378d, 46d),
                new CandelabraPlacementsEntry(232d, 378d, 46d),
                new CandelabraPlacementsEntry(104d, 452d, 62d),
                new CandelabraPlacementsEntry(256d, 452d, 62d),
            });
            public static readonly IReadOnlyList<CandelabraFlamesEntry> Flames = Array.AsReadOnly(new CandelabraFlamesEntry[]
            {
                new CandelabraFlamesEntry(0.17d, 0.07d),
                new CandelabraFlamesEntry(0.5d, 0.03d),
                new CandelabraFlamesEntry(0.83d, 0.07d),
            });
            public static class Glow
            {
                public const double RadiusRatio = 0.22d;
                public const double Amplitude = 0.12d;
                public const double MinPeriod = 2.1d;
                public const double MaxPeriod = 3.3d;
                public const double PhaseStep = 0.37d;
                public const string Center = "rgba(255, 200, 110, 0.55)";
                public const string Edge = "rgba(255, 200, 110, 0)";
            }
            public static class Fallback
            {
                public const string Color = "#d4b37a";
                public const double LineWidth = 1d;
                public const double BaseLeft = 0.25d;
                public const double BaseRight = 0.75d;
                public const double BranchY = 0.5d;
                public const double CandleTop = 0.14d;
            }
        }
        public static class Remilia
        {
            public const double ShockTime = 1d;
            public const double EatInterval = 0.5d;
            public const double HappyTime = 1.2d;
            public const double JumpTime = 0.4d;
            public const double JumpHeight = 12d;
            public const double GrumpyMood = 40d;
        }
        public const string Title = "時を止めろ！咲夜ちゃん！";
        public const string Subtitle = "〜 紅魔館のドタバタ晩餐会 〜";
        public static class ControlsDraw
        {
            public static class Groove
            {
                public const double X = 48d;
                public const double Y = 564d;
                public const double Width = 166d;
                public const double Height = 7d;
            }
            public const string NightStart = "#2b2950";
            public const string NightEnd = "#d4a548";
            public const string Tip = "#fff3c4";
            public const double TipRadius = 3d;
            public const double MarkerHeight = 4d;
            public const double MarkerHalfWidth = 3d;
            public const string MarkerPassed = "#655332";
            public static class Hint
            {
                public const double X = 131d;
                public const double Y = 601d;
                public const double MaxWidth = 228d;
            }
            public static class Face
            {
                public const double X = 32d;
                public const double Y = 601d;
                public const double Radius = 13d;
                public const double BorderWidth = 1.5d;
            }
            public static class Next
            {
                public const double X = 52d;
                public const double Y = 601d;
            }
            public static class Visitors
            {
                public static class Meiling
                {
                    public const string Name = "美鈴";
                    public const string Image = "meiling-carry.png";
                    public const double X = 0.52d;
                    public const double Y = 0.2d;
                    public const double Radius = 0.14d;
                }
                public static class Flandre
                {
                    public const string Name = "フラン";
                    public const string Image = "flandre-fly.png";
                    public const double X = 0.39d;
                    public const double Y = 0.29d;
                    public const double Radius = 0.12d;
                }
                public static class Marisa
                {
                    public const string Name = "魔理沙";
                    public const string Image = "marisa-fly.png";
                    public const double X = 0.29d;
                    public const double Y = 0.29d;
                    public const double Radius = 0.12d;
                }
                public static class Reimu
                {
                    public const string Name = "霊夢";
                    public const string Image = "reimu.png";
                    public const double X = 0.5d;
                    public const double Y = 0.18d;
                    public const double Radius = 0.16d;
                }
            }
        }

        public readonly struct LayoutSlotsEntry
        {
            public double X { get; }
            public double Y { get; }
            public LayoutSlotsEntry(double x, double y)
            {
                X = x;
                Y = y;
            }
        }

        public readonly struct LayoutClockHandsEntry
        {
            public double X { get; }
            public double Y { get; }
            public LayoutClockHandsEntry(double x, double y)
            {
                X = x;
                Y = y;
            }
        }

        public readonly struct TroubleScheduleEntry
        {
            public double Time { get; }
            public string Kind { get; }
            public int? Count { get; }
            public int? MaidIndex { get; }
            public int? VisitorIndex { get; }
            public TroubleScheduleEntry(double time, string kind, int? count, int? maidIndex, int? visitorIndex)
            {
                Time = time;
                Kind = kind;
                Count = count;
                MaidIndex = maidIndex;
                VisitorIndex = visitorIndex;
            }
        }

        public readonly struct TextStyleGoldStopsEntry
        {
            public double Offset { get; }
            public string Color { get; }
            public TextStyleGoldStopsEntry(double offset, string color) { Offset = offset; Color = color; }
        }

        public readonly struct MaidStartsEntry
        {
            public double X { get; }
            public double Y { get; }
            public double Direction { get; }
            public MaidPhase Phase { get; }
            public double Remaining { get; }
            public EntrySide EntrySide { get; }
            public MaidStartsEntry(double x, double y, double direction, MaidPhase phase, double remaining, EntrySide entrySide)
            {
                X = x;
                Y = y;
                Direction = direction;
                Phase = phase;
                Remaining = remaining;
                EntrySide = entrySide;
            }
        }

        public readonly struct MarisaStarsEntry
        {
            public double X { get; }
            public double Y { get; }
            public MarisaStarsEntry(double x, double y)
            {
                X = x;
                Y = y;
            }
        }

        public readonly struct BarrierCandidatesEntry
        {
            public Point A { get; }
            public Point B { get; }
            public BarrierCandidatesEntry(Point a, Point b)
            {
                A = a;
                B = b;
            }
        }

        public readonly struct CandelabraPlacementsEntry
        {
            public double X { get; }
            public double Y { get; }
            public double Height { get; }
            public CandelabraPlacementsEntry(double x, double y, double height)
            {
                X = x;
                Y = y;
                Height = height;
            }
        }

        public readonly struct CandelabraFlamesEntry
        {
            public double X { get; }
            public double Y { get; }
            public CandelabraFlamesEntry(double x, double y)
            {
                X = x;
                Y = y;
            }
        }
    }
}
