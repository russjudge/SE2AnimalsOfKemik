using System.Collections.Generic;

namespace SE2AnimalsOfKemik;

/// <summary>
/// The words of the contract "Animal Research Station": its title, its objectives, the screen of the first station
/// and the datapads. English; the other languages come with the localisation. The datapads and the animals' entries
/// are the author's own texts, letter for letter.
/// </summary>
public static class Lore
{
    public const string Title = "Animal Research Station";
    public const string Description = "An animal research station has gone silent. You are tasked to investigate what happened and ensure that all specimens remain contained.";
    public const string Giver = "Dustspire Junction";
    public const int Credits = 10000;
    /// <summary>The contract's picture in the "Side Contracts" tab: the research station (Art\banner.py).</summary>
    public const string Picture = "Station1Banner.png";
    public const string Goal1 = "Investigate research station", Goal2 = "Investigate containment center";
    public const string Desk = "Side Contracts";
    public const string Reward = "10,000 credits, and access to manufacture the Windmare Saddle, the Animal Trap, the Animal Containment and the Synapsis Inhibitor Relay";

    /// <summary>What the Side Contracts terminal says of the contract. stage 0: it is offered. Else: how far it has
    /// come - what is done, what is to do now and, where that is known, how far away it is.</summary>
    public static string Sheet(int stage, double? metres)
    {
        var text = new System.Text.StringBuilder(Title.ToUpperInvariant());
        if (stage > 0)
            text.Append("  -  accepted");
        text.Append("\n\n").Append(Description);
        if (stage > 0)
        {
            text.Append("\n");
            if (stage > 1)
                text.Append("\nDone: ").Append(Goal1);
            text.Append("\nNow: ").Append(stage == 1 ? Goal1 : Goal2);
            if (metres is { } far)
                text.Append(far >= 1000 ? $" ({far / 1000:0.0} km from here)" : $" ({far:0} m from here)");
        }
        return text.Append("\n\nOffered by: ").Append(Giver).Append("\nReward: ").Append(Reward).Append('.').ToString();
    }

    /// <summary>The contract's number among the side contracts, for good.</summary>
    public const int Number = 1;
    public const string Place = "Kemik";

    /// <summary>What the "Side Contracts" tab of the game's terminal says of the contract (its heading, its giver and
    /// its credits have places of their own there): what it is, how far it has come, what else it is rewarded with.</summary>
    public static string Listed(int stage, double? metres)
    {
        var text = new System.Text.StringBuilder(Description);
        if (stage > 0)
        {
            text.Append("\n");
            if (stage > 1)
                text.Append("\nDone: ").Append(Goal1);
            text.Append("\nNow: ").Append(stage == 1 ? Goal1 : Goal2);
            if (metres is { } far)
                text.Append(far >= 1000 ? $" ({far / 1000:0.0} km from {Desk})" : $" ({far:0} m from {Desk})");
        }
        return text.Append("\n\nReward: ").Append(Reward).Append('.').ToString();
    }

    /// <summary>A datapad: an item of the game of its own (Art\paddefs.py writes its definition from this list's
    /// order: the GUIDs end in 0101, 0201, ... 0701, then 0901, 1001, ... - 08xx are the screen's pictures).</summary>
    public sealed record Pad(string Id, string Name, string Subject, string From, string Text)
    {
        public string Guid => $"b3e51f70-6a2c-4c1d-8e0f-5d94a7c6{(System.Array.IndexOf(Pads, this) is var i && i < 7 ? i + 1 : i + 2):00}01";
    }

    public static readonly Pad[] Pads =
    [
        new("Pad1", "Datapad: Specimens", "Specimens", "Dr. R. Kellisburg",
            "Some of the specimens found are just incredible--like nothing I have ever seen before. Just today, Dr. Malcom brought in this strange, tree-like creature. Your first thought is that it is just a large plant of some kind, but it seems to have a mind of some type--and appears to even hunt after prey.\n"
            + "Anyway, the main containment facility is nearing its capacity. I have asked headquarters about either expanding or perhaps just creating a large containment camp around the facility for the livestock. For some reason, they aren't very interested. It seems the Big One is their main focus.\n\nDr. R. Kellisburg"),
        new("Pad2", "Datapad: Renegades", "Renegades", "Dr. D. Malcom",
            "Renegades have approached and demanded our surrender. They want to claim this facility for themselves. Dr. Kellisburg freaked out and in trying to get them to go away, told them about the other two sites. He almost blurted out about the Big One--I have no idea how bad that would be if the Renegades got ahold of that. Even so, they now know about the animals we've been capturing, and know about the windmares.\n\nDr. D. Malcom"),
        new("Pad3", "Datapad: The Big One", "The Big One", "J.S.",
            "The archaeological site uncovered something incredible! It seems to be a massive creature of some type--they so far know very little about it. Due to its size, and that we're on Kemik, we've catalogued it as \"Kemik Leviathan\". The diggers nicknamed it, \"The Big One\", and it is alive! It seems to be dormant at the moment, but they started getting readings that it might be waking up, so Dr. Kellisburg quickly had a synaptic suppression field set up to keep it in place, and he expects to get a larger permanent machine in place by the end of the week.\n\nJ.S."),
        new("Pad4", "Datapad: Doomed", "We are all doomed", "Dr. Z. Doomsayr",
            "I have no idea what is wrong with Dr. Kellisburg. Why does he insist we put every animal we find into containment? Some of these beasts are quite deadly. We should just kill them to keep Kemik clear. These beasts had been locked away, deep underground for millennia and now our curiosity got the better of us. We are all doomed.\n\nDr. Z. Doomsayr"),
        new("Pad5", "Datapad: Windmares", "Ride the wind", "Dr. Katherine Harbinger",
            "These windmares are absolutely amazing creatures--and incredibly fast. They seem very gentle toward me--I think it may even be possible to domesticate them. I designed a saddle, and was able to get it on one, and it didn't seem to mind. I might see about setting up a corral outside and see how it will take to being ridden. I want to ride the wind.\n\nDr. Katherine Harbinger"),
        new("Pad6", "Datapad: If someone finds this", "If someone finds this", "J.S.",
            "Dammit! Dr. Kellisburg just couldn't handle it--he blurted out about the Big One, and now they've taken him to the archaeology site. If someone finds this--maybe there's still time--you need to hurry and stop them from releasing the Big One. There's no telling how bad it would get if that monster got loose. At least Dr. Kellisburg can't disable the suppression relay on his own, and the renegades are in for a surprise if they try to figure it out for themselves. As it stands--I'm done for. I can only hide here for so long before the renegades find me.\n\nJ.S."),
        new("Pad7", "Datapad: Thank you", "Thank you for playing", "Confederate in Blue",
            "Thank you for playing my prototype!\n\nPrototype by Confederate in Blue\nCode by Claude Code\nModels, animations, and sound design by Meshy.AI\nMusic score by Suno\nStory and lore written by Confederate in Blue\nPlay tested by Confederate in Blue"),
        new("Pad8", "Datapad: The noise", "The noise", "Unsigned",
            "I can't take it any more. The noise these skrillhops make is just absolutely unbearable. I think I'd prefer listening to my nephew dragging his fingernails down a slate panel all day long.\n\n"
            + "I think I can modify our animal traps to mess with the skrillhops' neurology. Then all we'd have to do is toss a trap at them--and I could sleep without earmuffs."),
    ];

    /// <summary>What the second station's screens say (by the screen's tag in its plan). The game takes these as
    /// Markdown: a line's end is two spaces and a new line.</summary>
    public static readonly (string Tag, string Text, float Font)[] Signs =
    [
        ("sign_lobby", "**KEMIK CONTAINMENT CENTRE**  \nNorth: aviary, Skrillhop hall, grove  \nSouth: laboratory, hatchery, armoury  \nAhead: the run, then the Windmare hall  \nUp the stairs: gallery, atmospheric control", 24),
        ("sign_run", "**TRICHELIPED RUN**  \nDoors locked.  \nReleased from atmospheric control, upper level.  \nDo not enter while specimens are alive.", 26),
        ("sign_control", "**ATMOSPHERIC CONTROL: THE RUN**  \nLeft: release the run's doors.  \nMiddle: flood the run with oxygen.  \nRight: vent the run to vacuum.  \nTrichelipeds live in neither.", 30),
        ("sign_hall", "**WINDMARE HALL**  \nDoor locked.  \nReleased from the gallery above.", 28),
        ("sign_aviary", "**GLIMMERWING**  \nHarmless.", 84),
        ("sign_skrillhops", "**SKRILLHOP**  \nEar protection advised.", 84),
        ("sign_grove", "**VORATHORN**  \nKeep out of reach.", 84),
        ("sign_hatchery", "**TRICHELIPED**  \nHatchery. Do not open.", 84),
    ];

    /// <summary>The datapads of the first station: reading one of them sends the player on.</summary>
    public static readonly string[] First = ["Pad1", "Pad2", "Pad3"];

    /// <summary>One entry of the first station's screen. Picture: the model whose picture goes with it (none: the
    /// Leviathan's). Button: what its button and its timer are called (the game shows that by the crosshair).</summary>
    public sealed record Page(string Head, string Text, string? Picture, string Button);

    /// <summary>What the station's screen is called in its grid's list of blocks.</summary>
    public const string ScreenName = "Research Log";

    public static readonly Page[] Pages =
    [
        new("ANIMAL TRAP AND CONTAINMENT",
            "Throw the trap near a small animal. Its field closes on the animal and holds it for two minutes, then lets it go.\n\n"
            + "Carry the full trap to a containment vessel and dock it: the animal is moved inside.\n\n"
            + "Keep the hatch of the vessel shut. The animal stays unharmed, and it cannot escape.", null, "Trap and Containment"),
        new("TRICHELIPED", "Three-legged crab-like creature that burrows into the ground", "Tricheliped", "Tricheliped"),
        new("VORATHORN", "Tree-like creature that will rapidly grow out of the ground and wait for its prey to draw near, then strikes. If injured, it quickly returns to the soil and relocates elsewhere, close to the one who injured it.", "Vorathorn", "Vorathorn"),
        new("WINDMARE", "Very quick animal. Apparently gentle.", "Windmare", "Windmare"),
        new("SKRILLHOP", "Possibly a useless, ostrich-like monopod bird, with a very annoying screech. May be considered as a source of meat (earmuffs may be desired).", "Skrillhop", "Skrillhop"),
        new("GLIMMERWING", "Insect-like flying creature. Rather terrifying at sight, but seems to be generally harmless.", "Glimmerwing", "Glimmerwing"),
        new("KEMIK LEVIATHAN", "Little is known at this time. Size estimates are for about 500m in length.", null, "Kemik Leviathan"),
    ];

    /// <summary>What the screen shows for an entry.
    /// The game reads a screen's text as Markdown and lays it out in the screen's own pixels (the wide screen: 1024 by
    /// 512; a letter of size 26 is about 13 wide). Beside a picture, which fills the right half, the lines are broken
    /// here so that they stay in the left half.</summary>
    public static string Screen(int page)
    {
        var p = Pages[page];
        int width = p.Picture != null ? 34 : 72;
        var text = new System.Text.StringBuilder(Plain(p.Head));
        foreach (string paragraph in p.Text.Split("\n\n"))
            text.Append("\n\n").Append(string.Join("  \n", Wrap(paragraph, width).Select(Plain)));
        return text.Append("\n\n").Append(Plain($"Entry {page + 1} of {Pages.Length}")).ToString();
    }

    public const float ScreenFont = 26, ScreenPadding = 16;

    private static IEnumerable<string> Wrap(string text, int width)
    {
        var line = new System.Text.StringBuilder();
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > width)
            {
                yield return line.ToString();
                line.Clear();
            }
            if (line.Length > 0) line.Append(' ');
            line.Append(word);
        }
        if (line.Length > 0) yield return line.ToString();
    }

    /// <summary>Punctuation is kept from being taken for Markdown.</summary>
    private static string Plain(string text)
    {
        var plain = new System.Text.StringBuilder(text.Length + 8);
        foreach (char c in text)
        {
            if (c < 128 && (char.IsPunctuation(c) || char.IsSymbol(c)))
                plain.Append('\\');
            plain.Append(c);
        }
        return plain.ToString();
    }

    /// <summary>Every text the game is to know under a key of its own (the datapads' definitions name these keys).</summary>
    public static IEnumerable<(string Key, string Text)> Texts()
    {
        foreach (var p in Pads)
        {
            yield return ("AnimalsOfKemik_" + p.Id + "Name", p.Name);
            yield return ("AnimalsOfKemik_" + p.Id + "Subject", p.Subject);
            yield return ("AnimalsOfKemik_" + p.Id + "From", p.From);
            yield return ("AnimalsOfKemik_" + p.Id + "Text", p.Text);
        }
        yield return ("AnimalsOfKemik_PadTo", "Research log");
        yield return ("AnimalsOfKemik_PadDate", "Kemik station time");
    }
}
