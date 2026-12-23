using System;
using System.IO;
using WindowsInput;
using WindowsInput.Native;
using Plugin.Systems.Input;
using Plugin.Systems;

namespace Plugin.Prefs
{
    public sealed class ConfigMaster
    {
        private static string FoundConfigPath;
        // The config file, looked up once per game start.
        public static string ConfigPath => FoundConfigPath ??= Locate(BepInEx.Paths.ConfigPath, PluginInfo.PluginPath);

        // Returns the config file to use. Up to 2.0.5 it was next to the DLL, a folder mod managers empty at every update:
        // a file still there is moved to BepInEx/config.
        public static string Locate(string ConfigDir, string PluginDir)
        {
            string New = Path.Combine(ConfigDir, "VRTRAKILL_Config.json"), Old = Path.Combine(PluginDir, "VRTRAKILL_Config.json");
            if (!File.Exists(Old)) return New;
            if (File.Exists(New))
            {
                Vars.Log.LogWarning("Two settings files: BepInEx/config/VRTRAKILL_Config.json is used. The old VRTRAKILL_Config.json in the mod's own folder is not, you can delete it.");
                return New;
            }
            try
            {
                Directory.CreateDirectory(ConfigDir);
                File.Move(Old, New);
            }
            catch (Exception E)
            {
                Vars.Log.LogWarning("Unable to move VRTRAKILL_Config.json from the mod's own folder to BepInEx/config: " + E.Message + "\nUsing it where it is; the next start tries again.");
                return Old;
            }
            Vars.Log.LogMessage("Your settings were moved from the mod's own folder to BepInEx/config/VRTRAKILL_Config.json.");
            return New;
        }

        // true when KLastWeapon / MLastWeapon are the "Previous Variation" key (the game has no "Last Used Weapon" key)
        public static bool LastWeaponIsPrevVariation;

        public static VirtualKeyCode?
            KShoot = null, KAltShoot = null, KPunch = null,

            KJump = null, KSlide = null, KDash = null,

            KLastWeapon = null, KPrevWeapon = null, KNextWeapon = null,
            KChangeVariation = null, KPrevVariation = null,

            KSwapHand = null,
            KWhiplash = null,

            KSlot0 = null, KSlot1 = null, KSlot2 = null,
            KSlot3 = null, KSlot4 = null, KSlot5 = null,
            KSlot6 = null, KSlot7 = null, KSlot8 = null, KSlot9 = null;
        public static MouseButton?
            MShoot = null, MAltShoot = null, MPunch = null,

            MJump = null, MSlide = null, MDash = null,

            MLastWeapon = null, MPrevWeapon = null, MNextWeapon = null,
            MChangeVariation = null, MPrevVariation = null,

            MSwapHand = null,
            MWhiplash = null,

            MSlot0 = null, MSlot1 = null, MSlot2 = null,
            MSlot3 = null, MSlot4 = null, MSlot5 = null,
            MSlot6 = null, MSlot7 = null, MSlot8 = null, MSlot9 = null;

        // Joystick8Button9 is an unused placeholder; Unity rejects a null KeyCode
        public static UnityEngine.KeyCode?
            ToggleStreamerView = UnityEngine.KeyCode.Joystick8Button9,
            CycleComparison = UnityEngine.KeyCode.Joystick8Button9,

            TPCamUp = UnityEngine.KeyCode.Joystick8Button9,
            TPCamDown = UnityEngine.KeyCode.Joystick8Button9,
            TPCamLeft = UnityEngine.KeyCode.Joystick8Button9,
            TPCamRight = UnityEngine.KeyCode.Joystick8Button9,
            TPCamHoldMoveMode = UnityEngine.KeyCode.Joystick8Button9,

            ToggleAvatarSizeAdj = UnityEngine.KeyCode.Joystick8Button9,

            RecalibrateHeight = UnityEngine.KeyCode.Joystick8Button9;

        // Converts the game and VR binds in the config to key codes.
        public static void Init()
        {
            ConvertJSONToKeys(Vars.Config.UKBinds);
            ConvertJSONToKeys(Vars.Config.VRBinds);
        }

        // Converts the game binds to keyboard keys and mouse buttons for the input simulator.
        private static void ConvertJSONToKeys(UKBindings.ModifiedActions Binds)
        {
            try
            {
                #region Keys
                InputMap.Keys.TryGetValue(Binds.PrimaryFire[0].Path, out KShoot);
                InputMap.Keys.TryGetValue(Binds.SecondaryFire[0].Path, out KAltShoot);
                InputMap.Keys.TryGetValue(Binds.Punch[0].Path, out KPunch);

                InputMap.Keys.TryGetValue(Binds.Jump[0].Path, out KJump);
                InputMap.Keys.TryGetValue(Binds.Slide[0].Path, out KSlide);
                InputMap.Keys.TryGetValue(Binds.Dodge[0].Path, out KDash);

                InputMap.Keys.TryGetValue(Binds.LastWeapon[0].Path, out KLastWeapon);
                InputMap.Keys.TryGetValue(Binds.ChangeVariation[0].Path, out KChangeVariation);
                InputMap.Keys.TryGetValue(Binds.PrevVariation[0].Path, out KPrevVariation);

                InputMap.Keys.TryGetValue(Binds.ChangeFist[0].Path, out KSwapHand);
                InputMap.Keys.TryGetValue(Binds.Hook[0].Path, out KWhiplash);

                InputMap.Keys.TryGetValue(Binds.Slot0[0].Path, out KSlot0);
                InputMap.Keys.TryGetValue(Binds.Slot1[0].Path, out KSlot1);
                InputMap.Keys.TryGetValue(Binds.Slot2[0].Path, out KSlot2);
                InputMap.Keys.TryGetValue(Binds.Slot3[0].Path, out KSlot3);
                InputMap.Keys.TryGetValue(Binds.Slot4[0].Path, out KSlot4);
                InputMap.Keys.TryGetValue(Binds.Slot5[0].Path, out KSlot5);
                InputMap.Keys.TryGetValue(Binds.Slot6[0].Path, out KSlot6);
                InputMap.Keys.TryGetValue(Binds.Slot7[0].Path, out KSlot7);
                InputMap.Keys.TryGetValue(Binds.Slot8[0].Path, out KSlot8);
                InputMap.Keys.TryGetValue(Binds.Slot9[0].Path, out KSlot9);
                #endregion

                #region MouseKeys
                InputMap.KeysM.TryGetValue(Binds.PrimaryFire[0].Path, out MShoot);
                InputMap.KeysM.TryGetValue(Binds.SecondaryFire[0].Path, out MAltShoot);
                InputMap.KeysM.TryGetValue(Binds.Punch[0].Path, out MPunch);

                InputMap.KeysM.TryGetValue(Binds.Jump[0].Path, out MJump);
                InputMap.KeysM.TryGetValue(Binds.Slide[0].Path, out MSlide);
                InputMap.KeysM.TryGetValue(Binds.Dodge[0].Path, out MDash);

                InputMap.KeysM.TryGetValue(Binds.LastWeapon[0].Path, out MLastWeapon);
                InputMap.KeysM.TryGetValue(Binds.ChangeVariation[0].Path, out MChangeVariation);
                InputMap.KeysM.TryGetValue(Binds.PrevVariation[0].Path, out MPrevVariation);

                InputMap.KeysM.TryGetValue(Binds.ChangeFist[0].Path, out MSwapHand);
                InputMap.KeysM.TryGetValue(Binds.Hook[0].Path, out MWhiplash);

                InputMap.KeysM.TryGetValue(Binds.Slot0[0].Path, out MSlot0);
                InputMap.KeysM.TryGetValue(Binds.Slot1[0].Path, out MSlot1);
                InputMap.KeysM.TryGetValue(Binds.Slot2[0].Path, out MSlot2);
                InputMap.KeysM.TryGetValue(Binds.Slot3[0].Path, out MSlot3);
                InputMap.KeysM.TryGetValue(Binds.Slot4[0].Path, out MSlot4);
                InputMap.KeysM.TryGetValue(Binds.Slot5[0].Path, out MSlot5);
                InputMap.KeysM.TryGetValue(Binds.Slot6[0].Path, out MSlot6);
                InputMap.KeysM.TryGetValue(Binds.Slot7[0].Path, out MSlot7);
                InputMap.KeysM.TryGetValue(Binds.Slot8[0].Path, out MSlot8);
                InputMap.KeysM.TryGetValue(Binds.Slot9[0].Path, out MSlot9);
                #endregion

                // "Last Used Weapon" has no keyboard default; holding "Previous Variation" also opens the wheel (GunControl).
                // SVRActionsManager.TickWeaponWheel only holds the key once the press is long, so a tap is never a variation change
                LastWeaponIsPrevVariation = KLastWeapon == null && MLastWeapon == null;
                if (LastWeaponIsPrevVariation)
                {
                    InputMap.Keys.TryGetValue(Binds.PrevVariation[0].Path, out KLastWeapon);
                    InputMap.KeysM.TryGetValue(Binds.PrevVariation[0].Path, out MLastWeapon);
                }
            }
            catch (Exception E)
            {
                Vars.Log.LogError("Unable to convert keys in config. Perhaps mismatch? Perhaps keys are null?" +
                                  "Check spelling and replace every null key either with \"\", \"Empty\" or assign a value to it.");
                Vars.Log.LogError(E);
            }
        }
        // Converts the streamer view, avatar size and height keys to Unity key codes.
        private static void ConvertJSONToKeys(NewConfig._VRBinds VRConfig)
        {
            try
            {
                // a miss would store null, and VRKeybindsController's (KeyCode) cast of null throws every frame
                ToggleStreamerView = UnityKey(VRConfig.ToggleStreamerView);
                CycleComparison = UnityKey(VRConfig.CycleComparison);
                ToggleAvatarSizeAdj = UnityKey(VRConfig.ToggleAvatarSizeAdj);
                RecalibrateHeight = UnityKey(VRConfig.RecalibrateHeight);
            }
            catch (Exception E)
            {
                Vars.Log.LogError("Number 2 Unable to convert keys in config. Perhaps mismatch? Perhaps keys are null?" +
                                  "Check spelling and replace every null key either with \"\", \"Empty\" or assign a value to it.");
                Vars.Log.LogError(E);
            }
        }
        // Returns the Unity key code for a config key name, or KeyCode.None when the name is empty or unknown.
        private static UnityEngine.KeyCode UnityKey(string Name)
            => Name != null && InputMap.UKeys.TryGetValue(Name, out UnityEngine.KeyCode? Key) && Key != null ? (UnityEngine.KeyCode)Key : UnityEngine.KeyCode.None;
    }
}
