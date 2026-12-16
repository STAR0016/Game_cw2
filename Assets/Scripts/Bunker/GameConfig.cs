// All tunable numbers live here so balancing never means hunting through code.
// Every value is a starting point from the design draft, not a final decision.
public static class GameConfig
{
    // Length of the blizzard. Teammate suggested 10 or 14 days (7 felt too short).
    public const int TotalDays = 10;

    // Satisfaction thresholds (hidden from the player)
    public const float LowSat = 30f;      // below this = danger
    public const float HighSat = 80f;     // "high" for the final judgment
    public const int LowDaysToFail = 2;   // consecutive low days -> bad ending (teammate: maybe 3)

    // Fullness
    public const float DailyDecay = 20f;  // fullness lost every night
    public const float FullGain = 35f;    // gained from a full ration
    public const float HalfGain = 15f;    // gained from a half ration

    // Warning colours on the card (bar turns red)
    public const float WarnFullness = 30f;
    public const float WarnSatisfaction = 40f;

    // Portrait (trust) states: below AngryBelow = angry, from TrustingFrom up = trusting, otherwise normal
    public const float AngryBelow = 40f;
    public const float TrustingFrom = 70f;

    // Illness (hidden)
    public const float SickChanceScale = 0.35f;   // chance = (100 - fullness)/100 * this, only if fullness < 60
    public const int WorsenAfterNights = 2;       // ordinary illness left untreated this many nights becomes severe
    public const float SevereDeathChance = 0.30f; // a severely ill person dies with this chance each night
    public const float PillsOnSevereChance = 0.30f; // ordinary medicine tried on a severe case (night event only)
    public const float StarveDeathChance = 0.30f; // when fullness is 0

    // Cold (hidden from the player): illness gets more likely as the temperature drops.
    // cold01 = 0 at ColdFrom degrees and above, 1 at ColdFull degrees and below.
    // chance per group per night = hungerChance * (1 + cold01) + ColdBaseChance * cold01
    public const float ColdFrom = -5f;
    public const float ColdFull = -30f;
    public const float ColdBaseChance = 0.15f;    // even well-fed people can catch a chill on the coldest nights

    // Starting values
    public const int StartFood = 30;   // matches the opening: "a few days at most" for nine people
    public const int StartMedicine = 2;
    public const int FamilyStart = 8;
    public const int OutsiderStart = 6;

    // Scavenging -> shelter conversion
    public const float FullnessPerRation = 10f;   // an item's fullness value / this = rations it gives (canned food 30 -> 3)
    public const int MedicinePerItem = 1;         // every medicine item counts as one dose

    // Scene names (must be in Build Settings)
    public const string ShelterScene = "Shelter";
    public const string MapScene = "Scavenge_Map";
}
