using System;
using System.Collections.Generic;
using WhisperingWilds.Data;

namespace WhisperingWilds.Gameplay
{
    public enum CulinaryQuality
    {
        Simple = 0,
        Home = 1,
        Masterwork = 2
    }

    public enum CookingMethod
    {
        Steamed = 0,
        GriddleRoasted = 1,
        Simmered = 2,
        Tempered = 3,
        Brewed = 4
    }

    public sealed class CookingPrepDefinition
    {
        public string recipeId;
        public string resultItemId;
        public string titleEn;
        public string titleTa;
        public string step1En;
        public string step1Ta;
        public string step2En;
        public string step2Ta;
        public string step3En;
        public string step3Ta;
    }

    public sealed class CookingDishDefinition
    {
        public string recipeId;
        public string itemId;
        public CookingMethod method;
        public float requiredFuel;
        public float cookHours;        // Persistent in-game hours (~0.35 - 0.65h)
        public float realSimmerSeconds; // Gentle live PlayMode simmer duration (~8 - 14s)
        public float shelfLifeHours;   // Hours in carried satchel before spoiling
        public float hungerRestore;    // Satiety restore (0-100)
        public float warmthBoost;      // Immediate cold chill recovery (0-100)
        public string specialtyRegionId; // Extra +20% demand payout in this region
    }

    /// <summary>
    /// Static culinary rules, preparation pipelines, dish cooking times, shelf life, nutrition,
    /// and regional demand definitions for Phase 2 Cooking &amp; Food Production.
    /// </summary>
    public static class CookingCatalog
    {
        public const string RegionChennai = "chennai";
        public const string RegionThanjavur = "delta";
        public const string RegionPichavaram = "pichavaram";
        public const string RegionChettinad = "chettinad";
        public const string RegionNilgiris = "nilgiris";

        public const string HearthChennai = "cook_hearth_chennai";
        public const string HearthThanjavur = "cook_hearth_thanjavur";
        public const string HearthPichavaram = "cook_hearth_pichavaram";
        public const string HearthChettinad = "cook_hearth_chettinad";
        public const string HearthNilgiris = "cook_hearth_nilgiris";

        public const string PrepChennai = "cook_prep_chennai";
        public const string PrepThanjavur = "cook_prep_thanjavur";
        public const string PrepPichavaram = "cook_prep_pichavaram";
        public const string PrepChettinad = "cook_prep_chettinad";
        public const string PrepNilgiris = "cook_prep_nilgiris";

        public const string StorageThanjavur = "cook_storage_thanjavur";
        public const string StorageChennai = "cook_storage_chennai";
        public const string StoragePichavaram = "cook_storage_pichavaram";
        public const string StorageChettinad = "cook_storage_chettinad";
        public const string StorageNilgiris = "cook_storage_nilgiris";

        private static readonly Dictionary<string, CookingPrepDefinition> PrepDefs =
            new Dictionary<string, CookingPrepDefinition>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, CookingDishDefinition> DishByItemId =
            new Dictionary<string, CookingDishDefinition>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, CookingDishDefinition> DishByRecipeId =
            new Dictionary<string, CookingDishDefinition>(StringComparer.OrdinalIgnoreCase);

        static CookingCatalog()
        {
            RegisterPreps();
            RegisterDishes();
        }

        private static void RegisterPreps()
        {
            AddPrep(new CookingPrepDefinition
            {
                recipeId = CookingContent.RecipePrepBatter,
                resultItemId = CookingContent.PrepIdliDosaBatter,
                titleEn = "Idli-Dosa Batter",
                titleTa = "இட்லி-தோசை மாவு",
                step1En = "Wash & soak rice and urad dal",
                step1Ta = "அரிசி மற்றும் உளுந்தைக் கழுவி ஊறவை",
                step2En = "Grind on wet ammi stone",
                step2Ta = "அம்மியில் மென்மையாக அரை",
                step3En = "Mix & rest to aerate",
                step3Ta = "கலந்து புளிக்க வை"
            });

            AddPrep(new CookingPrepDefinition
            {
                recipeId = CookingContent.RecipePrepVeg,
                resultItemId = CookingContent.PrepChoppedVeg,
                titleEn = "Garden Vegetables",
                titleTa = "நாட்டுக் காய்கறி",
                step1En = "Wash vegetables in pot water",
                step1Ta = "காய்கறிகளை நீரில் கழுவு",
                step2En = "Peel & chop evenly",
                step2Ta = "தோல் சீவி நேர்த்தியாக நறுக்கு",
                step3En = "Set chopped platter ready",
                step3Ta = "நறுக்கிய காய்கறிகளைத் தட்டில் வை"
            });

            AddPrep(new CookingPrepDefinition
            {
                recipeId = CookingContent.RecipePrepMasala,
                resultItemId = CookingContent.PrepGroundMasala,
                titleEn = "Ammi Masala Paste",
                titleTa = "அம்மி மசாலா விழுது",
                step1En = "Measure roasted spices & tamarind",
                step1Ta = "வறுத்த மசாலா, புளியை அளந்து எடு",
                step2En = "Grind with ammi-kallu stone",
                step2Ta = "அம்மிக்கல்லில் நன்கு அரை",
                step3En = "Gather fragrant paste",
                step3Ta = "அரைத்த விழுதைக் கூட்டி எடு"
            });

            AddPrep(new CookingPrepDefinition
            {
                recipeId = CookingContent.RecipePrepSeafood,
                resultItemId = CookingContent.PrepCleanedSeafood,
                titleEn = "Spiced Seafood",
                titleTa = "மசாலா மீன்",
                step1En = "Wash & descale fresh catch",
                step1Ta = "புதிய மீனைக் கழுவிச் செதில் நீக்கு",
                step2En = "Score fillets cleanly",
                step2Ta = "துண்டுகளாக அரிந்து சுத்தம் செய்",
                step3En = "Marinate in sea salt & spice",
                step3Ta = "கடல் உப்பு, மசாலா தடவி ஊறவை"
            });
        }

        private static void RegisterDishes()
        {
            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookIdliSambar,
                itemId = CookingContent.DishIdliSambar,
                method = CookingMethod.Steamed,
                requiredFuel = 0.14f,
                cookHours = 0.40f,
                realSimmerSeconds = 8f,
                shelfLifeHours = 28f,
                hungerRestore = 46f,
                warmthBoost = 14f,
                specialtyRegionId = "chennai"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookNaatiDosa,
                itemId = CookingContent.DishNaatiDosa,
                method = CookingMethod.GriddleRoasted,
                requiredFuel = 0.14f,
                cookHours = 0.35f,
                realSimmerSeconds = 7f,
                shelfLifeHours = 26f,
                hungerRestore = 48f,
                warmthBoost = 12f,
                specialtyRegionId = "madurai"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookVenPongal,
                itemId = CookingContent.DishVenPongal,
                method = CookingMethod.Simmered,
                requiredFuel = 0.16f,
                cookHours = 0.50f,
                realSimmerSeconds = 9f,
                shelfLifeHours = 30f,
                hungerRestore = 56f,
                warmthBoost = 22f,
                specialtyRegionId = "delta"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookCurdRice,
                itemId = CookingContent.DishCurdRice,
                method = CookingMethod.Tempered,
                requiredFuel = 0.10f,
                cookHours = 0.35f,
                realSimmerSeconds = 7f,
                shelfLifeHours = 22f,
                hungerRestore = 42f,
                warmthBoost = 0f,
                specialtyRegionId = "delta"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookThanjavurMeal,
                itemId = CookingContent.DishThanjavurMeal,
                method = CookingMethod.Simmered,
                requiredFuel = 0.22f,
                cookHours = 0.65f,
                realSimmerSeconds = 11f,
                shelfLifeHours = 32f,
                hungerRestore = 78f,
                warmthBoost = 18f,
                specialtyRegionId = "delta"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookMeenKuzhambu,
                itemId = CookingContent.DishMeenKuzhambu,
                method = CookingMethod.Simmered,
                requiredFuel = 0.20f,
                cookHours = 0.60f,
                realSimmerSeconds = 10f,
                shelfLifeHours = 36f,
                hungerRestore = 68f,
                warmthBoost = 25f,
                specialtyRegionId = "pichavaram"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookPrawnRoast,
                itemId = CookingContent.DishPrawnRoast,
                method = CookingMethod.GriddleRoasted,
                requiredFuel = 0.18f,
                cookHours = 0.45f,
                realSimmerSeconds = 9f,
                shelfLifeHours = 34f,
                hungerRestore = 60f,
                warmthBoost = 24f,
                specialtyRegionId = "chettinad"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookEggMasala,
                itemId = CookingContent.DishEggMasala,
                method = CookingMethod.GriddleRoasted,
                requiredFuel = 0.12f,
                cookHours = 0.30f,
                realSimmerSeconds = 6f,
                shelfLifeHours = 24f,
                hungerRestore = 38f,
                warmthBoost = 15f,
                specialtyRegionId = "chennai"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookMasalaChai,
                itemId = CookingContent.DishMasalaChai,
                method = CookingMethod.Brewed,
                requiredFuel = 0.10f,
                cookHours = 0.25f,
                realSimmerSeconds = 6f,
                shelfLifeHours = 20f,
                hungerRestore = 18f,
                warmthBoost = 45f,
                specialtyRegionId = "nilgiris"
            });

            AddDish(new CookingDishDefinition
            {
                recipeId = CookingContent.RecipeCookPanchamirtham,
                itemId = CookingContent.DishPanchamirtham,
                method = CookingMethod.Simmered,
                requiredFuel = 0.12f,
                cookHours = 0.40f,
                realSimmerSeconds = 8f,
                shelfLifeHours = 48f,
                hungerRestore = 44f,
                warmthBoost = 10f,
                specialtyRegionId = "madurai"
            });
        }

        private static void AddPrep(CookingPrepDefinition def)
        {
            PrepDefs[def.recipeId] = def;
        }

        private static void AddDish(CookingDishDefinition def)
        {
            DishByItemId[def.itemId] = def;
            DishByRecipeId[def.recipeId] = def;
        }

        public static CookingPrepDefinition GetPrep(string recipeId) =>
            !string.IsNullOrEmpty(recipeId) && PrepDefs.TryGetValue(recipeId, out var def) ? def : null;

        public static CookingDishDefinition GetDishByItem(string itemId) =>
            !string.IsNullOrEmpty(itemId) && DishByItemId.TryGetValue(itemId, out var def) ? def : null;

        public static CookingDishDefinition GetDishByRecipe(string recipeId) =>
            !string.IsNullOrEmpty(recipeId) && DishByRecipeId.TryGetValue(recipeId, out var def) ? def : null;

        public static string NormalizeRegionId(string regionId)
        {
            if (string.IsNullOrWhiteSpace(regionId)) return string.Empty;
            if (string.Equals(regionId, "thanjavur", StringComparison.OrdinalIgnoreCase)) return "delta";
            if (string.Equals(regionId, "chettinad_mansion", StringComparison.OrdinalIgnoreCase)) return "chettinad";
            if (string.Equals(regionId, "mamallapuram_shore", StringComparison.OrdinalIgnoreCase)) return "mamallapuram";
            if (string.Equals(regionId, "madurai_meenakshi", StringComparison.OrdinalIgnoreCase)) return "madurai";
            if (string.Equals(regionId, "nilgiris_sanctuary", StringComparison.OrdinalIgnoreCase)) return "nilgiris";
            if (string.Equals(regionId, "pichavaram_wetlands", StringComparison.OrdinalIgnoreCase)) return "pichavaram";
            return regionId.Trim().ToLowerInvariant();
        }

        public static float QualityMultiplier(CulinaryQuality quality)
        {
            return quality switch
            {
                CulinaryQuality.Simple => 0.85f,
                CulinaryQuality.Masterwork => 1.35f,
                _ => 1.0f
            };
        }

        public static string QualityLabelKey(CulinaryQuality quality)
        {
            return quality switch
            {
                CulinaryQuality.Simple => "cooking.quality.simple",
                CulinaryQuality.Masterwork => "cooking.quality.masterwork",
                _ => "cooking.quality.home"
            };
        }

        public static string QualityFallback(CulinaryQuality quality)
        {
            return quality switch
            {
                CulinaryQuality.Simple => "Rustic",
                CulinaryQuality.Masterwork => "Masterwork",
                _ => "Home-Style"
            };
        }

        public static bool IsSpoiled(float freshness) => freshness <= 0.02f;
        public static bool IsStale(float freshness) => freshness > 0.02f && freshness < 0.40f;
    }
}
