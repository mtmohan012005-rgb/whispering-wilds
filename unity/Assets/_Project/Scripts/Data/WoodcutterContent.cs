using System;
using System.Collections.Generic;
using WhisperingWilds.Data;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Stable identifiers for Phase 1C Woodcutter occupation tools, care supplies,
    /// raw harvested logs, processed timber, and sawmill recipes. Registered in
    /// <see cref="GameDataCatalog"/> so saves resolve purely by item/recipe ids.
    /// </summary>
    public static class WoodcutterContent
    {
        // ---- Tools & Care Supplies ----------------------------------------
        public const string ToolBillhook = "tool_billhook";
        public const string ToolIronAxe = "tool_iron_axe";
        public const string Whetstone = "wood_whetstone";
        public const string ResinGrip = "wood_resin_grip";

        // ---- Harvested Raw Logs -------------------------------------------
        public const string LogFuelwood = "log_fuelwood";
        public const string LogBamboo = "log_bamboo";
        public const string LogTeak = "log_teak";
        public const string LogVengai = "log_vengai";

        // ---- Processed Timber ---------------------------------------------
        public const string TimberFirewoodBundle = "timber_firewood_bundle";
        public const string TimberBambooPoles = "timber_bamboo_poles";
        public const string TimberTeakPlank = "timber_teak_plank";
        public const string TimberVengaiBeam = "timber_vengai_beam";

        // ---- Sawmill Recipes ----------------------------------------------
        public const string RecipeSplitFirewood = "recipe_split_firewood";
        public const string RecipeLashBamboo = "recipe_lash_bamboo";
        public const string RecipePlaneTeak = "recipe_plane_teak";
        public const string RecipeDressVengai = "recipe_dress_vengai";

        private static bool initialized;

        private static readonly string[] OrderedToolIds =
        {
            ToolBillhook,
            ToolIronAxe
        };

        private static readonly string[] OrderedProcessRecipeIds =
        {
            RecipeSplitFirewood,
            RecipeLashBamboo,
            RecipePlaneTeak,
            RecipeDressVengai
        };

        private static readonly HashSet<string> LogIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            LogFuelwood, LogBamboo, LogTeak, LogVengai
        };

        private static readonly HashSet<string> ProcessedTimberIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            TimberFirewoodBundle, TimberBambooPoles, TimberTeakPlank, TimberVengaiBeam
        };

        public static bool IsInitialized => initialized;

        public static void EnsureInitialized()
        {
            if (initialized && GameDataCatalog.GetItem(ToolBillhook) != null && GameDataCatalog.GetRecipe(RecipeSplitFirewood) != null)
            {
                return;
            }
            initialized = true;

            RegisterToolsAndSupplies();
            RegisterLogs();
            RegisterProcessedTimber();
            RegisterSawmillRecipes();
        }

        public static bool IsTool(string itemId) =>
            !string.IsNullOrEmpty(itemId) &&
            (string.Equals(itemId, ToolBillhook, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(itemId, ToolIronAxe, StringComparison.OrdinalIgnoreCase));

        public static bool IsRawLog(string itemId) => !string.IsNullOrEmpty(itemId) && LogIds.Contains(itemId);
        public static bool IsProcessedTimber(string itemId) => !string.IsNullOrEmpty(itemId) && ProcessedTimberIds.Contains(itemId);
        public static bool IsSellableTimber(string itemId) => IsRawLog(itemId) || IsProcessedTimber(itemId);

        public static IReadOnlyList<string> GetOrderedToolIds() => OrderedToolIds;
        public static IReadOnlyList<string> GetOrderedProcessRecipeIds() => OrderedProcessRecipeIds;

        private static void RegisterToolsAndSupplies()
        {
            GameDataCatalog.RegisterItem(
                ToolBillhook,
                "Forest Billhook", "காட்டு வெட்டுக்கத்தி",
                "Traditional curved Tamil hill billhook for clearing fuelwood, bamboo, and young timber.",
                "விறகு, மூங்கில் மற்றும் சிறு மரங்களை வெட்டப் பயன்படும் பாரம்பரிய வளைந்த வெட்டுக்கத்தி.",
                ItemCategory.Tool, baseValue: 45, maxStack: 1, weightKg: 0.9f);

            GameDataCatalog.RegisterItem(
                ToolIronAxe,
                "Iron Woodcutting Axe", "இரும்பு கோடரி",
                "Heavy forged felling axe capable of cleaving dense shola teak and seasoned vengai trunks cleanly.",
                "அடர்ந்த தேக்கு மற்றும் வேங்கை மரங்களை எளிதில் வெட்டக்கூடிய உறுதியான இரும்பு கோடரி.",
                ItemCategory.Tool, baseValue: 110, maxStack: 1, weightKg: 1.8f);

            GameDataCatalog.RegisterItem(
                Whetstone,
                "Silica Whetstone", "சாணைக்கல்",
                "Coarse river whetstone that restores a dull billhook or felling axe to a clean cutting edge.",
                "மழுங்கிய வெட்டுக்கத்தி அல்லது கோடரியின் கூர்மையை மீட்டெடுக்கும் ஆற்றுச் சாணைக்கல்.",
                ItemCategory.Material, baseValue: 16, maxStack: 10, weightKg: 0.35f);

            GameDataCatalog.RegisterItem(
                ResinGrip,
                "Pine Resin Grip", "பிசின் கைப்பிடி",
                "Water-repellent resin balm that keeps axe handles steady during monsoon storms and heavy wind.",
                "மழைக்காலம் மற்றும் பலத்த காற்றில் கோடரிப் பிடி நழுவாமல் காக்கும் பிசின் தைலம்.",
                ItemCategory.Material, baseValue: 18, maxStack: 10, weightKg: 0.25f);
        }

        private static void RegisterLogs()
        {
            GameDataCatalog.RegisterItem(
                LogFuelwood,
                "Dry Scrub Fuelwood", "விறகுக் கட்டை",
                "Bundled dry scrubwood cut cleanly from fast-recovering hillside coppice.",
                "விரைந்து துளிர்க்கும் மலைப் புதர்மரங்களிலிருந்து வெட்டப்பட்ட உலர்ந்த விறகுக் கட்டை.",
                ItemCategory.Material, baseValue: 16, maxStack: 20, weightKg: 0.8f);

            GameDataCatalog.RegisterItem(
                LogBamboo,
                "Hill Bamboo Culm", "மலை மூங்கில்",
                "Strong hollow montane bamboo prized for ladders, poles, and rain-shelter frames.",
                "ஏணிகள், கம்புகள் மற்றும் மழைக் கூரைகளுக்குப் பயன்படும் உறுதியான மலை மூங்கில்.",
                ItemCategory.Material, baseValue: 20, maxStack: 20, weightKg: 0.6f);

            GameDataCatalog.RegisterItem(
                LogTeak,
                "Shola Teak Log", "தேக்கு மரம்",
                "Dense golden-brown teak timber seasoned in the Western Ghats slopes.",
                "மேற்குத் தொடர்ச்சி மலைச் சரிவுகளில் வளர்ந்த உறுதியான பொன்னிறத் தேக்கு மரம்.",
                ItemCategory.Material, baseValue: 42, maxStack: 15, weightKg: 1.2f);

            GameDataCatalog.RegisterItem(
                LogVengai,
                "Heartwood Vengai Log", "வேங்கை மரம்",
                "Prized deep-red vengai hardwood harvested sparingly from mature hill trunks.",
                "முதிர்ந்த மலை மரங்களிலிருந்து கவனமாக அறுவடை செய்யப்படும் மதிப்புமிக்க வேங்கை மரம்.",
                ItemCategory.Material, baseValue: 56, maxStack: 12, weightKg: 1.4f);
        }

        private static void RegisterProcessedTimber()
        {
            GameDataCatalog.RegisterItem(
                TimberFirewoodBundle,
                "Split Firewood Bundle", "பிளந்த விறகு கட்டு",
                "Seasoned and tightly lashed hearth firewood ready for village hearths and trade depots.",
                "உலர்த்தி நேர்த்தியாகக் கட்டப்பட்ட அடுப்பு விறகு கட்டு; விற்பனைக்குத் தயார்.",
                ItemCategory.Material, baseValue: 38, maxStack: 20, weightKg: 1.2f);

            GameDataCatalog.RegisterItem(
                TimberBambooPoles,
                "Lashed Bamboo Poles", "கட்டப்பட்ட மூங்கில் கம்புகள்",
                "Trimmed and bundled structural bamboo poles shaped at the forest sawhorse.",
                "பட்டை நீக்கி அளவாகக் கட்டப்பட்ட கட்டுமான மூங்கில் கம்புகள்.",
                ItemCategory.Material, baseValue: 48, maxStack: 20, weightKg: 1.0f);

            GameDataCatalog.RegisterItem(
                TimberTeakPlank,
                "Planed Teak Plank", "தேக்குப் பலகை",
                "Smoothly sawn teak carpentry planks suited for carts, boats, and doors.",
                "வண்டிகள், படகுகள் மற்றும் கதவுகளுக்கு ஏற்றவாறு அறுத்த நேர்த்தியான தேக்குப் பலகை.",
                ItemCategory.Material, baseValue: 96, maxStack: 15, weightKg: 1.8f);

            GameDataCatalog.RegisterItem(
                TimberVengaiBeam,
                "Dressed Vengai Beam", "வேங்கை உத்திரம்",
                "Master-hewn vengai structural beam prized by temple and manor builders across Tamil Nadu.",
                "கோயில் மற்றும் மாளிகைக் கட்டுமானத்தில் பெரிதும் விரும்பப்படும் வேங்கை மர உத்திரம்.",
                ItemCategory.Material, baseValue: 130, maxStack: 12, weightKg: 2.2f);
        }

        private static void RegisterSawmillRecipes()
        {
            GameDataCatalog.RegisterRecipe(
                RecipeSplitFirewood,
                "Split Firewood Bundle", "விறகு கட்டு பிளத்தல்",
                "Split and bind dry scrubwood logs into hearth firewood bundles.",
                "உலர்ந்த விறகுக் கட்டைகளைப் பிளந்து அடுப்பு விறகுக் கட்டாகக் கட்டவும்.",
                TimberFirewoodBundle, 1,
                new[] { (LogFuelwood, 2) });

            GameDataCatalog.RegisterRecipe(
                RecipeLashBamboo,
                "Lash Bamboo Poles", "மூங்கில் கம்பு கட்டுதல்",
                "Trim and lash montane bamboo culms into structural building poles.",
                "மலை மூங்கில்களை நேர்த்தியாகச் செதுக்கி கட்டுமானக் கம்புகளாகக் கட்டவும்.",
                TimberBambooPoles, 1,
                new[] { (LogBamboo, 2) });

            GameDataCatalog.RegisterRecipe(
                RecipePlaneTeak,
                "Plane Teak Plank", "தேக்குப் பலகை அறுத்தல்",
                "Saw shola teak logs into smooth joinery planks.",
                "சோலை தேக்கு மரக்கட்டைகளை மென்மையான பலகைகளாக அறுக்கவும்.",
                TimberTeakPlank, 1,
                new[] { (LogTeak, 2) });

            GameDataCatalog.RegisterRecipe(
                RecipeDressVengai,
                "Dress Vengai Beam", "வேங்கை உத்திரம் செதுக்கல்",
                "Hew prized vengai hardwood logs into heavy temple and manor beams.",
                "மதிப்புமிக்க வேங்கை மரக்கட்டைகளை உறுதியான உத்திரங்களாகச் செதுக்கவும்.",
                TimberVengaiBeam, 1,
                new[] { (LogVengai, 2) });
        }
    }
}
