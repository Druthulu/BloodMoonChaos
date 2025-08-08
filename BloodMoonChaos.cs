using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using HarmonyLib;
using UnityEngine;
using System.IO;
using UnityEngine.Windows;
using System.Security.AccessControl;

public class BloodMoonChaos : IModApi
{
    private static string modsFolderPath;

    public static bool isBloodMoonChaos = false;

    // vars from settings.XML
    public static bool isBloodMoonRandom = true;
    //public static bool isBloodMoonVanillaOverride = true;
    public static int bloodMoonStartDay = 7; public static int bloodMoonStartDayDefault = 7;
    //public static int bloodMoonChance = 5; public static int bloodMoonChanceDefault = 5;
    //public static string bloodMoonStartOption = "Top";
    //public static string[] bloodMoonStartOptionsList = { "Top", "Any" };
    public static int bloodMoonWarningMinutes = 60; public static int bloodMoonWarningMinutesDefault = 60;
    public static float bloodMoonDurationMin = 0.5f; public static float bloodMoonDurationMinDefault = 0.5f;
    public static float bloodMoonDurationMax = 2.0f; public static float bloodMoonDurationMaxDefault = 2.0f;
    public static int bloodMoonFrequencyGraceMin = 4; public static int bloodMoonFrequencyGraceMinDefault = 4;
    public static int bloodMoonFrequencyGraceMax = 18; public static int bloodMoonFrequencyGraceMaxDefault = 18;
    public static int bloodMoonLimitPerDay = 2; public static int bloodMoonLimitPerDayDefault = 2;
    public static int bloodMoonLimitPerWeek = 10; public static int bloodMoonLimitPerWeekDefault = 10;
    public static bool bloodMoonChaosDebug = false;
    public static string bloodMoonStartMessage = "BloodMoon has started!";
    public static string bloodMoonEndMessage = "BloodMoon has ended!";
    public static List<string> allowedPlayerNames = new List<string>();
    HashSet<string> intSettings = new HashSet<string>
    {
        "bloodMoonStartDay",
        "bloodMoonWarningMinutes",
        "bloodMoonFrequencyGraceMin",
        "bloodMoonFrequencyGraceMax",
        "bloodMoonLimitPerDay",
        "bloodMoonLimitPerWeek"
    };
    HashSet<string> floatSettings = new HashSet<string>
    {
        "bloodMoonDurationMin",
        "bloodMoonDurationMax"
    };
    HashSet<string> allSettings = new HashSet<string>
    {
        "isBloodMoonRandom",
        /*"isBloodMoonVanillaOverride",*/
        "bloodMoonStartDay",
        "bloodMoonWarningMinutes",
        "bloodMoonDurationMin",
        "bloodMoonDurationMax",
        "bloodMoonFrequencyGraceMin",
        "bloodMoonFrequencyGraceMax",
        "bloodMoonLimitPerDay",
        "bloodMoonLimitPerWeek",
        "bloodMoonStartMessage",
        "bloodMoonEndMessage"
    };

    // Client settings
    public static ulong client_nextBloodMoonStartTime = ulong.MaxValue;
    public static ulong client_nextBloodMoonWarningTime = ulong.MaxValue;
    public static ulong client_nextBloodMoonEndTime = ulong.MaxValue;
    public static bool client_recievedNextBloodMoon = false;

    //debug Vars
    public static bool debugTime = false;


    public void InitMod(Mod _modInstance)
    {
        Log.Out(" Loading Patch: " + base.GetType().ToString());
        modsFolderPath = _modInstance.Path;
        ReadXML();
        new Harmony(base.GetType().ToString()).PatchAll(Assembly.GetExecutingAssembly());
        ModEvents.ChatMessage.RegisterHandler(new ModEvents.ModEventInterruptibleHandlerDelegate<ModEvents.SChatMessageData>(this.ChatMessage));
        ModEvents.PlayerSpawnedInWorld.RegisterHandler(new ModEvents.ModEventHandlerDelegate<ModEvents.SPlayerSpawnedInWorldData>(this.PlayerSpawnedInWorld));
        ModEvents.GameStartDone.RegisterHandler(new ModEvents.ModEventHandlerDelegate<ModEvents.SGameStartDoneData>(this.GameStartDone));
        //ModEvents.PlayerDisconnected.RegisterHandler(new ModEvents.ModEventHandlerDelegate<ModEvents.SPlayerDisconnectedData>(this.PlayerDisconnected));
        ModEvents.WorldShuttingDown.RegisterHandler(new ModEvents.ModEventHandlerDelegate<ModEvents.SWorldShuttingDownData>(this.WorldShuttingDown));
        //ModEvents.GameShutdown.RegisterHandler(new ModEvents.ModEventHandlerDelegate<ModEvents.SGameShutdownData>(this.GameShutdown));
    }

    public void ReadXML()
    {
        string settingsPath = Path.Combine(modsFolderPath, "settings.xml");
        if (!File.Exists(settingsPath))
        {
            Log.Error($"[BloodMoonChaos] settings.xml not found at {settingsPath}, Generating default xml and writing file.");
            GenerateDefaultSettingsFile();
        }

        using (XmlReader xmlReader = XmlReader.Create(settingsPath))
        {
            while (xmlReader.Read())
            {
                if (xmlReader.NodeType == XmlNodeType.Element)
                {
                    switch (xmlReader.Name.ToString())
                    {
                        case "isBloodMoonRandom":
                            if (!bool.TryParse(xmlReader.ReadElementContentAsString(), out isBloodMoonRandom))
                                Log.Error($"[BloodMoonChaos] Failed to parse isBloodMoonRandom, using default: {isBloodMoonRandom}");
                            break;

                        case "bloodMoonStartDay":
                            if (!int.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonStartDay))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonStartDay, using default: {bloodMoonStartDay}");
                            break;

                        case "bloodMoonWarningMinutes":
                            if (!int.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonWarningMinutes))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonWarningMinutes, using default: {bloodMoonWarningMinutes}");
                            break;

                        case "bloodMoonDurationMin":
                            if (!float.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonDurationMin))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonDurationMin, using default: {bloodMoonDurationMin}");
                            break;

                        case "bloodMoonDurationMax":
                            if (!float.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonDurationMax))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonDurationMax, using default: {bloodMoonDurationMax}");
                            break;

                        case "bloodMoonFrequencyGraceMin":
                            if (!int.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonFrequencyGraceMin))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonFrequencyGraceMin, using default: {bloodMoonFrequencyGraceMin}");
                            break;

                        case "bloodMoonFrequencyGraceMax":
                            if (!int.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonFrequencyGraceMax))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonFrequencyGraceMax, using default: {bloodMoonFrequencyGraceMax}");
                            break;

                        case "bloodMoonLimitPerDay":
                            if (!int.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonLimitPerDay))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonLimitPerDay, using default: {bloodMoonLimitPerDay}");
                            break;

                        case "bloodMoonLimitPerWeek":
                            if (!int.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonLimitPerWeek))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonLimitPerWeek, using default: {bloodMoonLimitPerWeek}");
                            break;

                        case "bloodMoonStartMessage":
                            try { bloodMoonStartMessage = xmlReader.ReadElementContentAsString(); }
                            catch { Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonStartMessage, using default: {bloodMoonStartMessage}"); }
                            break;

                        case "bloodMoonEndMessage":
                            try { bloodMoonEndMessage = xmlReader.ReadElementContentAsString(); }
                            catch { Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonEndMessage, using default: {bloodMoonEndMessage}"); }
                            break;

                        case "bloodMoonChaosDebug":
                            if (!bool.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonChaosDebug))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonChaosDebug, using default: {bloodMoonChaosDebug}");
                            break;

                        case "allowedPlayerNames":
                            try
                            {
                                string[] rawParts = xmlReader.ReadElementContentAsString().Split(',');
                                foreach (string part in rawParts)
                                {
                                    string trimmed = part.Trim();
                                    if (!string.IsNullOrEmpty(trimmed))
                                        allowedPlayerNames.Add(trimmed);
                                }
                            }
                            catch
                            {
                                Log.Error("[BloodMoonChaos] Failed to parse allowedPlayerNames, using default empty list");
                                allowedPlayerNames = new List<string>();
                            }
                            break;
                        /*
                        case "isBloodMoonVanillaOverride":
                            if (!bool.TryParse(xmlReader.ReadElementContentAsString(), out isBloodMoonVanillaOverride))
                                Log.Error($"[BloodMoonChaos] Failed to parse isBloodMoonVanillaOverride, using default: {isBloodMoonVanillaOverride}");
                            break;

                        case "bloodMoonChance":
                            if (!int.TryParse(xmlReader.ReadElementContentAsString(), out bloodMoonChance))
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonChance, using default: {bloodMoonChance}");
                            break;

                        case "bloodMoonStartOption":
                            try
                            {
                                string option = xmlReader.ReadElementContentAsString();
                                if (bloodMoonStartOptionsList.Contains(option))
                                    bloodMoonStartOption = option;
                                else
                                    Log.Error($"[BloodMoonChaos] Invalid bloodMoonStartOption, using default: {bloodMoonStartOption}");
                            }
                            catch
                            {
                                Log.Error($"[BloodMoonChaos] Failed to parse bloodMoonStartOption, using default: {bloodMoonStartOption}");
                            }
                            break;
                        */
                    }
                }
            }
        }
        if (bloodMoonStartDay < 0)
        {
            Log.Error($"[BloodMoonChaos] Invalid value for bloodMoonStartDay, value cannot be below 0, using default value of {bloodMoonStartDayDefault}");
            bloodMoonStartDay = bloodMoonStartDayDefault;
        }
        /*
        if (bloodMoonChance < 0.01)
        {
            Log.Error($"[BloodMoonChaos] Invalid value for bloodMoonChance, value cannot be below 1%, using default value of {bloodMoonChanceDefault}");
            bloodMoonChance = bloodMoonChanceDefault;
        }*/
        if (bloodMoonWarningMinutes < 0)
        {
            Log.Error($"[BloodMoonChaos] Invalid value for bloodMoonWarningMinutes, value cannot be below 0, using default value of {bloodMoonWarningMinutesDefault}");
            bloodMoonWarningMinutes = bloodMoonWarningMinutesDefault;
        }
        if (bloodMoonDurationMin > bloodMoonDurationMax || bloodMoonDurationMin < 0.1f || bloodMoonDurationMax < 0.1f)
        {
            Log.Error($"[BloodMoonChaos] Invalid value either bloodMoonDurationMin or bloodMoonDurationMax, value of Min cannot be greater than value of Max and both must be >= 0.1, please double check your Settings XML values for both. Using defaults of min:{bloodMoonDurationMinDefault} hours, and max:{bloodMoonDurationMaxDefault} hours");
            bloodMoonDurationMin = bloodMoonDurationMinDefault;
            bloodMoonDurationMax = bloodMoonDurationMaxDefault;
        }
        if (bloodMoonFrequencyGraceMin > bloodMoonFrequencyGraceMax || bloodMoonFrequencyGraceMin < 0 || bloodMoonFrequencyGraceMax < 0)
        {
            Log.Error($"[BloodMoonChaos] Invalid value either bloodMoonFrequencyGraceMin or bloodMoonFrequencyGraceMax, value of Min cannot be greater than value of Max and both must be >= 0, please double check your Settings XML values for both. Using defaults of min:{bloodMoonFrequencyGraceMinDefault} hours, and max:{bloodMoonFrequencyGraceMaxDefault} hours");
            bloodMoonFrequencyGraceMin = bloodMoonFrequencyGraceMinDefault;
            bloodMoonFrequencyGraceMax = bloodMoonFrequencyGraceMaxDefault;
        }
        if (bloodMoonLimitPerDay > bloodMoonLimitPerWeek)
        {
            Log.Error($"[BloodMoonChaos] Invalid value either bloodMoonLimitPerDay or bloodMoonLimitPerWeek, value of day cannot be greater than value of week, please double check your Settings XML values for both. Using defaults of day:{bloodMoonLimitPerDayDefault} hours, and week:{bloodMoonLimitPerWeekDefault} hours");
            bloodMoonLimitPerDay = bloodMoonFrequencyGraceMinDefault;
            bloodMoonLimitPerWeek = bloodMoonFrequencyGraceMaxDefault;
        }
    }
    public void GenerateDefaultSettingsFile()
    {
        string settingsPath = Path.Combine(modsFolderPath, "settings.xml");

        if (File.Exists(settingsPath))
        {
            Log.Warning($"[BloodMoonChaos] settings.xml already exists at {settingsPath}. Skipping generation.");
            return;
        }

        string defaultXml = @"<tacoTown>

	<!--	This mod is required installed both server&client side. This mod works Singleplayer/Multiplayer/DedicatedServer  -->

	<!--	Most commands can be changed in game via chat, using slash ""/"" infront of the setting name.
				i.e. open chat with the Letter T, and type /isBloodMoonRandom false, would disable this mod
				i.e. open chat with the Letter T, and type /bloodMoonDurationMax 3, would raise max bloodmoon length to 3.
			
			Make sure you use the right value type for each command, explained below
			
			After most changes, you may want to disable and then enable the mod again (using ingame chat commands) to properly schedule the next bloodmoon using your new settings.
	-->

	<!--  Random Bloodmoons? bool - true/false  -->
		<!--  This enables/disables the entire mod  -->
		<isBloodMoonRandom>true</isBloodMoonRandom>

	<!--  Minimum day to start random BloodMoons after new game started. int  -->
		<!--  This will delay random BloodMoons until after specfified day to allow vanilla start to game -->
		<bloodMoonStartDay>7</bloodMoonStartDay>

	<!--  Warning time ingame minutes. int, 60 = 1 ingame hour warning, 360 = 6 hours, 0 to disable warning  -->
		<!--  Announces a warning to all players before next bloodmoon -->
		<bloodMoonWarningMinutes>60</bloodMoonWarningMinutes>


	<!-- DURATION -->
		<!--  Random BloodMoon duration minimum ingame hours. float >= 0.1  -->
			<!--  The minimum amount of time a BloodMoon can possibly last. You can set this to 0.5, 0.1, 1.5 etc -->
			<bloodMoonDurationMin>0.5</bloodMoonDurationMin>

		<!--  Random BloodMoon frequency maximum ingame hours. float >= 0.1  -->
			<!--  The minimum amount of time a BloodMoon can possibly last. You can set this to 0.5, 0.1, 1.5 etc -->
			<bloodMoonDurationMax>2.0</bloodMoonDurationMax>

	<!-- FREQUENCY -->
		<!--  Random BloodMoon frequency minimum ingame hours. int >= 0  -->
			<!--  The minimum amount of hours that has to pass in game after the last bloodmoon before another one could possible start. This value CAN exceed 24 -->
			<bloodMoonFrequencyGraceMin>4</bloodMoonFrequencyGraceMin>

		<!--  Random BloodMoon frequency maximum ingame hours. int >= 0  -->
			<!--  The maximum amount of hours that has to pass in game after the last bloodmoon before another one could possible start. This value CAN exceed 24 -->
			<bloodMoonFrequencyGraceMax>18</bloodMoonFrequencyGraceMax>

	<!-- LIMITS-->
		<!-- Note, if you have already reached your daily/weekly limit and you change the value ingame, you need to disable then enable isBloodMoonRandom-->
		<!--  Limits maximum number bloodmoons that are possible per day. int, 0 to disable  -->
			<!--  This impossed additinal limits on randomness  -->
			<bloodMoonLimitPerDay>2</bloodMoonLimitPerDay>

		<!--  Limits maximum number bloodmoons that are possible per week. int, 0 to disable  -->
			<!--  This impossed additinal limits on randomness  -->
			<bloodMoonLimitPerWeek>10</bloodMoonLimitPerWeek>

	<!-- MESSAGES -->
		<!--  BloodMoon start message. str  -->
			<bloodMoonStartMessage>BloodMoon has started!</bloodMoonStartMessage>

		<!--  BloodMoon end message. str  -->
			<bloodMoonEndMessage>BloodMoon has ended!</bloodMoonEndMessage>

	<!--  List of player names able to use in game chat commands to change settings. List<string> - Comma seperated list, CAN be a single player name  -->
		<!-- Example of proper list of player names:
				<allowedPlayerNames>McTaco,GlitchyHopkins,Taped Crusaider</allowedPlayerNames>
					OR
				<allowedPlayerNames>McTaco</allowedPlayerNames> 
			reboot required to initialize changes to this setting
		-->
		<allowedPlayerNames>McTaco,GlitchyHopkins,Taped Crusaider</allowedPlayerNames>

	<!--  debug, dont use. bool - false  -->
		<bloodMoonChaosDebug>true</bloodMoonChaosDebug>

	<!-- https://i.imgur.com/DQRZpvF.gif -->
</tacoTown>";

        File.WriteAllText(settingsPath, defaultXml);
        Log.Out($"[BloodMoonChaos] Default settings.xml written to {settingsPath}");
    }
    public void UpdateSetting(string settingName, string newValue, int sender)
    {
        string settingsPath = Path.Combine(modsFolderPath, "settings.xml");

        XmlDocument doc = new XmlDocument();
        doc.Load(settingsPath);

        XmlNode node = doc.SelectSingleNode($"/tacoTown/{settingName}");

        if (node != null)
        {
            node.InnerText = newValue;
            doc.Save(settingsPath);
            Log.Out($"[BloodMoonChaos] Updated setting '{settingName}' to '{newValue}'");
            string msg = $"[BloodMoonChaos] Updated {settingName} setting to new value of {newValue}";
            Log.Out(msg);
            sayToServer(msg, sender);
            ReadXML();
            // Send netpkg to all clients with new settings

            // TODO, net package sync

        }
        else
        {
            Log.Error($"[BloodMoonChaos] Setting '{settingName}' not found in settings.xml");
        }
    }
    public void GameStartDone(ref ModEvents.SGameStartDoneData data)
    {
        if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
        {
            //Log.Out("[BloodMoonChaos] I am SinglePlayer/server and GameStartDone event triggered on my client");
            // start controller
            if (GameManager.Instance.gameObject.GetComponent<BloodMoonChaosController>() == null)
            {
                GameManager.Instance.gameObject.AddComponent<BloodMoonChaosController>();
            }
        }
        else
        {
            //Log.Out("[BloodMoonChaos] I am a client and GameStartDone event triggered on my client");
            // moved start client to player spawned in world
        }
    }
    /*
    public void GameShutdown(ref ModEvents.SGameShutdownData data)
    {
        // This appears to be when the application quits, need to use something else, like player leave world,
        if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
        {
            Log.Out("[BloodMoonChaos] I am SinglePlayer/server and GameShutDown event triggered on my client");
            // destroy monobahoir
            var controller = GameManager.Instance.gameObject.GetComponent<BloodMoonChaosController>();
            if (controller != null)
            {
                UnityEngine.Object.Destroy(controller);
                Log.Out("[BloodMoonChaos] Destroyed BloodMoonChaosController.");
            }
        }
        else
        {
            Log.Out("[BloodMoonChaos] I am a client and GameShutDown event triggered on my client");
            // destroy monobahoir
            var controller = GameManager.Instance.gameObject.GetComponent<BloodMoonChaosClient>();
            if (controller != null)
            {
                UnityEngine.Object.Destroy(controller);
                Log.Out("[BloodMoonChaos] Destroyed BloodMoonChaosController.");
            }
        }
    }
    */
    public void PlayerSpawnedInWorld(ref ModEvents.SPlayerSpawnedInWorldData data)
    {
        /* some vars, I dont think I need them
        var _clientInfo = data.ClientInfo;
        var _isLocalPlayer = data.IsLocalPlayer;
        var _entityId = data.EntityId;
        var _respawnType = data.RespawnType;
        var _position = data.Position;
        */
        
        if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
        {
            //Log.Out("[BloodMoonChaos] I am Server/Singleplayer/Host starting Controller");
            // new player has spawned into the world need to sync data to them.
            SingletonMonoBehaviour<ConnectionManager>
            .Instance.SendToClientsOrServer(
                NetPackageManager.GetPackage<NetPkgBMC_Settings>()
                    .ToClient(
                        BloodMoonChaos.client_nextBloodMoonStartTime,
                        BloodMoonChaos.client_nextBloodMoonWarningTime,
                        BloodMoonChaos.client_nextBloodMoonEndTime)
                        );
        }
        else
        {
            // This is just to know if I can rely on this client side
            //Log.Out("[BloodMoonChaos] I am a client and PlayerSpawnedInWorld event triggered on my client");
            // start client
            if (GameManager.Instance.gameObject.GetComponent<BloodMoonChaosClient>() == null)
            {
                GameManager.Instance.gameObject.AddComponent<BloodMoonChaosClient>();
            }
        }
    }

    public void WorldShuttingDown(ref ModEvents.SWorldShuttingDownData data)
    {
        // tring world shutdown

        if (SingletonMonoBehaviour<ConnectionManager>.Instance.IsServer)
        {
            //Log.Out("[BloodMoonChaos] I am SinglePlayer/Server and WorldShuttingDown event triggered on my client");
            // destroy monobahoir
            var controller = GameManager.Instance.gameObject.GetComponent<BloodMoonChaosController>();
            if (controller != null)
            {
                UnityEngine.Object.Destroy(controller);
                Log.Out("[BloodMoonChaos] Destroyed BloodMoonChaosController.");
            }
        }
        else
        {
            //Log.Out("[BloodMoonChaos] I am a client and WorldShuttingDown event triggered on my client");
            // destroy monobahoir
            var controller = GameManager.Instance.gameObject.GetComponent<BloodMoonChaosClient>();
            if (controller != null)
            {
                UnityEngine.Object.Destroy(controller);
                Log.Out("[BloodMoonChaos] Destroyed BloodMoonChaosClient.");
            }
        }
    }

    public ModEvents.EModEventResult ChatMessage(ref ModEvents.SChatMessageData data)
    {
        /* empty message, not needed
        if (string.IsNullOrEmpty(data.Message) || data.ClientInfo == null)
        {
            string msg5 = "nothing to say";
            this.sayToServer(msg5, data.SenderEntityId);
            return ModEvents.EModEventResult.Continue;
        }
        */

        if (data.Message.StartsWith("/"))
        {
            if (allowedPlayerNames.Contains(data.MainName))
            {
                Log.Out($"[BloodMoonChaos] Command requested, valid playername {data.MainName}");
                if (bloodMoonChaosDebug && (data.Message == "/start" || data.Message == "/stop" || data.Message == "/time"))
                {
                    Log.Out($"[BloodMoonChaos] Command requested, valid playername {data.MainName}");
                    Log.Out($"[BloodMoonChaos] Command requested, debug is enabled, checking for start/stop");
                    if (data.Message == "/start")
                    {
                        // start bloodmoon
                        Log.Out("[BloodMoonChaos] Trying to get local primary player");
                        EntityPlayerLocal player = GameManager.Instance.World.GetPrimaryPlayer();
                        GameManager.ShowTooltip(player, "[FF0000]BloodMoon has started![-]");
                        sayToServer("[FF0000]BloodMoon has started![-]", 0, true);
                        isBloodMoonChaos = true;
                        return ModEvents.EModEventResult.Continue;
                    }
                    if (data.Message == "/stop")
                    {
                        // stop bloodmoon
                        Log.Out("[BloodMoonChaos] Trying to get local primary player");
                        EntityPlayerLocal player = GameManager.Instance.World.GetPrimaryPlayer();
                        GameManager.ShowTooltip(player, "[00FF00]BloodMoon has ended[-]");
                        sayToServer("[00FF00]BloodMoon has ended![-]", 0, true);
                        isBloodMoonChaos = false;
                        return ModEvents.EModEventResult.Continue;
                    }
                    if (data.Message == "/time")
                    {
                        if (!debugTime)
                        {
                            debugTime = true;
                        }
                        else
                        {
                            debugTime = false;
                        }
                    }
                }
                else
                {
                    int spaceIndex = data.Message.IndexOf(' ');
                    string command = ""; string argument = "";
                    if (spaceIndex >= 0)
                    {
                        command = data.Message.Substring(0, spaceIndex).TrimStart('/');
                        argument = data.Message.Substring(spaceIndex + 1);

                        // now we have two halfs, and we can check all known commands
                        if (allSettings.Contains(command))
                        {
                            bool update = false;
                            if (intSettings.Contains(command))
                            {
                                if (int.TryParse(argument, out int value))
                                {
                                    if (value >= 0)
                                    {
                                        update = true;
                                    }
                                }
                            }
                            else if (floatSettings.Contains(command))
                            {
                                if (float.TryParse(argument, out float value))
                                {
                                    if (value >= 0.1f)
                                    {
                                        update = true;
                                    }
                                }
                            }
                            else
                            {
                                if (command == "isBloodMoonRandom")
                                {
                                    if (bool.TryParse(argument, out bool value))
                                    {
                                        if (BloodMoonChaos.isBloodMoonRandom)
                                        {
                                            BloodMoonChaos.isBloodMoonRandom = false;
                                            // if already enabled, and changing to disabled, update clients

                                            BloodMoonChaos.client_nextBloodMoonStartTime = ulong.MaxValue;
                                            BloodMoonChaos.client_nextBloodMoonWarningTime = ulong.MaxValue;
                                            BloodMoonChaos.client_nextBloodMoonEndTime = ulong.MaxValue;


                                            // update clients of new times of never
                                            SingletonMonoBehaviour<ConnectionManager>
                                            .Instance.SendToClientsOrServer(
                                                NetPackageManager.GetPackage<NetPkgBMC_Settings>()
                                                    .ToClient(
                                                        BloodMoonChaos.client_nextBloodMoonStartTime,
                                                        BloodMoonChaos.client_nextBloodMoonWarningTime,
                                                        BloodMoonChaos.client_nextBloodMoonEndTime)
                                                        );
                                            update = true;
                                        }
                                        else
                                        {
                                            // Re-enabled
                                            BloodMoonChaos.isBloodMoonRandom = true;
                                            var controller = GameManager.Instance.gameObject.GetComponent<BloodMoonChaosController>();
                                            if (controller != null)
                                            {
                                                controller.ScheduleNextChaos();
                                            }
                                            update = true;
                                        }
                                    }
                                }
                                else
                                {
                                    update = true;
                                }
                                /*
                                if (command == "bloodMoonStartOption")
                                {
                                    if (bloodMoonStartOptionsList.Contains(argument))
                                    {
                                        update = true;
                                    }
                                }
                                else
                                {
                                    update = true;
                                }*/
                            }

                            // Finally update XML file and log message, also readXML to set settings in current game
                            var sender = data.SenderEntityId;
                            if (update)
                            {
                                UpdateSetting(command, argument, sender);
                            }
                            else
                            {
                                sayToServer("[BloodMoonChaos] Invalid value provided", sender);
                            }
                            return ModEvents.EModEventResult.Continue;
                        }
                    }
                }
            }
        }
        return ModEvents.EModEventResult.Continue;
    }

    public static void sayToServer(string msg, int playerId=0, bool all=false)
    {
        List<int> reciept = new List<int>();
        if (all)
        {
            foreach (EntityPlayer player in GameManager.Instance.World.Players.list)
            {
                if (player != null)
                {
                    reciept.Add(player.entityId);
                }
            }
        }
        else
        {
            reciept.Add(playerId);
        }
        GameManager.Instance.ChatMessageServer(null, EChatType.Global, -1, msg, reciept, EMessageSender.None, GeneratedTextManager.BbCodeSupportMode.Supported);
    }
}

[HarmonyPatch(typeof(GameUtils), "IsBloodMoonTime")]
[HarmonyPatch(new Type[] { typeof(ValueTuple<int, int>), typeof(int), typeof(int), typeof(int) })]
public class IsBloodMoonTime_Patch
{
    public static void Postfix(ref bool __result)
    {
        if (BloodMoonChaos.isBloodMoonRandom)
        {
            if (BloodMoonChaos.isBloodMoonChaos)
            {
                __result = true;
            }
            else
            {
                __result = false;
            }
        }
    }
}

[HarmonyPatch(typeof(SkyManager), "BloodMoonVisiblePercent")]
public class BloodMoonVisiblePercent_Patch
{
    public static void Postfix(ref float __result)
    {
        if (BloodMoonChaos.isBloodMoonRandom)
        {
            if (BloodMoonChaos.isBloodMoonChaos)
            {
                __result = 1.0f;
            }
            else
            {
                __result = 0.0f;
            }
        }
    }
}

[HarmonyPatch(typeof(World), "WorldEventUpdateTime")]
public class WorldEventUpdateTime_Patch
{
    public static bool Prefix()
    {
        if (BloodMoonChaos.isBloodMoonRandom)
        {
            // prevent code from running, event flag handled elsewhere
            return false;
        }
        // If mod is disabled, return true to allow vanilla code
        return true;
    }
}

[HarmonyPatch(typeof(World), "IsWorldEvent")]
public class IsWorldEvent_Patch
{
    public static void Postfix(ref bool __result)
    {
        if (BloodMoonChaos.isBloodMoonChaos)
        {
            __result = true;
        }
    }
}


/* This works just diabled for now, RBG bloodmoon fog, cool but uneeded, could be used to increase fog density and make it harder to see far out
[HarmonyPatch(typeof(WorldEnvironment), "Update")]
public class RGBBloodMoonEnvironmentPatch
{
    static void Postfix(WorldEnvironment __instance)
    {
        if (BloodMoonChaos.isBloodMoonChaos)
        {
            float hue = (Time.time * 0.1f) % 1f;
            Color rgb = Color.HSVToRGB(hue, 1f, 1f);
            __instance.SetFogOverride(rgb * 0.5f, 0.25f); // stronger fog tint .06 is light, .25 is stronger
        }
        else if (__instance.fogDensityOverride >= 0f)
        {
            __instance.SetFogOverride(default, -1f); // resets override
        }
    }
}
*/

/* This makes the zombie mouth and eyes glow RGB colors, this works and is saved by commenting out
[HarmonyPatch(typeof(EntityFactory), "CreateEntity")]
[HarmonyPatch(new Type[] { typeof(EntityCreationData) })]
public class BloodMoonZombieColorPatch
{
    public static void Postfix(ref Entity __result)
    {
        if (BloodMoonChaos.isBloodMoonChaos && __result is EntityZombie zombie)
        {
            float hue = (Time.time * 0.1f) % 1f;
            Color tint = Color.HSVToRGB(hue, 1f, 1f);

            var renderers = zombie.gameObject.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];

                    // Set the _EmissiveColor property directly
                    if (mat.HasProperty("_EmissiveColor"))
                    {
                        mat.SetColor("_EmissiveColor", tint * 2f); // Boost intensity

                        // Force Unity to recognize the emission
                        mat.EnableKeyword("_EMISSION");
                        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                }
            }
        }
    }
}
*/

/* this is full glow, very strong
[HarmonyPatch(typeof(EntityFactory), "CreateEntity")]
[HarmonyPatch(new Type[] { typeof(EntityCreationData) })]
public class BloodMoonZombieColorPatch
{
    public static void Postfix(ref Entity __result)
    {
        if (BloodMoonChaos.isBloodMoonChaos && __result is EntityZombie zombie)
        {
            float hue = (Time.time * 0.1f) % 1f;
            Color tint = Color.HSVToRGB(hue, 1f, 1f);

            var renderers = zombie.gameObject.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                foreach (var mat in r.materials)
                {
                    mat.shader = Shader.Find("Standard");
                    mat.color = tint;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", tint * 2f);
                }
            }
        }
    }
}
*/
/* Emo hair zombies
[HarmonyPatch(typeof(EntityFactory), "CreateEntity")]
[HarmonyPatch(new Type[] { typeof(EntityCreationData) })]
public class BloodMoonZombieColorPatch
{
    public static void Postfix(ref Entity __result)
    {
        if (BloodMoonChaos.isBloodMoonChaos && __result is EntityZombie zombie)
        {
            float hue = (Time.time * 0.1f) % 1f;
            Color tint = Color.HSVToRGB(hue, 1f, 1f);

            var renderers = zombie.gameObject.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                foreach (var mat in r.materials)
                {
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        Color baseEmission = mat.GetColor("_EmissionColor");
                        Color newEmission = Color.Lerp(baseEmission, tint, 0.5f); // blend gently
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", newEmission * 0.5f); // reduce intensity
                    }
                }
            }
        }
    }
}
*/
/* cant recall what this one does, unneeded
[HarmonyPatch(typeof(EntityFactory), "CreateEntity")]
[HarmonyPatch(new Type[] { typeof(EntityCreationData) })]
public class BloodMoonZombieColorPatch
{
    public static void Postfix(ref Entity __result)
    {
        if (BloodMoonChaos.isBloodMoonChaos && __result is EntityZombie zombie)
        {
            float hue = (Time.time * 0.1f) % 1f;
            Color tint = Color.HSVToRGB(hue, 1f, 1f);

            var renderers = zombie.gameObject.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                foreach (var mat in r.materials)
                {
                    if (mat.HasProperty("_BaseColor"))
                    {
                        Color baseColor = mat.GetColor("_BaseColor");
                        Color blended = Color.Lerp(baseColor, tint, 0.3f);
                        mat.SetColor("_BaseColor", blended);
                    }
                    
                }
            }
        }
    }
}
*/
