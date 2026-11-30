namespace TDTS.UI
{
    /// <summary>
    /// The notes and broadcasts players find by clicking things in the bunker room (RoomProps).
    /// Placeholder lore: the writing team can rewrite any of it here without touching the room code.
    /// The story it hints at: the sun sets for the last time at sundown on the tenth day, the shelters
    /// seal, and there's never enough room.
    /// </summary>
    public static class RoomLore
    {
        public enum Style { Paper, Radio, Newspaper }

        public struct Note
        {
            public string id, title, body;
            public Style style;
            public Note(string id, Style style, string title, string body) { this.id = id; this.style = style; this.title = title; this.body = body; }
        }

        // One entry per thing to find; the radio cycles through its broadcasts
        public static readonly Note Map = new Note("map", Style.Paper, "EVACUATION ROUTE · SECTOR 4",
            "Bunker 12 is circled in red. Every road out of town has been crossed out in somebody's pencil.\n\nIn the margin, pressed hard enough to tear: \"the bridge is gone. go through the mill. DON'T stop at the mill.\"");

        public static readonly Note GasMask = new Note("mask", Style.Paper, "GAS MASK",
            "The filter is three years past its date. Inside the strap, a name tag:\n\n\"PROPERTY OF D. ALVAREZ.\nIF FOUND, I DIDN'T MAKE IT.\"");

        public static readonly Note Tally = new Note("tally", Style.Paper, "SCRATCHED INTO THE WALL",
            "Forty-seven marks, in groups of five. The last ones are shaky.\n\nUnderneath, smaller: \"they said ten days. they said that last time too.\"");

        public static readonly Note Photo = new Note("photo", Style.Paper, "A PHOTOGRAPH",
            "A family on a beach, the sun high and white behind them. Four people, squinting, laughing.\n\nSomeone has circled two of them in pen.");

        public static readonly Note Rules = new Note("rules", Style.Paper, "BUNKER 12 · OCCUPANCY RULES",
            "1. Capacity: TWO (2).\n2. The hatch seals at sundown. It does not reopen.\n3. Bring your own supplies.\n4. Keys are not transferable.\n5. Do not open the hatch for anyone.\n    Anyone.");

        public static readonly Note FirstAid = new Note("firstaid", Style.Paper, "FIRST AID KIT",
            "Empty, apart from one bandage and a folded note:\n\n\"sorry. you'd have done the same.\"");

        public static readonly Note Paper = new Note("paper", Style.Newspaper, "TEN DAYS.",
            "Officials confirm the light will fail at sundown on the tenth day. Public shelters to seal at dusk. Lottery for remaining places \"under review\".\n\nALSO INSIDE: Depot rations gone by noon · Crowds at the river · Mayor: \"Stay calm, stay home\" · Storm warning for the eastern ridge");

        public static readonly Note Tins = new Note("tins", Style.Paper, "THREE TINS",
            "The labels are long gone. One of them rattles.\n\nYou decide not to think about that.");

        // Things painted in the v3 room
        public static readonly Note Sign = new Note("sign", Style.Paper, "BAWAL ANG PANG-TATLO!",
            "\"No third person!\" in red paint, nailed up crooked.\n\nSomeone has scratched a tally under it: three marks, then two of them crossed out.");

        public static readonly Note Poster = new Note("poster", Style.Paper, "MANATILI SA LOOB · SILONG SHELTERS",
            "\"Stay inside!\" The Silong sun grins down at you, thumbs up.\n\nThe small print at the bottom: Silong Shelters accepts no responsibility for occupants who open the hatch after sundown.");

        public static readonly Note Clock = new Note("clock", Style.Paper, "THE CLOCK",
            "It ticks loudly. Too loudly. Someone has painted a red line at the twelve.\n\nYou try not to look at it. You look at it.");

        public static readonly Note Tv = new Note("tv", Style.Radio, "CHANNEL 7 · NO SIGNAL",
            "...SUNDOWN SA... SA IKASAMPUNG ARAW... MANATILI SA LOOB... ANG MGA SILUNGAN AY ISASARA SA PAGLUBOG NG ARAW... MANATILI SA LO—");

        public static readonly Note Drawing = new Note("drawing", Style.Paper, "A CHILD'S DRAWING",
            "Crayon mountains, a big orange sun and two stick people holding hands.\n\nOn the back, in an adult's writing: \"for when we get out.\"");

        public static readonly Note Sun = new Note("sun", Style.Paper, "THE WINDOW",
            "It's lower than yesterday.\n\nIt's always lower than yesterday.");

        public static readonly Note Candle = new Note("candle", Style.Paper, "A CANDLE STUB",
            "Somebody has scratched lines down the side to mark the hours. There are nine left.\n\nIt was lit before you got here.");

        public static readonly Note Rondo = new Note("rondo", Style.Paper, "THE RONDO",
            "Bolted to the wall with more bolts than it needs. The paint on the wedges is hand-done: PURGE, TORNADO, OUTBREAK, PEACE.\n\nFrom the sixth morning, somebody spins it. Nobody remembers agreeing to that.");

        // Hidden ones
        public static readonly Note Mouse = new Note("mouse", Style.Paper, "A MOUSE HOLE",
            "Something small and quick bolts across the floor.\n\nEven the mice are looking for a way down.");

        public static readonly Note Lamp = new Note("lamp", Style.Paper, "THE LAMP",
            "It swings, and keeps swinging longer than it should.\n\nSomewhere above you, something heavy shifts. Then nothing.");

        public static readonly Note[] Radio =
        {
            new Note("radio", Style.Radio, "EMERGENCY BROADCAST · 87.9 FM",
                "...THIS IS THE EMERGENCY BROADCAST SYSTEM. THE SUN WILL SET ON THE TENTH DAY AND IT WILL NOT RISE. PROCEED TO YOUR ASSIGNED SHELTER. SHELTERS SEAL AT SUNDOWN. DO NOT—"),
            new Note("radio", Style.Radio, "WEATHER SERVICE · 87.9 FM",
                "...storms building along the eastern ridge. Winds above two hundred. If you can see the funnel, you are already too close..."),
            new Note("radio", Style.Radio, "UNKNOWN STATION · 91.3 FM",
                "...if anyone can hear this, Shelter 9 is full. Do not come to Shelter 9. We will not open the door. I'm sorry. I repeat, Shelter 9 is—"),
            new Note("radio", Style.Radio, "· · · STATIC · · ·",
                "...hold on... it's... it's beautiful, actually. The sky. Nobody tells you it's going to be beautiful..."),
        };

        /// <summary>Every note that counts toward "notes found".</summary>
        public static readonly string[] All = { "radio", "mask", "photo", "rules", "firstaid", "paper", "tins", "sun", "candle", "mouse", "lamp", "rondo", "sign", "poster", "clock", "tv", "drawing" };
    }
}
