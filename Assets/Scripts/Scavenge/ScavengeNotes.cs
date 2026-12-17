namespace CW2.Scavenge
{
    /// <summary>
    /// One handwritten note per location, left in a spot that would otherwise often be empty.
    /// Assigned at runtime by location and spot name, so the scenes themselves don't change.
    /// Reading a note sets a flag; the School and Apartment notes bring someone to the shelter door that night.
    /// </summary>
    public static class ScavengeNotes
    {
        class Note
        {
            public string location, spot, flag, text;
            public string[] items;   // what is left with the note (only Mr Mao's box)
        }

        static readonly Note[] notes =
        {
            new Note
            {
                location = "Apartment Block", spot = "Bookshelf", flag = "read_note_apartment",
                text = "Mrs Hale, flat 4,\n\n"
                     + "We gave the new family from Block C our spare key and half of everything we had left: six tins of food, "
                     + "the bread and two big bottles of water. They promised to share whatever they found outside with us.\n\n"
                     + "They left this morning and took all of it. Don't open your door to them.\n\n"
                     + "Ron, flat 2"
            },
            new Note
            {
                location = "Corner Store", spot = "Shop Counter", flag = "read_note_store",
                text = "To whoever comes in next,\n\n"
                     + "My name is Mr Mao. I have run this shop for twenty-two years. This morning my family and I left for my "
                     + "sister's house in the south, and we could only carry what fit on our backs.\n\n"
                     + "I put two tins of beans, a bottle of water and a packet of biscuits in the box under this counter. "
                     + "They are for you. Take them home to whoever is waiting for you.\n\n"
                     + "If you can spare anything, leave it here for the next person.\n\n"
                     + "Mr Mao",
                items = new[] { "canned_food", "canned_food", "water_bottle", "biscuits" }
            },
            new Note
            {
                location = "Clinic", spot = "Filing Cabinet", flag = "read_note_clinic",
                text = "Day 3.\n\n"
                     + "We have antibiotics for six patients. The doctor says our registered patients get them first, and the "
                     + "people who came in off the motorway get whatever is left.\n\n"
                     + "I gave two boxes to the motorway family anyway. Their daughter is four.\n\n"
                     + "If you are one of ours and you came here for medicine, I'm sorry.\n\n"
                     + "Amira, the nurse"
            },
            new Note
            {
                location = "School", spot = "Bookshelves", flag = "read_note_school",
                text = "My name is Ada Price. I teach here.\n\n"
                     + "I have been living in the library since the snow started, and I have a few days of food left.\n\n"
                     + "If you have a fire and room for one more, I will come to you. I can cook, I can stitch a wound, "
                     + "and I will not take more than my share.\n\n"
                     + "I'll watch for chimney smoke from the houses at the edge of town.\n\n"
                     + "Ada"
            },
            new Note
            {
                location = "Hospital", spot = "Ward Locker", flag = "read_note_hospital",
                text = "We are the last two nurses on Ward 3.\n\n"
                     + "When the motorway refugees came in, the doctor sent our own patients home to make room, because the "
                     + "newcomers were sicker. We gave them our beds, our medicine and our food.\n\n"
                     + "On the first clear day, the refugees left. They took the generator fuel with them.\n\n"
                     + "Our own patients never came back. We don't blame them.\n\n"
                     + "Ward 3"
            },
        };

        public static void Apply(string location, LootContainer[] containers, ItemDatabase db)
        {
            foreach (var n in notes)
            {
                if (n.location != location) continue;
                foreach (var c in containers)
                    if (c.displayName == n.spot)
                    {
                        // already read on an earlier trip: the note (and anything left with it) is gone
                        if (GameState.HasFlag(n.flag)) c.MakeEmpty(db);
                        else c.SetNote(n.text, n.flag, n.items, db);
                        break;
                    }
            }
        }
    }
}
