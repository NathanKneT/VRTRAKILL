using System;

namespace VRTRAKILL
{
    // How VRPatcher tells the plugin that it failed. BepInEx runs it before the game loads and only logs its errors, so a
    // game file that could not be turned to VR looked to the player like SteamVR not answering. Both run in the same
    // process and app domain, but the plugin does not reference the patcher's DLL.
    internal static class PatcherStatus
    {
        private const string Key = "VRTRAKILL.VRPatcher";

        // GameChanged: the patcher does not know the game's files (a game update). FilesBusy: Windows refused the change.
        public const string GameChanged = "game changed", FilesBusy = "files busy";

        // Null when the patcher worked, or did not run.
        public static string Problem
        {
            get => AppDomain.CurrentDomain.GetData(Key) as string;
            set => AppDomain.CurrentDomain.SetData(Key, value);
        }
    }
}
