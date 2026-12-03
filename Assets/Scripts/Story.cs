using System.Collections.Generic;

public class NoteData
{
    public string Id, Title, Body;
    public NoteData(string id, string title, string body) { Id = id; Title = title; Body = body; }
}

// All readable text. Keep it short, specific, and quiet.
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
            "Pinned over the stove. Every high water is circled in red pencil.\n\nUnderneath, in a child's handwriting:\n\nTHEY COME UP WITH THE WATER.");
        Add("sign", "KEEPERS' ROW",
            "Chapel, east.\nKeeper's cottage, west.\nBoathouse, down the cliff steps.\nThe Light, north.\n\nScratched below, newer than the paint:\n\nDo not stand at the crossing.");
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
            "If you are reading this, you came through the gate.\n\nClimb. The oil is in the boathouse. The mantle is in the attic. The crank is in the bell tower.\n\nWhatever you hear on the stairs, keep the lantern lit and keep climbing.");
        Add("last", "THE LAST PAGE",
            "I had it wrong. The light does not keep them out.\n\nIt tells them where we are.\n\nFor three nights I let it go dark and nothing came. Tonight Margit and Wren are standing at the water.\n\nIf you light it now, I think they will all look up.");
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
            case "mantle": return "LAMP MANTLE";
            case "crank": return "LENS CRANK";
            case "oil": return "LAMP OIL";
            default: return id.ToUpperInvariant();
        }
    }
}
