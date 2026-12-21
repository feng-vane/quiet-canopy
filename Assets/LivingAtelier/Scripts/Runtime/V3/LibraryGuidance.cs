namespace Atelier.V2
{
    public enum LibraryEntryStatus { Ready, Rewound, MatureUncollected, GrowBeforeCollection, Unfolding, WorkshopOnly, WorkshopLocked, LegacyPlanting }

    public struct LibraryEntryContext
    {
        public bool cultivated,workshopSample,workshopUnlocked,legacyHybrid;
        public bool earned,canTake,mature,wasMature;
    }

    public struct LibraryEmptyCopy
    {
        public string title,action,detail;
        public LibraryEmptyCopy(string title,string action,string detail){this.title=title;this.action=action;this.detail=detail;}
    }

    public static class LibraryGuidance
    {
        public static LibraryEntryStatus Status(LibraryEntryContext s)
        {
            // A nursery sample remains workshop-only even if another accession is mature.
            if(s.workshopSample)return s.workshopUnlocked?LibraryEntryStatus.WorkshopOnly:LibraryEntryStatus.WorkshopLocked;
            if(s.legacyHybrid)return s.workshopUnlocked?LibraryEntryStatus.LegacyPlanting:LibraryEntryStatus.WorkshopLocked;
            if(!s.cultivated)return LibraryEntryStatus.Ready;
            if(!s.earned)return s.mature?LibraryEntryStatus.MatureUncollected:LibraryEntryStatus.GrowBeforeCollection;
            // A certified workshop sample or reserved mature instance can be available even
            // when the gallery's original plant has been rewound. Respect actual eligibility.
            if(s.canTake)return LibraryEntryStatus.Ready;
            if(s.mature)return LibraryEntryStatus.Unfolding;
            return s.wasMature?LibraryEntryStatus.Rewound:LibraryEntryStatus.GrowBeforeCollection;
        }

        public static string Label(LibraryEntryStatus state)
        {
            switch(state)
            {
                case LibraryEntryStatus.Rewound:return "Rewound: grow with hourglass";
                case LibraryEntryStatus.MatureUncollected:return "Mature: collect at the exhibit";
                case LibraryEntryStatus.GrowBeforeCollection:return "Grow the exhibit, then collect";
                case LibraryEntryStatus.Unfolding:return "Wait for leaves to fully open";
                case LibraryEntryStatus.WorkshopOnly:return "Growing sample: workshop only";
                case LibraryEntryStatus.WorkshopLocked:return "Finish room 3 to unlock workshop";
                case LibraryEntryStatus.LegacyPlanting:return "Legacy piece: plant in workshop";
                default:return "Drag out to place";
            }
        }

        public static LibraryEmptyCopy Empty(CatalogueWing category,bool cultivation)
        {
            const string after="Once collected, middle click to return. Hold a model to drag it out.";
            if(category==CatalogueWing.Botanical)
                return new LibraryEmptyCopy("No plants collected yet",cultivation?
                    "Visit the west nursery. Click a young plant to read its archive.\nWater it, grow it with the hourglass, then hold to collect.":
                    "Hold a plant in the exhibition area.\nKeep holding, aim at the collection box, then release.",after);
            if(category==CatalogueWing.Hybrid)
                return new LibraryEmptyCopy("No living furniture collected yet",cultivation?
                    "Visit the living furniture area. Click a piece to read its archive.\nWater it and grow its leaves, then hold the piece to collect.":
                    "Hold a piece in the living furniture area.\nKeep holding, aim at the collection box, then release.",after);
            return new LibraryEmptyCopy("No furniture collected yet",
                "Visit the furniture area and hold a piece you like.\nKeep holding, aim at the collection box, then release.",after);
        }
    }

    // Dimensions include AtelierSC's ~1.45x CJK line height, plus separate title/status rows.
    public static class LibraryTypography
    {
        public const float TileWidth=318,TitleY=490,TitleHeight=46,TitleSize=30;
        public const float StatusY=540,StatusHeight=30,StatusSize=18;
        public const float PageY=584,PageHeight=50;
        public const float EmptyWidth=952,EmptyTitleY=294,EmptyTitleHeight=54,EmptyTitleSize=30;
        public const float EmptyActionY=363,EmptyActionHeight=92,EmptyActionSize=25;
        public const float EmptyDetailY=482,EmptyDetailHeight=48,EmptyDetailSize=22;
    }
}
