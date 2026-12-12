#nullable enable
namespace Sakuya.Unity
{
    public static class PlayerSettingsConfig
    {
        public const string AppName="時を止めろ！咲夜ちゃん！";
        public const string CompanyName = "sakuya-prototype";
        public const string ApplicationIdentifier = "dev.sakuyachan.proto", BundleVersion = "0.1";
        public const string IosMinimumVersion = "15.0", IosBuildNumber = "1";
        public const int AndroidMinimumApi = 26, AndroidVersionCode = 1;
        public const string IosOutputPath = "Builds/iOS", AndroidOutputPath = "Builds/Android/SakuyaChan.apk";
        public const int WindowWidth=540,WindowHeight=960, VSyncCount=0;
    }
}
