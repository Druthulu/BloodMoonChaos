using System;
using UnityEngine;
using System.IO;

public class BloodMoonChaosController : MonoBehaviour
{
    private ulong nextBloodMoonStartTime = ulong.MaxValue;
    private ulong nextBloodMoonWarningTime = ulong.MaxValue;
    private ulong NextBloodMoonEndTime = ulong.MaxValue;
    private EntityPlayerLocal player = null;
    private World world = null;
    private bool warned = false;
    //private int bloodMoonDaily = 0;
    //private int bloodMoonWeekly = 0;
    private bool scheduledBloodMoon = false;
    private static string path = Path.Combine(GameIO.GetSaveGameDir(), "BloodMoonChaosStats.json");
    private BloodMoonChaosCounts dailyWeeklyCounts;

    private void Start()
    {
        try
        {
            player = GameManager.Instance.World.GetPrimaryPlayer();

        }
        catch
        {
            Log.Out("[BloodMoonChaos] no primary player, this could be dedicated server");
        }
        try
        {
            world = GameManager.Instance.World;

        }
        catch
        {
            Log.Out("[BloodMoonChaos] no server/sp world, not sure why this is null");
        }

        // Read file to read in daily / weekly limits
        // new logic here for that
        dailyWeeklyCounts = LoadCounts();
        Log.Out($"[BloodMoonChaos] loaded counts daily:{dailyWeeklyCounts.DailyCount} weekly:{dailyWeeklyCounts.WeeklyCount}");

        if (BloodMoonChaos.isBloodMoonRandom)
        {
            // Only schedule after start day
            if (GameUtils.WorldTimeToDays(GameManager.Instance.World.worldTime) >= BloodMoonChaos.bloodMoonStartDay)
            {
                ScheduleNextChaos();
            }
            else
            {
                Log.Out($"[BloodMoonChaos] Skipping ScheduleNextChaos, current world day:{GameUtils.WorldTimeToDays(GameManager.Instance.World.worldTime)} is less than start day:{BloodMoonChaos.bloodMoonStartDay}");
            }
        }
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
            Log.Out($"[BloodMoonChaos] worldTime:{GameManager.Instance.World.worldTime}");
        }

        // prevent schedule until 
        if (!scheduledBloodMoon)
        {
            ScheduleNextChaos();
        }

        // Midnight check to reset daily variable
        if (gameTime == GameUtils.DaysToWorldTimeMidnight(GameUtils.WorldTimeToDays(GameManager.Instance.World.worldTime)))
        {
            dailyWeeklyCounts.DailyCount = 0;
            SaveCounts(dailyWeeklyCounts);
            // reset weekly
            if ((GameManager.Instance.World.WorldDay - 1) % 7 == 0)
            {
                dailyWeeklyCounts.WeeklyCount = 0;
                SaveCounts(dailyWeeklyCounts);
            }
        }

        // Main update logic
        if (!BloodMoonChaos.isBloodMoonChaos)
        {
            if (!warned && gameTime >= nextBloodMoonWarningTime)
            {
                TriggerWarning();
            }

            if (warned && gameTime >= nextBloodMoonStartTime)
            {
                StartChaos();
            }
        }

        if (BloodMoonChaos.isBloodMoonChaos && gameTime >= NextBloodMoonEndTime)
        {
            EndChaos();
        }
    }

    public static BloodMoonChaosCounts LoadCounts()
    {
        //string path = System.IO.Path.Combine(GameIO.GetSaveGameDir(), "BloodMoonChaosCounts.json");

        if (!File.Exists(path))
            return new BloodMoonChaosCounts(); // Start fresh

        string json = File.ReadAllText(path);
        return JsonUtility.FromJson<BloodMoonChaosCounts>(json);
    }

    public static void SaveCounts(BloodMoonChaosCounts stats)
    {
        //string path = System.IO.Path.Combine(GameIO.GetSaveGameDir(), "BloodMoonChaosCounts.json");

        string json = JsonUtility.ToJson(stats, true);
        File.WriteAllText(path, json);
        Log.Out($"[BloodMoonChaos] saved counts daily:{stats.DailyCount} weekly:{stats.WeeklyCount}");
    }

    public void ScheduleNextChaos()
    {
        ulong dailyOffset = 0;
        ulong weeklyOffset = 0;
        if (BloodMoonChaos.bloodMoonLimitPerDay > 0)
        {
            if (dailyWeeklyCounts.DailyCount >= BloodMoonChaos.bloodMoonLimitPerDay)
            {
                //dailyOffset = 24000;
                // need to calcuation current time, subtracted from midnight to start tomorrow
                //ulong currentTime = GameManager.Instance.World.worldTime;
                //int currentDay = GameManager.Instance.World.WorldDay;
                // offset nextbloodmoon to respect daily limit in place
                int hoursLeftInDay = 24 - GameUtils.WorldTimeToHours(GameManager.Instance.World.worldTime); // returns 0 to 23, so we can know how long till nex tday
                dailyOffset = (ulong)(hoursLeftInDay * 1000);
            }
        }
        if (BloodMoonChaos.bloodMoonLimitPerWeek > 0)
        {
            if (dailyWeeklyCounts.WeeklyCount >= BloodMoonChaos.bloodMoonLimitPerWeek)
            {
                int currentDay = GameManager.Instance.World.WorldDay;

                // Calculate how many days until the start of the next week
                int daysUntilNextWeek = 8 - ((currentDay - 1) % 7 + 1);

                // Calculate how many ticks until the start of that next week
                ulong worldTimeNow = GameManager.Instance.World.worldTime;
                ulong targetWeekStartTime = GameUtils.DaysToWorldTimeMidnight(currentDay + daysUntilNextWeek);

                if (targetWeekStartTime > worldTimeNow)
                {
                    weeklyOffset = targetWeekStartTime - worldTimeNow;
                }
            }
        }

        ulong nextBloodMoonStartOffset = 0;
        ulong nextBloodMoonGraceOffset = 0;

        ulong minGraceHours = (ulong)(BloodMoonChaos.bloodMoonFrequencyGraceMin * 1000); // 1000 game ticks equals 1 hour in game
        ulong maxGraceHours = (ulong)(BloodMoonChaos.bloodMoonFrequencyGraceMax * 1000);
        ulong warnHours = (ulong)(BloodMoonChaos.bloodMoonWarningMinutes / 60 * 1000); // var is in minutes, so divide by 60 to get fractional hours, multiply by 1000 to put into game ticks
        nextBloodMoonGraceOffset = (ulong)(UnityEngine.Random.value * (maxGraceHours +1 - minGraceHours));

        // respect grace, daily, and weekly offsets
        nextBloodMoonStartOffset =  Math.Max(nextBloodMoonGraceOffset, Math.Max(dailyOffset, weeklyOffset));

        // I dont like the way i am doing this, this causes an additional delay by up to warhours, it should be minux warnhours, fix later
        nextBloodMoonWarningTime = GameManager.Instance.World.worldTime + nextBloodMoonStartOffset;
        nextBloodMoonStartTime = nextBloodMoonWarningTime + warnHours;

        ulong minDurationHours = (ulong)(BloodMoonChaos.bloodMoonDurationMin * 1000);
        ulong maxDurationHours = (ulong)(BloodMoonChaos.bloodMoonDurationMax * 1000);

        ulong duration = minDurationHours + (ulong)(UnityEngine.Random.value * (maxDurationHours +1 - minDurationHours));
        // need to redo this ulong random, here we go, value * range
        //ulong duration = (ulong)UnityEngine.Random.Range(minDurationHours, maxDurationHours);
        NextBloodMoonEndTime = nextBloodMoonStartTime + duration;

        // set vars for clients
        BloodMoonChaos.client_nextBloodMoonStartTime = nextBloodMoonStartTime;
        BloodMoonChaos.client_nextBloodMoonWarningTime = nextBloodMoonWarningTime;
        BloodMoonChaos.client_nextBloodMoonEndTime = NextBloodMoonEndTime;

        // new scheduled bool to fix start day scheduling early
        scheduledBloodMoon = true;

        // debug times
        /*
        if (BloodMoonChaos.bloodMoonChaosDebug)
        {
            Log.Out($"[BloodMoonChaos] dumping values on shceudle GameManager.Instance.World.worldTime:{GameManager.Instance.World.worldTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle minHours:{minGraceHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle maxHours:{maxGraceHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle warnHours:{warnHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle nextBloodMoonGraceHours:{nextBloodMoonGraceOffset}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle nextBloodMoonTime:{nextBloodMoonWarningTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle nextBloodMoonStartTime:{nextBloodMoonStartTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle minDurationHours:{minDurationHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle maxDurationHours:{maxDurationHours}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle duration:{duration}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle NextBloodMoonEndTime:{NextBloodMoonEndTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle BloodMoonChaos.client_nextBloodMoonStartTime:{BloodMoonChaos.client_nextBloodMoonStartTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle BloodMoonChaos.client_nextBloodMoonTime:{BloodMoonChaos.client_nextBloodMoonWarningTime}");
            Log.Out($"[BloodMoonChaos] dumping values on shceudle BloodMoonChaos.client_nextBloodMoonEndTime:{BloodMoonChaos.client_nextBloodMoonEndTime}");
            (int dayStart, int hourStart, int minStart) = GameUtils.WorldTimeToElements(BloodMoonChaos.client_nextBloodMoonStartTime);
            Log.Out($"[BloodMoonChaos] dumping values on shceudle, blood moon starts on day:{dayStart} time:{hourStart}:{minStart}");
            (int dayWarn, int hourWarn, int minWarn) = GameUtils.WorldTimeToElements(BloodMoonChaos.client_nextBloodMoonWarningTime);
            Log.Out($"[BloodMoonChaos] dumping values on shceudle, blood moon starts on day:{dayWarn} time:{hourWarn}:{minWarn}");
            (int dayEnd, int hourEnd, int minEnd) = GameUtils.WorldTimeToElements(BloodMoonChaos.client_nextBloodMoonEndTime);
            Log.Out($"[BloodMoonChaos] dumping values on shceudle, blood moon starts on day:{dayEnd} time:{hourEnd}:{minEnd}");
        }
        */
        SingletonMonoBehaviour<ConnectionManager>
            .Instance.SendToClientsOrServer(
                NetPackageManager.GetPackage<NetPkgBMC_Settings>()
                    .ToClient(
                        BloodMoonChaos.client_nextBloodMoonStartTime, 
                        BloodMoonChaos.client_nextBloodMoonWarningTime, 
                        BloodMoonChaos.client_nextBloodMoonEndTime)
                        );

        warned = false;
    }

    private void TriggerWarning()
    {
        warned = true;
        if (BloodMoonChaos.bloodMoonWarningMinutes > 0)
        {
            // chat message to all
            string msg = "[FF0000]The air thickens... something is coming soon![-]";
            BloodMoonChaos.sayToServer(msg, 0, true);

            // local message to player
            if (player != null)
            {
                GameManager.ShowTooltip(player, "[FF0000]The air thickens... something is coming soon![-]");
            }

            //Audio.Manager.Play("sfx_ui_alert", AudioRolloffMode.Logarithmic); // This didn't work, the second argument is invalid, but a good idea
            Log.Out("[BloodMoonChaos] BloodMoon Warning issued.");
        }
    }

    private void StartChaos()
    {
        BloodMoonChaos.isBloodMoonChaos = true;
        // increase count,
        dailyWeeklyCounts.DailyCount++;
        dailyWeeklyCounts.WeeklyCount++;
        SaveCounts(dailyWeeklyCounts);

        // chat message to all
        string msg = $"[FF0000]{BloodMoonChaos.bloodMoonStartMessage}[-]";
        BloodMoonChaos.sayToServer(msg, 0, true);

        // local message to player
        GameManager.ShowTooltip(player, msg);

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

        // chat message to all
        string msg = $"[00FF00]{BloodMoonChaos.bloodMoonEndMessage}[-]";
        BloodMoonChaos.sayToServer(msg, 0, true);

        // local message to player
        GameManager.ShowTooltip(player, msg);

        if (world != null)
        {
            world.isEventBloodMoon = false;
        }

        // finish bloodmoon quest as well as disable paritipation
        if (player)
        {
            QuestEventManager.Current.BloodMoonSurvived();
            player.BloodMoonParticipation = false;
        }

        Log.Out("[BloodMoonChaos] BloodMoon ended.");

        ScheduleNextChaos();
    }
}