using System;
using System.Collections.Generic;
using UnityEngine;

// Storylet-style night events. Writers add cards; the program draws and resolves them.
public class EventOption
{
    public string label;
    public string result;   // text shown after choosing
    public Action apply;    // changes to the game world
}

public class EventCard
{
    public string id;
    public int priority;            // higher = more specific, drawn first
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { seen.Clear(); feverGroup = null; }

    public static void Reset() { seen.Clear(); }

    static void Sat(GroupData g, float d) { g.satisfaction = Mathf.Clamp(g.satisfaction + d, 0f, 100f); }
    static void Lose(GroupData g, int n)
    {
        g.headcount = Mathf.Max(0, g.headcount - n);
        g.ClampIll();
    }

    // Draw one eligible card, preferring the most specific (highest priority).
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
        var chosen = eligible[UnityEngine.Random.Range(0, eligible.Count)];
        if (chosen.once) seen.Add(chosen.id);
        return chosen;
    }

    static EventOption Opt(string label, string result, Action apply)
    {
        return new EventOption { label = label, result = result, apply = apply };
    }

    // The group the severe-fever event is about (chosen when the card is drawn).
    static GroupData feverGroup;

    static void AddSevereFever(bool haveKit)
    {
        var card = new EventCard { id = "severe_fever", priority = 2 };
        card.condition = () =>
        {
            if ((GameState.MedicalKits > 0) != haveKit) return false;
            var f = GameState.Family; var o = GameState.Outsiders;
            feverGroup = f.severe > 0 && f.headcount > 0 ? f : o.severe > 0 && o.headcount > 0 ? o : null;
            if (feverGroup == null) return false;
            card.portraitGroup = feverGroup == f ? 0 : 1;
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

    static void Build()
    {
        cards = new List<EventCard>();
        var fam = new Func<GroupData>(() => GameState.Family);
        var outs = new Func<GroupData>(() => GameState.Outsiders);

        // --- Second wave of outsiders (the fable's core moment) ---
        var wave2 = new EventCard
        {
            id = "wave2", priority = 3, portraitGroup = 1,
            condition = () => GameState.Day >= 5 && GameState.OutsiderWave == 1 && GameState.Family.headcount > 0,
            text = "Knocking at the door again. Four more people, half frozen, ask to come in. The people already inside go quiet and wait to see what you do."
        };
        wave2.options.Add(Opt("Let them in",
            "Four more cold, hungry people join the shelter. Your family counts the bunks and says nothing. The first outsiders watch how you greet them.",
            () => { var o = outs(); o.headcount += 4; o.fullness = Mathf.Max(0f, o.fullness - 8f); GameState.OutsiderWave = 2; GameState.SetFlag("took_in_wave2"); Sat(fam(), -5f); }));
        wave2.options.Add(Opt("Turn them away",
            "The door stays shut. The knocking fades. Behind you, the outsiders already inside have seen exactly how this door works.",
            () => { GameState.OutsiderWave = 2; GameState.SetFlag("turned_away_wave2"); Sat(outs(), -12f); }));
        cards.Add(wave2);

        // --- Theft ---
        var theft = new EventCard
        {
            id = "theft", priority = 2, portraitGroup = 1,
            condition = () => GameState.Day >= 3 && GameState.Outsiders.headcount > 0 && GameState.Outsiders.satisfaction < 45f && GameState.Food < 35,
            text = "Someone was caught with a tin of food under their coat. It's one of the newcomers. Everyone is looking at you."
        };
        theft.options.Add(Opt("Punish them",
            "You make an example of them. The room is silent. The family nods. The outsiders don't.",
            () => { Sat(outs(), -15f); GameState.SetFlag("punished_thief"); }));
        theft.options.Add(Opt("Let it go",
            "You say nothing and take the tin back. The family stares at you, then at the floor.",
            () => { Sat(fam(), -10f); }));
        cards.Add(theft);

        // --- Sick outsider child, one dose of medicine ---
        var child = new EventCard
        {
            id = "sick_child", priority = 2, portraitGroup = 1,
            condition = () => GameState.Outsiders.sick > 0 && GameState.Medicine >= 1,
            text = "An outsider child has a fever and a bad cough. There is medicine, but not much of it."
        };
        child.options.Add(Opt("Give the medicine to the child",
            "The child's mother takes your hand without a word. Somewhere behind you, a family member exhales through their teeth.",
            () => { GameState.Medicine--; GameState.Outsiders.sick = Mathf.Max(0, GameState.Outsiders.sick - 1); GameState.Outsiders.ClampIll(); Sat(outs(), 8f); Sat(fam(), -6f); GameState.SetFlag("treated_outsider_child"); }));
        child.options.Add(Opt("Keep it for the family",
            "You put the medicine back in the cabinet. The mother doesn't argue. She just sits by her child and doesn't look up.",
            () => { Sat(outs(), -10f); GameState.SetFlag("refused_child_medicine"); }));
        cards.Add(child);

        // --- Delayed consequence of refusing the medicine ---
        var aftermath = new EventCard
        {
            id = "child_aftermath", priority = 3, portraitGroup = 1,
            condition = () => GameState.HasFlag("refused_child_medicine") && GameState.FlagAge("refused_child_medicine") >= 2 && GameState.Outsiders.headcount > 1,
            text = "The child's mother isn't at dinner. Her bunk is stripped, her pack is gone. Nobody will say when she left."
        };
        aftermath.options.Add(Opt("Say nothing",
            "Nobody asks you to explain. The silence is its own question.",
            () => { Lose(outs(), 1); Sat(outs(), -8f); }));
        cards.Add(aftermath);

        // --- Severe illness: the story entry for big medicine (first aid kit / IV drip) ---
        // Two versions share one id, so only one of them is ever shown: with a kit in stock, or without.
        AddSevereFever(true);
        AddSevereFever(false);

        // --- Fallback quiet nights (always eligible, lowest priority) ---
        var quiet1 = new EventCard
        {
            id = "quiet1", priority = 0, once = false, condition = () => true,
            text = "A quiet night. The wind pushes at the walls and the lamp flickers. People sleep in shifts."
        };
        quiet1.options.Add(Opt("Keep watch", "You sit up until dawn and listen to the storm.", () => { }));
        cards.Add(quiet1);

        var quiet2 = new EventCard
        {
            id = "quiet2", priority = 0, once = false, condition = () => true,
            text = "Somebody starts humming in the dark. Nobody tells them to stop."
        };
        quiet2.options.Add(Opt("Let them", "The humming goes on for a while, then fades.", () => { }));
        cards.Add(quiet2);
    }
}
