using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Plugin.Systems.UI.Patches
{
    // Canvases that turn on long after a scene change. The scene change converts every canvas that exists then, and the
    // ones that appear in the next 180 frames (SceneWorker); a canvas another mod built or switched on later stayed a
    // flat screen overlay, which the headset never shows and the laser cannot reach. Seen with Angry Level Loader's menu
    // (through PluginConfigurator) in the main menu: it only worked from a level's pause menu. Each root canvas whose
    // scaler turns on is noted here and converted at the end of the frame, once its owner has finished setting it up.
    [HarmonyPatch]
    internal static class LateCanvasP
    {
        private static readonly List<Canvas> Pending = new List<Canvas>();
        private static int Logged;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CanvasScaler), "OnEnable")]
        static void ScalerEnabled(CanvasScaler __instance)
        {
            if (UIConverter.UIEventCamera == null) return; // not converted to VR (yet): the scene change converts it
            Canvas C = __instance.GetComponent<Canvas>();
            if (C != null && !Pending.Contains(C)) Pending.Add(C);
        }

        // Called once a frame from ModHost.LateUpdate.
        internal static void ConvertPending()
        {
            if (Pending.Count == 0) return;
            if (UIConverter.UIEventCamera == null) { Pending.Clear(); return; }
            foreach (Canvas C in Pending)
            {
                if (C == null || !C.isRootCanvas) continue;
                if (C.GetComponent<VRCamera.MonitorOnly>() != null) continue; // the streamer view's monitor canvas
                // a menu kept across scenes was converted before: give it this scene's laser camera back
                if (C.GetComponent<UICanvas>() != null) { if (C.worldCamera == null) C.worldCamera = UIConverter.UIEventCamera; continue; }
                if (C.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (Logged++ < 20) Vars.Log.LogInfo($"Late canvas \"{C.name}\" converted for VR.");
                try { UIConverter.ConvertCanvas(C); }
                catch (System.Exception e) { Vars.Log.LogWarning($"Late canvas \"{C.name}\" not converted: {e.Message}"); }
            }
            Pending.Clear();
        }
    }
}
