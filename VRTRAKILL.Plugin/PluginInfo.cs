using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace Plugin
{
    public static class PluginInfo
    {
        public const string
            PLUGIN_GUID = "VRTRAKILL", // do not change this string EVER
            PLUGIN_NAME = "VRTRAKILL",
            PLUGIN_VERSION = VRTRAKILL.BuildVersion.Value, // VRTRAKILLVersion in Directory.Build.props
            // who maintains this build, where its source is and what it is based on: shown under the VR settings
            // column and at the top of the log (AGPL-3.0: the source stays public, the upstream credit stays)
            AUTHOR = "NathanKneT",
            REPO = "github.com/NathanKneT/VRTRAKILL",
            BASED_ON = "based on whateverusername0's VRTRAKILL";

        public static readonly string
            PluginPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), // "~/BepInEx/plugins/VRTRAKILL"
            FullGamePath = Process.GetCurrentProcess().MainModule.FileName, // "~/ULTRAKILL/ULTRAKILL.exe"
            GamePath = Path.GetDirectoryName(FullGamePath); // "~/ULTRAKILL"
    }
}
