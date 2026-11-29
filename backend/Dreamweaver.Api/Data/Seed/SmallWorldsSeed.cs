using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Worlds;
using static Dreamweaver.Api.Data.Seed.Tiptap;

namespace Dreamweaver.Api.Data.Seed;

/// <summary>The smaller seed worlds, spread across owners and visibilities.</summary>
internal static class SmallWorldsSeed
{
    /// <summary>Mira's private world (shows that private worlds stay hidden from others).</summary>
    public static readonly SeedWorld DrownedArchive = new(
        SeedIds.DrownedArchive,
        "drowned-archive",
        SeedIds.Mira,
        "The Drowned Archive",
        "A library city that sank in a single night, and the archivists who still dive for its books.",
        "Work in progress. Notes for a gothic mystery campaign set around a sunken library.",
        "gothic mystery",
        WorldVisibility.Private,
        "#2F5D62",
        [
            new("archive", "The Drowned Archive", ArticleType.Place,
                "Seven floors of shelves, now under forty feet of black water.", 1031, 1207, ["library", "underwater"],
                Doc(
                    P("The Archive was built on a salt marsh to keep its books dry. In 1207 the sea wall failed and the whole city went "
                      + "under before morning. The top floor of the reading tower still breaks the surface at low tide."),
                    P("Divers say the lamps on the fourth floor are still lit."))),
            new("seren", "Archivist Seren Hale", ArticleType.Character,
                "The last archivist to leave the building, and the first to go back.", 1180, null, ["archivist", "diver"],
                Doc(P("Seren was cataloguing the restricted stacks the night the sea wall broke. She has spent every year since mapping "
                      + "the flooded floors from a rowing boat."))),
            new("index", "The Tidebound Index", ArticleType.Item,
                "A catalogue of the Archive that rewrites itself with every tide.", null, null, ["artefact", "catalogue"],
                Doc(P("Seren carried the Index out of the flood. Its entries change at high water, and some of them describe books "
                      + "nobody remembers shelving."))),
            new("high-water", "The Night of High Water", ArticleType.Event,
                "The night the sea wall failed.", 1207, 1207, ["disaster"],
                Doc(P("Survivors agree on almost nothing about that night, except that the bells in the reading tower rang before the "
                      + "water came, not after."))),
            new("salt-choir", "The Salt Choir", ArticleType.Organisation,
                "Divers who sing to each other underwater to keep their bearings in the stacks.", 1209, null, ["divers"],
                Doc(P("The Choir recovers books for whoever pays. Each diver learns a single note, and the group navigates the drowned "
                      + "floors by listening for the others."))),
        ],
        [
            new("seren", "located in", "archive", 1207, null),
            new("seren", "owns", "index"),
            new("high-water", "located in", "archive", 1207, 1207),
            new("salt-choir", "enemy of", "seren", 1212, null, "They want the Index."),
        ]);

    /// <summary>Tomas's public sci-fi world.</summary>
    public static readonly SeedWorld HollowStars = new(
        SeedIds.HollowStars,
        "hollow-stars",
        SeedIds.Tomas,
        "Hollow Stars",
        "Salvage crews work the edge of a dead star that swallows light, ships and, sometimes, time.",
        "Hard-ish science fiction about salvage crews on the rim of the Hollow, a collapsed star that bends time near its edge. "
        + "Years use the standard calendar.",
        "sci-fi",
        WorldVisibility.Public,
        "#3B4A6B",
        [
            new("meridian", "Station Meridian", ArticleType.Place,
                "The last station before the Hollow: a docking ring, a scrap market and a bar that never closes.",
                2287, null, ["station", "hub"],
                Doc(
                    H("Layout"),
                    P("Meridian is a single rotating ring built around an old ore tug. The inner deck holds the docks and the scrap market; "
                      + "the outer deck holds bunks, a clinic and the Last Light bar."),
                    P("Clocks on the station run eleven seconds a day slow, compared with the inner system. Nobody bothers fixing them.")),
                HasCover: true,
                Id: SeedIds.StationMeridian),
            new("varga", "Captain Ilse Varga", ArticleType.Character,
                "Salvage captain of the Patience of Stone. Has crossed the Hollow's edge more times than anyone alive.",
                2291, null, ["captain", "salvage"],
                Doc(
                    P("Ilse grew up on Meridian and bought the Patience of Stone at an auction nobody else showed up to."),
                    P("She lost four years during the Long Drift, which she spent, from her own point of view, in about nine hours."))),
            new("quispe", "Dr. Amaru Quispe", ArticleType.Character,
                "Physicist who measures the Hollow's time slip and pays salvagers to carry his instruments.",
                2279, null, ["scientist"],
                Doc(P("Quispe runs the only research lab on Meridian out of a converted cargo pod. His instruments ride along on every "
                      + "Patience of Stone job."))),
            new("hollow", "The Hollow", ArticleType.Lore,
                "A collapsed star with no light of its own. Time runs slower the closer you get.",
                null, null, ["phenomenon", "physics"],
                Doc(
                    P("The Hollow does not glow. Crews find its edge by watching the stars behind it smear and stop."),
                    List("At the outer rim, clocks lose seconds per day.", "At the salvage line, they lose hours.", "Past the Drift line, nobody has come back to say."))),
            new("kessler", "Kessler Syndicate", ArticleType.Organisation,
                "The company that owns Meridian's docks and most of its debts.", 2260, null, ["corporation"],
                Doc(P("Kessler buys every salvage claim filed on Meridian at a fixed rate and resells it in the inner system at whatever the "
                      + "market will pay."))),
            new("long-drift", "The Long Drift", ArticleType.Event,
                "The Patience of Stone lost engines inside the salvage line and came back four years later.", 2318, 2322, ["incident"],
                Doc(P("The ship lost power for what the crew experienced as nine hours. When it drifted back out, four years had passed on "
                      + "Meridian and the crew had been declared dead."))),
            new("patience", "Patience of Stone", ArticleType.Item,
                "A rebuilt ore tug with a reinforced hull and far too many grapples.", 2251, null, ["ship"],
                Doc(P("The Patience is older than anyone who flies her. She has been rebuilt so often that only the name plate is original."))),
            new("tharsis", "Tharsis Ring", ArticleType.Place,
                "The inner-system shipyard where salvage from the Hollow is sold.", 2190, null, ["shipyard", "inner system"],
                Doc(P("Tharsis buys hull plating, reactor cores and anything that came back from the Hollow with odd clock readings."))),
        ],
        [
            new("varga", "owns", "patience", 2309, null),
            new("varga", "born in", "meridian", 2291, 2291),
            new("varga", "participated in", "long-drift", 2318, 2322),
            new("quispe", "ally of", "varga"),
            new("quispe", "located in", "meridian"),
            new("kessler", "owns", "meridian"),
            new("kessler", "enemy of", "varga", 2322, null, "Kessler kept her salvage claims while she was declared dead."),
            new("long-drift", "located in", "hollow", 2318, 2322),
            new("kessler", "located in", "tharsis"),
        ]);

    /// <summary>Tomas's private world (shows that a member can't see another member's private world).</summary>
    public static readonly SeedWorld Thornbury = new(
        SeedIds.Thornbury,
        "thornbury",
        SeedIds.Tomas,
        "Thornbury",
        "A village of prize marrows, church fêtes and one poisoned Victoria sponge.",
        "A cosy mystery set in an English village in the summer of 1954.",
        "cozy mystery",
        WorldVisibility.Private,
        "#6B7F3A",
        [
            new("village", "Thornbury", ArticleType.Place,
                "A village in the chalk hills with one pub, two churches and a famous flower show.", null, null, ["village"],
                Doc(P("Thornbury has had the same three families on its parish council for two hundred years, and the same argument "
                      + "about the bypass for twenty."))),
            new("wren", "Mrs Philippa Wren", ArticleType.Character,
                "Retired botanist who knows exactly which plants in the vicarage garden are poisonous.", 1889, null, ["amateur detective"],
                Doc(P("Mrs Wren spent forty years cataloguing plants at Kew and has opinions about every hedge in the village."))),
            new("dunmore", "Inspector Dunmore", ArticleType.Character,
                "The county detective who would rather Mrs Wren stayed out of it.", 1911, null, ["police"],
                Doc(P("Dunmore drives over from the county town whenever something happens in Thornbury, which lately is often."))),
            new("fete", "The Fête Poisoning", ArticleType.Event,
                "The churchwarden collapses after judging the cake competition.", 1954, 1954, ["murder"],
                Doc(P("Seven cakes were judged. Six judges ate from all of them. Only the churchwarden died."))),
            new("gardening-society", "Thornbury Gardening Society", ArticleType.Organisation,
                "Runs the flower show, the fête and, some say, the village.", 1902, null, ["society"],
                Doc(P("The Society's committee meets every Tuesday in the back room of the Copper Teapot."))),
            new("teapot", "The Copper Teapot", ArticleType.Place,
                "The tea room on the green, where every rumour in Thornbury starts.", 1931, null, ["café"],
                Doc(P("Mrs Wren takes the window table at four o'clock and watches the green."))),
        ],
        [
            new("wren", "member of", "gardening-society"),
            new("wren", "participated in", "fete", 1954, 1954),
            new("dunmore", "participated in", "fete", 1954, 1954),
            new("fete", "located in", "village", 1954, 1954),
            new("teapot", "located in", "village"),
            new("gardening-society", "located in", "teapot"),
        ]);

    /// <summary>The admin's public post-apocalyptic world.</summary>
    public static readonly SeedWorld Saltglass = new(
        SeedIds.Saltglass,
        "saltglass",
        SeedIds.Admin,
        "Saltglass",
        "Two generations after the Dimming, caravans cross a salt desert that used to be a sea.",
        "Post-apocalyptic setting. Years are counted from the Dimming (year 0).",
        "post-apocalyptic",
        WorldVisibility.Public,
        "#9A6B2F",
        [
            new("flats", "The Saltglass Flats", ArticleType.Place,
                "A dry seabed of white salt crust that cuts boots and blinds at noon.", 0, null, ["desert"],
                Doc(P("The Flats were a sea before the Dimming. The salt crust is thin in places, and caravans follow old shipping "
                      + "buoys that now stand on dry ground."))),
            new("ninefold", "Ninefold", ArticleType.Place,
                "A caravan town built from nine beached ferries chained together.", 4, null, ["town"],
                Doc(P("Ninefold moves twice a year, dragged by tractors to wherever the water table is highest."))),
            new("waterwrights", "The Waterwrights", ArticleType.Organisation,
                "The guild that builds and repairs rainstills, and decides who gets water.", 7, null, ["guild"],
                Doc(P("No one may build a rainstill without a Waterwright's mark. The guild says this keeps the stills safe; everyone "
                      + "else says it keeps the guild rich."))),
            new("mara", "Mara Kettle", ArticleType.Character,
                "A Waterwright apprentice who has started building rainstills without the mark.", 31, null, ["rebel", "engineer"],
                Doc(P("Mara builds stills from scrap and gives them away at the edges of the Flats."))),
            new("dimming", "The Dimming", ArticleType.Event,
                "The year the sky went grey and the sea started to leave.", 0, 0, ["catastrophe"],
                Doc(P("Nobody agrees on what caused it. Everyone agrees on what came after: grey skies for six years and a sea that drew "
                      + "back a little further every season."))),
            new("rainstill", "Rainstill", ArticleType.Item,
                "A folding condenser that pulls drinking water out of the night air.", 7, null, ["technology", "water"],
                Doc(P("A good rainstill gives a family four litres a night. A bad one gives salt."))),
        ],
        [
            new("ninefold", "located in", "flats"),
            new("waterwrights", "located in", "ninefold"),
            new("mara", "member of", "waterwrights", 25, 31),
            new("mara", "enemy of", "waterwrights", 31, null),
            new("waterwrights", "owns", "rainstill"),
            new("dimming", "located in", "flats", 0, 0),
        ]);
}
