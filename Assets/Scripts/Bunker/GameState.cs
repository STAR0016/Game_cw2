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
    public int sick;                // how many are currently ill
    public Ration ration = Ration.Full;
    public string lastLine = "";    // so the text pool never repeats the same line twice in a row

    public GroupData(string name, int headcount)
    {
        this.name = name;
        this.headcount = headcount;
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
    public static GroupData Family, Outsiders;
    public static int FavorDays;          // hidden: nights the family was fed less than the outsiders
    public static int OutsiderWave = 1;   // which batch of outsiders has arrived
    public static List<string> Deaths = new List<string>();

    // flag name -> the day it was set (lets events say "two days after...")
    static Dictionary<string, int> flags = new Dictionary<string, int>();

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
        Started = true;
    }

    public static GroupData Group(int i) { return i == 0 ? Family : Outsiders; }

    public static void SetFlag(string f) { flags[f] = Day; }
    public static bool HasFlag(string f) { return flags.ContainsKey(f); }
    public static int FlagAge(string f) { return flags.ContainsKey(f) ? Day - flags[f] : -1; }
    public static IEnumerable<string> AllFlags { get { return flags.Keys; } }

    // Called when supplies come back to the shelter (scavenging, later dispatch).
    public static void AddSupplies(int food, int medicine, int medicalKits = 0)
    {
        Food += food;
        Medicine += medicine;
        MedicalKits += medicalKits;
    }
}
