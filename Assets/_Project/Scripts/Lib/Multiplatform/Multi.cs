namespace BitCraft.Multiplatform
{
    public static class Multi
    {
#if UNITY_EDITOR
        public static Platform Platform => UnityEditor.EditorPrefs.GetInt("MultiplatformEmulation", Platform.Windows);
#else
        public static Platform Platform
        {
            get
            {
                switch (UnityEngine.Application.platform)
                {
                    case UnityEngine.RuntimePlatform.Android:
                        return Platform.Android;
                    case UnityEngine.RuntimePlatform.IPhonePlayer:
                        return Platform.iOS;
                    case UnityEngine.RuntimePlatform.WindowsPlayer:
                        return Platform.Windows;
                    case UnityEngine.RuntimePlatform.OSXPlayer:
                        return Platform.Mac;
                    case UnityEngine.RuntimePlatform.LinuxPlayer:
                        return Platform.Linux;
                    case UnityEngine.RuntimePlatform.WebGLPlayer:
                        return Platform.WebGL;
                    case UnityEngine.RuntimePlatform.LinuxServer:
                        return Platform.LinuxServer;
                    default:
                        throw new UnityEngine.UnityException("Platform not supported");
                }
            }
        }
#endif

        public static bool IsMobile => Platform.Is(PlatformGroup.Mobile);
        public static bool IsDesktop => Platform.Is(PlatformGroup.Desktop);
    }
}