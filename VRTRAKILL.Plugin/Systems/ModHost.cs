using UnityEngine;

namespace Plugin.Systems
{
    // A hidden object that lives for the whole session and runs the mod's coroutines and overlay.
    // The BepInEx manager object (the plugin's own GameObject) is destroyed shortly after the game starts
    // (seen on build 22957324: right after "Chainloader startup complete"). Coroutines started on it died with it:
    // the SteamVR retry loop stopped after the first try, so a game started before SteamVR was ready stayed flat,
    // and the late canvas conversion in SceneWorker never ran. Hidden like BepInEx's HideManagerGameObject option,
    // so scene cleanup code does not find it.
    internal sealed class ModHost : MonoBehaviour
    {
        public static ModHost Instance { get; private set; }
        private bool quitting;

        public static ModHost Create()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("VRTRAKILL Host") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ModHost>();
            // the triggers must be freed however the game ends: also when it is closed from SteamVR or Windows
            Application.quitting += () => { try { Feedback.AdaptiveTriggers.Shutdown(); } catch { } };
            System.AppDomain.CurrentDomain.ProcessExit += (s, e) => { try { Feedback.AdaptiveTriggers.Shutdown(); } catch { } };
            // it uses the game's HUD types: when an update removed one, the rest of the mod still starts
            try { CreateStreamerView(go); }
            catch (System.Exception e) { Plugin.Log.LogError("The streamer view could not be made: " + e); }
            return Instance;
        }
        // apart from Create, which the runtime could not even enter with one of those types gone
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void CreateStreamerView(GameObject go) => VRCamera.StreamerView.Create(go);

        // The game filters Unity exceptions out of its log (the plugin sets filterLogType to Warning), so an exception in
        // the VR start loop would stop it silently; log the first few of each step to BepInEx's log instead. Each step
        // has its own count: with one shared count, a step failing early used it up and a later failure (gestures that
        // stopped mid-game) left nothing in the log.
        private readonly System.Collections.Generic.Dictionary<string, int> loggedErrors = new System.Collections.Generic.Dictionary<string, int>();
        private void LogStepError(string step, System.Exception e)
        {
            loggedErrors.TryGetValue(step, out int count);
            loggedErrors[step] = count + 1;
            if (count < 3) Vars.Log.LogError(step + " step failed: " + e);
        }

        private void Update()
        {
            try { Plugin.TickVRStart(); }
            catch (System.Exception e) { LogStepError("VR start", e); }
            try { Input.SVRActionsManager.TickVirtualInput(); VRCamera.FramePacing.Apply(); }
            catch (System.Exception e) { LogStepError("Virtual input", e); }
            try { if (Vars.Config != null) Movement.MovementGestures.Tick(); }
            catch (System.Exception e) { LogStepError("Movement gesture", e); }
        }

        // Sends controller vibration once a frame, after the game's rumble and the mod's pulses for this frame are in.
        private void LateUpdate()
        {
            if (Vars.Config == null) return;
            try { PlaceEyesWithoutCameraController(); }
            catch (System.Exception e) { LogStepError("Eye placement fallback", e); }
            try { UI.Patches.LateCanvasP.ConvertPending(); }
            catch (System.Exception e) { LogStepError("Late canvas conversion", e); }
            try { Feedback.LowHealth.Tick(); }
            catch (System.Exception e) { LogStepError("Low health warning", e); }
            try { Feedback.ParryWarning.Tick(); }
            catch (System.Exception e) { LogStepError("Parry warning", e); }
            try { Feedback.Psvr2Toolkit.Tick(); Feedback.AdaptiveTriggers.Tick(); }
            catch (System.Exception e) { LogStepError("Adaptive trigger", e); }
            try { Feedback.Haptics.Flush(); }
            catch (System.Exception e) { LogStepError("Haptics", e); }
        }

        // The eyes follow the head from a postfix on CameraController.LateUpdate. Some mod menus (Configgy) pause the game
        // by turning that component off, so its LateUpdate stopped running: the view froze in place and moved with the
        // head while the hands still tracked. Place the eyes from here on those frames. Not in 4-S or Clash mode, which
        // place the eyes on the platformer camera earlier in the frame.
        private bool loggedFallback;
        private void PlaceEyesWithoutCameraController()
        {
            CameraController cc = Vars.Registered<CameraController>();
            if (cc == null || cc.enabled || !cc.gameObject.activeInHierarchy || cc.platformerCamera) return;
            if (!Vars.IsPaused && Time.timeScale != 0f) return; // only a pause: a sequence that scripts the camera keeps it
            if (VRCamera.Patches.CameraConverterP.EyesPlacedFrame == Time.frameCount) return;
            if (!loggedFallback) { loggedFallback = true; Vars.Log.LogInfo("The camera controller was turned off (a mod menu?); the mod moves the view with the head itself while it is off."); }
            VRCamera.Patches.CameraConverterP.HandleRotationsAndPositions(cc);
        }

        private void OnApplicationQuit()
        {
            quitting = true;
            Input.SVRActionsManager.ReleaseAll(); // a key held at exit would stay down in Windows
            try { Feedback.AdaptiveTriggers.Shutdown(); } catch { } // free the triggers for the next game
        }

        // With "Windows key presses", held keys must not stay down for the program that gets focus.
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Input.SVRActionsManager.OnFocusLost();
        }

        private void OnDestroy()
        {
            if (!quitting) Vars.Log.LogError("The VRTRAKILL host object was destroyed. VR start retries and late UI conversion stop.");
        }
    }
}
