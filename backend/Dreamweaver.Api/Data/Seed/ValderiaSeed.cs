using Dreamweaver.Api.Features.Articles;
using Dreamweaver.Api.Features.Worlds;
using static Dreamweaver.Api.Data.Seed.Tiptap;

namespace Dreamweaver.Api.Data.Seed;

/// <summary>Valderia: Mira's public high-fantasy world and the main demo data.</summary>
internal static class ValderiaSeed
{
    public static readonly SeedWorld World = new(
        SeedIds.Valderia,
        "valderia",
        SeedIds.Mira,
        "Valderia",
        "A river kingdom held together by an old crown, a grain ledger and older grudges.",
        "Valderia sits where the Vael and the Ash rivers meet. For two hundred years House Vardas has ruled it from Kingsmere, "
        + "taxing every barge and every ford. This world follows the reign of King Juozas II, the Long Winter, and the "
        + "rebellion that ended at the Ashen Ford.",
        "high fantasy",
        WorldVisibility.Public,
        "#7A2E2E",
        Articles,
        Relationships);

    private static SeedArticle[] Articles =>
    [
        new("juozas-ii", "King Juozas II", ArticleType.Character,
            "The last king of Valderia to ride into battle himself. Crowned at twenty-five, killed at the Ashen Ford.",
            451, 500, ["royalty", "house vardas", "ashen ford"],
            Doc(
                H("Early life"),
                P("Juozas was born in Kingsmere in the winter of 451, the second son of King Mindaugas III. Nobody expected him to rule. "
                  + "His elder brother Darius was raised for the crown, while Juozas spent his youth with the river wardens on the Vael, "
                  + "learning to read currents rather than ledgers."),
                P("That changed in 474, when Darius drowned crossing the Ashen Ford during the spring floods. Within the year Juozas was "
                  + "named heir and married to Elzbieta of the Marrow Isles to seal the Treaty of Marrow."),
                H("Reign"),
                P("He was crowned in 476 and wore the Hearthstone Crown for twenty-four years. His reign is remembered for the Long Winter "
                  + "of 488–490, and for the slow collapse of his peace with the toll-keepers along the river."),
                List(
                    "Opened the royal granaries to every village on the Vael during the Long Winter.",
                    "Granted the Order of the Ninth Lamp a charter to copy the royal archives.",
                    "Refused the Ember Pact's petition to lower the ford tolls in 496."),
                H("Death"),
                P("Juozas died at the **Battle of the Ashen Ford** in 500, leading the river wardens across the same crossing that had "
                  + "killed his brother. Court chronicles written under his son still list his reign as ending in 501, the year Aurimas "
                  + "was formally crowned.")),
            HasCover: true,
            Id: SeedIds.JuozasII),

        new("elzbieta", "Queen Elzbieta of Marrow", ArticleType.Character,
            "Island-born queen who ran the royal treasury and, for one year after the Ashen Ford, the kingdom itself.",
            455, 512, ["royalty", "marrow isles", "regent"],
            Doc(
                P("Elzbieta was the eldest daughter of the harbour council of the Marrow Isles. She came to Kingsmere in 474 as part of the "
                  + "Treaty of Marrow and, by most accounts, understood the kingdom's finances better than anyone at court within a year."),
                P("She kept the treasury ledgers herself. During the Long Winter it was Elzbieta who worked out how long the royal granaries "
                  + "would last, and who convinced Juozas to open them early rather than late."),
                H("Regency"),
                P("After Juozas died at the Ashen Ford she ruled as regent for her son Aurimas until his coronation in 501. She spent her "
                  + "last years at Lantern Abbey and died there in 512."))),

        new("aurimas", "King Aurimas I", ArticleType.Character,
            "Juozas's only son. Crowned in 501, he spent his reign rebuilding the river crossings his father died on.",
            478, 534, ["royalty", "house vardas"],
            Doc(
                P("Aurimas was twenty-two when his father died. He had not been at the Ashen Ford; Juozas had left him in Kingsmere with "
                  + "the household guard."),
                P("His reign was quiet by design. He lowered the ford tolls the Ember Pact had fought over, paid for stone bridges at three "
                  + "crossings of the Vael, and never once led an army himself."))),

        new("vaidotas", "Lord Commander Vaidotas Grey", ArticleType.Character,
            "Commander of the river wardens for thirty years. He fell at the Ashen Ford holding the eastern bank.",
            440, 500, ["river wardens", "ashen ford"],
            Doc(
                P("Vaidotas took command of the river wardens in 470 and taught a young Juozas to swim the Vael in full mail. The two "
                  + "remained close for the rest of their lives."),
                P("At the Ashen Ford he held the eastern bank with sixty wardens while the king's column crossed. The Ashen Chronicle "
                  + "says he was the last man standing on that bank."))),

        new("ona", "Ona of the Ninth Lamp", ArticleType.Character,
            "Archivist-priestess and author of the Ashen Chronicle, the only eyewitness account of the battle.",
            462, 531, ["order of the ninth lamp", "chronicler"],
            Doc(
                P("Ona joined the Order of the Ninth Lamp at fourteen and was sent to Kingsmere in 495 to copy the royal archives under "
                  + "the king's charter."),
                P("She followed the royal column to the Ashen Ford as a scribe and wrote the **Ashen Chronicle** in the months after the "
                  + "battle. She later led the Order from 510 until her death."),
                Quote("The water was grey before the battle and grey after it. Only the men on it changed."))),

        new("kestas", "Kestas the Red", ArticleType.Character,
            "Toll-collector turned rebel. He founded the Ember Pact and led it across the Ashen Ford.",
            459, 503, ["ember pact", "rebel"],
            Doc(
                P("Kestas collected the crown's tolls at the Ashen Ford for twelve years before he started keeping a second ledger: "
                  + "what each family on the river paid, and what it could afford to pay."),
                P("In 496 he brought that ledger to Kingsmere with a petition signed by forty villages. When the king refused it, he "
                  + "founded the Ember Pact. He survived the battle and was hanged in 503."))),

        new("kingdom", "Kingdom of Valderia", ArticleType.Place,
            "The river kingdom at the meeting of the Vael and the Ash, ruled by House Vardas since 312.",
            312, null, ["kingdom", "vael river"],
            Doc(
                H("Geography"),
                P("Valderia follows two rivers. The Vael runs fast and cold from the northern hills; the Ash runs slow and grey through "
                  + "the lowlands. Most of the kingdom's towns sit on one bank or the other, and nearly all of its wealth moves by barge."),
                H("Government"),
                P("The crown rules from Kingsmere through river lords who hold the fords and collect tolls in the king's name. In practice "
                  + "the tolls are the kingdom: they pay for the river wardens, the granaries and the court."),
                List(
                    "**Upper Vael**: hill villages, timber, the wardens' training grounds.",
                    "**The Confluence**: Kingsmere and the royal granaries.",
                    "**Lower Ash**: farmland, the Ashen Ford, and most of the toll houses."),
                H("History"),
                P("House Vardas founded the kingdom in 312 when it united the river lords under the Hearthstone Crown.")),
            HasCover: true,
            Id: SeedIds.KingdomOfValderia),

        new("kingsmere", "Kingsmere", ArticleType.Place,
            "The capital, built on an island where the two rivers meet.",
            298, null, ["city", "capital"],
            Doc(
                P("Kingsmere grew up around a toll house on a gravel island at the confluence. The royal keep, the granaries and the "
                  + "treasury all stand within the old toll walls."),
                P("The city floods most springs. Its people measure years by how high the water reached on the granary steps."))),

        new("ashen-ford", "The Ashen Ford", ArticleType.Place,
            "A shallow crossing of the Ash, named for the grey silt that turns its water the colour of ash.",
            null, null, ["river crossing", "ashen ford"],
            Doc(
                P("The Ashen Ford is the only place a loaded wagon can cross the Ash for forty miles in either direction, which made its "
                  + "toll house the richest in the kingdom."),
                P("In spring the ford becomes dangerous. Prince Darius drowned here in 474, and his brother died here in battle "
                  + "twenty-six years later."))),

        new("marrow-isles", "The Marrow Isles", ArticleType.Place,
            "A chain of harbour islands at the mouth of the Ash, independent until the Treaty of Marrow.",
            null, null, ["islands", "marrow isles"],
            Doc(
                P("The Marrow Isles are run by a harbour council of shipping families. They controlled the mouth of the Ash, and with it "
                  + "every barge leaving Valderia, until the Treaty of Marrow in 474."))),

        new("lantern-abbey", "Lantern Abbey", ArticleType.Place,
            "Mother house of the Order of the Ninth Lamp, on a hill above the Upper Vael.",
            389, null, ["abbey", "order of the ninth lamp"],
            Doc(
                P("Lantern Abbey keeps nine lamps burning in its chapel, one for each of the Nine Lamps, and a library that holds copies "
                  + "of most of the kingdom's records."))),

        new("battle", "Battle of the Ashen Ford", ArticleType.Event,
            "The battle in which King Juozas II defeated the Ember Pact and lost his life.",
            500, 500, ["battle", "ashen ford", "ember pact"],
            Doc(
                H("Background"),
                P("By the spring of 500 the Ember Pact held most of the toll houses on the Lower Ash and had stopped all barge traffic to "
                  + "Kingsmere. The city had two months of grain left."),
                H("The battle"),
                P("Juozas marched the river wardens south and chose to cross at the Ashen Ford rather than wait for the water to drop. "
                  + "Vaidotas Grey held the eastern bank while the king's column crossed under fire."),
                P("The Pact broke when its centre was caught in the current. Juozas was struck down in the river itself, within sight of "
                  + "the place his brother had drowned."),
                H("Aftermath"),
                List(
                    "The Ember Pact was dissolved; Kestas the Red was captured and later hanged.",
                    "Queen Elzbieta ruled as regent until Aurimas was crowned in 501.",
                    "Ona of the Ninth Lamp wrote the Ashen Chronicle, the only eyewitness account.")),
            HasCover: true,
            Id: SeedIds.BattleOfTheAshenFord),

        new("coronation", "Coronation of Juozas II", ArticleType.Event,
            "Juozas is crowned in Kingsmere with the Hearthstone Crown.",
            476, 476, ["coronation", "kingsmere"],
            Doc(
                P("The coronation was held on the granary steps rather than in the keep, a tradition from the founding of the kingdom. "
                  + "Every river lord had to cross to the island and kneel on wet stone."))),

        new("treaty-of-marrow", "Treaty of Marrow", ArticleType.Event,
            "The marriage treaty that brought the Marrow Isles into Valderia.",
            474, 474, ["treaty", "marrow isles"],
            Doc(
                P("The harbour council gave up its independence in exchange for a seat at court, half the Lower Ash tolls, and the "
                  + "marriage of its eldest daughter, Elzbieta, to the new heir."))),

        new("long-winter", "The Long Winter", ArticleType.Event,
            "Two failed harvests and a frozen Vael that nearly emptied the royal granaries.",
            488, 490, ["famine", "winter"],
            Doc(
                P("For two years the Vael froze before the barges could bring the harvest down. The crown opened the royal granaries to "
                  + "every village on the river, which kept people alive and left the treasury empty."),
                P("To refill it, the river lords raised the ford tolls. Most historians trace the Ember Pact back to those tolls."))),

        new("house-vardas", "House Vardas", ArticleType.Organisation,
            "The royal house of Valderia since the kingdom's founding.",
            312, null, ["royalty", "house vardas"],
            Doc(
                P("House Vardas began as one river lord among many. It united the others in 312 and has held the Hearthstone Crown ever "
                  + "since. Its sigil is a grey heron standing in running water."))),

        new("order-ninth-lamp", "Order of the Ninth Lamp", ArticleType.Organisation,
            "Archivist-priests who keep the Nine Lamps lit and copy every record they can reach.",
            389, null, ["order of the ninth lamp", "religion", "archives"],
            Doc(
                P("The Order holds that a thing written down twice cannot be lost. Its members copy deeds, ledgers, letters and "
                  + "chronicles, and keep the copies at Lantern Abbey."))),

        new("ember-pact", "The Ember Pact", ArticleType.Organisation,
            "A league of river villages that rose against the ford tolls.",
            496, 503, ["ember pact", "rebellion"],
            Doc(
                P("The Pact was founded by Kestas the Red after the crown refused his petition in 496. Members marked their doors with a "
                  + "smudge of ash from the hearth, which gave the movement its name."))),

        new("hearthstone-crown", "The Hearthstone Crown", ArticleType.Item,
            "The crown of Valderia, cut from the hearthstone of the first toll house.",
            312, null, ["regalia", "house vardas"],
            Doc(
                P("The crown is a plain ring of grey stone, heavy and uncomfortable. Every ruler of House Vardas has worn it at their "
                  + "coronation and almost never again."))),

        new("nine-lamps", "The Nine Lamps", ArticleType.Lore,
            "Valderia's faith: nine lamps, each for a thing that must not be forgotten.",
            null, null, ["religion", "order of the ninth lamp"],
            Doc(
                P("The faith of the Nine Lamps has no gods, only nine things worth remembering: names, debts, promises, borders, songs, "
                  + "deaths, harvests, floods and the Ninth, which is never spoken aloud."))),

        new("reckoning", "The Reckoning of Years", ArticleType.Lore,
            "How Valderians count years: from the lighting of the first lamp.",
            null, null, ["calendar"],
            Doc(
                P("Years are counted from the lighting of the first lamp at Lantern Hill. The kingdom was founded in the year 312 and "
                  + "the Battle of the Ashen Ford took place in 500."))),
    ];

    private static SeedRelationship[] Relationships =>
    [
        // INTENTIONAL CONTRADICTION: Juozas died in 500 but "ruled" runs until 501. This is the demo case
        // for the future consistency linter. Don't "fix" it.
        new("juozas-ii", "ruled", "kingdom", 476, 501, "Crowned after his father's death; the court chronicles end his reign in 501."),
        new("juozas-ii", "participated in", "battle", 500, 500, "Led the river wardens across the ford."),
        new("juozas-ii", "member of", "house-vardas"),
        new("juozas-ii", "born in", "kingsmere", 451, 451),
        new("juozas-ii", "died in", "ashen-ford", 500, 500),
        new("juozas-ii", "married to", "elzbieta", 474, 500),
        new("juozas-ii", "parent of", "aurimas"),
        new("juozas-ii", "participated in", "coronation", 476, 476),
        new("juozas-ii", "participated in", "treaty-of-marrow", 474, 474),
        new("juozas-ii", "owns", "hearthstone-crown", 476, 500),
        new("elzbieta", "born in", "marrow-isles", 455, 455),
        new("elzbieta", "parent of", "aurimas"),
        new("elzbieta", "ruled", "kingdom", 500, 501, "Regent for Aurimas."),
        new("elzbieta", "participated in", "treaty-of-marrow", 474, 474),
        new("aurimas", "ruled", "kingdom", 501, 534),
        new("aurimas", "member of", "house-vardas"),
        new("vaidotas", "participated in", "battle", 500, 500, "Held the eastern bank."),
        new("vaidotas", "ally of", "juozas-ii", 470, 500),
        new("vaidotas", "died in", "ashen-ford", 500, 500),
        new("kestas", "leader of", "ember-pact", 496, 503),
        new("kestas", "founded", "ember-pact", 496, 496),
        new("kestas", "enemy of", "juozas-ii", 496, 500),
        new("kestas", "participated in", "battle", 500, 500),
        new("ember-pact", "participated in", "battle", 500, 500),
        new("ona", "member of", "order-ninth-lamp", 476, 531),
        new("ona", "leader of", "order-ninth-lamp", 510, 531),
        new("ona", "participated in", "battle", 500, 500, "As a scribe, not a fighter."),
        new("battle", "located in", "ashen-ford"),
        new("coronation", "located in", "kingsmere"),
        new("long-winter", "located in", "kingdom", 488, 490),
        new("kingsmere", "located in", "kingdom"),
        new("ashen-ford", "located in", "kingdom"),
        new("lantern-abbey", "located in", "kingdom"),
        new("order-ninth-lamp", "located in", "lantern-abbey"),
        new("order-ninth-lamp", "keeps the rites of", "nine-lamps"),
        new("house-vardas", "founded", "kingdom", 312, 312),
        new("house-vardas", "owns", "hearthstone-crown", 312, null),
        new("treaty-of-marrow", "located in", "marrow-isles"),
    ];
}
