namespace Atelier.V2
{
    public readonly struct HelpGuideRow
    {
        public readonly string title,action,result;
        public HelpGuideRow(string title,string action,string result){this.title=title;this.action=action;this.result=result;}
    }

    // This is a reference sheet. Opening it never marks any learning action complete.
    public static class HelpGuideCopy
    {
        public const float StartY=174,RowPitch=108,TitleWidth=132,TitleHeight=46,TitleSize=29;
        public const float BodyWidth=798,ActionHeight=42,ActionSize=25,ResultHeight=60,ResultSize=20;
        public const float RecommendationWidth=998,RecommendationHeight=42,RecommendationSize=26;
        public const float RecommendationDetailHeight=38,RecommendationDetailSize=22;
        public static readonly HelpGuideRow[] Cultivation={
            new HelpGuideRow("Read","Click a young plant to open its profile",
                "Choose a specimen in the nursery or furniture gallery.\nRead its profile before watering. Right click to return."),
            new HelpGuideRow("Water","Take the can → aim and hold left for 4 seconds",
                "Read the profile first. Release when fully watered.\nRight click to put it away. First pickup unlocks Q."),
            new HelpGuideRow("Grow","Take the hourglass → aim and scroll forward",
                "Water first. Grow to maturity before collecting.\nScroll back to rewind. After pickup, aim away and press E to recall."),
            new HelpGuideRow("Collect","Put the tool away → hold the mature specimen",
                "Keep holding, aim at the collection tray, then release.\nOnce collected, middle click to open the library.")
        };
    }
}
