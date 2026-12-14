#nullable enable
namespace Sakuya.Unity
{
    public static class PlayerSettingsConfig
    {
        public const string AppName="時を止めろ！咲夜ちゃん！";
        public const string CompanyName = "sakuyachan";
        // 仮の ID。App Store Connect に登録する前に、正式な値をもう一度決める。
        public const string ApplicationIdentifier = "dev.sakuyachan.timestop", BundleVersion = "0.1";
        public const string IosMinimumVersion = "15.0", IosBuildNumber = "1";
        public const int AndroidMinimumApi = 26, AndroidVersionCode = 1;
        public const string IosOutputPath = "Builds/iOS", AndroidOutputPath = "Builds/Android/SakuyaChan.apk";
        public const string MacOutputPath = "Builds/macOS/SakuyaChan.app";
        public const int MacWindowWidth = 1280, MacWindowHeight = 720;
        public const int WindowWidth=540,WindowHeight=960, VSyncCount=0;
    }
}
