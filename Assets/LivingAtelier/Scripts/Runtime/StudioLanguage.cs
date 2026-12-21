using System;
using System.IO;
using Newtonsoft.Json;

namespace Atelier
{
    // Display names are independent of the stable IDs written to existing designs.
    public static class StudioLanguage
    {
        public static string ModeName(Mode mode)
        {
            switch(mode)
            {
                case Mode.Explore: return "Explore";
                case Mode.Inspect: return "Inspect";
                case Mode.Library: return "Design Library";
                case Mode.Arrange: return "Arrange";
                case Mode.Environment: return "Environment";
                case Mode.Review: return "Showcase";
                default: return "Main Menu";
            }
        }
        public static string Finish(string id)
        {
            switch(id)
            {
                case "Smoked": return "Smoked";
                case "Chalk": return "Chalk";
                default: return "Natural";
            }
        }
        public static string Stage(GrowthStage stage)
        {
            switch(stage)
            {
                case GrowthStage.Developing: return "Developing";
                case GrowthStage.Mature: return "Mature";
                default: return "Seedling";
            }
        }
        public static string Socket(string id)
        {
            switch(id)
            {
                case "Court-West": return "West courtyard planter";
                case "Court-South": return "South courtyard planter";
                case "Court-East": return "East courtyard planter";
                default: return StudioRules.SocketIndex(id,out int index) ? $"Furniture planter {index + 1}" : "Planting position";
            }
        }
        public static string FileProblem(Exception error)
        {
            if(error is InvalidDataException)return "The design file contains invalid or incompatible data. Your current design is kept.";
            if(error is FileNotFoundException || error is DirectoryNotFoundException)return "Save file not found. Save a design before loading.";
            if(error is UnauthorizedAccessException)return "This folder is not accessible.";
            if(error is JsonException || error is ArgumentException)return "The save file could not be read. Your current design is kept.";
            if(error is IOException)return "File access failed. Check free disk space and whether the file is in use.";
            return "The action could not be completed. Please try again.";
        }
    }
}
