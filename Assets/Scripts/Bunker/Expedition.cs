using System.Collections.Generic;
using UnityEngine;

// Sending a small team out to scavenge on their own (Frostpunk-scout style).
// One team at a time. They take food with them, are away for 1-2 days and come back
// with supplies, sometimes hurt; outsiders with low trust may not come back at all.
public class Expedition
{
    public int group;            // 0 = family, 1 = outsiders
    public int count;            // people sent
    public string location;      // MapLocation.displayName
    public int returnDay;        // they are back on the morning of this day

    // ---------------------------------------------------------------- location table

    public class Site
    {
        public string name;
        public int days;              // 1 = back tomorrow, 2 = back the day after
        public string loot;           // shown to the player
        public int foodMin, foodMax;  // rations found per person
        public float medicineChance;  // per person: one ordinary medicine
        public float kitChance;       // per person: one medical kit
        public float injuryChance;    // per person: comes back ill
    }

    // Names match the map's location names.
    public static readonly Site[] Sites =
    {
        new Site { name = "Apartment Block", days = 1, loot = "Some food, a little medicine", foodMin = 1, foodMax = 3, medicineChance = 0.10f, kitChance = 0.01f, injuryChance = 0.10f },
        new Site { name = "Corner Store",    days = 1, loot = "Mostly food",                  foodMin = 2, foodMax = 4, medicineChance = 0.03f, kitChance = 0f,    injuryChance = 0.10f },
        new Site { name = "Clinic",          days = 2, loot = "Medicine, maybe a medical kit", foodMin = 1, foodMax = 2, medicineChance = 0.35f, kitChance = 0.04f, injuryChance = 0.20f },
        new Site { name = "School",          days = 2, loot = "Food from the canteen",         foodMin = 3, foodMax = 5, medicineChance = 0.10f, kitChance = 0.01f, injuryChance = 0.20f },
        new Site { name = "Hospital",        days = 2, loot = "Medicine and medical kits",     foodMin = 1, foodMax = 2, medicineChance = 0.40f, kitChance = 0.08f, injuryChance = 0.30f },
    };

    public const float FamilyLootScale = 0.7f;    // family: reliable but careful, bring back less
    public const int MaxTeam = 2;
    public const int FoodPerPersonPerDay = 1;

    public static Site FindSite(string name)
    {
        foreach (var s in Sites) if (s.name == name) return s;
        return null;
    }

    // ---------------------------------------------------------------- rules

    public static int Healthy(GroupData g) { return Mathf.Max(0, g.headcount - g.Ill); }

    // At least one person must stay at home in each group, and only healthy people go.
    public static int MaxSendable(int group)
    {
        var g = GameState.Group(group);
        return Mathf.Clamp(Mathf.Min(Healthy(g), g.headcount - 1), 0, MaxTeam);
    }

    public static int FoodCost(Site s, int count) { return s.days * count * FoodPerPersonPerDay; }

    // Why this site can't be chosen right now (null = it can).
    public static string Blocked(Site s, int count)
    {
        if (s.name == GameState.TodayLocation) return "You went there today";
        if (GameState.Day + s.days > GameConfig.TotalDays) return "They wouldn't be back in time";
        if (GameState.Food < FoodCost(s, count)) return "Not enough food to send them";
        return null;
    }

    public static string CantSendReason()
    {
        if (GameState.Away != null) return "A team is already out";
        if (MaxSendable(0) <= 0 && MaxSendable(1) <= 0) return "Nobody is fit to go";
        return null;
    }

    // ---------------------------------------------------------------- send / return

    public static void Send(int group, int count, Site s)
    {
        var g = GameState.Group(group);
        GameState.Food -= FoodCost(s, count);
        g.headcount -= count;            // away people don't eat at home or count towards anything
        g.ClampIll();
        GameState.Away = new Expedition { group = group, count = count, location = s.name, returnDay = GameState.Day + s.days };
    }

    // Called every morning. Adds lines to the report if the team came back.
    public static void TryReturn(List<string> report)
    {
        var e = GameState.Away;
        if (e == null || GameState.Day < e.returnDay) return;
        GameState.Away = null;

        var g = GameState.Group(e.group);
        var s = FindSite(e.location);
        string who = e.group == 0 ? "family" : "outsiders";

        // Outsiders who don't trust you may simply keep walking.
        int back = 0;
        for (int i = 0; i < e.count; i++)
        {
            bool deserts = false;
            if (e.group == 1)
            {
                float chance = g.satisfaction < GameConfig.AngryBelow ? 0.35f
                             : g.satisfaction < GameConfig.TrustingFrom ? 0.15f : 0.03f;
                deserts = Random.value < chance;
            }
            if (!deserts) back++;
        }

        // Tomas volunteered for the first outsider trip after he offered; the ending remembers whether he came back.
        if (e.group == 1 && GameState.HasFlag("sent_tomas") && !GameState.HasFlag("tomas_back") && !GameState.HasFlag("tomas_gone"))
            GameState.SetFlag(back > 0 ? "tomas_back" : "tomas_gone");

        if (back == 0)
        {
            report.Add("The " + who + " you sent to the " + e.location + " never came back. Nobody saw where they went.");
            if (e.group == 1) GameState.SetFlag("dispatch_deserted");
            return;
        }

        // Loot, per person who made it back.
        int food = 0, medicine = 0, kits = 0, hurt = 0;
        float scale = e.group == 0 ? FamilyLootScale : 1f;
        for (int i = 0; i < back; i++)
        {
            if (s != null)
            {
                food += Mathf.RoundToInt(Random.Range(s.foodMin, s.foodMax + 1) * scale);
                if (Random.value < s.medicineChance * scale) medicine++;
                if (Random.value < s.kitChance * scale) kits++;
                if (Random.value < s.injuryChance) hurt++;
            }
        }

        g.headcount += back;
        g.sick += hurt;
        g.ClampIll();
        GameState.AddSupplies(food, medicine, kits);

        string got = food + " food" + (medicine > 0 ? ", " + medicine + " medicine" : "")
                   + (kits > 0 ? ", " + kits + " medical kit" + (kits > 1 ? "s" : "") : "");
        string line = (back == e.count ? "The " + who + " you sent" : back + " of the " + who + " you sent")
                    + " came back from the " + e.location + " with " + got + ".";
        if (back < e.count) { line += " The others didn't return."; if (e.group == 1) GameState.SetFlag("dispatch_deserted"); }
        if (hurt > 0) line += (hurt == 1 ? " One of them" : " " + hurt + " of them") + " came back hurt and feverish.";
        if (back == e.count && hurt == 0) g.satisfaction = Mathf.Clamp(g.satisfaction + 3f, 0f, 100f);
        report.Add(line);
    }
}
