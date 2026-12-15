using HarmonyLib;
using UnityEngine.XR;

namespace Plugin.Systems.VRCamera.Patches
{
    // Keeps the game's camera shake off the game camera in VR. The game shakes its camera by moving it to a random spot
    // around its place every frame: about 10 cm while you slide on the ground or a wall, up to a metre for hard hits.
    // The VR eyes are placed from the head and never followed that camera (CameraConverterP). The UI camera was a child
    // of it, so the wrist panel and the crosshair shook against a steady world while sliding (PS VR2 test: 10 cm seen
    // from 30 cm is a jump of up to 18 degrees every frame). The UI camera now sits between the eyes
    // (CameraConverterP.PlaceUICamera), which also takes it off the game's lower view while sliding and its walking bob,
    // and the floating menus and HUD are placed from the UI camera (UICanvas). What is still placed from the game camera
    // shook with it: the body (VRigController) and the warning for a head inside a wall (GTFOTW). So in VR the camera is
    // also put back on its unshaken spot at the end of the same update, before anything else reads it. The shake's
    // strength (cameraShaking) is left as the game sets it, and the bob and the lower view while sliding stay the game's.
    // With VR not running, the game shakes as usual.
    [HarmonyPatch]
    internal static class CameraShakeP
    {
        // Whether the game's shake moves the camera in this update: it does while cameraShaking is above zero and the
        // camera has its player (when paused it puts the camera back itself). Not the platformer camera of 4-S and Clash
        // mode, which the mod leaves to the game; CrashBandicrootCCP places the eyes there.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.LateUpdate))]
        static void ShakeBefore(CameraController __instance, out bool __state)
            => __state = __instance.cameraShaking > 0f && __instance.nm != null && !__instance.platformerCamera && XRSettings.isDeviceActive;

        // Puts the camera back where the game holds it without a shake: defaultPos, which it eases down while sliding.
        // First among the postfixes, so no later postfix (another mod's) sees the shaken spot; the eye and UI placement
        // read only its rotation.
        [HarmonyPostfix]
        [HarmonyPriority(Priority.First)]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.LateUpdate))]
        static void ShakeAfter(CameraController __instance, bool __state)
        {
            if (__state) __instance.transform.localPosition = __instance.defaultPos;
        }
    }
}
