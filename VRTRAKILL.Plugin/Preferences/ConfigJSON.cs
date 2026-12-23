using Newtonsoft.Json;
using System;
using System.IO;
using Plugin.Systems;

namespace Plugin.Prefs
{
    public class ConfigJSON
    {
        [JsonProperty("VRTRAKILL Settings")] public NewConfig Config { get; set; }

        public static ConfigJSON Instance { get; set; }

        // the file may hold the player's settings behind a typo: the next save keeps it as a .bak
        private static bool LastLoadFailed;

        // Creates a config with default settings.
        public ConfigJSON()
        {
            Config = new NewConfig();
        }

        // A default config marked with the current config version, for a newly written file.
        private static ConfigJSON NewDefault()
        {
            ConfigJSON C = new ConfigJSON();
            C.Config.ConfigVersion = NewConfig.CurrentConfigVersion;
            return C;
        }

        // Returns the loaded config, reading the file on first use.
        public static ConfigJSON GetConfig()
        {
            if (Instance == null) Instance = Deserialize();
            return Instance;
        }

        // Reads the config file; writes defaults if it is missing, and returns defaults if it is missing, empty, invalid or unreadable.
        public static ConfigJSON Deserialize()
        {
            LastLoadFailed = true; // until the file has been read
            try
            {
                string Temp = File.ReadAllText(ConfigMaster.ConfigPath);
                ConfigJSON Config = JsonConvert.DeserializeObject<ConfigJSON>(Temp);
                // an empty file or "null" deserializes to null, and a section set to null stays null
                if (Config?.Config == null) throw new JsonSerializationException("The file is empty or has no \"VRTRAKILL Settings\" object.");
                LastLoadFailed = false;
                Config.Config.FillMissingSections();
                if (Config.Config.Migrate())
                {
                    Vars.Log.LogMessage($"VRTRAKILL_Config.json updated to config version {NewConfig.CurrentConfigVersion}: new settings added, old defaults moved to the new ones, values you changed kept.");
                    Serialize(Config);
                }
                return Config;
            }
            catch (Exception E) when (E is FileNotFoundException || E is DirectoryNotFoundException)
            {
                // the normal first start: no release zip has the file
                if (Serialize(NewDefault())) Vars.Log.LogMessage("The default settings were written to BepInEx/config/VRTRAKILL_Config.json.");
                return NewDefault();
            }
            catch (Exception E) when (E is IOException || E is UnauthorizedAccessException)
            {
                Vars.Log.LogError("Unable to read VRTRAKILL_Config.json: " + E.Message + "\nStarting up using default settings.");
                return NewDefault();
            }
            catch (JsonException)
            {
                Vars.Log.LogError("Something went wrong when trying to read VRTRAKILL_Config.json\n" +
                                     "Please fix any typos, formatting errors, etc.\n" +
                                     "Or delete the config and let it generate once more.\n" +
                                     "Starting up using default settings.");
                return NewDefault();
            }
        }
        // Writes the config to the config file as indented JSON through a temporary file; logs and returns false if the folder is not writable.
        public static bool Serialize(ConfigJSON Config)
        {
            string Temp = ConfigMaster.ConfigPath + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigMaster.ConfigPath));
                File.WriteAllText(Temp, JsonConvert.SerializeObject(Config, Formatting.Indented));
                // a crash during the write leaves the old file whole
                if (File.Exists(ConfigMaster.ConfigPath))
                {
                    string Kept = null;
                    if (LastLoadFailed)
                    {
                        // an earlier .bak may be the one with the player's settings
                        Kept = ConfigMaster.ConfigPath + ".bak";
                        for (int i = 2; File.Exists(Kept); i++) Kept = ConfigMaster.ConfigPath + ".bak" + i;
                    }
                    File.Replace(Temp, ConfigMaster.ConfigPath, Kept);
                    if (Kept != null) Vars.Log.LogMessage("The VRTRAKILL_Config.json that could not be read is kept next to the new one as " + Path.GetFileName(Kept) + ".");
                }
                else File.Move(Temp, ConfigMaster.ConfigPath);
                LastLoadFailed = false;
                return true;
            }
            catch (Exception E)
            {
                Vars.Log.LogWarning("Unable to write VRTRAKILL_Config.json: " + E.Message);
                try { if (File.Exists(Temp)) File.Delete(Temp); } catch (Exception) { }
                return false;
            }
        }
    }
}
