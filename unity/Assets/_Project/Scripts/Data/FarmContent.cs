using System;
using System.Collections.Generic;
using System.Linq;
using WhisperingWilds.Data;
using WhisperingWilds.Vegetation;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Stable identifiers for farmer daily-life items. These live in the same code-defined
    /// GameDataCatalog pattern as the region content registries so harvested produce and field
    /// supplies are resolved by item id on load instead of depending on throwaway ItemData objects.
    /// </summary>
    public static class FarmContent
    {
        public const string SeedPaddy = "seed_paddy";
        public const string SeedBrinjal = "seed_brinjal";
        public const string SeedTomato = "seed_tomato";

        public const string FertilizerCompost = "farm_compost";
        public const string WeatherProtection = "farm_mulch";

        public const string ProduceRice = "rice_grain";
        public const string ProduceTea = "tea_leaves";
        public const string ProduceBanana = "banana_cluster";
        public const string ProducePalmyra = "palmyra_fruit";
        public const string ProduceBrinjal = "fresh_brinjal";
        public const string ProduceTomato = "fresh_tomato";

        private static bool initialized;

        private static readonly Dictionary<string, string> SeedToPlant = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { SeedPaddy, "crop_paddy" },
            { SeedBrinjal, "veg_brinjal" },
            { SeedTomato, "veg_tomato" }
        };

        private static readonly HashSet<string> ProduceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ProduceRice, ProduceTea, ProduceBanana, ProducePalmyra, ProduceBrinjal, ProduceTomato
        };

        public static bool IsInitialized => initialized;

        public static IReadOnlyDictionary<string, string> SeedPlantMap => SeedToPlant;

        public static void EnsureInitialized()
        {
            if (initialized && GameDataCatalog.GetItem(SeedPaddy) != null) return;
            initialized = true;

            RegisterFieldSupplies();
            RegisterProduce();
        }

        public static bool IsSeed(string itemId) => !string.IsNullOrEmpty(itemId) && SeedToPlant.ContainsKey(itemId);
        public static bool IsProduce(string itemId) => !string.IsNullOrEmpty(itemId) && ProduceIds.Contains(itemId);

        public static string GetPlantIdForSeed(string seedItemId)
        {
            if (string.IsNullOrEmpty(seedItemId)) return null;
            return SeedToPlant.TryGetValue(seedItemId, out string plantId) ? plantId : null;
        }

        public static string GetSeedItemIdForPlant(string plantId)
        {
            if (string.IsNullOrEmpty(plantId)) return null;
            foreach (var pair in SeedToPlant)
            {
                if (string.Equals(pair.Value, plantId, StringComparison.OrdinalIgnoreCase)) return pair.Key;
            }
            return null;
        }

        /// <summary>Ordered seed ids so cycling through them is deterministic.</summary>
        public static List<string> GetSeedIds()
        {
            return SeedToPlant.Keys.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static void RegisterFieldSupplies()
        {
            GameDataCatalog.RegisterItem(
                SeedPaddy,
                "Samba Paddy Seed", "சாம்பா நெல் விதை",
                "Seed of the short-duration samba paddy grown in the Cauvery Delta.",
                "காவேரி குடாநாட்டில் வளர்க்கப்படும் குறுகிய கால சாம்பா நெல்லின் விதை.",
                ItemCategory.Material, baseValue: 12, maxStack: 30, weightKg: 0.02f);

            GameDataCatalog.RegisterItem(
                SeedBrinjal,
                "Country Brinjal Seed", "நாட்டு கத்தரி விதை",
                "Seed of the hardy country brinjal suited to delta and inland garden plots.",
                "குடாநாட்டு மற்றும் உள்நாட்டுத் தோட்டங்களுக்கு ஏற்ற உறுதியான நாட்டு கத்தரி விதை.",
                ItemCategory.Material, baseValue: 10, maxStack: 30, weightKg: 0.02f);

            GameDataCatalog.RegisterItem(
                SeedTomato,
                "Country Tomato Seed", "நாட்டுத் தக்காளி விதை",
                "Seed of the small country tomato that prefers cooler growing days.",
                "குளிர்ந்த வளரும் நாட்களை விரும்பும் சிறு நாட்டுத் தக்காளி விதை.",
                ItemCategory.Material, baseValue: 10, maxStack: 30, weightKg: 0.02f);

            GameDataCatalog.RegisterItem(
                FertilizerCompost,
                "Field Compost", "வயல் உரம்",
                "Well-rotted farm compost that improves soil fertility for a planted crop.",
                "நன்றாக மக்கிய வயல் உரம்; நடப்பட்ட பயிரின் மண் வளத்தை மேம்படுத்தும்.",
                ItemCategory.Material, baseValue: 18, maxStack: 20, weightKg: 0.4f);

            GameDataCatalog.RegisterItem(
                WeatherProtection,
                "Paddy Straw Mulch", "வைக்கோல் மூடு",
                "A straw cover that shields young crops from heavy rain and hot dry wind.",
                "கனமழை, வெப்பமான வறண்ட காற்று ஆகியவற்றிலிருந்து இளம் பயிரைக் காப்பதற்கான வைக்கோல் மூடு.",
                ItemCategory.Material, baseValue: 14, maxStack: 20, weightKg: 0.25f);
        }

        private static void RegisterProduce()
        {
            GameDataCatalog.RegisterItem(
                ProduceRice,
                "Rice Grain", "அரிசி",
                "Clean rice grain harvested from a mature samba paddy crop.",
                "முதிர்ந்த சாம்பா நெல் பயிரிருந்து அறுவடை செய்த சுத்தமான அரிசி.",
                ItemCategory.Material, baseValue: 30, maxStack: 40, weightKg: 0.08f);

            GameDataCatalog.RegisterItem(
                ProduceBrinjal,
                "Country Brinjal", "நாட்டு கத்தரிக்காய்",
                "Small, firm country brinjal from a kitchen garden plot.",
                "கைத்தோட்ட வயலிருந்து வந்த சிறு, உறுதியான நாட்டு கத்தரிக்காய்.",
                ItemCategory.Material, baseValue: 18, maxStack: 30, weightKg: 0.12f);

            GameDataCatalog.RegisterItem(
                ProduceTomato,
                "Country Tomato", "நாட்டுத் தக்காளி",
                "Ripe country tomato with a strong local flavour.",
                "உள்ளூர் சுவையுடன் பழுத்த நாட்டுத் தக்காளி.",
                ItemCategory.Material, baseValue: 16, maxStack: 30, weightKg: 0.10f);

            GameDataCatalog.RegisterItem(
                ProduceTea,
                "Tea Leaves", "தேயிலை",
                "Fresh highland tea leaves. Kept resolvable so older botanical saves still load.",
                "புதிய மலைத் தேயிலை இலைகள். பழைய தாவர சேமிப்புகளும் ஏற்றப்படக்கூடியவை.",
                ItemCategory.Material, baseValue: 24, maxStack: 30, weightKg: 0.05f);

            GameDataCatalog.RegisterItem(
                ProduceBanana,
                "Banana Cluster", "வாழைக்குலை",
                "A ripe cluster of country bananas. Kept resolvable so older botanical saves still load.",
                "பழுத்த நாட்டு வாழைக்குலை. பழைய தாவர சேமிப்புகளும் ஏற்றப்படக்கூடியவை.",
                ItemCategory.Material, baseValue: 35, maxStack: 12, weightKg: 0.8f);

            GameDataCatalog.RegisterItem(
                ProducePalmyra,
                "Palmyra Fruit", "பனங்காய்",
                "Young palmyra fruit. Kept resolvable so older botanical saves still load.",
                "இளைய பனங்காய். பழைய தாவர சேமிப்புகளும் ஏற்றப்படக்கூடியவை.",
                ItemCategory.Material, baseValue: 20, maxStack: 20, weightKg: 0.45f);
        }
    }
}
