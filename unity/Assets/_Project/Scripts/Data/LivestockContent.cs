using System;
using System.Collections.Generic;
using WhisperingWilds.Data;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Authoritative code-defined catalog of Phase 1E Tamil Nadu Livestock & Dairy items and recipes:
    /// cattle fodder, poultry grain, Siddha herbal tonic, brass milk pail, Kangayam/Buffalo/Goat
    /// milk, country eggs, shed manure, and traditional churned curd/butter/ghee + farm compost.
    /// </summary>
    public static class LivestockContent
    {
        // Utensils, Feed & Care Supplies
        public const string MilkPail = "livestock_milk_pail";
        public const string FodderBundle = "livestock_fodder_bundle";
        public const string PoultryGrain = "livestock_poultry_grain";
        public const string HerbalTonic = "livestock_herbal_tonic";

        // Raw Livestock Produce
        public const string FreshMilk = "dairy_fresh_milk";
        public const string BuffaloMilk = "dairy_buffalo_milk";
        public const string GoatMilk = "dairy_goat_milk";
        public const string CountryEggs = "livestock_country_eggs";
        public const string ShedManure = "livestock_manure";

        // Value-Added Dairy & Compost Goods
        public const string ClayPotCurd = "dairy_curd";
        public const string ChurnedButter = "dairy_butter";
        public const string GoldenGhee = "dairy_ghee";

        // Dairy Churn & Compost Recipes
        public const string RecipeFermentCurd = "recipe_ferment_curd";
        public const string RecipeChurnButter = "recipe_churn_butter";
        public const string RecipeSimmerGhee = "recipe_simmer_ghee";
        public const string RecipeShedCompost = "recipe_shed_compost";

        private static bool initialized;

        private static readonly List<string> OrderedDairyRecipeIds = new List<string>
        {
            RecipeFermentCurd,
            RecipeChurnButter,
            RecipeSimmerGhee,
            RecipeShedCompost
        };

        private static readonly HashSet<string> DairyProduceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            FreshMilk,
            BuffaloMilk,
            GoatMilk,
            CountryEggs,
            ShedManure,
            ClayPotCurd,
            ChurnedButter,
            GoldenGhee
        };

        public static bool IsInitialized => initialized;

        public static IReadOnlyList<string> GetOrderedDairyRecipeIds() => OrderedDairyRecipeIds;

        public static bool IsLivestockProduce(string itemId) =>
            !string.IsNullOrEmpty(itemId) && DairyProduceIds.Contains(itemId);

        public static void EnsureInitialized()
        {
            FarmContent.EnsureInitialized();
            if (initialized && GameDataCatalog.GetItem(MilkPail) != null) return;
            initialized = true;

            RegisterSupplies();
            RegisterRawProduce();
            RegisterProcessedDairy();
            RegisterDairyRecipes();
        }

        private static void RegisterSupplies()
        {
            GameDataCatalog.RegisterItem(
                MilkPail,
                "Brass Milk Kudam", "பித்தளை பால் குடம்",
                "Traditional heavy-necked brass milk vessel kept clean for morning and evening milking.",
                "காலை மற்றும் மாலை பால் கறவைக்காகச் சுத்தமாகப் பராமரிக்கப்படும் பாரம்பரிய பித்தளைப் பால் குடம்.",
                ItemCategory.Tool, baseValue: 55, maxStack: 2, weightKg: 1.4f);

            GameDataCatalog.RegisterItem(
                FodderBundle,
                "Paddy Straw & Green Fodder", "வைக்கோல் மற்றும் பசுந்தீவனம்",
                "Sun-cured samba paddy straw bundled with fresh Napier grass for cattle and village goats.",
                "பசு, எருமை மற்றும் ஆடுகளுக்கான சாம்பா வைக்கோல் மற்றும் பசுந்தீவனக் கட்டு.",
                ItemCategory.Material, baseValue: 10, maxStack: 40, weightKg: 1.2f);

            GameDataCatalog.RegisterItem(
                PoultryGrain,
                "Broken Rice & Millet Feed", "குருணைத் தீவனம்",
                "Sieved paddy grit, sorghum, and pearl millet scatter fed to courtyard country hens.",
                "நாட்டுக்கோழிகளுக்குத் தூவும் உடைத்த அரிசி, சோளம் மற்றும் கம்பு தீவனம்.",
                ItemCategory.Material, baseValue: 8, maxStack: 40, weightKg: 0.4f);

            GameDataCatalog.RegisterItem(
                HerbalTonic,
                "Siddha Herbal Shed Tonic", "மூலிகை கால்நடை மருந்து",
                "Warm turmeric, fenugreek, and pepper decoction that restores monsoon-chilled or heat-stressed livestock.",
                "மழைக்குளிர் அல்லது வெப்ப அயர்ச்சியால் வாடும் கால்நடைகளைக் குணப்படுத்தும் மஞ்சள், வெந்தயம், மிளகு மருந்து.",
                ItemCategory.Material, baseValue: 22, maxStack: 20, weightKg: 0.3f);
        }

        private static void RegisterRawProduce()
        {
            GameDataCatalog.RegisterItem(
                FreshMilk,
                "Fresh Kangayam Milk", "பசும்பால்",
                "Warm frothy milk drawn from hardy Kangayam cows at the Thanjavur cattle shed.",
                "தஞ்சாவூர் மாட்டுத் தொழுவத்தில் உள்ள காங்கேயம் பசுக்களிடம் கறந்த சுவையான பசும்பால்.",
                ItemCategory.Consumable, baseValue: 26, maxStack: 24, weightKg: 0.5f,
                consumable: true, staminaRestore: 14f, hydrationRestore: 22f);

            GameDataCatalog.RegisterItem(
                BuffaloMilk,
                "Rich Buffalo Milk", "எருமைப் பால்",
                "Creamy high-butterfat buffalo milk prized for clay-pot curd and hand-churned ghee.",
                "மண்பானைத் தயிருக்கும் நெய் காய்ச்சுவதற்கும் சிறந்த அடர்த்தியான எருமைப் பால்.",
                ItemCategory.Consumable, baseValue: 32, maxStack: 24, weightKg: 0.55f,
                consumable: true, staminaRestore: 18f, hydrationRestore: 20f);

            GameDataCatalog.RegisterItem(
                GoatMilk,
                "Village Goat Milk", "ஆட்டுப் பால்",
                "Nourishing light milk collected from Kodiyadu browse goats in the village paddock.",
                "கிராமப்புறக் கொடியாடு பட்டியிலிருந்து கறக்கப்பட்ட சத்தான ஆட்டுப் பால்.",
                ItemCategory.Consumable, baseValue: 28, maxStack: 24, weightKg: 0.45f,
                consumable: true, staminaRestore: 16f, hydrationRestore: 20f);

            GameDataCatalog.RegisterItem(
                CountryEggs,
                "Country Hen Eggs", "நாட்டுக்கோழி முட்டை",
                "Deep-yolk speckled eggs gathered from free-ranging Siruvidai country hens.",
                "முற்றத்தில் மேயும் சிறுவிடை நாட்டுக்கோழிகள் இட்ட சத்தான முட்டைகள்.",
                ItemCategory.Material, baseValue: 22, maxStack: 30, weightKg: 0.15f);

            GameDataCatalog.RegisterItem(
                ShedManure,
                "Dried Shed Manure", "சாண உரம்",
                "Organic cattle-shed bedding ready to enrich delta compost pits and samba paddy fields.",
                "நெல் வயல்களுக்கு இயற்கை உரமாக்க உதவும் காய்ந்த மாட்டுச் சாண உரம்.",
                ItemCategory.Material, baseValue: 12, maxStack: 30, weightKg: 0.8f);
        }

        private static void RegisterProcessedDairy()
        {
            GameDataCatalog.RegisterItem(
                ClayPotCurd,
                "Clay-Pot Farm Curd", "மண்பானை தயிர்",
                "Cool earthen-pot set curd beloved beside midday delta meals.",
                "மண்பானையில் உறைந்த குளிர்ச்சியான, சுவையான கிராமத்துத் தயிர்.",
                ItemCategory.Consumable, baseValue: 64, maxStack: 20, weightKg: 0.5f,
                consumable: true, staminaRestore: 26f, hydrationRestore: 30f);

            GameDataCatalog.RegisterItem(
                ChurnedButter,
                "Hand-Churned Butter", "மத்து வெண்ணெய்",
                "Fresh pale-cream butter lifted with a wooden mathu whisk before simmering into ghee.",
                "மர மத்தால் கடைந்து எடுத்த புதிய வெண்ணெய்; நெய் காய்ச்சத் தயாராக உள்ளது.",
                ItemCategory.Material, baseValue: 78, maxStack: 20, weightKg: 0.35f);

            GameDataCatalog.RegisterItem(
                GoldenGhee,
                "Clarified Golden Ghee", "சுத்தமான நெய்",
                "Aromatic slow-simmered clarified ghee fetching top price on the bullock-cart market run.",
                "சந்தை வணிக வண்டியில் உயர்ந்த விலை பெறும் நறுமணமிக்க சுத்தமான நெய்.",
                ItemCategory.Consumable, baseValue: 185, maxStack: 16, weightKg: 0.45f,
                consumable: true, staminaRestore: 46f, hydrationRestore: 10f);
        }

        private static void RegisterDairyRecipes()
        {
            GameDataCatalog.RegisterRecipe(
                RecipeFermentCurd,
                "Set Clay-Pot Curd", "மண்பானை தயிர் உறைத்தல்",
                "Culture two measures of fresh Kangayam cow milk in an earthen vessel.",
                "இரண்டு அளவு பசும்பாலை மண்பானையில் உறைவைத்துத் தயிர் செய்யவும்.",
                ClayPotCurd, 1,
                new[] { (FreshMilk, 2) });

            GameDataCatalog.RegisterRecipe(
                RecipeChurnButter,
                "Churn Fresh Butter", "மத்து வெண்ணெய் கடைதல்",
                "Churn two measures of rich buffalo milk with a wooden whisk to skim fresh butter.",
                "இரண்டு அளவு எருமைப் பாலை மத்தால் கடைந்து வெண்ணெய் எடுக்கவும்.",
                ChurnedButter, 1,
                new[] { (BuffaloMilk, 2) });

            GameDataCatalog.RegisterRecipe(
                RecipeSimmerGhee,
                "Simmer Golden Ghee", "நெய் காய்ச்சுதல்",
                "Slow-simmer two blocks of churned butter until fragrant golden ghee clears.",
                "இரண்டு மத்து வெண்ணெயை நறுமணம் வீசும் சுத்தமான நெய்யாகக் காய்ச்சவும்.",
                GoldenGhee, 1,
                new[] { (ChurnedButter, 2) });

            GameDataCatalog.RegisterRecipe(
                RecipeShedCompost,
                "Blend Shed Field Compost", "தொழுவ வயல் உரம் தயாரித்தல்",
                "Mix dried cattle-shed manure with paddy straw fodder into rich Field Compost for crops.",
                "காய்ந்த சாண உரத்துடன் வைக்கோலைக் கலந்து பயிர்களுக்கான வளமான வயல் உரம் தயாரிக்கவும்.",
                FarmContent.FertilizerCompost, 2,
                new[] { (ShedManure, 2), (FodderBundle, 1) });
        }
    }
}
