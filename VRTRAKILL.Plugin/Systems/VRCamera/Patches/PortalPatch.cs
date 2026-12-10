using HarmonyLib;
using System;
using ULTRAKILL.Portal;
using UnityEngine;

namespace Plugin.Systems.VRCamera.Patches
{
    [HarmonyPatch]
    public class PortalPatch
    {
        static PortalRenderV2 leftEyeRender;
        static PostProcessV2_Handler leftEyePP;

        static PortalRenderV2 rightEyeRender; // the left eye uses the game's own
        static PostProcessV2_Handler rightEyePP;

        static Camera rightEyePortalCam;

        // Replaces InitCam so the pre-render callback is added only once.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.InitCam))]
        static bool InitStopDuplicate(PortalManagerV2 __instance)
        {
            Camera.onPreRender -= __instance.OnPreRenderCallback; // only add it once
            Camera.onPreRender += __instance.OnPreRenderCallback;
            return false;
        }
        // Creates the eye cameras and makes the left eye the portal manager camera; an error here must not abort OnEnable.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.OnEnable))]
        static void SetCamToLeft(PortalManagerV2 __instance)
        {
            try { CameraConverterP.SetupEyeCameras(); }
            catch (Exception e) { Vars.Log.LogError("VR eye camera setup failed: " + e); }
            __instance.mainCamera = CameraConverterP.leftEye;
        }
        // Creates the right eye portal renderer, post-processing handler and portal camera as copies of the left eye ones.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.OnEnable))]
        static void SetupDuplicates(PortalManagerV2 __instance)
        {
            leftEyeRender = __instance.render;
            if (leftEyeRender == null || PostProcessV2_Handler.Instance == null)
            {
                Vars.Log.LogWarning("No portal renderer or post-processing handler; the right eye gets no portals or post-processing.");
                return;
            }

            if (rightEyeRender != null) GameObject.Destroy(rightEyeRender);
            rightEyeRender = __instance.gameObject.AddComponent<PortalRenderV2>();
            rightEyeRender.portalCompositeMaterial = new Material(leftEyeRender.portalCompositeMaterial);
            rightEyeRender.portalMaterial = new Material(leftEyeRender.portalMaterial);
            rightEyeRender.portalBitset64DownsampleMat = new Material(leftEyeRender.portalBitset64DownsampleMat);
            rightEyeRender.fakeRecursionCopy = new Material(leftEyeRender.fakeRecursionCopy);
            rightEyeRender.obliqueCutoff = 0.2f;
            rightEyeRender.mainCam = CameraConverterP.rightEye;

            // clone the left eye's post-processing for the right eye
            leftEyePP = PostProcessV2_Handler.Instance;

            if (rightEyePP != null) GameObject.Destroy(rightEyePP);
            rightEyePP = __instance.gameObject.AddComponent<PostProcessV2_Handler>();
            rightEyePP.postProcessV2_VSRM = new Material(leftEyePP.postProcessV2_VSRM);
            rightEyePP.screenNormal = new Material(leftEyePP.screenNormal);
            rightEyePP.heatWaveMat = new Material(leftEyePP.heatWaveMat);
            rightEyePP.outlinePx = leftEyePP.outlinePx;
            rightEyePP.oilTex = leftEyePP.oilTex;
            rightEyePP.sandTex = leftEyePP.sandTex;
            rightEyePP.buffTex = leftEyePP.buffTex;
            rightEyePP.ditherTexture = leftEyePP.ditherTexture;
            rightEyePP.vignetteTexture = leftEyePP.vignetteTexture;
            rightEyePP.distance = leftEyePP.distance;
            rightEyePP.radiantBuff = new Material(leftEyePP.radiantBuff);
            rightEyePP.paletteCompute = leftEyePP.paletteCompute;
            rightEyePP.paletteCalc = leftEyePP.paletteCalc;
            // eye camera is set after Start

            if (rightEyePortalCam != null) GameObject.Destroy(rightEyePortalCam);
            rightEyePortalCam = new GameObject("Right portal cam", typeof(Camera)).GetComponent<Camera>();
            rightEyePortalCam.transform.parent = __instance.transform;
            rightEyePortalCam.CopyFrom(__instance.portalCamera);
            rightEyePortalCam.enabled = false;
        }

        // Points each eye's post-processing handler at its eye camera.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PostProcessV2_Handler), nameof(PostProcessV2_Handler.Start))]
        [HarmonyPatch(typeof(PostProcessV2_Handler), nameof(PostProcessV2_Handler.ChangeCamera))]
        static void PPSetCamera(PostProcessV2_Handler __instance)
        {
            if (__instance == leftEyePP) __instance.mainCam = CameraConverterP.leftEye;
            else if (__instance == rightEyePP) __instance.mainCam = CameraConverterP.rightEye;
        }
        // Sets the left eye post-processing and projection before the portal manager updates (its portal renderer reads them).
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.LateUpdate))]
        static void LateUpdateLeft(PortalManagerV2 __instance)
        {
            if (leftEyePP == null || leftEyeRender == null) return;
            PostProcessV2_Handler.Instance = leftEyePP;
            leftEyeRender.pph = leftEyePP;
            leftEyePP.mainCam = CameraConverterP.leftEye;

            __instance.mainCamera = CameraConverterP.leftEye;
            if (__instance.mainCamera)
                __instance.mainCamera.projectionMatrix = __instance.mainCamera.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left);
        }
        // Sets both eyes' view matrices, the right eye's post-processing and projection, and sets up its portal renderer
        // after the portal manager updates. The left eye's view was frozen before the update: when the manager moved the
        // player through a portal, the left eye drew from its spot before the travel (behind the entry portal, often black)
        // for one frame, with the portal data of after it.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.LateUpdate))]
        static void LateUpdateRight(PortalManagerV2 __instance)
        {
            Camera left = CameraConverterP.leftEye;
            if (left) left.SetStereoViewMatrix(Camera.StereoscopicEye.Left, left.worldToCameraMatrix);
            if (rightEyePP == null || rightEyeRender == null || leftEyePP == null) return;
            PostProcessV2_Handler.Instance = rightEyePP;
            rightEyeRender.pph = rightEyePP;
            rightEyePP.mainCam = CameraConverterP.rightEye;

            if (rightEyeRender.mainCam)
            {
                rightEyeRender.mainCam.SetStereoViewMatrix(Camera.StereoscopicEye.Right, rightEyeRender.mainCam.worldToCameraMatrix);
                rightEyeRender.mainCam.projectionMatrix = rightEyeRender.mainCam.GetStereoProjectionMatrix(Camera.StereoscopicEye.Right);
            }
            if (__instance.initialized)
                rightEyeRender.Setup(__instance.Scene, CameraConverterP.rightEye, rightEyePortalCam);
            PostProcessV2_Handler.Instance = leftEyePP;
        }

        // Selects the left eye post-processing before a camera pre-renders.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.OnPreRenderCallback))]
        static void OnPreRenderCalbackLeft(PortalManagerV2 __instance, Camera cam)
        {
            if (leftEyePP == null || leftEyeRender == null) return;
            PostProcessV2_Handler.Instance = leftEyePP;
            leftEyeRender.pph = leftEyePP;
            leftEyePP.mainCam = CameraConverterP.leftEye;
        }

        private static readonly AccessTools.FieldRef<PortalManagerV2, Action<Camera>> RenderFromRef =
            AccessTools.FieldRefAccess<PortalManagerV2, Action<Camera>>("RenderFrom"); // resolved once; reflection is slow

        // Renders the right eye portals and look-at-camera objects when the right eye camera pre-renders.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.OnPreRenderCallback))]
        static void OnPreRenderCallbackRight(PortalManagerV2 __instance, Camera cam)
        {
            if (__instance == null || cam == null || PortalManagerV2.Instance == null) return;
            if (rightEyePP == null || rightEyeRender == null || leftEyePP == null) return;

            PostProcessV2_Handler.Instance = rightEyePP;
            rightEyeRender.pph = rightEyePP;
            rightEyePP.mainCam = CameraConverterP.rightEye;
            if (cam == CameraConverterP.rightEye)
            {
                rightEyeRender.Render(cam);
                // The Limbo and space skies are a picture of the far scenery that a hidden camera renders before an
                // eye renders, and that the walls and sky show by screen position. Only the left eye rendered it, so
                // the right eye showed the left eye's picture: other trees, other clouds, a different image in each
                // eye (PS VR2 test, Limbo). The right eye now renders its own, like the game does for its camera.
                Shader.SetGlobalVector("_PortalClipPlane", Vector4.zero);
                rightEyePP.RenderSkyboxes();
                RenderFromRef(__instance)?.Invoke(cam); // so look-at-camera objects face both eyes
            }

            PostProcessV2_Handler.Instance = leftEyePP;
        }

        // Applies portal occlusion changes to the right eye renderer too.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PortalManagerV2), nameof(PortalManagerV2.SetPortalOcclusion))]
        static void SetPortalOcclusion(bool enabled)
        {
            if (rightEyeRender != null) rightEyeRender.SetPortalOcclusion(enabled);
        }
        // Keeps the portal camera mono after Setup copies the stereo eye into it, since it is rendered manually.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PortalRenderV2), nameof(PortalRenderV2.Setup))]
        static void KeepPortalCameraMonoAfterSetup(PortalRenderV2 __instance)
        {
            if (__instance.portalCam) __instance.portalCam.stereoTargetEye = StereoTargetEyeMask.None;
        }
        // Restores the portal shader textures the other eye overwrote and keeps the portal camera mono before it renders.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PortalRenderV2), nameof(PortalRenderV2.Render))]
        static void PortalRenderFix2(PortalRenderV2 __instance)
        {
            // Setup returns before Initialize when the scene has no portals, so the textures stay null
            if (__instance.portalCam && __instance.portalCompositeOcclusionData != null)
            {
                // restore the globals the other eye overwrote
                Shader.SetGlobalTexture(__instance.portalDepthID, __instance.pph.depthBuffer);
                Shader.SetGlobalTexture(__instance.portalOcclusionDataID, __instance.portalOcclusionData);
                Shader.SetGlobalTexture(__instance.portalCompositeColorID, __instance.portalCompositeColor);
                Shader.SetGlobalTexture(__instance.portalCompositeOutlineDatahID, __instance.portalCompositeOutlineData);
                Shader.SetGlobalTexture(__instance.portalCompositeOcclusionDataID, __instance.portalCompositeOcclusionData[0]);
            }

            if (__instance.portalCam)
                __instance.portalCam.stereoTargetEye = StereoTargetEyeMask.None;
        }

        // Turns off usedComputeShadersAtStart before each post-processing pre-render, unless the experimental stains option restores the game's value.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PostProcessV2_Handler), nameof(PostProcessV2_Handler.OnPreRenderCallback))]
        static void FixRed(PostProcessV2_Handler __instance, Camera cam)
        {
            // false skips binding the blood instance buffers and the oil draw in OnPreRenderCallback, so stains are mostly missing;
            // why it was added (0d4fbc4) is not recorded, the name suggests a red view, so the game's value is opt-in
            __instance.usedComputeShadersAtStart = Vars.Config.Misc.Stains && !SettingsMenu.Components.Pages.GraphicsSettings.disabledComputeShaders;
        }
        // Makes weapons render through portals; VRArmTransformer does the same for arms.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(WeaponPos), nameof(WeaponPos.Start))]
        static void AddWeaponRenderers(WeaponPos __instance)
        {
            if (!__instance.GetComponent<PortalAwareRenderer>())
                __instance.gameObject.AddComponent<PortalAwareRenderer>().objectType = PortalAwareRenderer.ObjectType.Player;
        }

        // Adds a Limbo skybox to the post-processing of both eyes.
        public static void AddLimboSkyboxToAllPPHs(LimboSkybox l)
        {
            if (leftEyePP != null) leftEyePP.AddLimboSkybox(l);
            if (rightEyePP != null) rightEyePP.AddLimboSkybox(l);
        }
    }
}
