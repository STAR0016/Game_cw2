using System;
using System.Collections.Generic;
using UnityEngine;

// Storylet-style night events. Writers add cards; the program draws and resolves them.
// Every card offers a real choice (at least two options, each with a cost).
public class EventOption
{
    public string label;
    public string result;   // text shown after choosing (an option may rewrite it in apply)
    public Action apply;    // changes to the game world
}

public class EventCard
{
    public string id;
    public int priority;            // higher = drawn first when eligible (story beats > reactions > stage events > small nights)
    public bool once = true;
    public int portraitGroup = -1;  // whose portrait the event shows: 0 family, 1 outsiders, -1 none
    public Func<bool> condition;
    public string text;
    public List<EventOption> options = new List<EventOption>();
}

public static class EventLibrary
{
    static List<EventCard> cards;
    static readonly HashSet<string> seen = new HashSet<string>();
    static string lastId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { seen.Clear(); feverGroup = null; lastId = null; }

    public static void Reset() { seen.Clear(); lastId = null; }

    public static void Export(List<string> seenOut, out string last, out int fever)
    {
        seenOut.AddRange(seen);
        last = lastId;
        fever = feverGroup == null ? -1 : feverGroup == GameState.Family ? 0 : 1;
    }

    public static void Import(List<string> seenIn, string last, int fever)
    {
        seen.Clear();
        if (seenIn != null) foreach (var id in seenIn) seen.Add(id);
        lastId = string.IsNullOrEmpty(last) ? null : last;
        feverGroup = fever == 0 ? GameState.Family : fever == 1 ? GameState.Outsiders : null;
    }

    static GroupData F { get { return GameState.Family; } }
    static GroupData O { get { return GameState.Outsiders; } }
    static int Day { get { return GameState.Day; } }
    static int Temp { get { return DayDisplay.TemperatureOn(GameState.Day); } }
    static bool Both { get { return F.headcount > 0 && O.headcount > 0; } }

    static void Sat(GroupData g, float d) { g.satisfaction = Mathf.Clamp(g.satisfaction + d, 0f, 100f); }
    static void Lose(GroupData g, int n)
    {
        g.headcount = Mathf.Max(0, g.headcount - n);
        g.ClampIll();
    }

    // The protagonist can't go out scavenging tomorrow (the reason is shown in the morning).
    static void LockTomorrow(string reason)
    {
        GameState.LockedDay = GameState.Day + 1;
        GameState.LockReason = reason;
    }

    // Draw one eligible card: the highest priority wins, ties are random, and the small
    // repeatable nights never come up twice in a row.
    public static EventCard Draw()
    {
        if (cards == null) Build();

        var eligible = new List<EventCard>();
        int best = int.MinValue;
        foreach (var c in cards)
        {
            if (c.once && seen.Contains(c.id)) continue;
            if (!c.condition()) continue;
            eligible.Add(c);
            if (c.priority > best) best = c.priority;
        }
        eligible = eligible.FindAll(c => c.priority == best);
        if (eligible.Count > 1) eligible.RemoveAll(c => c.id == lastId);
        var chosen = eligible[UnityEngine.Random.Range(0, eligible.Count)];
        if (chosen.once) seen.Add(chosen.id);
        lastId = chosen.id;
        return chosen;
    }

    static EventOption Opt(string label, string result, Action apply)
    {
        return new EventOption { label = label, result = result, apply = apply };
    }

    // ------------------------------------------------------------------ severe fever (big medicine)

    static GroupData feverGroup;

    static void AddSevereFever(bool haveKit)
    {
        var card = new EventCard { id = "severe_fever", priority = 2 };
        card.condition = () =>
        {
            if ((GameState.MedicalKits > 0) != haveKit) return false;
            feverGroup = F.severe > 0 && F.headcount > 0 ? F : O.severe > 0 && O.headcount > 0 ? O : null;
            if (feverGroup == null) return false;
            card.portraitGroup = feverGroup == F ? 0 : 1;
            card.text = "One of the " + feverGroup.name.ToLower() + " is burning up. Two days of fever, and the pills did nothing. "
                      + (haveKit ? "In the corner sits the medical kit you carried back through the snow."
                                 : "Only a first aid kit or an IV drip could help, and you have neither. The clinic or the hospital might.");
            return true;
        };

        if (haveKit)
        {
            card.options.Add(Opt("Open the medical kit",
                "You get the strong medicine and the fluids into them, then sit with them through the night. By morning the fever has broken.",
                () => { GameState.MedicalKits--; feverGroup.severe--; feverGroup.ClampIll(); Sat(feverGroup, 8f); }));
        }

        var pills = Opt("Try ordinary medicine", "", null);
        pills.apply = () =>
        {
            if (GameState.Medicine <= 0)
            {
                pills.result = "You search every shelf. There is nothing left to try.";
                return;
            }
            GameState.Medicine--;
            if (UnityEngine.Random.value < GameConfig.PillsOnSevereChance)
            {
                feverGroup.severe--; feverGroup.ClampIll(); Sat(feverGroup, 4f);
                pills.result = "You crush the last pills into warm water. Against all odds, the fever breaks before dawn.";
            }
            else pills.result = "You crush the pills into warm water. It isn't enough. The fever burns on.";
        };
        card.options.Add(pills);

        card.options.Add(Opt(haveKit ? "Save the kit for later" : "Let them fight it",
            haveKit ? "You leave the kit where it is. Their people watch you put it back, and nobody says a word."
                    : "You wrap them in every blanket you have and wait. There is nothing else to do.",
            () => { if (haveKit) Sat(feverGroup, -8f); }));
        cards.Add(card);
    }

    // ------------------------------------------------------------------ the cards

    static void Build()
    {
        cards = new List<EventCard>();

        // ================= story beats (priority 3-4) =================

        // The night before the storm breaks: what happens to the outsiders afterwards? Counts towards the ending.
        var last = new EventCard
        {
            id = "last_night", priority = 4, portraitGroup = 1,
            condition = () => Day == GameConfig.TotalDays - 1 && Both,
            text = "The radio crackles for the first time in days: the storm should break by tomorrow night. Across the room the outsiders go quiet. "
                 + "Then one of them asks what everyone has been thinking. \"And after?\""
        };
        last.options.Add(Opt("\"Stay. We rebuild together.\"",
            "The outsiders look at each other as if they're not sure they heard right. Your family hears it too. Your father goes very still.",
            () => { Sat(O, 12f); Sat(F, -6f); }));
        last.options.Add(Opt("\"When the roads open, you go your own way.\"",
            "Nobody argues. The outsiders start sorting their things that same night. Your wife squeezes your hand under the table.",
            () => { Sat(F, 8f); Sat(O, -12f); }));
        last.options.Add(Opt("\"Let's get through tomorrow first.\"",
            "It isn't an answer, and everyone knows it. The fire pops. Nobody asks again.",
            () => { Sat(F, -3f); Sat(O, -3f); }));
        cards.Add(last);

        // Second wave of outsiders (the fable's core moment).
        var wave2 = new EventCard
        {
            id = "wave2", priority = 3, portraitGroup = 1,
            condition = () => Day >= 5 && GameState.OutsiderWave == 1 && F.headcount > 0,
            text = "Knocking at the door again. Four more people, half frozen, ask to come in. The people already inside go quiet and wait to see what you do."
        };
        wave2.options.Add(Opt("Let them all in",
            "Four more cold, hungry people join the shelter. Your family counts the bunks and says nothing. The first outsiders watch how you greet them.",
            () => { O.headcount += 4; O.fullness = Mathf.Max(0f, O.fullness - 8f); GameState.OutsiderWave = 2; GameState.SetFlag("took_in_wave2"); Sat(F, -5f); Sat(O, 3f); }));
        wave2.options.Add(Opt("Only the children and the old",
            "You let in a grandmother and a little boy. The two men with them stand in the snow a moment longer, then turn away without a word.",
            () => { O.headcount += 2; GameState.OutsiderWave = 2; GameState.SetFlag("took_in_some"); Sat(F, -2f); Sat(O, -4f); }));
        wave2.options.Add(Opt("Turn them away",
            "The door stays shut. The knocking fades. Behind you, the outsiders already inside have seen exactly how this door works.",
            () => { GameState.OutsiderWave = 2; GameState.SetFlag("turned_away_wave2"); Sat(O, -12f); Sat(F, 3f); }));
        cards.Add(wave2);

        // Delayed consequence of refusing the child's medicine.
        var aftermath = new EventCard
        {
            id = "child_aftermath", priority = 3, portraitGroup = 1,
            condition = () => GameState.HasFlag("refused_child_medicine") && GameState.FlagAge("refused_child_medicine") >= 2 && O.headcount > 1,
            text = "The child's mother isn't at dinner. Her bunk is stripped, her pack is gone. Somebody says she walked out into the snow an hour ago."
        };
        var search = Opt("Go out and look for her", "", null);
        search.apply = () =>
        {
            LockTomorrow("You were out half the night searching the snow, and you can barely stand.");
            if (UnityEngine.Random.value < 0.5f)
            {
                Sat(O, 10f);
                GameState.SetFlag("mother_found");
                search.result = "You find her two streets away, sitting in a doorway. She lets you walk her back. The outsiders get up when you come in.";
            }
            else
            {
                Lose(O, 1); Sat(O, 2f);
                GameState.SetFlag("mother_lost");
                search.result = "You search until your lantern dies. The snow has covered her tracks. The outsiders saw you go out for her, at least.";
            }
        };
        aftermath.options.Add(search);
        aftermath.options.Add(Opt("Let her go",
            "Nobody asks you to explain. The silence is its own question.",
            () => { Lose(O, 1); Sat(O, -8f); GameState.SetFlag("mother_lost"); }));
        cards.Add(aftermath);

        // ---- people from the notes found while scavenging (they knock the night you read the note) ----

        var ada = new EventCard
        {
            id = "ada", priority = 3, portraitGroup = 1,
            condition = () => GameState.HasFlag("read_note_school") && O.headcount + F.headcount > 0,
            text = "A woman with a teacher's satchel knocks at the door. \"I'm Ada Price, from the school. I left a note in the library. "
                 + "I saw your smoke.\" She holds up a bag: three days of food, all she has left. \"I can cook and I can stitch a wound. "
                 + "I won't take more than my share.\""
        };
        ada.options.Add(Opt("Let her in",
            "She stamps the snow off her boots and puts her food on the shelf with yours without being asked. The outsiders make room for her.",
            () => { O.headcount += 1; GameState.Food += 3; Sat(O, 4f); Sat(F, -2f); GameState.SetFlag("ada_in"); }));
        ada.options.Add(Opt("Tell her there's no room",
            "She nods as if she expected it, and walks back towards the school. The outsiders saw you send her away.",
            () => { Sat(O, -5f); Sat(F, 1f); GameState.SetFlag("ada_refused"); }));
        cards.Add(ada);

        var blockC = new EventCard
        {
            id = "block_c", priority = 3, portraitGroup = 1,
            condition = () => GameState.HasFlag("read_note_apartment") && O.headcount + F.headcount > 0,
            text = "A man, a woman and a teenage girl are at the door. They're the family from Block C, the ones Ron's note warned about: "
                 + "they took his food and water and never came back. \"The flats are empty now,\" the man says. \"Please. We'll pull our weight.\""
        };
        blockC.options.Add(Opt("Let them in",
            "Three more people come in out of the cold. Your family has read the same note you did; they watch where the food is kept.",
            () => { O.headcount += 3; Sat(F, -5f); Sat(O, 2f); GameState.SetFlag("block_c_in"); }));
        blockC.options.Add(Opt("Turn them away",
            "\"We know what you did to Ron,\" you tell them. The man starts to argue, then doesn't. They walk on down the road.",
            () => { Sat(F, 3f); Sat(O, -3f); GameState.SetFlag("block_c_refused"); }));
        cards.Add(blockC);

        // ================= reactions to the state of things (priority 2) =================

        AddSevereFever(true);
        AddSevereFever(false);

        var child = new EventCard
        {
            id = "sick_child", priority = 2, portraitGroup = 1,
            condition = () => O.sick > 0 && GameState.Medicine >= 1,
            text = "An outsider child has a fever and a bad cough. There is medicine, but not much of it."
        };
        child.options.Add(Opt("Give the medicine to the child",
            "The child's mother takes your hand without a word. Somewhere behind you, a family member exhales through their teeth.",
            () => { GameState.Medicine--; O.sick = Mathf.Max(0, O.sick - 1); O.ClampIll(); Sat(O, 8f); Sat(F, -6f); GameState.SetFlag("treated_outsider_child"); }));
        child.options.Add(Opt("Keep it for the family",
            "You put the medicine back in the cabinet. The mother doesn't argue. She just sits by her child and doesn't look up.",
            () => { Sat(O, -10f); GameState.SetFlag("refused_child_medicine"); }));
        cards.Add(child);

        var theft = new EventCard
        {
            id = "theft", priority = 2, portraitGroup = 1,
            condition = () => Day >= 3 && O.headcount > 0 && GameState.Food >= 2
                              && (GameState.HasFlag("talked_him_into_staying") || (O.satisfaction < 45f && GameState.Food < 35)),
            text = "Someone was caught with a tin of food under their coat. It's one of the outsiders. Everyone is looking at you."
        };
        theft.options.Add(Opt("Punish them in front of everyone",
            "You make an example of them. The room is silent. The family nods. The outsiders don't.",
            () => { Sat(O, -15f); Sat(F, 4f); GameState.SetFlag("punished_thief"); }));
        theft.options.Add(Opt("Let it go",
            "You say nothing and take the tin back. The family stares at you, then at the floor.",
            () => { Sat(F, -10f); Sat(O, 2f); GameState.SetFlag("forgave_thief"); }));
        theft.options.Add(Opt("Take it out of their share",
            "Their portion goes back into the stores. It's fair, and everyone knows it's fair. Nobody likes it.",
            () => { GameState.Food += 2; Sat(O, -6f); Sat(F, 2f); GameState.SetFlag("docked_thief"); }));
        cards.Add(theft);

        // You got frostbite out there.
        var frost = new EventCard
        {
            id = "frostbite", priority = 2, portraitGroup = 0,
            condition = () => Day >= 3 && GameState.TodayLocation != null && (GameState.FlagAge("caught_out") == 0 || Temp <= -17),
            text = "Back by the fire, you finally pull off your gloves. Two fingers are white and waxy. Your wife takes one look and goes for the medicine."
        };
        var treatHand = Opt("Use the medicine", "", null);
        treatHand.apply = () =>
        {
            if (GameState.Medicine <= 0)
            {
                LockTomorrow("Your frostbitten hand needs a day by the fire.");
                treatHand.result = "There's none left. You wrap the hand and keep it close to the fire. Tomorrow you won't be able to grip a ladder.";
                return;
            }
            GameState.Medicine--;
            treatHand.result = "It stings like fire as the feeling comes back. By morning you can close your fist again.";
        };
        frost.options.Add(treatHand);
        frost.options.Add(Opt("Keep it for the others",
            "You wrap the hand and keep it near the fire. Tomorrow you won't be able to grip a ladder.",
            () => { LockTomorrow("Your frostbitten hand needs a day by the fire."); Sat(F, 2f); Sat(O, 2f); }));
        cards.Add(frost);

        // The coldest days: the family begs you not to go out.
        var begs = new EventCard
        {
            id = "family_begs", priority = 2, portraitGroup = 0,
            condition = () => Day >= 6 && Day <= 8 && Temp <= -17 && F.headcount > 0,
            text = "Your wife catches your sleeve. It's colder than anyone has ever known it. \"Not tomorrow,\" she says. \"Please. The children need you here.\""
        };
        begs.options.Add(Opt("Promise to stay in tomorrow",
            "She lets out a breath she seems to have been holding for days. Your son climbs into your lap and falls asleep there.",
            () => { LockTomorrow("You promised your wife you'd stay in."); Sat(F, 8f); }));
        begs.options.Add(Opt("\"We need the supplies.\"",
            "She lets go of your sleeve and doesn't say anything else.",
            () => { Sat(F, -6f); }));
        cards.Add(begs);

        // ================= stage events (priority 1) =================

        // Days 1-3: settling in.
        var fire = new EventCard
        {
            id = "fire_spot", priority = 1, portraitGroup = 1,
            condition = () => Day <= 3 && Both,
            text = "There is one warm spot by the fire, and not enough room for everyone. An outsider woman pulls her two children close and looks at it. So does your mother."
        };
        fire.options.Add(Opt("Give it to the outsider children",
            "The children fall asleep within minutes. Your mother takes the cold corner by the door and doesn't complain. She doesn't have to.",
            () => { Sat(O, 8f); Sat(F, -5f); }));
        fire.options.Add(Opt("Keep it for your parents",
            "Your parents settle by the fire. The outsider woman wraps her coat around both children and turns her back to the room.",
            () => { Sat(F, 6f); Sat(O, -8f); }));
        fire.options.Add(Opt("Draw lots",
            "You tear a page into strips. An outsider boy wins. Nobody is happy, but nobody can say it was unfair.",
            () => { Sat(F, -2f); Sat(O, 2f); }));
        cards.Add(fire);

        var trade = new EventCard
        {
            id = "trade", priority = 1,
            condition = () => Day <= 8 && (GameState.Medicine >= 1 || GameState.Food >= 8),
            text = "A voice at the door, muffled by a scarf. A man from the next street with a sack over his shoulder. He wants to trade, and he won't come in."
        };
        var medForFood = Opt("Trade one medicine for food", "", null);
        medForFood.apply = () =>
        {
            if (GameState.Medicine < 1) { medForFood.result = "You check the cabinet. There's no medicine to trade. He shrugs and walks off."; return; }
            GameState.Medicine -= 1; GameState.Food += 8;
            medForFood.result = "He counts eight tins out onto the step, one by one. The medicine disappears into his coat.";
        };
        var foodForMed = Opt("Trade food for medicine", "", null);
        foodForMed.apply = () =>
        {
            if (GameState.Food < 8) { foodForMed.result = "He wants eight tins. You don't have eight tins to spare. He walks off."; return; }
            GameState.Food -= 8; GameState.Medicine += 1;
            foodForMed.result = "Eight tins for one box of pills. Behind you, someone does the maths out loud.";
        };
        trade.options.Add(medForFood);
        trade.options.Add(foodForMed);
        trade.options.Add(Opt("Keep the door shut", "He waits a while. Then the footsteps crunch away.", () => { }));
        cards.Add(trade);

        var hoard = new EventCard
        {
            id = "hoard", priority = 1, portraitGroup = 0,
            condition = () => Day >= 2 && Day <= 6 && Both,
            text = "Behind the woodpile you find a bundle wrapped in a scarf: four tins and a bag of biscuits. It's your cousin's scarf. She was hiding it for the family."
        };
        hoard.options.Add(Opt("Put it with everyone's food",
            "Your cousin won't look at you all evening. The outsiders saw where the tins came from.",
            () => { GameState.Food += 4; Sat(F, -6f); Sat(O, 5f); }));
        hoard.options.Add(Opt("Pretend you didn't see it",
            "You put the scarf back. The next morning an outsider asks why the family's children don't seem hungry.",
            () => { F.fullness = Mathf.Min(100f, F.fullness + 6f); Sat(O, -6f); }));
        hoard.options.Add(Opt("Have a quiet word with her",
            "Half the tins go to the stores, half stay with the family. She nods. It's a compromise nobody will thank you for.",
            () => { GameState.Food += 2; Sat(F, -2f); Sat(O, 1f); }));
        cards.Add(hoard);

        // Days 3-7.
        var birthday = new EventCard
        {
            id = "birthday", priority = 1, portraitGroup = 0,
            condition = () => Day >= 3 && Day <= 7 && F.headcount > 0,
            text = "Your son turns seven tomorrow. Your wife asks, very quietly, whether there could be something extra. The outsiders' children are watching from across the room."
        };
        var extra = Opt("Something extra for the family", "", null);
        extra.apply = () =>
        {
            if (GameState.Food < 4) { extra.result = "You open the stores and look for a long time. There isn't enough. Your son says it doesn't matter."; Sat(F, -2f); return; }
            GameState.Food -= 4; Sat(F, 8f); Sat(O, -3f);
            extra.result = "Your wife makes biscuits from the last of the sugar. The outsiders' children watch every bite.";
        };
        var feast = Opt("A little feast for all the children", "", null);
        feast.apply = () =>
        {
            if (GameState.Food < 6) { feast.result = "There isn't enough for everyone. You hand out what you can and promise the rest when the storm is over."; Sat(F, 1f); Sat(O, 1f); return; }
            GameState.Food -= 6; Sat(F, 5f); Sat(O, 7f);
            feast.result = "For one evening the children don't belong to anyone's side. Someone even sings.";
        };
        birthday.options.Add(extra);
        birthday.options.Add(feast);
        birthday.options.Add(Opt("Not this year",
            "Your son nods like he expected it. That's somehow worse.",
            () => { Sat(F, -6f); }));
        cards.Add(birthday);

        // Days 4-7: an outsider offers to go out in your place.
        var volunteer = new EventCard
        {
            id = "volunteer", priority = 1, portraitGroup = 1,
            condition = () => Day >= 4 && Day <= GameConfig.TotalDays - 3 && GameState.Away == null && Expedition.MaxSendable(1) > 0 && GameState.Food >= 2,
            text = "One of the outsiders, a broad man called Tomas, offers to go out at first light in your place. \"You're needed here,\" he says. He'd take two days of food."
        };
        volunteer.options.Add(Opt("Let him go",
            "He leaves before dawn with two days of food in his pack. Someone has to keep the fire and watch the door, so tomorrow that's you.",
            () =>
            {
                var site = Expedition.FindSite("School");
                if (site != null) Expedition.Send(1, 1, site);
                GameState.SetFlag("sent_tomas");
                LockTomorrow("Tomas is out, and someone has to keep the fire and watch the door.");
                Sat(O, 6f);
            }));
        volunteer.options.Add(Opt("Thank him, but no",
            "He shrugs. \"Suit yourself.\" Later you hear him telling the others that you don't trust them.",
            () => { Sat(O, -5f); }));
        cards.Add(volunteer);

        // Days 5-8: a fight over blankets.
        var blankets = new EventCard
        {
            id = "blankets", priority = 1,
            condition = () => Day >= 5 && Day <= 8 && Both,
            text = "A blanket went missing from the family's corner in the night. Now two of your cousins and two outsiders are shouting over it, and the cold is the only one winning."
        };
        blankets.options.Add(Opt("Side with the family",
            "The blanket goes back to your cousins. The outsiders sleep in their coats.",
            () => { Sat(F, 5f); Sat(O, -7f); }));
        blankets.options.Add(Opt("Side with the outsiders",
            "You give the blanket to the outsider with the cough. Your cousins call you a stranger in your own house.",
            () => { Sat(O, 5f); Sat(F, -7f); }));
        blankets.options.Add(Opt("Cut it in two",
            "Neither half is enough to keep anyone warm. But the shouting stops.",
            () => { Sat(F, -2f); Sat(O, -2f); }));
        cards.Add(blankets);

        // Days 6-9: someone wants to leave.
        var leaving = new EventCard
        {
            id = "leaving", priority = 1, portraitGroup = 1,
            condition = () => Day >= 6 && O.headcount > 1 && O.satisfaction < 55f,
            text = "An older outsider is lacing his boots. He'd rather take his chances on the road than wait to be the next one who goes without. He asks for food for the walk."
        };
        var give = Opt("Give him three rations", "", null);
        give.apply = () =>
        {
            Lose(O, 1);
            GameState.SetFlag("gave_leaver_food");
            if (GameState.Food >= 3) { GameState.Food -= 3; Sat(O, 5f); give.result = "He shakes your hand at the door. The outsiders watch him go, and then they watch you."; }
            else { Sat(O, 1f); give.result = "You give him what little you can. He takes it without counting and walks out into the white."; }
        };
        leaving.options.Add(give);
        leaving.options.Add(Opt("He leaves with nothing",
            "He doesn't argue. He just goes. The door bangs in the wind for a long time after.",
            () => { Lose(O, 1); Sat(O, -8f); GameState.SetFlag("leaver_nothing"); }));
        leaving.options.Add(Opt("Talk him into staying",
            "He sits back down. He doesn't look convinced.",
            () => { Sat(O, 2f); GameState.SetFlag("talked_him_into_staying"); }));
        cards.Add(leaving);

        // ================= small nights (priority 0, can repeat, never twice in a row) =================

        var noise = new EventCard
        {
            id = "night_noise", priority = 0, once = false,
            condition = () => true,
            text = "Something scrapes along the back wall. Footsteps in the snow, or just the wind?"
        };
        var look = Opt("Go out and look", "", null);
        look.apply = () =>
        {
            float r = UnityEngine.Random.value;
            if (r < 0.4f) { GameState.Food += 2; look.result = "Nobody there. But the wind has uncovered two frozen tins half buried by the fence."; }
            else if (r < 0.6f) { LockTomorrow("You caught a chill out in the dark last night."); look.result = "Nothing but wind. You come back soaked to the knees, shaking, and it doesn't stop until morning."; }
            else look.result = "Only the wind, and a loose shutter. You nail it down and go back to bed.";
        };
        noise.options.Add(look);
        noise.options.Add(Opt("Bar the door and wait", "The scraping stops after a while. Nobody sleeps much.", () => { }));
        cards.Add(noise);

        var lamp = new EventCard
        {
            id = "lamp_oil", priority = 0, once = false,
            condition = () => Both,
            text = "There's oil for one lamp tonight. Both corners of the room want it."
        };
        lamp.options.Add(Opt("The family's corner", "Your parents play cards in the light. The other corner stays dark.", () => { Sat(F, 3f); Sat(O, -3f); }));
        lamp.options.Add(Opt("The outsiders' corner", "The outsiders mend their boots by the lamp. Your mother sits in the dark and says nothing.", () => { Sat(O, 3f); Sat(F, -3f); }));
        lamp.options.Add(Opt("Keep it dark", "Everyone sits in the dark together. Nobody can say it was unfair.", () => { }));
        cards.Add(lamp);

        var story = new EventCard
        {
            id = "story", priority = 0, once = false,
            condition = () => Both,
            text = "An outsider asks if she can tell the children a story by the fire. Your son is already sitting at her feet."
        };
        story.options.Add(Opt("Let her", "It's a story about goats on a mountain. All the children laugh in the same places.", () => { Sat(O, 3f); Sat(F, 1f); }));
        story.options.Add(Opt("\"Not tonight.\"", "The children go to bed in their own corners. The fire burns down.", () => { Sat(O, -2f); }));
        cards.Add(story);

        var cold = new EventCard
        {
            id = "cold_night", priority = 0, once = false,
            condition = () => !Both,
            text = "The fire is low and the wood is wet. Somebody has to sit up and keep it going."
        };
        cold.options.Add(Opt("Sit up yourself",
            "You feed the fire until dawn. Everyone else sleeps. You'll be slow tomorrow, but it held.",
            () => { var g = F.headcount > 0 ? F : O; Sat(g, 3f); }));
        cold.options.Add(Opt("Let it burn down",
            "You wake up to frost on the inside of the walls.",
            () => { var g = F.headcount > 0 ? F : O; g.fullness = Mathf.Max(0f, g.fullness - 5f); }));
        cards.Add(cold);
    }
}
