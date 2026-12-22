using System.Collections.Generic;
using Unity.XR.OpenVR;

namespace Plugin.Systems.VRCamera
{
    // The OpenVR plugin copies the headset's right eye onto the window after the overlay canvases are drawn, so the
    // window showed only that mirror: what the mod draws there was drawn and then covered. While something of the mod
    // shows on the window (the streamer view, a message of StartupStatus), the plugin's own mirror
    // (OpenVRSettings.MirrorView) is off; it comes back when nothing does. (Unity's XRSettings.gameViewRenderMode is not
    // the plugin's switch: setting it to None instead made Unity draw the canvas into the right eye, where the PS VR2
    // tester saw the gaze ring.)
    internal static class HeadsetMirror
    {
        private static readonly HashSet<string> Hiders = new HashSet<string>();
        private static bool Off;
        private static OpenVRSettings.MirrorViewModes Saved;

        // Called every frame by each user of the window; changes the setting only when the answer changes.
        public static void Hide(string Who, bool Hidden)
        {
            if (Hidden) Hiders.Add(Who); else Hiders.Remove(Who);
            if (Off == Hiders.Count > 0) return;
            try
            {
                OpenVRSettings Settings = OpenVRSettings.GetSettings();
                if (Settings == null) return;
                if (!Off) { Saved = Settings.GetMirrorViewMode(); Settings.SetMirrorViewMode(OpenVRSettings.MirrorViewModes.None); }
                else Settings.SetMirrorViewMode(Saved);
            }
            catch (System.Exception E) { Plugin.Log.LogWarning("The headset mirror setting could not be changed: " + E.Message); }
            Off = !Off;
        }
    }
}
