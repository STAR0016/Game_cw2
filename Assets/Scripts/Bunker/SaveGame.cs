using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// One saved run, kept in memory only: it lasts while the game is running (Esc -> Main Menu -> Continue)
// and is gone as soon as the game is closed, so every launch starts completely fresh. Written at calm moments only:
// the start of each day, on coming back from scavenging, and when the player goes back to the main menu.
// Never in the middle of a night (rations settled but the day not yet over), so a loaded run can't settle twice.
public static class SaveGame
{
    [Serializable]
    class GroupSave
    {
        public string name;
        public int headcount;
        public float fullness, satisfaction, prevSatisfaction;
        public int lowSatDays, sick, severe;
        public List<int> sickAges = new List<int>();
        public int ration;
        public string lastLine;

        public static GroupSave From(GroupData g)
        {
            if (g == null) return null;
            return new GroupSave
            {
                name = g.name, headcount = g.headcount, fullness = g.fullness, satisfaction = g.satisfaction,
                prevSatisfaction = g.prevSatisfaction, lowSatDays = g.lowSatDays, sick = g.sick, severe = g.severe,
                sickAges = new List<int>(g.sickAges), ration = (int)g.ration, lastLine = g.lastLine
            };
        }

        public GroupData To()
        {
            var g = new GroupData(name, headcount)
            {
                fullness = fullness, satisfaction = satisfaction, prevSatisfaction = prevSatisfaction,
                lowSatDays = lowSatDays, sick = sick, severe = severe, ration = (Ration)ration, lastLine = lastLine ?? ""
            };
            g.sickAges = sickAges != null ? new List<int>(sickAges) : new List<int>();
            g.ClampIll();
            return g;
        }
    }

    [Serializable]
    class Data
    {
        public int version = 1;
        public int day, food, medicine, kits;
        public bool scavengedToday;
        public string todayLocation;
        public int lockedDay;
        public string lockReason;
        public int favorDays, outsiderWave;
        public List<string> deaths = new List<string>();
        public List<string> flagNames = new List<string>();
        public List<int> flagDays = new List<int>();
        public GroupSave family, outsiders;
        public bool teamAway;
        public int teamGroup, teamCount, teamReturnDay;
        public string teamLocation;
        public List<string> eventsSeen = new List<string>();
        public string lastEvent;
        public int feverGroup = -1;
        public List<string> tipsSeen = new List<string>();
        public bool tipsSkipped;
    }

    static string saved;   // the saved run as JSON; null = no save

    // A new launch (or a new play session in the editor) never sees an old run. Earlier builds wrote save.json
    // to the player's data folder; that file is removed so it can't linger on the computer either.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        saved = null;
        try
        {
            string old = Path.Combine(Application.persistentDataPath, "save.json");
            if (File.Exists(old)) File.Delete(old);
        }
        catch (Exception e) { Debug.LogWarning("Save: could not remove the old save file: " + e.Message); }
    }

    public static bool HasSave { get { return saved != null; } }

    public static void Delete() { saved = null; }

    public static void Save()
    {
        if (!GameState.Started || GameState.Family == null || GameState.Outsiders == null) return;
        var d = new Data
        {
            day = GameState.Day, food = GameState.Food, medicine = GameState.Medicine, kits = GameState.MedicalKits,
            scavengedToday = GameState.ScavengedToday, todayLocation = GameState.TodayLocation,
            lockedDay = GameState.LockedDay, lockReason = GameState.LockReason,
            favorDays = GameState.FavorDays, outsiderWave = GameState.OutsiderWave,
            deaths = new List<string>(GameState.Deaths),
            family = GroupSave.From(GameState.Family), outsiders = GroupSave.From(GameState.Outsiders)
        };
        GameState.ExportFlags(d.flagNames, d.flagDays);
        var away = GameState.Away;
        if (away != null)
        {
            d.teamAway = true; d.teamGroup = away.group; d.teamCount = away.count;
            d.teamLocation = away.location; d.teamReturnDay = away.returnDay;
        }
        EventLibrary.Export(d.eventsSeen, out d.lastEvent, out d.feverGroup);
        d.tipsSkipped = Tips.Export(d.tipsSeen);

        saved = JsonUtility.ToJson(d);
    }

    /// <summary>Puts the saved run back into GameState. False if there is no usable save.</summary>
    public static bool Load()
    {
        if (saved == null) return false;
        Data d;
        try { d = JsonUtility.FromJson<Data>(saved); }
        catch (Exception e) { Debug.LogWarning("Save: could not read: " + e.Message); return false; }
        if (d == null || d.family == null || d.outsiders == null || d.day < 1) return false;

        GameState.NewGame();   // clean slate first, then the saved values on top
        GameState.Day = d.day;
        GameState.Food = d.food; GameState.Medicine = d.medicine; GameState.MedicalKits = d.kits;
        GameState.ScavengedToday = d.scavengedToday;
        GameState.TodayLocation = string.IsNullOrEmpty(d.todayLocation) ? null : d.todayLocation;
        GameState.LockedDay = d.lockedDay;
        GameState.LockReason = d.lockReason;
        GameState.FavorDays = d.favorDays;
        GameState.OutsiderWave = d.outsiderWave;
        GameState.Deaths.Clear();
        if (d.deaths != null) GameState.Deaths.AddRange(d.deaths);
        GameState.ImportFlags(d.flagNames, d.flagDays);
        GameState.Family = d.family.To();
        GameState.Outsiders = d.outsiders.To();
        GameState.Away = d.teamAway
            ? new Expedition { group = d.teamGroup, count = d.teamCount, location = d.teamLocation, returnDay = d.teamReturnDay }
            : null;
        EventLibrary.Import(d.eventsSeen, d.lastEvent, d.feverGroup);
        Tips.Import(d.tipsSeen, d.tipsSkipped);
        return true;
    }
}
