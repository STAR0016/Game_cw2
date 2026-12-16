using System.Collections.Generic;
using UnityEngine;

// Picks the line shown on a group card.
// Priority (most specific first): flag line > trend line > combo line > composed tier line.
// Never returns the same line twice in a row for a group.
public static class DescriptionPool
{
    class FlagLine { public string flag; public int group; public string text; }

    static readonly FlagLine[] flagLines =
    {
        new FlagLine{ flag="punished_thief",        group=1, text="Nobody mentions the thief. Everybody remembers how it ended." },
        new FlagLine{ flag="refused_child_medicine",group=1, text="An empty seat at the table says what nobody will." },
        new FlagLine{ flag="treated_outsider_child",group=0, text="\"The medicine went to one of them,\" someone mutters. \"Ours were coughing too.\"" },
        new FlagLine{ flag="turned_away_wave2",     group=1, text="They heard the knocking fade. They haven't forgotten whose door it was." },
        new FlagLine{ flag="took_in_wave2",         group=0, text="More mouths, same stores. The family counts every loaf." },
    };

    static readonly string[] trendDown =
    {
        "Something changed since yesterday. Talk stops when you walk in.",
        "The mood has dropped. You can feel it before anyone says a word.",
    };
    static readonly string[] trendUp =
    {
        "People seem a little lighter than yesterday.",
        "Someone nods at you. It's been a while.",
    };

    // key = fullnessTier * 5 + satisfactionTier
    static readonly Dictionary<int, string[]> combos = new Dictionary<int, string[]>
    {
        { 4 * 5 + 0, new[]{ "Fed and furious. A full stomach didn't buy their loyalty.", "They ate well and still won't meet your eyes." } },
        { 0 * 5 + 4, new[]{ "Hungry but still loyal. That won't last.", "They'd follow you anywhere, if they had the strength to stand." } },
    };

    // [group][tier 0..4] -> lines.  group 0 = family, 1 = outsiders
    static readonly string[][][] fullnessLines =
    {
        new[] { // family
            new[]{ "Stomachs are empty. Nobody pretends otherwise anymore.", "The kids stopped asking when dinner is." },
            new[]{ "Meals are thin. Belts have been tightened a notch.", "Everyone eats slowly to make it last." },
            new[]{ "They've eaten enough to get by.", "Dinner was plain, but nobody went to bed hungry." },
            new[]{ "A decent meal tonight. The room softens.", "The smell of something warm hangs in the air." },
            new[]{ "Full bellies and quiet contentment.", "For once there were seconds." },
        },
        new[] { // outsiders
            new[]{ "The newcomers sit with their arms wrapped around their stomachs.", "Someone is chewing a strip of leather, just to chew." },
            new[]{ "They eat fast, as if the food might be taken back.", "Bowls are scraped clean." },
            new[]{ "They ate. They keep their packs close all the same.", "Enough to stop the shaking, not enough to relax." },
            new[]{ "Colour has come back to their faces.", "A few of them are almost talking to each other." },
            new[]{ "For the first time they sit like people, not refugees.", "One of them laughs, then looks around, embarrassed." },
        },
    };

    static readonly string[][][] satisfactionLines =
    {
        new[] { // family
            new[]{ "They no longer look at you when you speak.", "Bags are packed by the door, half-hidden." },
            new[]{ "Their glances toward you are cold.", "Conversation dies when you walk in." },
            new[]{ "They're watching how things unfold.", "They trust you, mostly, for now." },
            new[]{ "They nod when you pass. Small things, but they count.", "Someone saved you a seat." },
            new[]{ "They'd follow you anywhere in this storm.", "\"We'll get through this,\" someone says, and means it." },
        },
        new[] { // outsiders
            new[]{ "They talk in low voices, glancing at the door.", "Someone is counting the steps to the exit." },
            new[]{ "Suspicion hasn't left. They aren't staying out of loyalty.", "They keep to their corner and watch." },
            new[]{ "They're not sure about you yet.", "They stay close, yet distant." },
            new[]{ "They've started helping with chores unasked.", "One of them thanks you, quietly." },
            new[]{ "They talk about what to do after the snow, as if they belong.", "A child falls asleep on a stranger's shoulder." },
        },
    };

    public static int Tier(float v) { return Mathf.Clamp((int)(v / 20f), 0, 4); }

    public static string Get(GroupData g, int groupIndex)
    {
        var pick = new List<string>();

        // 1. flag lines (only for a few days after the flag was set)
        foreach (var fl in flagLines)
            if (fl.group == groupIndex && GameState.HasFlag(fl.flag) && GameState.FlagAge(fl.flag) <= 3)
                pick.Add(fl.text);

        // 2. trend lines
        if (pick.Count == 0)
        {
            float d = g.satisfaction - g.prevSatisfaction;
            if (d <= -10f) pick.AddRange(trendDown);
            else if (d >= 10f) pick.AddRange(trendUp);
        }

        int ft = Tier(g.fullness), st = Tier(g.satisfaction);

        // 3. combo lines
        string[] combo;
        if (pick.Count == 0 && combos.TryGetValue(ft * 5 + st, out combo)) pick.AddRange(combo);

        // 4. composed: fullness line + satisfaction line
        if (pick.Count == 0)
        {
            foreach (var a in fullnessLines[groupIndex][ft])
                foreach (var b in satisfactionLines[groupIndex][st])
                    pick.Add(a + " " + b);
        }

        return Choose(g, pick);
    }

    static string Choose(GroupData g, List<string> options)
    {
        var filtered = options.FindAll(s => s != g.lastLine);
        if (filtered.Count == 0) filtered = options;
        string line = filtered[Random.Range(0, filtered.Count)];
        g.lastLine = line;
        return line;
    }
}
