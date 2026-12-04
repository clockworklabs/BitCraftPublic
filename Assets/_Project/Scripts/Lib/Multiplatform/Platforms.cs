using System;
using System.Linq;

namespace BitCraft.Multiplatform
{

    [Serializable]
    public sealed class Platform : IEquatable<Platform>
    {
#if UNITY_EDITOR
        public static readonly Platform NoPlatform = new Platform("No Platform", 0, UnityEditor.BuildTarget.NoTarget);
        public static readonly Platform Android = new Platform("Android", 1 << 0, UnityEditor.BuildTarget.Android);
        public static readonly Platform iOS = new Platform("iOS", 1 << 1, UnityEditor.BuildTarget.iOS);
        public static readonly Platform Windows = new Platform("Windows", 1 << 2, UnityEditor.BuildTarget.StandaloneWindows, UnityEditor.BuildTarget.StandaloneWindows64);
        public static readonly Platform Mac = new Platform("Mac", 1 << 3, UnityEditor.BuildTarget.StandaloneOSX);
        public static readonly Platform Linux = new Platform("Linux", 1 << 4, UnityEditor.BuildTarget.StandaloneLinux64);
        public static readonly Platform WebGL = new Platform("WebGL", 1 << 5, UnityEditor.BuildTarget.WebGL);
        public static readonly Platform LinuxServer = new Platform("Linux Server", 1 << 6, UnityEditor.BuildTarget.LinuxHeadlessSimulation);
#else
        public static readonly Platform NoPlatform = new Platform("No Platform", 0);
        public static readonly Platform Android = new Platform("Android", 1 << 0);
        public static readonly Platform iOS = new Platform("iOS", 1 << 1);
        public static readonly Platform Windows = new Platform("Windows", 1 << 2);
        public static readonly Platform Mac = new Platform("Mac", 1 << 3);
        public static readonly Platform Linux = new Platform("Linux", 1 << 4);
        public static readonly Platform WebGL = new Platform("WebGL", 1 << 5);
        public static readonly Platform LinuxServer = new Platform("Linux Server", 1 << 6);
#endif

        public static readonly Platform[] Values = { Android, iOS, Windows, Mac, Linux, WebGL, LinuxServer };

        public string Name { get; }
        public int Value { get; }

#if UNITY_EDITOR
        public UnityEditor.BuildTarget[] BuildTargets { get; }
#endif

        private Platform(string name, int value)
        {
            Name = name;
            Value = value;
        }

#if UNITY_EDITOR
        private Platform(string name, int value, params UnityEditor.BuildTarget[] buildTargets) : this(name, value)
        {
            BuildTargets = buildTargets;
        }
#endif

        public bool Is(PlatformGroup group) => (group.Value & Value) > 0;

        public bool Equals(Platform other) => other != null && Value == other.Value;

        public static implicit operator int(Platform platform) => platform.Value;

        public static implicit operator Platform(int value)
        {
            foreach (var platform in Values)
            {
                if (value == platform)
                {
                    return platform;
                }
            }

            return NoPlatform;
        }

#if UNITY_EDITOR
        public static explicit operator Platform(UnityEditor.BuildTarget buildTarget)
        {
            foreach (var platform in Values)
            {
                foreach (var target in platform.BuildTargets)
                {
                    if (target == buildTarget)
                    {
                        return platform;
                    }
                }
            }

            return NoPlatform;
        }
#endif
    }

    public sealed class PlatformGroup
    {
        public static readonly PlatformGroup Mobile = new PlatformGroup("Mobile", Platform.Android, Platform.iOS);
        public static readonly PlatformGroup Desktop = new PlatformGroup("Desktop", Platform.Windows, Platform.Mac, Platform.Linux, Platform.WebGL, Platform.LinuxServer);

        public static readonly PlatformGroup[] Values = { Mobile, Desktop };

        public string Name { get; }
        public int Value { get; }

        private PlatformGroup(string name, params Platform[] targets)
        {
            Name = name;

            var value = targets.Aggregate(0, (current, target) => current | target);
            Value = value;
        }

        public static implicit operator int(PlatformGroup platform) => platform.Value;
    }
}