using System.Collections.Generic;
using UnityEngine;

public enum Ration { None = 0, Half = 1, Full = 2 }

public class GroupData
{
    public string name;
    public int headcount;
    public float fullness = 70f;
    public float satisfaction = 60f;
    public float prevSatisfaction = 60f;
    public int lowSatDays;          // hidden: consecutive days below the low line
    public int sick;                // ordinary illness: cured by ordinary medicine
    public int severe;              // severe illness: only big medicine (first aid kit, IV drip) cures it
    public List<int> sickAges = new List<int>();   // nights each ordinary case has gone untreated (oldest first)
    public Ration ration = Ration.Full;
    public string lastLine = "";    // so the text pool never repeats the same line twice in a row

    public GroupData(string name, int headcount)
    {
        this.name = name;
        this.headcount = headcount;
    }

    public int Ill { get { return sick + severe; } }

    // Keeps the illness counts valid after anything changes headcount or sick directly (events, deaths).
    public void ClampIll()
    {
        severe = Mathf.Clamp(severe, 0, headcount);
        sick = Mathf.Clamp(sick, 0, headcount - severe);
        // treated / removed cases come off the front (the ones closest to getting worse)
        while (sickAges.Count > sick) sickAges.RemoveAt(0);
        while (sickAges.Count < sick) sickAges.Add(0);
    }
}

// The shared data both halves of the game read and write.
// Teammate's scavenging code can call GameState.AddSupplies(...) and edit
// GameState.Family / GameState.Outsiders directly.
public static class GameState
{
    public static int Day = 1;
    public static int Food, Medicine;
    public static int MedicalKits;       // big medicine (first aid kit, IV drip): reserved for severe illness
    public static bool Started;          // false until the first NewGame(), so returning from scavenging doesn't reset
    public static bool ScavengedToday;   // one trip per day; lives here because the shelter scene reloads
    public static string TodayLocation;  // where the protagonist went today (a team can't be sent there)
    public static int LockedDay;         // a night event can keep the protagonist home on this day (0 = none)
    public static string LockReason;
    public static Expedition Away;       // the team that is out scavenging, if any
    public static GroupData Family, Outsiders;
    public static int FavorDays;          // hidden: nights the family was fed less than the outsiders
    public static int OutsiderWave = 1;   // which batch of outsiders has arrived
    public static List<string> Deaths = new List<string>();

    // flag name -> the day it was set (lets events say "two days after...")
    static Dictionary<string, int> flags = new Dictionary<string, int>();

    // Unity keeps static fields between play sessions when domain reload is off (Enter Play Mode Options),
    // so every session starts from a clean slate here.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        Day = 1;
        Food = Medicine = MedicalKits = 0;
        Started = false;
        ScavengedToday = false;
        TodayLocation = null;
        LockedDay = 0; LockReason = null;
        Away = null;
        Family = Outsiders = null;
        FavorDays = 0;
        OutsiderWave = 1;
        Deaths.Clear();
        flags.Clear();
    }

    public static void NewGame()
    {
        Day = 1;
        Food = GameConfig.StartFood;
        Medicine = GameConfig.StartMedicine;
        MedicalKits = 0;
        Family = new GroupData("Family", GameConfig.FamilyStart) { fullness = 70f, satisfaction = 60f, prevSatisfaction = 60f };
        Outsiders = new GroupData("Outsiders", GameConfig.OutsiderStart) { fullness = 40f, satisfaction = 40f, prevSatisfaction = 40f };
        FavorDays = 0;
        OutsiderWave = 1;
        Deaths.Clear();
        flags.Clear();
        ScavengedToday = false;
        TodayLocation = null;
        LockedDay = 0; LockReason = null;
        Away = null;
        Started = true;
    }

    public static GroupData Group(int i) { return i == 0 ? Family : Outsiders; }

    public static void SetFlag(string f) { flags[f] = Day; }
    public static bool HasFlag(string f) { return flags.ContainsKey(f); }
    public static int FlagAge(string f) { return flags.ContainsKey(f) ? Day - flags[f] : -1; }
    public static IEnumerable<string> AllFlags { get { return flags.Keys; } }

    public static void ExportFlags(List<string> names, List<int> days)
    {
        foreach (var kv in flags) { names.Add(kv.Key); days.Add(kv.Value); }
    }

    public static void ImportFlags(List<string> names, List<int> days)
    {
        flags.Clear();
        if (names == null || days == null) return;
        for (int i = 0; i < names.Count && i < days.Count; i++) flags[names[i]] = days[i];
    }

    // Called when supplies come back to the shelter (scavenging, later dispatch).
    public static void AddSupplies(int food, int medicine, int medicalKits = 0)
    {
        Food += food;
        Medicine += medicine;
        MedicalKits += medicalKits;
    }
}
