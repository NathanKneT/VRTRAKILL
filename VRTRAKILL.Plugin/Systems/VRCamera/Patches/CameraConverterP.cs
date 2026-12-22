using HarmonyLib;
using Plugin.Systems.Input;
using System.Linq;
using ULTRAKILL.Portal;
using UnityEngine;
using UnityEngine.XR;
using VRBasePlugin.Systems.VRCamera;

namespace Plugin.Systems.VRCamera.Patches
{
    [HarmonyPatch]
    public class CameraConverterP
    {
        // adapted from HuskVR
        public static Camera leftEye, rightEye;
        // the frame the eyes were last placed, and whether the portal check placed them (not in 4-S); the streamer view
        // follows the eyes only on those frames: while a level loads the portal data is being torn down
        public static int EyesPlacedFrame = -1;
        public static bool EyesThroughPortals;

        // Sets up the main camera for VR and creates the left and right eye cameras; logs and returns if there is no camera yet.
        public static void SetupEyeCameras()
        {
            // PortalManagerV2.OnEnable can run before CameraController registers or sets cam (Start, CheckAspectRatio)
            CameraController cc = Vars.Registered<CameraController>() ?? Object.FindAnyObjectByType<CameraController>();
            if (cc != null && cc.cam == null) cc.cam = cc.GetComponent<Camera>();
            if (cc == null || cc.cam == null)
            {
                Vars.Log.LogWarning("No camera controller when the portal manager started; VR eye cameras not created.");
                return;
            }

            cc.cam.nearClipPlane = 0.01f;
            cc.cam.stereoTargetEye = StereoTargetEyeMask.None;

            // render the AlwaysOnTop layer (hands)
            cc.cam.cullingMask |= 1 << (int)Layers.AlwaysOnTop;
            if (cc.hudCamera != null) cc.hudCamera.enabled = false;

            leftEye = new GameObject("Left", typeof(Camera)).GetComponent<Camera>();
            VRTRAKILL.Utilities.Unity.CopyCameraValues(leftEye, cc.cam);
            leftEye.transform.SetParent(cc.transform.parent);
            leftEye.stereoTargetEye = StereoTargetEyeMask.Left;

            rightEye = new GameObject("Right", typeof(Camera)).GetComponent<Camera>();
            VRTRAKILL.Utilities.Unity.CopyCameraValues(rightEye, cc.cam);
            rightEye.transform.SetParent(cc.transform.parent);
            rightEye.stereoTargetEye = StereoTargetEyeMask.Right;
            ComfortVignette.Attach(leftEye, rightEye);

            if (PendingHeadMaterial != null) { AddHead(PendingHeadMaterial); PendingHeadMaterial = null; }
        }
        // Turns off the virtual camera and the main camera before the camera controller starts, if the camera is set.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.Start))]
        static void ConvertCameras(CameraController __instance)
        {
            // OnEnable sets cam through CheckAspectRatio; the old busy-wait here could never end on the main thread
            if (__instance.cam == null)
            {
                Vars.Log.LogWarning("CameraController.Start ran without a camera; VR camera conversion skipped.");
                return;
            }

            // deactivate, not destroy: destroying it breaks the game
            GameObject VirtualCamera = GameObject.Find("Virtual Camera");
            if (VirtualCamera != null) VirtualCamera.SetActive(false);

            __instance.cam.enabled = false;
        }
        // Restores the player rigidbody constraints and turns cc back on when a hit kills the player.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(NewMovement), nameof(NewMovement.GetHurt))]
        public static void FixWeirdDeathThing(NewMovement __instance)
        {
            if (__instance.dead)
            {
                __instance.rb.constraints = __instance.defaultRBConstraints;
                __instance.cc.enabled = true;
            }

        }
        // Adds the VR keybinds controller to the player and resets the turn offset.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(NewMovement), nameof(NewMovement.Start))]
        static void ScaleObjects(NewMovement __instance)
        {
            __instance.gameObject.AddComponent<VRPlayer.VRKeybindsController>();

            InputVars.TurnOffset = 0;
        }


        // Drives the FPS camera rotation from the headset and places the eye cameras on the FPS player, through portals if needed.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.LateUpdate))]
        internal static void HandleRotationsAndPositions(CameraController __instance)
        {
            // the platformer camera is handled by CrashBandicrootCCP; leave its eyes there
            if (__instance.platformerCamera) return;
            if (leftEye == null || rightEye == null) return;
            // back from 4-S or Clash mode: return the eyes to the FPS player
            if (__instance == CameraController.Instance && leftEye.transform.parent != __instance.transform.parent)
            {
                leftEye.transform.SetParent(__instance.transform.parent);
                rightEye.transform.SetParent(__instance.transform.parent);
            }

            if (!__instance.player && Vars.Registered<NewMovement>() is NewMovement NM) { __instance.nm = NM; __instance.player = NM.gameObject; }

            __instance.rotationX = -VRControllerLocations.Instance.headRot.eulerAngles.x;
            __instance.rotationY = VRControllerLocations.Instance.headRot.eulerAngles.y + InputVars.TurnOffset;
            __instance.tiltRotationZ = VRControllerLocations.Instance.headRot.eulerAngles.z;
            // After a portal or a gravity change the game rolls its camera back to level over 0.25-0.5 s (transitionRotationZ,
            // rotationOffset). On a flat screen that hides the cut; in VR it rolled the view against the head, a strong cue
            // for motion sickness. The eyes keep only the real head roll: the new orientation applies at once.
            __instance.transitionRotationZ = 0f; __instance.transitionRotationZSmooth = 0f;
            __instance.rotationOffset = Quaternion.identity;
            __instance.ApplyRotations();

            if (__instance == CameraController.Instance) UpdateHeightAdjust(__instance);
            Vector3 Push = WallPush();
            Vector3 Left = InputTracking.GetLocalPosition(XRNode.LeftEye), Right = InputTracking.GetLocalPosition(XRNode.RightEye);
            PortalAwareSetTransformFromBody(leftEye.transform, Left, __instance.transform.rotation, false, Push);
            PortalAwareSetTransformFromBody(rightEye.transform, Right, __instance.transform.rotation, false, Push);
            PlaceUICamera(__instance, (Left + Right) * .5f, Push);
            EyesPlaced(true);
        }
        // Called by the code that has just placed the eyes for this frame.
        public static void EyesPlaced(bool ThroughPortals)
        {
            EyesPlacedFrame = Time.frameCount; EyesThroughPortals = ThroughPortals;
            // the eyes are also placed, with no head to follow, in the flat game that waits for SteamVR
            if (StartupStatus.State == StartupStatus.VRState.Running) StartupStatus.ViewPlaced = true;
        }

        // ---- UI camera ----
        // The UI camera draws the UI layer over the eyes: the menus, the HUD, the wrist panel and the crosshair
        // (UIConverter). It was a child of the game camera, which the eyes never follow: the game shakes that camera,
        // lowers it 62.5 cm while you slide and bobs it 10 cm while you walk, and it stays on the body when you lean. The
        // menus, 72 m away, hardly moved, but the wrist panel and the crosshair, drawn from the game camera over a world
        // drawn from the eyes, moved against that world: they shook while sliding (PS VR2 test), and the slide's drop moved
        // them up the view. In VR it now sits between the eyes, as a child of the player body like them, and is placed
        // with them on every path that places them (this method: the camera's update, the paused fallback in ModHost, a
        // portal travel); nothing that moves the game camera reaches it. Unlike the eyes it is not carried through a portal
        // the head pokes through before the body: the floating menus and HUD (UICanvas, placed from this camera, maybe
        // before it moves in a frame) and a paused menu that holds its place stay on the body's side, and a portal shows
        // the same picture from both sides, so they stay in view. In 4-S and Clash mode it stays on the FPS player, as
        // before.
        private static void PlaceUICamera(CameraController cc, Vector3 Middle, Vector3 Push)
        {
            Camera UICamera = Vars.UICamera;
            if (UICamera == null || cc.transform.parent == null || !XRSettings.isDeviceActive) return;
            if (cc == CameraController.Instance && UICamera.transform.parent != cc.transform.parent)
                UICamera.transform.SetParent(cc.transform.parent, true);
            PortalAwareSetTransformFromBody(UICamera.transform, Middle, cc.transform.rotation, false, Push, throughPortals: false);
        }

        // ---- Walls ----
        // The eyes follow the real head, which can lean or step past the player body's collider: walking up to a wall
        // then put the view inside it, which shows black. The view now stops a few centimetres before any level
        // geometry between the body and the head, the way a real head stops at a wall; leaning still moves the view
        // where there is room. One push for both eyes, so the stereo stays intact.
        private const float WallMargin = .12f; // metres kept between the eyes and a wall
        private static Vector3 WallPush()
        {
            CameraController cc = Vars.Registered<CameraController>();
            if (cc == null || cc.transform.parent == null) return Vector3.zero;
            Vector3 Head = InputTracking.GetLocalPosition(XRNode.Head);
            Quaternion ParentRot = TargetRig(cc);
            // from the body's centre line at eye height out to the head, the way the eyes are placed below
            Vector3 From = cc.transform.parent.position + ParentRot * new Vector3(0f, Head.y + HeightAdjust, 0f);
            Vector3 Out = ParentRot * new Vector3(Head.x - HeadCentre.x, 0f, Head.z - HeadCentre.y);
            float Distance = Out.magnitude;
            if (Distance < .001f) return Vector3.zero;
            Vector3 Direction = Out / Distance;
            if (!Physics.SphereCast(From, WallMargin, Direction, out RaycastHit Hit, Distance, LayerMaskDefaults.Get(LMD.Environment), QueryTriggerInteraction.Ignore))
                return Vector3.zero;
            return Direction * Hit.distance - Out;
        }

        // ---- Height ----
        // The eyes were placed at the player body plus the raw tracked height, so the view height depended on the
        // player's real height, on sitting or standing, and on the tracking origin (10 issues: "constant crouch",
        // "too tall", "weapons huge when short", "can't jump past the tutorial"). With "Auto height" the tracked head
        // height is measured once per level (and on the "Recalibrate height" key) and mapped to the game's own eye
        // height, so everybody sees the levels from where the game expects; crouching and leaning stay real.
        // "Height offset (meters)" is added on top either way. The same adjustment moves the hands, so they stay
        // where they are relative to the head.
        private const int CalibrationDelayFrames = 45; // let tracking settle after a level loads
        private static float HeightAdjust;
        private static CameraController CalibratedFor;
        private static int FramesSinceCamera;
        private static bool CalibrationRequested;
        private static float GameEyeHeight, CalibratedHeadHeight = float.NaN;
        // The tracked head's x/z at the last recenter. The eyes were placed at the player body plus the head's offset
        // from the play area's centre, so a player standing away from that centre saw from beside or ahead of the body
        // (and into walls the body touched). At each recenter the head's spot becomes the body's spot; the hands move
        // with it, so they stay where they are relative to the head.
        private static Vector2 HeadCentre;

        // The head's height above the tracking floor when standing, measured at the last calibration; NaN before one.
        // The crouch slide gesture compares the head with it (Systems/Movement/MovementGestures).
        internal static float StandingHeadHeight => CalibratedHeadHeight;

        // Asks for a new height calibration on the next frames (the "Recalibrate height" key).
        public static void RequestHeightCalibration() => CalibrationRequested = true;

        private static void UpdateHeightAdjust(CameraController cc)
        {
            if (cc != CalibratedFor)
            {
                // a new level: its camera's start height is the game's eye height (defaultPos moves down while sliding later)
                CalibratedFor = cc;
                FramesSinceCamera = 0;
                GameEyeHeight = cc.defaultPos.y;
                CalibratedHeadHeight = float.NaN;
            }
            FramesSinceCamera++;

            // recentering runs with auto height off too; only the height part depends on it
            if (CalibrationRequested || (float.IsNaN(CalibratedHeadHeight) && FramesSinceCamera >= CalibrationDelayFrames))
            {
                CalibrationRequested = false;
                Vector3 Head = InputTracking.GetLocalPosition(XRNode.Head);
                CalibratedHeadHeight = Head.y;
                HeadCentre = new Vector2(Head.x, Head.z);
                Vars.Log.LogInfo($"Height calibrated: head {CalibratedHeadHeight:0.00} m above the tracking floor, game eye height {GameEyeHeight:0.00} m"
                               + $" above the player body, \"Height offset\" {Vars.Config.HeightOffset:0.00} m"
                               + $"{(Vars.Config.AutoHeight ? "" : " (auto height off: not applied)")}; head centred on the body, {HeadCentre.magnitude:0.00} m from the play area centre.");
            }

            float Adjust = Vars.Config.HeightOffset;
            if (Vars.Config.AutoHeight && !float.IsNaN(CalibratedHeadHeight)) Adjust += GameEyeHeight - CalibratedHeadHeight;
            HeightAdjust = Adjust;
            LogTrackedHeightOnce(InputTracking.GetLocalPosition(XRNode.Head).y + HeightAdjust);
        }

        // Logs the eye height above the player body once per game, so a player can tune "Height offset" from a number.
        private static bool LoggedTrackedHeight;
        private static void LogTrackedHeightOnce(float eyeHeight)
        {
            if (LoggedTrackedHeight || FramesSinceCamera < CalibrationDelayFrames + 1) return;
            LoggedTrackedHeight = true;
            Vars.Log.LogInfo($"Eye height above the player body: {eyeHeight:0.00} m (auto height {(Vars.Config.AutoHeight ? "on" : "off")}, "
                           + $"\"Height offset\" {Vars.Config.HeightOffset:0.00} m). If the view is too low or too high, change \"Height offset\" in VRTRAKILL_Config.json.");
        }

        // The rotation from tracking space to the world: stick turning and the player's gravity (as the hands are placed).
        public static Quaternion TrackingToWorld()
        {
            CameraController cc = Vars.Registered<CameraController>();
            if (cc == null) return Quaternion.identity;
            Quaternion Target = TargetRig(cc);
            return UpdateGravityEase(cc) ? GravityEase * Target : Target;
        }

        // Places a transform at a pose relative to the player body, with turn and gravity applied, then moves it through crossed portals
        // (unless throughPortals is false: the UI camera).
        public static void PortalAwareSetTransformFromBody(Transform t, Vector3 localPosition, Quaternion worldRotation, bool hands = false, Vector3 worldPush = default, bool throughPortals = true)
        {
            CameraController cc = Vars.Registered<CameraController>();
            if (cc == null || cc.transform.parent == null) return;
            Quaternion parentRot = TargetRig(cc);

            // auto height and "Height offset" move the eyes and the hands together, along the player's up (see UpdateHeightAdjust)
            localPosition.y += HeightAdjust;
            // and the recenter puts the head, not the play area's centre, on the body (see HeadCentre)
            localPosition.x -= HeadCentre.x;
            localPosition.z -= HeadCentre.y;

            Vector3 transformedLocalPos = parentRot * localPosition;
            t.position = cc.transform.parent.position + transformedLocalPos + worldPush;

            if (hands) t.rotation = parentRot * worldRotation;
            else t.rotation = worldRotation;

            // a smoothed gravity change still easing out: turned around the head, which glides to its new place
            if (UpdateGravityEase(cc))
            {
                Vector3 Head = TargetHead(cc, parentRot);
                t.SetPositionAndRotation(Head + GravityEase * (t.position - Head) + GravityShift, GravityEase * t.rotation);
            }

            if (throughPortals) MoveFromPlayerThroughPortals(t);
        }

        // ---- Smooth gravity changes ----
        // A gravity change turns the player's whole frame at once (CameraController.Transform, from NewMovement.SwitchGravity
        // and from portals that change gravity or turn you over). On a monitor the game keeps the view where it was and
        // rolls it to the new up in about half a second (transitionRotationZ, rotationOffset); the mod drops that roll
        // (HandleRotationsAndPositions), so in VR the room turned over in one frame, which is the comfortable choice for
        // most players. "Smooth gravity changes" (off by default, issue #3) turns it over smoothly instead: the player's
        // body and movement take the new gravity at once as before, but the view and the hands (and so the aim), which are
        // placed from the tracking space, keep their old orientation and ease into the new one. They turn around the head,
        // and the head glides in a straight line from where it was to its new place (through a portal, from where the
        // portal carries it, so a portal stays seamless); both shrink to nothing on the game's own curve. Only changes made
        // through CameraController.Transform ease, the ones the game rolls out on a monitor too. A checkpoint, a teleport or
        // the camera's own reset puts the view straight at once, as on a monitor.
        private static Quaternion GravityEase = Quaternion.identity; // the turn still to ease out, in world space, around the head
        private static Vector3 GravityShift;                             // where the head still is from its new place, in world space
        private static float GravityEaseSpeed;                          // the curve's speed, degrees per second
        private static Quaternion RigBeforeTransform = Quaternion.identity;
        private static Vector3 HeadBeforeTransform;
        internal static Vector3? HeadAfterTravel;                         // a portal's head point, until the body has moved (OnTravel)
        internal static int TravelFrame = -1, InstantFrame = -1;
        private static CameraController EaseFor;
        private static int EasedFrame = -1;

        // gravity and stick turning: what the tracking space is placed with when nothing is easing
        private static Quaternion TargetRig(CameraController cc) => cc.gravityRotation * Quaternion.AngleAxis(InputVars.TurnOffset, Vector3.up);
        // where the head goes with that rotation (the eyes and hands are placed the same way)
        private static Vector3 TargetHead(CameraController cc, Quaternion Rig)
        {
            Vector3 Head = InputTracking.GetLocalPosition(XRNode.Head);
            Head.y += HeightAdjust; Head.x -= HeadCentre.x; Head.z -= HeadCentre.y;
            return cc.transform.parent.position + Rig * Head;
        }

        // Moves the easing along its curve once a frame and says whether anything is still easing. With the setting off or
        // in a new level there is nothing.
        private static bool UpdateGravityEase(CameraController cc)
        {
            if (!Vars.Config.Comfort.SmoothGravity || cc != EaseFor)
            {
                EaseFor = cc; StopGravityEase();
                return false;
            }
            // a portal head point the travel never came back for (OnTravel threw)
            if (HeadAfterTravel.HasValue && TravelFrame != Time.frameCount) ResolveTravel(cc);
            if (EasedFrame != Time.frameCount)
            {
                EasedFrame = Time.frameCount;
                float Angle = Quaternion.Angle(Quaternion.identity, GravityEase);
                if (Angle < .05f) StopGravityEase();
                else
                {
                    // the game's own curve for its roll (Mathf.SmoothDampAngle, 0.25 s for about half a second); real time,
                    // so slow motion and hit stops do not stretch it
                    float SmoothTime = Mathf.Clamp(Vars.Config.Comfort.SmoothGravityTime, .1f, 3f) * .5f;
                    float Left = Mathf.SmoothDamp(Angle, 0f, ref GravityEaseSpeed, SmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
                    float Keep = Mathf.Clamp01(Left / Angle);
                    GravityEase = Quaternion.Slerp(Quaternion.identity, GravityEase, Keep);
                    GravityShift *= Keep;
                }
            }
            return GravityEase != Quaternion.identity || GravityShift != Vector3.zero;
        }

        internal static void StopGravityEase()
        {
            GravityEase = Quaternion.identity; GravityShift = Vector3.zero; GravityEaseSpeed = 0f; HeadAfterTravel = null;
        }

        // The head glides from the point it was carried to; a jump too long to be a portal or a gravity change is dropped.
        internal static void ResolveTravel(CameraController cc)
        {
            if (!HeadAfterTravel.HasValue) return;
            Vector3 Shift = HeadAfterTravel.Value - TargetHead(cc, TargetRig(cc));
            GravityShift = Shift.sqrMagnitude < 25f ? Shift : Vector3.zero;
            HeadAfterTravel = null;
        }

        // Moves a transform through any portal crossed between the player and the transform.
        public static void MoveFromPlayerThroughPortals(Transform t)
        {
            CameraController cc = Vars.Registered<CameraController>();
            PortalManagerV2 pm = Vars.Registered<PortalManagerV2>();
            if (cc == null || cc.transform.parent == null || pm == null || pm.Scene == null) return;
            PortalScene Scene = pm.Scene;

            PortalHandle portalHandle;
            Vector3 intersection;
            PortalTravellerFlags portalTravellerFlags = PortalTravellerFlags.Player;

            // a portal scene that is still being set up or torn down (level loads) has no native data yet: no portal then
            bool Crossed;
            try { Crossed = Scene.FindCrossedPortal(cc.transform.parent.position, t.transform.position, out portalHandle, out intersection); }
            catch (System.NullReferenceException) { return; }

            // adapted from PortalManagerV2
            if (Crossed)
            {
                Portal portalObject = Scene.GetPortalObject(portalHandle);
                PortalTravellerFlags travelFlags = portalObject.GetTravelFlags(portalHandle.side);
                bool canTravel = travelFlags.HasFlag(portalTravellerFlags);
                PortalHandleSequence portalSequence = new PortalHandleSequence(new PortalHandle[]
                {
                    portalHandle
                });
                if (canTravel)
                {
                    Matrix4x4 travelMatrix = Scene.GetTravelMatrix(portalHandle);
                    Vector3 vector2 = travelMatrix.MultiplyPoint3x4(intersection);
                    Vector3 direction = travelMatrix.MultiplyPoint3x4(t.transform.position) - vector2;
                    PortalTraversalV2[] intersections;
                    PortalPhysicsV2.ProjectThroughPortals(vector2, direction, pm.empty_lm, out _, out _, out intersections);
                    for (int i = 0; i < intersections.Length; i++)
                    {
                        PortalHandle portalHandle2 = intersections[i].portalHandle;
                        if (!Scene.GetPortalObject(portalHandle2).GetTravelFlags(intersections[i].portalHandle.side).HasFlag(portalTravellerFlags))
                        {
                            canTravel = false;
                            break;
                        }
                    }
                    if (canTravel)
                    {
                        if (intersections.Length != 0)
                        {
                            portalSequence = PortalHandleSequence.Prepend(portalHandle, intersections);
                            travelMatrix = Scene.GetTravelMatrix(portalSequence);
                        }
                        PortalTravelDetails details = PortalTravelDetails.WithInteresction(portalSequence, intersections, travelMatrix, intersection);

                        t.transform.position = details.enterToExit.MultiplyPoint3x4(t.transform.position);
                        t.transform.rotation = details.enterToExit.rotation * t.transform.rotation;
                    }
                }
            }
        }

        // Stores the camera yaw before CameraController.Transform runs, and where the view and the head were (smooth gravity).
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.Transform))]
        static void TransformBefore(CameraController __instance, ref float __state)
        {
            __state = __instance.rotationY;
            if (!Vars.Config.Comfort.SmoothGravity || __instance != EaseFor || __instance.transform.parent == null) return;
            Quaternion Target = TargetRig(__instance);
            RigBeforeTransform = GravityEase * Target;
            HeadBeforeTransform = TargetHead(__instance, Target) + GravityShift;
        }
        // Adds the yaw change from CameraController.Transform to the turn offset, then, with smooth gravity changes on, keeps
        // the view and the head where they were (carried through a portal) and leaves the change to ease out.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.Transform))]
        static void TransformAfter(CameraController __instance, ref float __state, Matrix4x4 matrix)
        {
            InputVars.TurnOffset += __instance.rotationY - __state;
            if (!Vars.Config.Comfort.SmoothGravity || __instance != EaseFor || __instance.transform.parent == null) return;
            if (InstantFrame == Time.frameCount) { StopGravityEase(); return; }
            Quaternion Ease = matrix.rotation * RigBeforeTransform * Quaternion.Inverse(TargetRig(__instance));
            // a portal that only turns you around the up axis needs no easing
            if (Quaternion.Angle(Quaternion.identity, Ease) < .5f) { StopGravityEase(); return; }
            GravityEase = Ease;
            HeadAfterTravel = matrix.MultiplyPoint3x4(HeadBeforeTransform);
            // through a portal the body moves after this (NewMovement.OnTravel); a gravity switch leaves it where it is
            if (TravelFrame != Time.frameCount) ResolveTravel(__instance);
        }
        // A checkpoint, a teleport or the camera's own reset puts the view straight (as on a monitor); no easing is left over.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.ResetCamera))]
        static void ResetCameraAfter() => StopGravityEase();

        // Returns the gun hand position as the camera default position.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CameraController), nameof(CameraController.GetDefaultPos))]
        static bool GetDefaultPos(ref Vector3 __result)
        {
            // Instance never returns null: without a VR hand it auto-creates a VRGunsSystem with no GunOffset
            Controllers.VRGunsSystem Guns = Controllers.VRGunsSystem.Instance;
            __result = Guns != null && Guns.GunOffset != null ? Guns.GunOffset.transform.position : Vector3.zero;
            return false;
        }

        // the player model material for a head whose eye camera did not exist yet
        static Material PendingHeadMaterial;
        // Adds the VR head, with the player model's material, to the left eye.
        static void AddHead(Material PlayerMaterial)
        {
            GameObject head = GameObject.Instantiate(Assets.VHead, leftEye.transform);
            head.transform.localPosition = new Vector3(0, 0, -0.07f);
            head.transform.localScale *= 2f;
            Object.Destroy(head.GetComponent<CapsuleCollider>());
            foreach (Transform t in head.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = LayerMask.NameToLayer("Portal");
            // reuse the player model's material for the correct unlit look
            head.GetComponentInChildren<SkinnedMeshRenderer>().material = PlayerMaterial;
        }

        // Adds the VR head to the left eye, or after the eyes exist, and removes the player model renderers.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PlayerAnimations), nameof(PlayerAnimations.Start))]
        static void RemovePlayerModel(PlayerAnimations __instance)
        {
            // read before the renderers are destroyed below
            Material PlayerMaterial = __instance.transform.GetChild(1).GetComponent<SkinnedMeshRenderer>().material;
            // leftEye can still be the previous scene's destroyed eye when this Start runs before PortalManagerV2.OnEnable
            if (leftEye != null) AddHead(PlayerMaterial);
            else PendingHeadMaterial = PlayerMaterial;

            __instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToList().ForEach(x => UnityEngine.Object.Destroy(x));
            __instance.GetComponentsInChildren<MeshRenderer>(true).ToList().ForEach(x => UnityEngine.Object.Destroy(x));
            __instance.GetComponentsInChildren<GunColorGetter>(true).ToList().ForEach(x => UnityEngine.Object.Destroy(x));
        }
    }

    // The smooth gravity change's exceptions (CameraConverterP, "Smooth gravity changes"), apart so that a game update that
    // changes one of these methods only loses them, not the eye placement in CameraConverterP.
    [HarmonyPatch]
    internal static class SmoothGravityP
    {
        // A respawn and the teleport cheat set the gravity straight and then hand the checkpoint's own gravity to
        // CameraController.Transform in the same call: that is put straight at once too, as on a monitor.
        private static void Instant() { CameraConverterP.InstantFrame = Time.frameCount; CameraConverterP.StopGravityEase(); }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(CheckPoint), nameof(CheckPoint.OnRespawn))]
        static void RespawnBefore() => Instant();
        [HarmonyPostfix]
        [HarmonyPatch(typeof(CheckPoint), nameof(CheckPoint.OnRespawn))]
        static void RespawnAfter() => CameraConverterP.StopGravityEase();

        [HarmonyPrefix]
        [HarmonyPatch(typeof(TeleportCheat), nameof(TeleportCheat.Teleport))]
        static void CheatTeleportBefore() => Instant();
        [HarmonyPostfix]
        [HarmonyPatch(typeof(TeleportCheat), nameof(TeleportCheat.Teleport))]
        static void CheatTeleportAfter() => CameraConverterP.StopGravityEase();

        // a level's teleport only sets the gravity straight when it also sets the view's own rotation; a teleport that
        // only moves the player keeps an easing that is under way, which moves with the player
        [HarmonyPrefix]
        [HarmonyPatch(typeof(TeleportPlayer), nameof(TeleportPlayer.PerformTheTeleport), new[] { typeof(Transform) })]
        static void TeleportBefore(TeleportPlayer __instance, out bool __state)
        {
            __state = __instance.affectRotation && __instance.notRelativeRotation;
            if (__state) Instant();
        }
        [HarmonyPostfix]
        [HarmonyPatch(typeof(TeleportPlayer), nameof(TeleportPlayer.PerformTheTeleport), new[] { typeof(Transform) })]
        static void TeleportAfter(bool __state) { if (__state) CameraConverterP.StopGravityEase(); }

        // Marks a portal traversal, whose CameraController.Transform comes before the body is moved.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(NewMovement), nameof(NewMovement.OnTravel))]
        static void TravelBefore() => CameraConverterP.TravelFrame = Time.frameCount;
        // Once the body is through, the head's glide starts from where the portal carried it. The eyes were placed before the
        // travel this frame and only moved with the body, while both eyes' views are taken after this
        // (PortalPatch.LateUpdateRight): they are placed again, with smooth gravity or without, so neither eye shows the
        // spot behind the entry portal (black or the wall behind it) for one frame. A travel the game refused (false: a wall
        // right behind the exit) leaves the body where it was: no easing then.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(NewMovement), nameof(NewMovement.OnTravel))]
        static void TravelAfter(bool? __result)
        {
            CameraConverterP.TravelFrame = -1;
            CameraController cc = Vars.Registered<CameraController>();
            if (CameraConverterP.HeadAfterTravel.HasValue)
            {
                if (__result != true || cc == null || cc.transform.parent == null) { CameraConverterP.StopGravityEase(); return; }
                CameraConverterP.ResolveTravel(cc);
            }
            else if (__result != true || cc == null || cc.transform.parent == null) return;
            if (CameraConverterP.EyesPlacedFrame == Time.frameCount && cc == CameraController.Instance && !cc.platformerCamera)
                CameraConverterP.HandleRotationsAndPositions(cc);
        }
    }
}
