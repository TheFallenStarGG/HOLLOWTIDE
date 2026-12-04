using System.Collections.Generic;

public class NoteData
{
    public string Id, Title, Body;
    public NoteData(string id, string title, string body) { Id = id; Title = title; Body = body; }
}

public static class Story
{
    public static readonly Dictionary<string, NoteData> Notes = new Dictionary<string, NoteData>();
    public static readonly List<string> Order = new List<string>();

    static void Add(string id, string title, string body)
    {
        Notes[id] = new NoteData(id, title, body);
        Order.Add(id);
    }

    public static int Total { get { return Order.Count; } }
    public static NoteData Get(string id) { return Notes[id]; }

    static Story()
    {
        Add("notice", "NOTICE TO MARINERS",
            "GULL'S END LIGHT\n\nLanding is forbidden after dark.\n\nIf the lamp is not burning, do not come ashore.\n\nIf you see people standing in the water, do not call to them. Do not wave.\n\n- Northern Lights Board");
        Add("gatelog", "RADIO LOG",
            "NIGHT 38.\n\nChained the gate again. The key stays in this hut, on the nail, where I can see it from my cot.\n\nThey only follow the path when the gate is open. Margit says they are patient.\n\nI say so are the tides.\n\n- T. Hale");
        Add("tide", "TIDE TABLE",
            "Pinned over the stove. Every high water is circled in red pencil.\n\nTONIGHT:  HIGH WATER  6:05\n\nUnderneath, in a child's handwriting:\n\nTHEY COME UP WITH THE WATER.");
        Add("sign", "KEEPERS' ROW",
            "Chapel and the quarry road, east.\nKeeper's cottage and the marsh road, west.\nBoathouse, down the cliff steps.\nThe Light, north. The moor beyond it.\n\nScratched below, newer than the paint:\n\nDo not stand at the crossing.");
        Add("hymn", "FOR THOSE THE SEA KEPT",
            "Light the candles in the order the sea took them.\n\nThe Captain first, who went out after the others.\nThe Widow next, who followed him into the surf.\nThe Child third, who watched from the window.\nThe Hound last, who would not leave the shore.\n\nEach has left something behind. Remember them by it.");
        Add("diary", "MARGIT'S DIARY",
            "Wren talks to the window again. I asked who she is talking to.\n\nShe says the tall ones are not angry. They are only waiting for the lamp to turn.\n\nTobias has not slept in nine days. He keeps counting heads on the shingle.");
        Add("drawing", "A CHILD'S DRAWING",
            "A crayon drawing: a lighthouse, a long row of gray figures standing in the waves, and one small figure holding a lamp.\n\nBeneath it, pressed hard into the paper:\n\nTHEY ARE NOT COLD.");
        Add("mantle", "RECEIPT",
            "One incandescent mantle, wrapped in Wren's blanket and kept dry.\n\nHandle it by the neck. Seat it before you feed the lamp, or it will crack.\n\n- T.H.");
        Add("boatlog", "BOAT LOG",
            "Found the Marta Lise drifting off the north rocks. No crew.\n\nForty lanterns hung along her rail, every one still burning. We put them out one by one.\n\nTobias says the last one went out by itself.");
        Add("bell", "SCRAP OF PAPER",
            "The bell rings by itself when the tide turns. We stopped muffling it.\n\nWhen it rings, they stop climbing. I think it tells them we are still here, and still keeping.");
        Add("base", "TOBIAS'S NOTE",
            "If you are reading this, you came through the gate.\n\nThe lamp needs five things. Oil. A mantle. A crank. The lens. The weight.\n\nNone of them are where I left them. I stopped trusting the island after the second night.\n\nWhatever you hear behind you, keep the lantern lit and keep moving.");
        Add("last", "THE LAST PAGE",
            "I had it wrong. The light does not keep them out.\n\nIt tells them where we are.\n\nFor three nights I let it go dark and nothing came. Tonight Margit and Wren are standing at the water.\n\nIf you light it now, I think they will all look up.");
        Add("marsh", "HALE'S LEDGER",
            "Nets came up empty. Then they came up full of lantern glass.\n\nFive fires on the boardwalk, lit at dusk, so the boats could find the channel. I stopped lighting them after the Marta Lise.\n\nThe marsh does not forgive an unlit path.");
        Add("beacons", "BOARDWALK RULES",
            "ALL FIVE FIRES, OR NONE.\n\nA boat that sees four will steer for the fifth. There is no fifth.\n\nThe channel to the wreck lies under the water until the last fire is lit.");
        Add("wreckcap", "CAPTAIN'S SLATE",
            "We hung forty lanterns so the shore could find us.\n\nThe shore found us.\n\nIf you take the bar from its hook, pry gently. Boards remember who nailed them.");
        Add("boarded", "NAILED FROM OUTSIDE",
            "Someone boarded this door from the outside, and not for the weather.\n\nThe oil is still in there.\n\nYou will want a bar for these nails.");
        Add("stones", "THE TIDE STONES",
            "Seven keep watch over what was buried here.\n\nThey do not like being looked away from. Turn their eyes inward, all of them, and the ground will give back what it was given.");
        Add("school1", "MISS ALDOUS'S REGISTER",
            "I stopped erasing the board after the wreck. The board keeps the roll now.\n\nThose who stayed. The one who carried the lamp. Those the sea kept.\n\nRead it left to right, the way the children were taught.");
        Add("school2", "WREN'S SLATE",
            "I told the tall ones my name.\n\nThey said it back.\n\nThey said it very nicely.");
        Add("hollow1", "FOREMAN'S ORDERS",
            "THE HOLLOW IS SEALED. After the second collapse nothing goes in without the iron key, and the iron key stays with the school, where nobody would think to look.\n\nIn the east gallery the lens case is dialled to the paint. Do not carry a light into the west chamber. The paint is shy.");
        Add("hollow2", "PAINTED IN THE DARK",
            "In the west chamber, in paint that only shows when the light is gone:\n\n3  -  8  -  1\n\nSomeone has gone over each stroke more than once.");
        Add("cannery1", "FOREMAN'S SAFE",
            "COUNTERWEIGHT, ONE. Locked in the office safe.\n\nThe combination is the dusk tide, the way it is pinned over the keeper's stove. Cullen wanted every clock on the island to agree with the water.");
        Add("cannery2", "TALLY SHEET",
            "Every tin has a name. We stopped writing them down after the crew did not come home.\n\nThe cans keep coming down the line anyway.");
        Add("lens", "LENS CASE",
            "FRESNEL LENS, FOURTH ORDER.\n\nHandle by the brass. Do not look through it after dark.\n\nWhat it shows is accurate.");
        Add("shrine", "CAIRN",
            "One stone for each night the lamp stayed lit.\n\nThere are not many stones.");
        Add("orchard", "ORCHARD POST",
            "The trees bear no fruit. They bear lanterns, and the lanterns are never lit.\n\nDo not pick them. Do not count them. The number changes.");
    }

    public static readonly string[] RadioLines =
    {
        "...this is Gull's End, calling anyone. The lamp is out. Say again, the lamp is out.",
        "...there are more of them tonight. They are standing very still. They are facing the light.",
        "...if you hear this, do not come up the path. Do not..."
    };

    public static string ItemName(string id)
    {
        switch (id)
        {
            case "lantern": return "LANTERN";
            case "gatekey": return "GATE KEY";
            case "cottagekey": return "COTTAGE KEY";
            case "towerkey": return "TOWER KEY";
            case "schoolkey": return "SCHOOL KEY";
            case "hollowkey": return "HOLLOW KEY";
            case "crowbar": return "CROWBAR";
            case "mantle": return "LAMP MANTLE";
            case "crank": return "LENS CRANK";
            case "oil": return "LAMP OIL";
            case "lens": return "FRESNEL LENS";
            case "weight": return "COUNTERWEIGHT";
            default: return id.ToUpperInvariant();
        }
    }
}
