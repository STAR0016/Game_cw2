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
    public static BunkerManager Instance { get; private set; }
    public static bool MenuOnLoad;      // Esc menu on the map: "Main menu" was chosen
    public static bool RestartOnLoad;   // Esc menu on the map: "Restart" was chosen

    // The last scavenging result that was already turned into supplies (scene reloads must not add it twice).
    static RaidResult appliedRaid;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        titleShown = false;
        appliedRaid = null;
        MenuOnLoad = RestartOnLoad = false;
    }

    BunkerUI ui;
    readonly List<string> report = new List<string>();
    bool gameOver;

    public bool ScavengedToday { get { return GameState.ScavengedToday; } }
    public bool GameOver { get { return gameOver; } }

    void Start()
    {
        Instance = this;
        ui = GetComponent<BunkerUI>();
        ui.Init(this);
        PauseMenu.SetFont(openingFont);

        // came back from the map through the Esc menu
        if (MenuOnLoad) { MenuOnLoad = false; titleShown = true; ReturnToMenu(); return; }
        if (RestartOnLoad) { RestartOnLoad = false; titleShown = true; RestartFromOpening(); return; }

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
                TitleScreen.Show(openingFont, openingWind, PlayOpening, SaveGame.HasSave ? (System.Action)ContinueGame : null);
                return;
            }
            NewGame();
        }
        else
        {
            if (!ApplyRaidResult()) ui.SetReport("Day " + GameState.Day + ". You stayed in today.");
            ui.Refresh();
            SaveGame.Save();   // back from the map or a site: a calm moment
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

    // Back to the main menu (after an ending, or from the Esc menu), with a fresh game set up behind it.
    // If a run is saved, the menu offers Continue.
    public void ReturnToMenu()
    {
        StartGame(false);
        MusicPlayer.Play(null, 0f, 0.5f);
        TitleScreen.Show(openingFont, openingWind, PlayOpening, SaveGame.HasSave ? (System.Action)ContinueGame : null);
    }

    // Continue from the main menu: the saved run comes back exactly where it was left.
    public void ContinueGame()
    {
        if (!SaveGame.Load()) { PlayOpening(); return; }
        ScavengeGame.LastResult = null;
        appliedRaid = null;
        report.Clear();
        gameOver = false;
        ui.SetReport("Day " + GameState.Day + ". You pick up where you left off.");
        ui.Refresh();
        MusicPlayer.Play(music, musicVolume, 2.5f);
        ui.ShowDayBanner(GameState.Day);
    }

    // Esc may open the pause menu only at calm moments in the shelter.
    public bool CanPause { get { return !gameOver && GameState.Started && ui != null && ui.PauseAllowed; } }

    // A fresh game from the very start (opening included).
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

    // Test shortcuts (F1 panel open): F4 Thaw, F5 Full House Cold Hearth, F6 The Wild Goats, F7 the collapses in turn.
    int debugCollapse;

    public void DebugEnding(int which)
    {
        if (gameOver) return;
        var fam = GameState.Family; var outs = GameState.Outsiders;
        fam.headcount = Mathf.Max(1, fam.headcount); outs.headcount = Mathf.Max(1, outs.headcount);
        fam.lowSatDays = outs.lowSatDays = 0;
        float hi = 95f, lo = 20f;
        switch (which)
        {
            case 4: fam.satisfaction = hi; outs.satisfaction = lo; Finish(FinalJudgment()); return;
            case 5: fam.satisfaction = lo; outs.satisfaction = hi; Finish(FinalJudgment()); return;
            case 6: fam.satisfaction = lo; outs.satisfaction = lo; Finish(FinalJudgment()); return;
        }
        // F7: Nobody Left, The Door Opens From Inside, The Family Walks Out, in turn
        int k = debugCollapse++ % 3;
        if (k == 0) { fam.headcount = 0; outs.headcount = 0; GameState.Away = null; }
        else if (k == 1) { outs.lowSatDays = GameConfig.LowDaysToFail; }
        else { fam.lowSatDays = GameConfig.LowDaysToFail; }
        var e = CheckBlizzardFail();
        if (e != null) Finish(e);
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
        SaveGame.Save();   // a new morning: the night is fully over
        ui.ShowDayBanner(GameState.Day);
    }

    void Finish(EndingResult e)
    {
        gameOver = true;
        SaveGame.Delete();   // the run is over: the main menu goes back to Play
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
                "In the dark hours the newcomers moved together. Nobody woke who might have stopped them. They took everything and were gone before the snow settled.\n\n"
              + "Your family wakes to empty shelves and a storm with days left to run.");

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
                "The snow stops. By midday the outsiders are at the door with their packs. Your family watches from the corner, and nobody tries to stop them.\n\n"
              + "\"We saw how you treated your own,\" one of the outsiders says on the way out. \"One day new people will come, and you'll do the same to us.\"\n\n"
              + "Your family leaves the next morning for your wife's sister, without you. You are alone in a house built for fifteen." + favor);

        if (fh && !oh)
            return Make("outsiders_leave", "Thaw", "Mixed",
                "Your family is still beside you, and they still believe in you.\n\n"
              + "The outsiders pack in silence. At the door the oldest of them looks back once. \"You kept your own alive,\" she says. "
              + "\"Just don't ask us to call it fair.\" They walk out into the melt and don't turn around." + favor);

        if (!fh && oh)
            return Make("home_gone_cold", "Full House, Cold Hearth", "Mixed",
                "The outsiders stay. They are grateful, and they say so often.\n\n"
              + "Your family sets their bowls down without looking at you. Your wife sleeps beside your son now, not beside you. "
              + "You fed strangers while your own went hungry, and nobody in this house will ever say it out loud.\n\n"
              + "The house is full. It no longer feels like home.");

        return Make("good", "Spring", "Good",
            "The snow stops and nobody leaves. Everyone who is still here steps outside together and squints at the grey sky. You made it through the winter.");
    }

    // "Afterwards": what became of the people your choices touched, at most three lines, most important first.
    string Afterwards()
    {
        var lines = new List<string>();
        var outs = GameState.Outsiders;

        if (GameState.HasFlag("took_in_wave2"))
            lines.Add("The four you let in on the fifth night stayed until the roads opened. The grandmother taught your son to knit, and the two men rebuilt the roof before they left.");
        else if (GameState.HasFlag("took_in_some"))
            lines.Add("The grandmother and the boy you let in on the fifth night lived to see the thaw. The two men you left outside were never seen again.");
        else if (GameState.HasFlag("turned_away_wave2"))
            lines.Add("In spring, the four you turned away on the fifth night were found under the snow by the road. They hadn't made it a mile from your door.");

        if (GameState.HasFlag("treated_outsider_child"))
            lines.Add("The boy you gave the medicine to was the first one out into the snow when it stopped. His mother never forgot whose pills those were.");
        else if (GameState.HasFlag("mother_found"))
            lines.Add("The mother you went out into the snow for stayed. She never mentioned the medicine again, and neither did you.");
        else if (GameState.HasFlag("mother_lost"))
            lines.Add("The mother who walked out after you refused her child medicine was never found. The child asked about her every night.");

        if (GameState.HasFlag("ada_in"))
            lines.Add("Ada, the teacher from the school, stayed on after the thaw. By summer she was teaching the children at your kitchen table.");
        else if (GameState.HasFlag("ada_refused"))
            lines.Add("Nobody went back to the school library. Ada's note is probably still on the shelf.");

        if (GameState.HasFlag("block_c_in"))
            lines.Add(outs.satisfaction >= GameConfig.TrustingFrom
                ? "The Block C family surprised everyone: they stayed to help dig the road out, and left with only what they had brought."
                : "The Block C family left the morning the roads opened, with a week of your food. Ron had warned you.");
        else if (GameState.HasFlag("block_c_refused"))
            lines.Add("The Block C family went knocking further down the road. You never found out who opened the door to them.");

        if (GameState.HasFlag("tomas_back"))
            lines.Add("Tomas came back from the school with a full pack, and he never let anyone forget that you had trusted him.");
        else if (GameState.HasFlag("tomas_gone"))
            lines.Add("Tomas never came back. In spring a trader said he had seen a broad man heading south with a full pack.");

        if (GameState.HasFlag("punished_thief"))
            lines.Add("The man you shamed in front of everyone left the day the roads opened. He didn't say goodbye.");
        else if (GameState.HasFlag("forgave_thief"))
            lines.Add("The man you caught stealing that night was the one who carried your father to the road when the snow stopped.");
        else if (GameState.HasFlag("docked_thief"))
            lines.Add("The man you docked a ration never stole again. He never thanked you either.");

        if (GameState.HasFlag("gave_leaver_food"))
            lines.Add("The old man you sent off with food reached the coast. His letter came in May.");
        else if (GameState.HasFlag("leaver_nothing"))
            lines.Add("Nobody heard from the old man who walked out with nothing.");

        if (lines.Count == 0) return "";
        if (lines.Count > 3) lines.RemoveRange(3, lines.Count - 3);
        return "\n\n" + string.Join("\n", lines.ToArray());
    }

    // What the winter cost, told in a sentence rather than a list: gentle in the good ending, heavy in the bad ones.
    static string Losses(string id)
    {
        int fam = 0, outs = 0;
        foreach (var d in GameState.Deaths)
        {
            if (d.Contains("of the family")) fam++;
            else outs++;
        }
        int total = fam + outs;
        string who = Who(fam, outs);
        string Who1 = who.Length > 0 ? char.ToUpper(who[0]) + who.Substring(1) : who;
        string lie = total == 1 ? "lies" : "lie";

        switch (id)
        {
            case "good":
                return total == 0 ? "\n\nNobody died."
                    : "\n\nNot everyone made it. You buried " + who + " behind the house before the ground thawed, and every winter you will remember them.";
            case "outsiders_leave":
                return total == 0 ? "\n\nNobody died under your roof. Nobody knows how far the outsiders got."
                    : "\n\nIt cost you. " + Who1 + " didn't live to see the thaw, and nobody knows how far the outsiders got.";
            case "home_gone_cold":
                return total == 0 ? "\n\nNobody died. It doesn't feel like anyone was saved, either."
                    : "\n\nIt cost you. " + Who1 + " didn't live to see the thaw, and the ones who did no longer feel like a family.";
            case "fable":
                return total == 0 ? "\n\nNobody died in the house. There is nobody left in it to die."
                    : "\n\n" + Who1 + " died before the snow stopped. Everyone who lived has gone their own way.";
            case "rebellion":
                return total == 0 ? "\n\nWith nothing left on the shelves, your family won't outlast the storm."
                    : "\n\n" + Who1 + " already " + lie + " under the snow. With nothing left on the shelves, the rest of your family won't outlast the storm.";
            case "family_leaves":
                return total == 0 ? "\n\nYou are left with the outsiders, empty shelves and a storm that isn't finished with you."
                    : "\n\n" + Who1 + " already " + lie + " under the snow. You are left with the outsiders, empty shelves and a storm that isn't finished with you.";
        }
        return "";   // "Nobody Left" already says it all
    }

    // "one of the family and two of the outsiders"
    static string Who(int fam, int outs)
    {
        string f = fam == 0 ? "" : CountWord(fam) + " of the family";
        string o = outs == 0 ? "" : CountWord(outs) + " of the outsiders";
        return f.Length > 0 && o.Length > 0 ? f + " and " + o : f + o;
    }

    static string CountWord(int n)
    {
        string[] w = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };
        return n < w.Length ? w[n] : n.ToString();
    }

    EndingResult Make(string id, string title, string tier, string body)
    {
        string deaths = Losses(id);
        return new EndingResult { id = id, title = title, tier = tier, body = body + Afterwards() + deaths };
    }
}
