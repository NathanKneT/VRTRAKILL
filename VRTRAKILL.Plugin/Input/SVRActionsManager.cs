using UnityEngine;
using Valve.VR;
using WindowsInput;
using WindowsInput.Native;
using Plugin.Prefs;
namespace Plugin.Systems.Input
{
    internal static class SVRActionsManager
    {
        // one Windows input simulator for all keyboard and mouse events; a new one per event allocated three objects
        private static readonly InputSimulator InpSim = new InputSimulator();
        // presses go to the virtual keyboard and mouse inside the game (VirtualInput), unless "Windows key presses" is on
        // or the Input System refused the devices
        public static bool UseVirtualInput { get; private set; }
        private static bool WantVirtualInput, VirtualInputTried;

        // Called every frame (ModHost): adds the virtual keyboard and mouse once the game is running. VR, and with it
        // this class, can start inside BepInEx's loader, before the Input System has its device layouts: adding a
        // device then throws (NullReferenceException in InputControlLayout). Nothing is pressed before the menus anyway.
        public static void TickVirtualInput()
        {
            if (!WantVirtualInput || VirtualInputTried || Time.frameCount < 30) return;
            VirtualInputTried = true;
            if (VirtualInput.Init())
            {
                ReleaseAll(); // Windows keys pressed before the switch
                UseVirtualInput = true;
            }
            else Vars.Log.LogInfo("VR buttons are sent as Windows key presses; the game window must have focus.");
        }

        public static bool
            Jump = false,
            Dash = false,
            Slide = false;

        public static bool
            RHPrimaryFire = false,
            RHAltFire = false,
            ChangeVariation = false,
            PrevVariation = false,
            OpenWeaponWheel = false,
            NextWeapon = false,
            PrevWeapon = false;

        public static bool
            Punch = false,
            SwapHand = false,
            Whiplash = false;

        public static bool
            Slot0 = false,
            Slot1 = false, Slot2 = false, Slot3 = false,
            Slot4 = false, Slot5 = false, Slot6 = false,
            Slot7 = false, Slot8 = false, Slot9 = false;

        public static bool Escape = false, MenuBack = false;

        // Returns the input origin name of the action, with Left or Right for the active device.
        public static string FriendlyBindingName(this ISteamVR_Action_In SVRAI)
        {
            string Direction;
            switch (SVRAI.activeDevice)
            {
                case SteamVR_Input_Sources.LeftHand:
                case SteamVR_Input_Sources.LeftFoot:
                case SteamVR_Input_Sources.LeftShoulder:
                    Direction = "Left"; break;
                case SteamVR_Input_Sources.RightHand:
                case SteamVR_Input_Sources.RightFoot:
                case SteamVR_Input_Sources.RightShoulder:
                    Direction = "Right"; break;
                default: Direction = string.Empty; break;
            }
            // GetLocalizedOriginPart's params array is emitted as a SteamVR-scoped EVRInputStringBits typeref that fails to load
            if (string.IsNullOrEmpty(Direction))
                return SVRAI.GetLocalizedOrigin(SteamVR_Input_Sources.Any);
            else return $"{Direction} {SVRAI.GetLocalizedOrigin(SteamVR_Input_Sources.Any)}";
        }

        // Presses or releases the given key and the given mouse button.
        private static void TriggerKey(bool Started, bool Ended, VirtualKeyCode? KeyCode = null, MouseButton? Button = null)
        {
            if (KeyCode != null) TriggerKey((VirtualKeyCode)KeyCode, Started, Ended);
            if (Button != null) TriggerKey((MouseButton)Button, Started, Ended);
        }
        // The presses are real Windows input (SendInput): they go to whatever window has focus, and Windows reads
        // combinations. Two problems players reported (issue #117, 14 comments): with the default binds, slide (Ctrl) +
        // dash (Shift) + pause (Escape) is Ctrl+Shift+Esc and opens Task Manager mid-fight; and presses with the game
        // unfocused land in other programs (a mouse press clicks the desktop). So: track what we hold, send nothing while
        // the game is unfocused, release the modifiers before Escape, and release everything when focus goes.
        private static readonly System.Collections.Generic.HashSet<VirtualKeyCode> HeldKeys = new System.Collections.Generic.HashSet<VirtualKeyCode>();
        private static readonly System.Collections.Generic.HashSet<MouseButton> HeldButtons = new System.Collections.Generic.HashSet<MouseButton>();
        private static readonly VirtualKeyCode[] Modifiers =
        {
            VirtualKeyCode.CONTROL, VirtualKeyCode.LCONTROL, VirtualKeyCode.RCONTROL,
            VirtualKeyCode.SHIFT, VirtualKeyCode.LSHIFT, VirtualKeyCode.RSHIFT,
            VirtualKeyCode.MENU, VirtualKeyCode.LMENU, VirtualKeyCode.RMENU,
            VirtualKeyCode.LWIN, VirtualKeyCode.RWIN,
        };
        private static bool WarnedUnfocused;

        // True when a press may be sent: the game window has focus. Logs once per focus loss when a press is dropped.
        private static bool CanSend()
        {
            if (Application.isFocused) { WarnedUnfocused = false; return true; }
            if (!WarnedUnfocused)
            {
                WarnedUnfocused = true;
                Vars.Log.LogWarning("The ULTRAKILL window does not have focus, so VR button presses are not sent (they would go to another program). Click the ULTRAKILL window to give it focus.");
            }
            return false;
        }

        // Releases every key and mouse button the mod is holding. Called when the game quits.
        public static void ReleaseAll()
        {
            if (UseVirtualInput)
            {
                VirtualInput.ReleaseAll();
                HeldKeys.Clear(); HeldButtons.Clear();
                return;
            }
            foreach (VirtualKeyCode Key in HeldKeys) InpSim.Keyboard.KeyUp(Key);
            HeldKeys.Clear();
            foreach (MouseButton Button in new System.Collections.Generic.List<MouseButton>(HeldButtons)) TriggerKey(Button, false, true);
            HeldButtons.Clear();
        }
        // Windows key presses held when the game loses focus would reach the program that gets it, so they are released.
        // The virtual devices only reach the game, and keep working while another window is in front.
        public static void OnFocusLost()
        {
            if (!UseVirtualInput) ReleaseAll();
        }

        // Presses the key when the action starts and releases it when the action ends.
        private static void TriggerKey(VirtualKeyCode KeyCode, bool Started, bool Ended)
        {
            if (UseVirtualInput)
            {
                // no focus check and no modifier release: nothing reaches Windows
                if (Started) { if (VirtualInput.SetKey(KeyCode, true)) HeldKeys.Add(KeyCode); }
                else if (Ended && HeldKeys.Remove(KeyCode)) VirtualInput.SetKey(KeyCode, false);
                return;
            }
            if (Started)
            {
                if (!CanSend()) return;
                if (KeyCode == VirtualKeyCode.ESCAPE)
                    foreach (VirtualKeyCode Modifier in Modifiers)
                        if (HeldKeys.Remove(Modifier)) InpSim.Keyboard.KeyUp(Modifier); // Esc with Ctrl/Shift/Alt held is a Windows shortcut
                InpSim.Keyboard.KeyDown(KeyCode);
                HeldKeys.Add(KeyCode);
            }
            // only release what we pressed: a stray key up would reach another program
            else if (Ended && HeldKeys.Remove(KeyCode)) InpSim.Keyboard.KeyUp(KeyCode);
        }
        // Presses or releases a mouse button; 3 is XBUTTON1, 4 is XBUTTON2 and 10 scrolls up with no release.
        private static void TriggerKey(MouseButton Button, bool Started, bool Ended)
        {
            if (UseVirtualInput)
            {
                if ((int)Button == 10) { if (Started) VirtualInput.Scroll(1); return; }
                if (Started) { if (VirtualInput.SetButton(Button, true)) HeldButtons.Add(Button); }
                else if (Ended && HeldButtons.Remove(Button)) VirtualInput.SetButton(Button, false);
                return;
            }
            if (Started && !CanSend()) return;
            if (Started && (int)Button != 10) HeldButtons.Add(Button);
            if (Ended && !HeldButtons.Remove(Button)) return;
            if (Started)
                switch (Button)
                {
                    case MouseButton.LeftButton:
                        InpSim.Mouse.LeftButtonDown(); break;
                    case MouseButton.RightButton:
                        InpSim.Mouse.RightButtonDown(); break;
                    case MouseButton.MiddleButton:
                        InpSim.Mouse.MiddleButtonDown(); break;
                    case (MouseButton)3:
                        InpSim.Mouse.XButtonDown(1); break;
                    case (MouseButton)4:
                        InpSim.Mouse.XButtonDown(2); break;
                    case (MouseButton)10:
                        MouseScroll(1); break;
                }
            else if (Ended)
                switch (Button)
                {
                    case MouseButton.LeftButton:
                        InpSim.Mouse.LeftButtonUp(); break;
                    case MouseButton.RightButton:
                        InpSim.Mouse.RightButtonUp(); break;
                    case MouseButton.MiddleButton:
                        InpSim.Mouse.MiddleButtonUp(); break;
                    case (MouseButton)3:
                        InpSim.Mouse.XButtonUp(1); break;
                    case (MouseButton)4:
                        InpSim.Mouse.XButtonUp(2); break;
                }
        }
        // Scrolls the mouse wheel by the given amount, only while the game has focus.
        private static void MouseScroll(int Amount)
        {
            if (UseVirtualInput) { VirtualInput.Scroll(Amount); return; }
            if (!CanSend()) return;
            InpSim.Mouse.VerticalScroll(Amount);
        }

        // Adds the SteamVR action listeners that drive movement, guns, arms and key presses.
        public static void Init()
        {
            WantVirtualInput = !Vars.Config.Controllers.WindowsKeyPresses;
            if (!WantVirtualInput) Vars.Log.LogInfo("VR buttons are sent as Windows key presses (\"Windows key presses\" is on); the game window must have focus.");
            // the first per-hand read (UIInteraction, the pose trackers) adds a source and updates it at once, mid-frame,
            // which logs NoData; added here, in SteamVR_Input's startup frame, their first update waits for the input update
            SteamVR_Actions._default.Shoot.ForceAddSourceToUpdateList(SteamVR_Input_Sources.LeftHand);
            SteamVR_Actions._default.Shoot.ForceAddSourceToUpdateList(SteamVR_Input_Sources.RightHand);
            SteamVR_Actions._default.Punch.ForceAddSourceToUpdateList(SteamVR_Input_Sources.LeftHand);
            SteamVR_Actions._default.Punch.ForceAddSourceToUpdateList(SteamVR_Input_Sources.RightHand);
            SteamVR_Actions._default.LeftPose.ForceAddSourceToUpdateList(SteamVR_Input_Sources.LeftHand);
            SteamVR_Actions._default.RightPose.ForceAddSourceToUpdateList(SteamVR_Input_Sources.RightHand);

            // Movement
            Listen(SteamVR_Actions._default.Movement, MovementH);
            Listen(SteamVR_Actions._default.Turn, TurnH);
            Listen(SteamVR_Actions._default.Jump, JumpH);
            Listen(SteamVR_Actions._default.Slide, SlideH);
            Listen(SteamVR_Actions._default.Dash, DashH);

            // Arms
            Listen(SteamVR_Actions._default.Punch, PunchH);
            Listen(SteamVR_Actions._default.SwapHand, SwapHandH);
            Listen(SteamVR_Actions._default.Whiplash, WhiplashH);

            // Guns
            Listen(SteamVR_Actions._default.Shoot, RHShootH);
            Listen(SteamVR_Actions._default.AltShoot, RHAltShootH);
            Listen(SteamVR_Actions._default.IterateWeapon, IterateWeaponH);
            Listen(SteamVR_Actions._default.ChangeWeaponVariation, ChangeWeaponVariationH);
            Listen(SteamVR_Actions._default.NextWeapon, NextWeaponH);
            Listen(SteamVR_Actions._default.PrevWeapon, PrevWeaponH);

            // Weapon quick switch, open weapon wheel
            Listen(SteamVR_Actions._default.OpenWeaponWheel, OpenWeaponWheelH);
            Listen(SteamVR_Actions._default.WeaponWheelScroll, WeaponWheelScrollH);

            // Slots
            Listen(SteamVR_Actions._default.Slot0, Slot0H);
            Listen(SteamVR_Actions._default.Slot1, Slot1H);
            Listen(SteamVR_Actions._default.Slot2, Slot2H);
            Listen(SteamVR_Actions._default.Slot3, Slot3H);
            Listen(SteamVR_Actions._default.Slot4, Slot4H);
            Listen(SteamVR_Actions._default.Slot5, Slot5H);
            Listen(SteamVR_Actions._default.Slot6, Slot6H);
            Listen(SteamVR_Actions._default.Slot7, Slot7H);
            Listen(SteamVR_Actions._default.Slot8, Slot8H);
            Listen(SteamVR_Actions._default.Slot9, Slot9H);

            // Go back, pause, etc.
            Listen(SteamVR_Actions._default.Escape, EscapeH);

            // the generated SteamVR_Actions class has no WeaponWheelHold, PrevVariation or MenuBack, so they are built from their paths and updated in UpdateRuntimeActions
            try
            {
                SteamVR_Action_Boolean Hold = SteamVR_Action.Create<SteamVR_Action_Boolean>("/actions/default/in/WeaponWheelHold");
                Hold.Initialize(true, false);
                if (Hold.handle == 0) Vars.Log.LogWarning("SteamVR has no handle for the WeaponWheelHold action. The weapon wheel closes after the long press delay.");
                else
                {
                    Hold.ForceAddSourceToUpdateList(SteamVR_Input_Sources.Any);
                    Listen(Hold, WeaponWheelHoldH);
                    WeaponWheelHoldAction = Hold;
                }
            }
            // a failed optional action must not stop VR start-up
            catch (System.Exception E) { Vars.Log.LogWarning($"The weapon wheel closes after the long press delay, the WeaponWheelHold action failed: {E.Message}"); }
            RuntimeActionsInitFrame = Time.frameCount;
            try
            {
                SteamVR_Action_Boolean Prev = SteamVR_Action.Create<SteamVR_Action_Boolean>("/actions/default/in/PrevVariation");
                Prev.Initialize(true, false);
                if (Prev.handle == 0) Vars.Log.LogWarning("SteamVR has no handle for the PrevVariation action. Previous weapon variation is off.");
                else
                {
                    Prev.ForceAddSourceToUpdateList(SteamVR_Input_Sources.Any);
                    Listen(Prev, PrevVariationH);
                    PrevVariationAction = Prev;
                }
            }
            // a failed optional action must not stop VR start-up
            catch (System.Exception E) { Vars.Log.LogWarning($"Previous weapon variation is off, the PrevVariation action failed: {E.Message}"); }
            try
            {
                SteamVR_Action_Boolean Back = SteamVR_Action.Create<SteamVR_Action_Boolean>("/actions/default/in/MenuBack");
                Back.Initialize(true, false);
                if (Back.handle == 0) { Vars.Log.LogWarning("SteamVR has no handle for the MenuBack action. Back in menus is off."); return; }
                Back.ForceAddSourceToUpdateList(SteamVR_Input_Sources.Any);
                Listen(Back, MenuBackH);
                MenuBackAction = Back;
            }
            // a failed optional action must not stop VR start-up
            catch (System.Exception E) { Vars.Log.LogWarning($"Back in menus is off, the MenuBack action failed: {E.Message}"); }
        }

        // Adds the update listener, and releases the bind when the action goes inactive (SteamVR dashboard, lost controller), since onUpdate then stops.
        private static void Listen(SteamVR_Action_Boolean Action, SteamVR_Action_Boolean.UpdateHandler Handler)
        {
            Action.AddOnUpdateListener(Handler, SteamVR_Input_Sources.Any);
            Action.AddOnActiveChangeListener((FromAction, FromSource, Active) => { if (!Active) Handler(FromAction, FromSource, false); }, SteamVR_Input_Sources.Any);
        }
        // Adds the update listener, and centers the stick when the action goes inactive, since onUpdate then stops.
        private static void Listen(SteamVR_Action_Vector2 Action, SteamVR_Action_Vector2.UpdateHandler Handler)
        {
            Action.AddOnUpdateListener(Handler, SteamVR_Input_Sources.Any);
            Action.AddOnActiveChangeListener((FromAction, FromSource, Active) => { if (!Active) Handler(FromAction, FromSource, Vector2.zero, Vector2.zero); }, SteamVR_Input_Sources.Any);
        }

        // Stores the movement stick axis.
        private static void MovementH(SteamVR_Action_Vector2 fromAction, SteamVR_Input_Sources fromSource, Vector2 axis, Vector2 delta)
        { InputVars.MoveVector = axis; }
        // Stores the turn stick axis and, while paused, scrolls the menu every frame the stick is pushed up or down.
        private static void TurnH(SteamVR_Action_Vector2 fromAction, SteamVR_Input_Sources fromSource, Vector2 axis, Vector2 delta)
        {
            InputVars.TurnVector = axis;
            if (!Vars.IsPaused || Vars.IsWeaponWheelPresent) return;
            // menus scroll naturally: stick up moves the list up
            float Threshold = Vars.Config.Controllers.Deadzone * 1.5f;
            if (axis.y > Threshold) MouseScroll(1);
            if (axis.y < -Threshold) MouseScroll(-1);
        }
        // true while the held jump selects in a menu or clicks a shop item instead of jumping
        public static bool JumpSelects { get; private set; }
        private static VirtualKeyCode? JumpKey; private static MouseButton? JumpButton;
        // Presses the jump bind, nothing in a menu, or the shoot bind with the laser on a shop item, and releases the bind it pressed.
        private static void JumpH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            if (newState != Jump)
            {
                Jump = newState;
                // a menu or shop can close while held, so the release goes to whatever the press sent
                if (Jump)
                {
                    bool Menu = Vars.IsPaused, Shop = !Menu && Vars.IsPlayerUsingShop && UI.UIInteraction.OverItem;
                    JumpSelects = Menu || Shop;
                    JumpKey = Menu ? null : Shop ? ConfigMaster.KShoot : ConfigMaster.KJump;
                    JumpButton = Menu ? null : Shop ? ConfigMaster.MShoot : ConfigMaster.MJump;
                }
                TriggerKey(Jump, !Jump, JumpKey, JumpButton);
            }
        }
        // Presses or releases the slide bind when the slide action changes.
        private static void SlideH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { SlideButton = newState; ApplySlide(); }
        // The slide key is down while the button or a movement gesture (slam with fists, crouch) asks for it.
        private static bool SlideButton, SlideGesture;
        internal static void SetSlideGesture(bool Down)
        {
            if (Down == SlideGesture) return;
            SlideGesture = Down; ApplySlide();
        }
        private static void ApplySlide()
        {
            bool Now = SlideButton || SlideGesture;
            if (Now != Slide) { Slide = Now; TriggerKey(Slide, !Slide, ConfigMaster.KSlide, ConfigMaster.MSlide); }
        }
        // Presses or releases the dash bind when the dash action changes.
        private static void DashH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Dash) { Dash = newState; TriggerKey(Dash, !Dash, ConfigMaster.KDash, ConfigMaster.MDash); } }

        private static VirtualKeyCode? PunchKey; private static MouseButton? PunchButton;
        // Presses the punch bind, the shoot bind while the player is frozen or in a shop, or nothing in a menu, and releases the bind it pressed.
        // Developer test hook only (DevTestHooks): drives buttons the way their SteamVR actions do.
        internal static void TestPunchButton(bool down) => PunchH(null, SteamVR_Input_Sources.Any, down);
        internal static void TestButton(string Name, bool Down)
        {
            switch (Name)
            {
                case "slide": SlideH(null, SteamVR_Input_Sources.Any, Down); break;
                case "dash": DashH(null, SteamVR_Input_Sources.Any, Down); break;
                case "escape": EscapeH(null, SteamVR_Input_Sources.Any, Down); break;
                case "whiplash": WhiplashH(null, SteamVR_Input_Sources.Any, Down); break;
                case "jump": JumpH(null, SteamVR_Input_Sources.Any, Down); break;
                case "shoot": RHShootH(null, SteamVR_Input_Sources.Any, Down); break;
                case "slot1": Slot1H(null, SteamVR_Input_Sources.Any, Down); break;
                case "slot2": Slot2H(null, SteamVR_Input_Sources.Any, Down); break;
                case "next": NextWeaponH(null, SteamVR_Input_Sources.Any, Down); break;
                // the weapon wheel button: SteamVR sends its held and its click outputs together
                case "wheel": OpenWeaponWheelH(null, SteamVR_Input_Sources.Any, Down); WeaponWheelHoldH(null, SteamVR_Input_Sources.Any, Down); break;
                case "stickup": IterateWeaponH(null, SteamVR_Input_Sources.Any, Down ? Vector2.up : Vector2.zero, Vector2.zero); break;
                case "stickdown": IterateWeaponH(null, SteamVR_Input_Sources.Any, Down ? Vector2.down : Vector2.zero, Vector2.zero); break;
            }
        }
        private static void PunchH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            if (newState != Punch)
            {
                Punch = newState;
                // the frozen or shop state can change while held; releasing the other bind left this one down
                if (Punch)
                {
                    // in a menu the trigger only clicks the laser target (UIInteraction)
                    bool Menu = Vars.IsPaused, Shoot = Vars.IsPlayerFrozen || Vars.IsPlayerUsingShop;
                    PunchKey = Menu ? null : Shoot ? ConfigMaster.KShoot : ConfigMaster.KPunch;
                    PunchButton = Menu ? null : Shoot ? ConfigMaster.MShoot : ConfigMaster.MPunch;
                }
                TriggerKey(Punch, !Punch, PunchKey, PunchButton);
            }
        }
        // Presses or releases the change fist bind when the swap hand action changes.
        private static void SwapHandH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != SwapHand) { SwapHand = newState; TriggerKey(SwapHand, !SwapHand, ConfigMaster.KSwapHand, ConfigMaster.MSwapHand); } }
        // Presses or releases the whiplash bind when the whiplash action changes.
        private static void WhiplashH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            WhiplashButton = newState;
            if (!newState) WhiplashYanked = false; // the next press throws again
            ApplyWhiplash();
        }
        // The whiplash key is down while the button is held, until a yank of the arm hand lets it go: the game pulls on
        // the release (MovementGestures, "Pull the whiplash by yanking").
        private static bool WhiplashButton, WhiplashYanked;
        internal static bool YankWhiplash()
        {
            if (!WhiplashButton || WhiplashYanked) return false;
            WhiplashYanked = true; ApplyWhiplash();
            return true;
        }
        private static void ApplyWhiplash()
        {
            bool Now = WhiplashButton && !WhiplashYanked;
            if (Now != Whiplash) { Whiplash = Now; TriggerKey(Whiplash, !Whiplash, ConfigMaster.KWhiplash, ConfigMaster.MWhiplash); }
        }

        private static bool ShootInMenu;
        // Presses or releases the shoot bind, but sends nothing for a press that started in a menu, where the trigger clicks the laser target.
        private static void RHShootH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            if (newState != RHPrimaryFire)
            {
                RHPrimaryFire = newState;
                // decided at the press, so a menu that closes while held never fires on release
                if (RHPrimaryFire) ShootInMenu = Vars.IsPaused;
                if (!ShootInMenu) TriggerKey(RHPrimaryFire, !RHPrimaryFire, ConfigMaster.KShoot, ConfigMaster.MShoot);
            }
        }
        // Presses or releases the alt fire bind when the alt shoot action changes.
        private static void RHAltShootH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != RHAltFire) { RHAltFire = newState; TriggerKey(RHAltFire, !RHAltFire, ConfigMaster.KAltShoot, ConfigMaster.MAltShoot); } }

        private static bool IterateLatched;
        // Scrolls once per up or down flick in play, unless paused (TurnH scrolls menus) or the weapon wheel is open.
        // The default layouts put it on the turn stick: up is the next weapon, like the mouse wheel up.
        private static void IterateWeaponH(SteamVR_Action_Vector2 fromAction, SteamVR_Input_Sources fromSource, Vector2 axis, Vector2 delta)
        {
            // a stick still pushed when a menu or the wheel closes must come back to the middle first
            if (Vars.IsWeaponWheelPresent || Vars.IsPaused) { IterateLatched = true; return; }
            // the turn stick's click slides, and a click can tilt the stick, so a slide never switches weapons and the
            // stick must come back to the middle after it
            if (Slide) { IterateLatched = true; return; }
            // a firm push only, for the same reason
            float Threshold = Mathf.Max(0.6f, Vars.Config.Controllers.Deadzone * 1.5f);
            // onUpdate fires every frame and the game takes a scroll every 0.1 s, so latch until the stick returns
            if (IterateLatched)
            {
                if (Mathf.Abs(axis.y) < Vars.Config.Controllers.Deadzone) IterateLatched = false;
                return;
            }
            // left and right turn (VRControllerLocations), so only a mostly vertical push switches weapons
            if (Mathf.Abs(axis.y) > Threshold && Mathf.Abs(axis.y) > Mathf.Abs(axis.x))
            {
                IterateLatched = true;
                MouseScroll(axis.y > 0 ? 1 : -1);
            }
        }
        // Presses or releases the change variation bind when the action changes.
        private static void ChangeWeaponVariationH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != ChangeVariation) { ChangeVariation = newState; TriggerKey(ChangeVariation, !ChangeVariation, ConfigMaster.KChangeVariation, ConfigMaster.MChangeVariation); } }
        private static SteamVR_Action_Boolean PrevVariationAction;
        // Presses or releases the previous variation bind when the action changes. Like the key, a press under 0.25 s
        // changes the variation and a longer one opens the weapon wheel (GunControl).
        private static void PrevVariationH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != PrevVariation) { PrevVariation = newState; TriggerKey(PrevVariation, !PrevVariation, ConfigMaster.KPrevVariation, ConfigMaster.MPrevVariation); } }
        // Scrolls the mouse wheel up once when the next weapon action is pressed.
        private static void NextWeaponH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != NextWeapon) { NextWeapon = newState; if (NextWeapon) MouseScroll(1); } }
        // Scrolls the mouse wheel down once when the previous weapon action is pressed.
        private static void PrevWeaponH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != PrevWeapon) { PrevWeapon = newState; if (PrevWeapon) MouseScroll(-1); } }

        private static bool WeaponWheelHeld, LastWeaponDown;
        private static SteamVR_Action_Boolean WeaponWheelHoldAction;
        // Starts timing a press of the weapon wheel button; TickWeaponWheel does the rest.
        private static void OpenWeaponWheelH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            if (newState == OpenWeaponWheel) return;
            OpenWeaponWheel = newState;
            if (OpenWeaponWheel) StartWheelPress();
        }
        // Stores the weapon wheel button's click. SteamVR's held output ends after the long press delay (1 s at most), so
        // the click says when a long press really ends.
        private static void WeaponWheelHoldH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            if (newState == WeaponWheelHeld) return;
            WeaponWheelHeld = newState;
            if (WeaponWheelHeld) StartWheelPress();
        }

        // The game's hold time for the weapon wheel, which is also the longest tap for quick swap (GunControl, in game time).
        private const float WheelHoldTime = 0.25f;
        // Longer than SteamVR's double press, so the pause's second press finds the first press's swap (EscapeH).
        private const float DoubleTapWindow = 0.75f;
        private static float WheelPressTime = -1f, LastWeaponDownTime, LastQuickSwapTime = -10f;
        private static bool WheelPressInMenu, LastWeaponLong;
        // Starts timing a press of the weapon wheel button (its held or its click output, whichever comes first).
        private static void StartWheelPress()
        {
            if (LastWeaponDown || WheelPressTime >= 0f) return;
            WheelPressTime = Time.time;
            WheelPressInMenu = Vars.IsPaused;
        }
        // The button holds the "Last Used Weapon" key, or "Previous Variation" when the game has none (ConfigMaster),
        // and a short press of either key does something else (a quick swap the key may not reach, a variation change).
        // So the mod times the press every frame: shorter than WheelHoldTime is a quick swap; longer presses the key and
        // makes the game read it as already held (MakeWheelKeyLong), so the game opens the wheel at once and the key's
        // release only picks the wheel's weapon. The key goes up with the button.
        private static void TickWeaponWheel()
        {
            bool Down = OpenWeaponWheel || WeaponWheelHeld;
            float Now = Time.time;
            if (WheelPressTime >= 0f)
            {
                if (!Down)
                {
                    WheelPressTime = -1f;
                    // a press in a menu goes back a page (MenuBackH)
                    if (!WheelPressInMenu && !Vars.IsPaused && QuickSwap()) LastQuickSwapTime = Now;
                }
                else if (Now - WheelPressTime >= WheelHoldTime)
                {
                    WheelPressTime = -1f;
                    LastWeaponDown = true; LastWeaponLong = false; LastWeaponDownTime = Time.unscaledTime;
                    TriggerKey(true, false, ConfigMaster.KLastWeapon, ConfigMaster.MLastWeapon);
                }
            }
            else if (LastWeaponDown)
            {
                if (!LastWeaponLong) LastWeaponLong = MakeWheelKeyLong();
                // the game reads the key a frame or two after it is sent; without a key or game input, stop waiting.
                // A pause lets go at once: it closes the wheel, and a key held through it would reopen the wheel after.
                bool Waited = LastWeaponLong || Time.unscaledTime - LastWeaponDownTime > 0.5f;
                if ((!Down && Waited) || Vars.IsPaused)
                {
                    LastWeaponDown = false;
                    TriggerKey(false, true, ConfigMaster.KLastWeapon, ConfigMaster.MLastWeapon);
                }
            }
        }
        private static readonly System.Reflection.MethodInfo SetPerformedTime =
            HarmonyLib.AccessTools.PropertySetter(typeof(InputActionState), nameof(InputActionState.PerformedTime));
        private static bool PerformedTimeFailed;
        // Moves the press time of the key the mod holds ("Last Used Weapon", or "Previous Variation") back by more than the
        // wheel's hold time: the game shows the wheel on its next frame, and reads the release as the end of a long
        // press. Measuring it in game time would not work: the open wheel slows the game to a quarter.
        // Returns true once the game has the key down.
        private static bool MakeWheelKeyLong()
        {
            try
            {
                PlayerInput Source = MonoSingleton<InputManager>.Instance?.InputSource;
                if (Source == null) return false;
                // only that key: another button may hold the other action for itself
                InputActionState State = ConfigMaster.LastWeaponIsPrevVariation ? Source.PreviousVariation : Source.LastWeapon;
                if (State == null || !State.IsPressed) return false;
                if (State.HoldTime < WheelHoldTime * 2f) SetPerformedTime.Invoke(State, new object[] { Time.time - WheelHoldTime * 2f });
                return true;
            }
            catch (System.Exception E)
            {
                if (!PerformedTimeFailed) { PerformedTimeFailed = true; Vars.Log.LogWarning($"The weapon wheel key can't be made a long press: {E.Message}"); }
                return false;
            }
        }
        // Switches to the last used weapon, as the game does for a short "Last Used Weapon" press (GunControl.Update).
        // Returns true when it switched.
        private static bool QuickSwap()
        {
            try
            {
                GunControl GC = MonoSingleton<GunControl>.Instance;
                if (!GC || !GC.activated || GameStateManager.Instance == null || GameStateManager.Instance.PlayerInputLocked) return false;
                int Slot = GC.lastSlotIndex; // 69 is the game's "none"
                if (Slot < 1 || Slot > GC.slots.Count || GC.slots[Slot - 1] == null) return false;
                GC.SwitchWeapon(Slot, null, useRetainedVariation: true);
                return true;
            }
            catch (System.Exception E) { Vars.Log.LogWarning($"Quick swap failed: {E.Message}"); return false; }
        }
        // Stores the weapon wheel stick axis.
        private static void WeaponWheelScrollH(SteamVR_Action_Vector2 fromAction, SteamVR_Input_Sources fromSource, Vector2 axis, Vector2 delta)
        { InputVars.WWVector = axis; }

        // Presses or releases the slot 0 bind when the slot 0 action changes.
        private static void Slot0H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot0) { Slot0 = newState; TriggerKey(Slot0, !Slot0, ConfigMaster.KSlot0, ConfigMaster.MSlot0); } }
        // Presses or releases the slot 1 bind when the slot 1 action changes.
        private static void Slot1H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot1) { Slot1 = newState; TriggerKey(Slot1, !Slot1, ConfigMaster.KSlot1, ConfigMaster.MSlot1); } }
        // Presses or releases the slot 2 bind when the slot 2 action changes.
        private static void Slot2H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot2) { Slot2 = newState; TriggerKey(Slot2, !Slot2, ConfigMaster.KSlot2, ConfigMaster.MSlot2); } }
        // Presses or releases the slot 3 bind when the slot 3 action changes.
        private static void Slot3H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot3) { Slot3 = newState; TriggerKey(Slot3, !Slot3, ConfigMaster.KSlot3, ConfigMaster.MSlot3); } }
        // Presses or releases the slot 4 bind when the slot 4 action changes.
        private static void Slot4H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot4) { Slot4 = newState; TriggerKey(Slot4, !Slot4, ConfigMaster.KSlot4, ConfigMaster.MSlot4); } }
        // Presses or releases the slot 5 bind when the slot 5 action changes.
        private static void Slot5H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot5) { Slot5 = newState; TriggerKey(Slot5, !Slot5, ConfigMaster.KSlot5, ConfigMaster.MSlot5); } }
        // Presses or releases the slot 6 bind when the slot 6 action changes.
        private static void Slot6H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot6) { Slot6 = newState; TriggerKey(Slot6, !Slot6, ConfigMaster.KSlot6, ConfigMaster.MSlot6); } }
        // Presses or releases the slot 7 bind when the slot 7 action changes.
        private static void Slot7H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot7) { Slot7 = newState; TriggerKey(Slot7, !Slot7, ConfigMaster.KSlot7, ConfigMaster.MSlot7); } }
        // Presses or releases the slot 8 bind when the slot 8 action changes.
        private static void Slot8H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot8) { Slot8 = newState; TriggerKey(Slot8, !Slot8, ConfigMaster.KSlot8, ConfigMaster.MSlot8); } }
        // Presses or releases the slot 9 bind when the slot 9 action changes.
        private static void Slot9H(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        { if (newState != Slot9) { Slot9 = newState; TriggerKey(Slot9, !Slot9, ConfigMaster.KSlot9, ConfigMaster.MSlot9); } }

        // Presses or releases Escape when the escape action changes.
        private static void EscapeH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            if (newState == Escape) return;
            Escape = newState;
            // a double press of the weapon wheel button pauses, and its first press was a quick swap: swap back first,
            // before the pause locks input. The button is down for its second press; a pause button is another button.
            if (Escape && !Vars.IsPaused && Time.time - LastQuickSwapTime < DoubleTapWindow)
            {
                // SteamVR may update this action before the button's click this frame
                WeaponWheelHoldAction?.UpdateValues();
                if (OpenWeaponWheel || WeaponWheelHeld) { LastQuickSwapTime = -10f; QuickSwap(); }
            }
            TriggerKey(Escape, !Escape, VirtualKeyCode.ESCAPE, null);
        }

        private static SteamVR_Action_Boolean MenuBackAction;
        private static int RuntimeActionsInitFrame;
        private static bool MenuBackSent;
        // Updates the WeaponWheelHold, PrevVariation and MenuBack actions once per frame; SteamVR_Input only updates the actions of the generated class.
        public static void UpdateRuntimeActions()
        {
            // a read before SteamVR_Input's first update of the action set logs NoData
            if (Time.frameCount <= RuntimeActionsInitFrame + 1) return;
            WeaponWheelHoldAction?.UpdateValues();
            PrevVariationAction?.UpdateValues();
            MenuBackAction?.UpdateValues();
            TickWeaponWheel();
        }
        // Presses Escape, the game's menu back key, for a press that starts in a menu, and releases it with the press.
        private static void MenuBackH(SteamVR_Action_Boolean fromAction, SteamVR_Input_Sources fromSource, bool newState)
        {
            if (newState == MenuBack) return;
            MenuBack = newState;
            // in play the button pauses only on a double press (Escape action), so a single press there does nothing
            if (MenuBack) MenuBackSent = Vars.IsPaused;
            if (MenuBackSent) TriggerKey(MenuBack, !MenuBack, VirtualKeyCode.ESCAPE, null);
        }
    }
}
