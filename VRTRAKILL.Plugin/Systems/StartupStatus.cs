using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using VRTRAKILL;

namespace Plugin.Systems
{
    // Says on the desktop window why VR is not running (SteamVR closed, headset off, game updated, patches missing),
    // so a failed start is not just "the game opens flat" with the reason buried in BepInEx/LogOutput.log.
    // The most reported problem with the mod (about 17 of 171 GitHub issues) is "the game does not start in VR".
    // It must work when a game update broke the rest of the mod: no game type here, nor a mod class that uses one (Vars).
    internal sealed class StartupStatus : MonoBehaviour
    {
        // the Steam build this release was tested on; README and CHANGELOG name the same build
        public const string TestedGameBuild = "22957324";

        public enum VRState { Starting, Waiting, Running, Stopped }

        public static VRState State { get; private set; } = VRState.Starting;
        public static int Attempt { get; private set; }
        public static string LastError { get; private set; } = "";
        // Harmony patch types that threw, plus transpiler patterns that matched nothing (both usually mean the game changed)
        public static int PatchProblems;
        // Most patches failed, or none could be tried: the game changed too much for this version.
        public static bool MostPatchesFailed;
        // The mod's camera patches have moved the view with the head at least once since VR runs.
        public static bool ViewPlaced;
        public static bool Installed { get; private set; }
        // Steam build id read from the app manifest; null for a non-Steam copy or an unreadable manifest
        public static string GameBuild { get; private set; }

        public static bool BuildMismatch => GameBuild != null && GameBuild != TestedGameBuild;

        private GUIStyle style;

        // Reads the game build and adds the overlay to the plugin's object (BepInEx keeps it across scenes).
        public static void Install(GameObject host)
        {
            // the overlay first: whatever fails after it, the player can still read a message
            host.AddComponent<StartupStatus>();
            Installed = true;
            patcherFailure = PatcherFailure();
            if (patcherFailure != null) Plugin.Log.LogError("VRPatcher failed before the game loaded; its error is further up in this log.");
            GameBuild = ReadSteamBuild();
            if (GameBuild == null) Plugin.Log.LogInfo("Steam build of the game: unknown (app manifest not found).");
            else if (BuildMismatch) Plugin.Log.LogWarning($"ULTRAKILL build {GameBuild} is not the tested build {TestedGameBuild}. Some VR features may be broken.");
            else Plugin.Log.LogInfo($"ULTRAKILL build {GameBuild} (tested build).");
        }

        public static void ReportAttempt(int attempt, string error)
        {
            Attempt = attempt;
            State = VRState.Waiting;
            if (!string.IsNullOrEmpty(error)) LastError = error;
        }
        public static void ReportRunning() { State = VRState.Running; LastError = ""; }
        // VR ran and SteamVR took it away; shown on the desktop until the game restarts.
        public static void ReportStopped(string reason) { State = VRState.Stopped; LastError = reason; }

        private bool loggedDraw;

        // Where a fixed version comes from. The Thunderstore build is updated by its mod manager; a zip from GitHub on top of
        // it would install the mod twice.
#if THUNDERSTORE
        private const string CheckForUpdate = "Check for an update in your mod manager.";
#else
        private const string CheckForUpdate = "Check for an update: " + PluginInfo.REPO + "/releases/latest";
#endif
        public const string NotWorking = "VRTRAKILL does not work with this version of ULTRAKILL.\n" + CheckForUpdate;

        // What VRPatcher could not do to the game's files before the game loaded, or null.
        public static string PatcherFailure()
        {
            string problem = DevTestHooks.Requested("failpatcher") ? PatcherStatus.GameChanged : PatcherStatus.Problem;
            return problem == null ? null : problem == PatcherStatus.FilesBusy ? FilesBusy
                : "VRTRAKILL could not set up VR in this version of ULTRAKILL, so VR may not start.\n" + CheckForUpdate;
        }
        private const string FilesBusy = "VRTRAKILL could not change some game files.\nClose programs that use the ULTRAKILL folder, then restart the game.";
        private static string patcherFailure;

        // The worst thing known to be wrong with this game version, in one or two short sentences, or null. Shown in the
        // headset's main menu and on the desktop.
        public static string Problem()
        {
            if (MostPatchesFailed) return NotWorking;
            if (patcherFailure != null && State != VRState.Running && State != VRState.Stopped) return patcherFailure;
            if (PatchProblems > 0) return "Some VR features do not work with this version of ULTRAKILL.\n" + CheckForUpdate;
            // VR started although the patcher failed: busy files can be the mod's own (controller layouts)
            if (patcherFailure == FilesBusy) return FilesBusy;
            if (BuildMismatch || patcherFailure != null)
                return "ULTRAKILL was updated" + (BuildMismatch ? $" (build {GameBuild})" : "") + ": some VR features may not work.\n" + CheckForUpdate;
            return null;
        }

        // ---- While VR runs ----
        // The player is in the headset, where the main menu notice says it. But that notice may never show, or show in a view
        // that does not follow the head (camera patches that failed, or that apply and then throw): until the view follows
        // the head, the monitor says it too, and for 30 seconds more when something is known to have failed.
        // IMGUI does not reach the window while VR runs (it drew into the right eye, seen on PS VR2) and the headset mirror
        // covers what does, so this is a canvas of its own with the mirror off, like the streamer view.
        private static string MonitorMessage()
        {
            if (State != VRState.Running) return null;
            bool failed = MostPatchesFailed || PatchProblems > 0 || patcherFailure != null;
            return !ViewPlaced || (failed && secondsWithView < 30f) ? Problem() : null;
        }
        private static float secondsWithView;

        private GameObject monitor;
        private Behaviour[] monitorParts;
        private bool monitorFailed;
        private void Update()
        {
            if (ViewPlaced && secondsWithView < 30f) secondsWithView += Time.unscaledDeltaTime;
            string text = monitorFailed ? null : MonitorMessage();
            VRCamera.HeadsetMirror.Hide("startup status", text != null);
            if (text == null)
            {
                if (monitor != null) Destroy(monitor);
                return;
            }
            try
            {
                if (monitor == null)
                {
                    monitor = Updates.UpdateNotice.Create(text, 480, onMonitor: true);
                    monitorParts = monitor.GetComponentsInChildren<Behaviour>(true);
                    Plugin.Log.LogInfo("Startup status shown on the monitor while VR runs: " + text.Replace('\n', ' '));
                }
                // the game turns off objects and images it does not know as it starts (seen with the streamer view)
                monitor.SetActive(true);
                foreach (Behaviour part in monitorParts) part.enabled = true;
            }
            catch (Exception e)
            {
                monitorFailed = true;
                Plugin.Log.LogError("The message could not be shown on the monitor: " + e);
            }
        }

        private void OnGUI()
        {
            string text = DesktopMessage();
            if (text == null) return;
            if (!loggedDraw) { loggedDraw = true; Plugin.Log.LogInfo("Startup status shown on the desktop window."); }

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    richText = false,
                };
                style.normal.textColor = Color.white;
            }
            style.fontSize = Mathf.Clamp(Screen.height / 40, 14, 40);

            float width = Mathf.Min(Screen.width - 40, style.fontSize * 48);
            float height = style.CalcHeight(new GUIContent(text), width) + style.fontSize;
            Rect rect = new Rect((Screen.width - width) / 2, 20, width, height);
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0, 0, 0, .9f);
            GUI.Box(rect, text, style);
            GUI.backgroundColor = previous;
        }

        // The desktop message for the current state, or null when VR runs and nothing is wrong.
        private static string DesktopMessage()
        {
            if (State == VRState.Running) return null; // Update shows it: IMGUI is not drawn on the window then

            string problem = Problem(), text = null;
            if (MostPatchesFailed) return problem; // VR would not be playable: no word on how to get it
            switch (State)
            {
                case VRState.Waiting when Attempt >= 2: // the first try often fails while SteamVR starts; do not flash a warning
                    text = "VRTRAKILL is waiting for SteamVR."
                         + (LastError.Length > 0 ? "\n" + LastError : "")
                         // not certain when VRPatcher failed, and its message can ask for a restart
                         + (patcherFailure == null ? "\nVR starts by itself as soon as SteamVR sees the headset; you do not need to restart the game." : "");
                    break;
                case VRState.Stopped:
                    text = "VRTRAKILL: " + LastError;
                    break;
            }
            if (string.IsNullOrEmpty(text)) return problem;
            return problem == null ? text : text + "\n\n" + problem;
        }

        // Finds steamapps/appmanifest_1229490.acf next to the game's library folder and returns its buildid.
        private static string ReadSteamBuild()
        {
            try
            {
                DirectoryInfo game = Directory.GetParent(Application.dataPath);               // ...\steamapps\common\ULTRAKILL
                DirectoryInfo steamapps = game?.Parent?.Parent;                                // ...\steamapps
                if (steamapps == null) return null;
                string manifest = Path.Combine(steamapps.FullName, "appmanifest_1229490.acf");
                if (!File.Exists(manifest)) return null;
                Match m = Regex.Match(File.ReadAllText(manifest), "\"buildid\"\\s+\"(\\d+)\"");
                return m.Success ? m.Groups[1].Value : null;
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug("Could not read the Steam app manifest: " + e.Message);
                return null;
            }
        }
    }
}
