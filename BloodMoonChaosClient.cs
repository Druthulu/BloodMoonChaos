using UnityEngine;


public class BloodMoonChaosClient : MonoBehaviour
{
    //public ulong nextTriggerGameTime = ulong.MaxValue;
    //public ulong nextBloodMoonWarningTime = ulong.MaxValue;
    //public ulong endGameTime = ulong.MaxValue;
    private EntityPlayerLocal player = null;
    private World world = null;
    private bool warned = false;

    private void Start()
    {
        try
        {
            player = GameManager.Instance.World.GetPrimaryPlayer();
            Log.Out("[BloodMoonChaos] primary player found, this is a client");
        }
        catch
        {
            Log.Out("[BloodMoonChaos] no primary player, this must be dedicated server, this message should never appear");
        }
        try
        {
            world = GameManager.Instance.World;

        }
        catch
        {
            Log.Out("[BloodMoonChaos] no client side world, not sure why this is null");
        }

        //nextTriggerGameTime = BloodMoonChaos.client_nextBloodMoonStartTime;
        //nextBloodMoonWarningTime = BloodMoonChaos.client_nextBloodMoonWarningTime;
        //endGameTime = BloodMoonChaos.client_nextBloodMoonEndTime;

        ScheduleNextChaos();
    }

    private void OnDestroy()
    {
        Log.Out("[BloodMoonChaos] Monobehavoir reports BloodMoonChaosController destroyed.");
    }

    private void Update()
    {
        // Prevent bloodmoons until configured day
        if (GameUtils.WorldTimeToDays(GameManager.Instance.World.worldTime) < BloodMoonChaos.bloodMoonStartDay)
        {
            return;
        }

        ulong gameTime = GameManager.Instance.World.worldTime;

        // debug time
        if (BloodMoonChaos.debugTime)
        {
            //Log.Out($"[BloodMoonChaos] worldTime:{GameManager.Instance.World.worldTime}");
        }
        // wait until next schedule is recieved
        if (!BloodMoonChaos.client_recievedNextBloodMoon)
        {
            return;
        }

        if (!BloodMoonChaos.isBloodMoonChaos)
        {
            if (!warned && gameTime >= BloodMoonChaos.client_nextBloodMoonWarningTime && gameTime <= BloodMoonChaos.client_nextBloodMoonEndTime)
            {
                TriggerWarning();
            }

            if (warned && gameTime >= BloodMoonChaos.client_nextBloodMoonStartTime && gameTime <= BloodMoonChaos.client_nextBloodMoonEndTime)
            {
                StartChaos();
            }
        }

        if (BloodMoonChaos.isBloodMoonChaos && gameTime >= BloodMoonChaos.client_nextBloodMoonEndTime - 1) // 4 seconds early
        {
            EndChaos();
        }
    }

    private void ScheduleNextChaos()
    {
        /* Clients wont be running this
        float minHours = BloodMoonChaos.bloodMoonFrequencyGraceMin * 1000; // 1000 game ticks equals 1 hour in game
        float maxHours = BloodMoonChaos.bloodMoonFrequencyGraceMax * 1000;
        float warnHours = BloodMoonChaos.bloodMoonWarningMinutes / 60 * 1000; // var is in minutes, so divide by 60 to get fractional hours, multiply by 1000 to put into game ticks
        float nextBloodMoonDelay = UnityEngine.Random.Range(minHours, maxHours);
        // I dont like the way i am doing this, this causes an additional delay by up to warhours, it should be minux warnhours, fix later
        nextBloodMoonTime = GameManager.Instance.World.worldTime + nextBloodMoonDelay;
        nextBloodMoonStartTime = nextBloodMoonTime + warnHours;

        float minDurationHours = BloodMoonChaos.bloodMoonDurationMin * 1000;
        float maxDurationHours = BloodMoonChaos.bloodMoonDurationMax * 1000;
        float duration = UnityEngine.Random.Range(minDurationHours, maxDurationHours);
        NextBloodMoonEndTime = nextBloodMoonStartTime + duration;

        // set vars for clients
        BloodMoonChaos.client_nextBloodMoonStartTime = nextBloodMoonStartTime;
        BloodMoonChaos.client_nextBloodMoonTime = nextBloodMoonStartTime;
        BloodMoonChaos.client_nextBloodMoonEndTime = NextBloodMoonEndTime;
        */

        // debug times
        if (BloodMoonChaos.bloodMoonChaosDebug)
        {
            Log.Out($"[BloodMoonChaos] dumping values on shceudle GameManager.Instance.World.worldTime:{GameManager.Instance.World.worldTime}");
            /*
            Log.Out($"[BloodMoonChaos] dumping values on shceudle minHours:{minHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle maxHours:{maxHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle warnHours:{warnHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle nextBloodMoonDelay:{nextBloodMoonDelay}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle nextBloodMoonTime:{nextBloodMoonTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle nextBloodMoonStartTime:{nextBloodMoonStartTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle minDurationHours:{minDurationHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle maxDurationHours:{maxDurationHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle duration:{duration}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle NextBloodMoonEndTime:{NextBloodMoonEndTime}");
            */
            Log.Out($"[BloodMoonChaos] dumping values on shceudle BloodMoonChaos.client_nextBloodMoonStartTime:{BloodMoonChaos.client_nextBloodMoonStartTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle BloodMoonChaos.client_nextBloodMoonWarningTime:{BloodMoonChaos.client_nextBloodMoonWarningTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle BloodMoonChaos.client_nextBloodMoonEndTime:{BloodMoonChaos.client_nextBloodMoonEndTime}");
        }
        /* Clients wont be sending data
        SingletonMonoBehaviour<ConnectionManager>
            .Instance.SendToClientsOrServer(
                NetPackageManager.GetPackage<NetPkgBMC_Settings>()
                    .ToClient(
                        BloodMoonChaos.client_nextBloodMoonStartTime,
                        BloodMoonChaos.client_nextBloodMoonTime,
                        BloodMoonChaos.client_nextBloodMoonEndTime)
                        );
        */
        warned = false;
    }

    private void TriggerWarning()
    {
        warned = true;
        if (BloodMoonChaos.bloodMoonWarningMinutes > 0)
        {
            // local message to player
            if (player != null)
            {
                GameManager.ShowTooltip(player, "[FF0000]The air thickens... something is coming![-]");
            }

            //Audio.Manager.Play("sfx_ui_alert", AudioRolloffMode.Logarithmic); // This didn't work, the second argument is invalid, but a good idea
            Log.Out("[BloodMoonChaos] BloodMoon Warning issued.");
        }
    }

    private void StartChaos()
    {
        BloodMoonChaos.isBloodMoonChaos = true;
        //BloodMoonChaos.client_recievedNextBloodMoon = false; //dont need this here
        // local message to player
        GameManager.ShowTooltip(player, $"[FF0000]{BloodMoonChaos.bloodMoonStartMessage}[-]");

        if (world != null)
        {
            world.isEventBloodMoon = true;
        }

        if (player)
        {
            // Set partitipation to allow complete quests
            player.BloodMoonParticipation = true;
        }

        Log.Out("[BloodMoonChaos] BloodMoon started.");
    }

    private void EndChaos()
    {
        BloodMoonChaos.isBloodMoonChaos = false;
        //BloodMoonChaos.client_recievedNextBloodMoon = false;
        if (BloodMoonChaos.client_nextBloodMoonStartTime < GameManager.Instance.World.worldTime)
        {
            // This is the current, set false
            BloodMoonChaos.client_recievedNextBloodMoon = false;
        }

        // local message to player
        GameManager.ShowTooltip(player, $"[00FF00]{BloodMoonChaos.bloodMoonEndMessage}[-]");

        if (world != null)
        {
            world.isEventBloodMoon = false;
        }

        if (player)
        {
            // finish bloodmoon quest as well as disable paritipation
            QuestEventManager.Current.BloodMoonSurvived();
            player.BloodMoonParticipation = false;
        }
        
        Log.Out("[BloodMoonChaos] BloodMoon ended.");
        

        ScheduleNextChaos();
        // Need to know to wait for new data
    }
}