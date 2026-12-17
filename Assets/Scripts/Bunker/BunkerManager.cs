using System.Collections.Generic;
using CW2.Scavenge;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingResult
{
    public string id, title, tier, body;
}

// Day loop for the bunker half of the game.
// Add this to one empty GameObject (it adds BunkerUI automatically).
[RequireComponent(typeof(BunkerUI))]
public class BunkerManager : MonoBehaviour
{
    [Tooltip("Shelter music. Leave empty to fade the music out in the shelter.")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.3f;

    [Header("Opening slideshow (pictures: Resources/Opening/Slide1..4)")]
    public Font openingFont;
    public AudioClip openingWind;
    public AudioClip openingKnock;
    public AudioClip openingTypeTick;
    static bool titleShown;     // the main menu appears once per launch

    // The last scavenging result that was already turned into supplies (scene reloads must not add it twice).
    static RaidResult appliedRaid;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        titleShown = false;
        appliedRaid = null;
    }

    BunkerUI ui;
    readonly List<string> report = new List<string>();
    bool gameOver;

    public bool ScavengedToday { get { return GameState.ScavengedToday; } }
    public bool GameOver { get { return gameOver; } }

    void Start()
    {
        ui = GetComponent<BunkerUI>();
        ui.Init(this);

        // The shelter scene is reloaded every time the player comes back from scavenging:
        // only start a new game the first time, otherwise carry on with the saved state.
        if (!GameState.Started)
        {
            if (!titleShown)
            {
                // Main menu -> Play -> opening slideshow -> day 1. The game is set up behind the menu.
                titleShown = true;
                StartGame(false);
                MusicPlayer.Play(null, 0f, 0.5f);
                TitleScreen.Show(openingFont, openingWind, PlayOpening);
                return;
            }
            NewGame();
        }
        else
        {
            if (!ApplyRaidResult()) ui.SetReport("Day " + GameState.Day + ". You stayed in today.");
            ui.Refresh();
        }
        MusicPlayer.Play(music, musicVolume, 2.5f);
    }

    public void NewGame() { StartGame(true); }

    // Opening slideshow, then the day-1 card and the shelter music.
    public void PlayOpening()
    {
        if (!OpeningPlayer.HasSlides)
        {
            MusicPlayer.Play(music, musicVolume, 2.5f);
            ui.ShowDayBanner(1, ui.ShowIntro);
            return;
        }
        MusicPlayer.Play(null, 0f, 0.5f);
        OpeningPlayer.Play(openingFont, openingWind, openingKnock, openingTypeTick, () =>
        {
            MusicPlayer.Play(music, musicVolume, 2.5f);
            ui.ShowDayBanner(1, ui.ShowIntro);
        });
    }

    // After the good ending's credits: a fresh game from the very start (opening included).
    public void RestartFromOpening()
    {
        StartGame(false);
        PlayOpening();
    }

    void StartGame(bool dayBanner)
    {
        GameState.NewGame();
        EventLibrary.Reset();
        ScavengeGame.LastResult = null;
        appliedRaid = null;
        report.Clear();
        gameOver = false;
        int people = GameConfig.FamilyStart + GameConfig.OutsiderStart + 1;
        ui.SetReport("Day 1. " + people + " people under one roof, and food for a few days. Go out and scavenge, then decide tonight's rations.");
        ui.Refresh();
        if (dayBanner) ui.ShowDayBanner(1, ui.ShowIntro);
    }

    // Turns what came back in the backpack into shelter supplies.
    bool ApplyRaidResult()
    {
        var r = ScavengeGame.LastResult;
        if (r == null || r == appliedRaid) return false;
        appliedRaid = r;

        if (!r.escaped)
        {
            GameState.SetFlag("caught_out");   // the frostbite event looks for this
            // caught by the dark: the protagonist spends tomorrow in bed with a fever
            GameState.LockedDay = GameState.Day + 1;
            GameState.LockReason = "You're in bed with a fever after getting caught out in the dark.";
        }
        int food = Mathf.RoundToInt(r.totalFullness / GameConfig.FullnessPerRation);
        int medicine = r.medicineItems * GameConfig.MedicinePerItem;
        int kits = r.bigMedicineItems;
        GameState.AddSupplies(food, medicine, kits);

        string head = r.escaped
            ? "You made it back from the " + r.location + "."
            : "You were caught out after dark at the " + r.location + " and dropped half of what you carried. You've caught a fever: tomorrow you stay in bed.";
        ui.SetReport("Day " + GameState.Day + ". " + head + "\nBrought back: " + food + " food, " + medicine + " medicine"
                     + (kits > 0 ? ", " + kits + " medical kit" + (kits > 1 ? "s" : "") : "") + ".");
        return true;
    }

    // ---------------- player actions ----------------

    public void SetRation(int group, Ration r)
    {
        GameState.Group(group).ration = r;
        ui.Refresh();
    }

    // Ordinary medicine cures ordinary illness; severe cases need a medical kit (first aid kit / IV drip).
    public void TreatSick(int group)
    {
        var g = GameState.Group(group);
        g.ClampIll();
        int n = Mathf.Min(g.sick, GameState.Medicine);
        int k = Mathf.Min(g.severe, GameState.MedicalKits);
        if (n + k <= 0) return;
        GameState.Medicine -= n;
        g.sick -= n;
        GameState.MedicalKits -= k;
        g.severe -= k;
        g.ClampIll();
        g.satisfaction = Mathf.Clamp(g.satisfaction + 3f * n + 5f * k, 0f, 100f);
        ui.Refresh();
    }

    // Night page: hand out a chosen number of doses (ordinary medicine for the coughing, kits for the severe).
    public void TreatSome(int group, int pills, int kits)
    {
        var g = GameState.Group(group);
        g.ClampIll();
        int n = Mathf.Clamp(pills, 0, Mathf.Min(g.sick, GameState.Medicine));
        int k = Mathf.Clamp(kits, 0, Mathf.Min(g.severe, GameState.MedicalKits));
        if (n + k <= 0) return;
        GameState.Medicine -= n;
        g.sick -= n;
        GameState.MedicalKits -= k;
        g.severe -= k;
        g.ClampIll();
        g.satisfaction = Mathf.Clamp(g.satisfaction + 3f * n + 5f * k, 0f, 100f);
        ui.Refresh();
    }

    // Leaves the shelter for today's scavenging trip (night map -> location -> back here).
    public void GoScavenge()
    {
        if (GameState.ScavengedToday || gameOver) return;
        if (!Application.CanStreamedLevelBeLoaded(GameConfig.MapScene))
        {
            ui.SetReport("The map scene (" + GameConfig.MapScene + ") is not in Build Settings.");
            return;
        }
        SceneManager.LoadScene(GameConfig.MapScene);   // the trip is only used up once the player sets out from the map
    }

    public void DebugAddFood()
    {
        GameState.AddSupplies(15, 1);
        ui.Refresh();
    }

    // Test shortcut: jump straight to the good ending through the real final judgment.
    public void DebugGoodEnding()
    {
        if (gameOver) return;
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            g.headcount = Mathf.Max(1, g.headcount);
            g.satisfaction = 95f;
            g.lowSatDays = 0;
        }
        Finish(FinalJudgment());
    }

    // ---------------- the night ----------------

    public void EndDay()
    {
        if (gameOver) return;
        report.Clear();
        Settle();

        var bad = CheckBlizzardFail();
        if (bad != null) { Finish(bad); return; }

        if (GameState.Day >= GameConfig.TotalDays) { Finish(FinalJudgment()); return; }

        var card = EventLibrary.Draw();
        ui.SetReport(string.Join("\n", report.ToArray()));
        ui.Refresh();
        ui.ShowEvent(card, AdvanceDay);
    }

    void AdvanceDay()
    {
        // An event can also change things enough to end the game.
        var bad = CheckBlizzardFail();
        if (bad != null) { Finish(bad); return; }

        GameState.Day++;
        GameState.ScavengedToday = false;
        GameState.TodayLocation = null;
        if (GameState.LockedDay == GameState.Day)
        {
            // a choice last night keeps you home today
            GameState.ScavengedToday = true;
            report.Add("You can't go out today. " + GameState.LockReason);
        }
        Expedition.TryReturn(report);      // a dispatched team may be back this morning
        string prefix = "Day " + GameState.Day + ".";
        ui.SetReport(report.Count > 0 ? prefix + " Last night:\n" + string.Join("\n", report.ToArray()) : prefix);
        ui.Refresh();
        ui.ShowDayBanner(GameState.Day);
    }

    void Finish(EndingResult e)
    {
        gameOver = true;
        ui.Refresh();
        ui.ShowEnding(e);
    }

    void Settle()
    {
        var fam = GameState.Family;
        var outs = GameState.Outsiders;
        fam.prevSatisfaction = fam.satisfaction;
        outs.prevSatisfaction = outs.satisfaction;

        if (fam.headcount > 0 && outs.headcount > 0 && fam.ration < outs.ration)
            GameState.FavorDays++;

        // 1. Feed (the family eats first, then the outsiders, from the same stock)
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            if (g.headcount <= 0) continue;

            float per = g.ration == Ration.Full ? 1f : g.ration == Ration.Half ? 0.5f : 0f;
            int need = Mathf.CeilToInt(g.headcount * per);
            int used = Mathf.Min(need, GameState.Food);
            GameState.Food -= used;
            float scale = need > 0 ? used / (float)need : 0f;
            if (need > 0 && scale < 1f) report.Add("There wasn't enough food to feed the " + g.name.ToLower() + " properly.");

            float baseGain = g.ration == Ration.Full ? GameConfig.FullGain : g.ration == Ration.Half ? GameConfig.HalfGain : 0f;
            g.fullness = Mathf.Clamp(g.fullness - GameConfig.DailyDecay + baseGain * scale, 0f, 100f);
        }

        // 2. Satisfaction
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            if (g.headcount <= 0) continue;

            float f = g.fullness;
            float d = f >= 70f ? 6f : f >= 50f ? 2f : f >= 30f ? -4f : -10f;

            // Fairness
            if (i == 0 && outs.headcount > 0 && outs.fullness > fam.fullness + 10f) d -= 6f;
            if (i == 1 && fam.headcount > 0 && fam.fullness + 10f < outs.fullness && d > 0f) d *= 0.5f;

            g.satisfaction = Mathf.Clamp(g.satisfaction + d, 0f, 100f);
        }

        // 3. Illness and starvation
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            if (g.headcount <= 0) continue;

            g.ClampIll();

            // Severe cases can die in the night.
            int severeNow = g.severe;
            for (int k = 0; k < severeNow; k++)
                if (Random.value < GameConfig.SevereDeathChance) Kill(g, "illness", 2);

            // Ordinary cases left untreated for too long turn severe: pills won't help any more.
            int worsened = 0;
            for (int k = g.sickAges.Count - 1; k >= 0; k--)
            {
                g.sickAges[k]++;
                if (g.sickAges[k] >= GameConfig.WorsenAfterNights)
                {
                    g.sickAges.RemoveAt(k);
                    g.sick--;
                    g.severe++;
                    worsened++;
                }
            }
            if (worsened > 0)
                report.Add((worsened == 1 ? "One of the " : worsened + " of the ") + g.name.ToLower()
                           + " got worse. The fever won't break and ordinary pills won't touch it now. Only a first aid kit or an IV drip can help.");

            // Hunger and cold both make people ill. The cold part is hidden: the player only sees the temperature.
            float temp = DayDisplay.TemperatureOn(GameState.Day);
            float cold01 = Mathf.Clamp01((GameConfig.ColdFrom - temp) / (GameConfig.ColdFrom - GameConfig.ColdFull));
            float hunger = g.fullness < 60f ? (100f - g.fullness) / 100f * GameConfig.SickChanceScale : 0f;
            float sickChance = hunger * (1f + cold01) + GameConfig.ColdBaseChance * cold01;
            if (g.headcount > 0 && g.Ill < g.headcount && Random.value < sickChance)
            {
                g.sick++;
                g.sickAges.Add(0);
                report.Add("Someone among the " + g.name.ToLower() + " has started coughing badly. Treat them within "
                           + GameConfig.WorsenAfterNights + " days or it will get worse.");
            }

            if (g.headcount > 0 && g.fullness <= 0f && Random.value < GameConfig.StarveDeathChance)
                Kill(g, "starvation", 0);
        }

        // 4. Low-satisfaction streaks
        for (int i = 0; i < 2; i++)
        {
            var g = GameState.Group(i);
            if (g.headcount <= 0) continue;
            if (g.satisfaction < GameConfig.LowSat)
            {
                g.lowSatDays++;
                if (g.lowSatDays == 1)
                    report.Add(i == 0 ? "The family's patience is close to breaking."
                                      : "The outsiders are muttering. This can't go on.");
            }
            else g.lowSatDays = 0;
        }
    }

    // illness: 0 = was healthy, 1 = ordinary sick, 2 = severe
    void Kill(GroupData g, string cause, int illness)
    {
        g.headcount = Mathf.Max(0, g.headcount - 1);
        if (illness == 1) g.sick = Mathf.Max(0, g.sick - 1);
        if (illness == 2) g.severe = Mathf.Max(0, g.severe - 1);
        g.ClampIll();
        g.satisfaction = Mathf.Clamp(g.satisfaction - 5f, 0f, 100f);
        GameState.Deaths.Add("Day " + GameState.Day + ": one of the " + g.name.ToLower() + " (" + cause + ")");
        report.Add("One of the " + g.name.ToLower() + " died in the night (" + cause + ").");
    }

    // ---------------- endings ----------------

    EndingResult CheckBlizzardFail()
    {
        var fam = GameState.Family;
        var outs = GameState.Outsiders;
        // people out on a dispatch are still alive
        var away = GameState.Away;
        bool famDead = fam.headcount <= 0 && !(away != null && away.group == 0);
        bool outDead = outs.headcount <= 0 && !(away != null && away.group == 1);

        if (famDead && outDead)
            return Make("wipeout", "Nobody Left", "Bad",
                "The house is silent. The blizzard outside is as indifferent as it was on the first day.");

        bool fFail = !famDead && fam.lowSatDays >= GameConfig.LowDaysToFail;
        bool oFail = !outDead && outs.lowSatDays >= GameConfig.LowDaysToFail;

        // If both break on the same day, the outsiders' revolt wins.
        if (oFail)
            return Make("rebellion", "The Door Opens From Inside", "Bad",
                "In the dark hours the newcomers moved together. Nobody woke who might have stopped them. They took everything and were gone before the snow settled.");

        if (fFail)
            return Make("family_leaves", "The Family Walks Out", "Bad",
                "Your family stopped believing in you. Before dawn they took the food they could carry and left. You and the outsiders are left with empty shelves and the storm.");

        return null;
    }

    EndingResult FinalJudgment()
    {
        var fam = GameState.Family;
        var outs = GameState.Outsiders;
        bool fh = fam.headcount > 0 && fam.satisfaction >= GameConfig.HighSat;
        bool oh = outs.headcount > 0 && outs.satisfaction >= GameConfig.HighSat;

        string favor = GameState.FavorDays > 0
            ? "\n\nFor " + GameState.FavorDays + " nights, your family ate less than the strangers did."
            : "";

        if (!fh && !oh)
            return Make("fable", "The Wild Goats", "Bad",
                "The snow stops. By midday the outsiders are at the door with their packs. Your family watches from the corner, and nobody tries to stop either group.\n\n\"You treated them like that,\" one of the outsiders says. \"One day new people will come, and you'll do the same to us.\"" + favor);

        if (fh && !oh)
            return Make("outsiders_leave", "Thaw", "Mixed",
                "Your family still trusts you. But when the snow stops, the outsiders shoulder their packs and walk away without turning around." + favor);

        if (!fh && oh)
            return Make("home_gone_cold", "Full House, Cold Hearth", "Mixed",
                "The outsiders stay, grateful for the shelter. But your family sets their bowls down without looking at you. The house is full, and it no longer feels like home.");

        return Make("good", "Spring", "Good",
            "The snow stops and nobody leaves. Everyone who is still here steps outside together and squints at the grey sky. You made it through the winter.");
    }

    EndingResult Make(string id, string title, string tier, string body)
    {
        string deaths;
        if (GameState.Deaths.Count == 0) deaths = "\n\nNobody died.";
        else deaths = "\n\nWe lost:\n" + string.Join("\n", GameState.Deaths.ToArray());
        return new EndingResult { id = id, title = title, tier = tier, body = body + deaths };
    }
}
