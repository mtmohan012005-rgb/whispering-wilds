using System;
using System.Collections.Generic;
using WhisperingWilds.Data;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Stable identifiers for Phase 1D Fisherman occupation gear, bait, traps,
    /// raw catch species, salt-cured seafood, and drying-rack recipes.
    /// Registered in <see cref="GameDataCatalog"/> so saves resolve by id across regions.
    /// </summary>
    public static class FishermanContent
    {
        // ---- Tools & Supplies ----------------------------------------------
        public const string GearBambooRod = "gear_bamboo_rod";
        public const string GearCastNet = "gear_cast_net";
        public const string BaitEarthworm = "bait_earthworm";
        public const string BaitPrawnPaste = "bait_shrimp_paste";
        public const string SaltPack = "fish_salt_pack";
        public const string CrabTrap = "fish_trap_cage";

        // ---- Fresh Catch Species -------------------------------------------
        public const string FishMullet = "fish_mullet";
        public const string FishPearlspot = "fish_pearlspot";
        public const string FishTigerPrawn = "fish_tiger_prawn";
        public const string FishHilsa = "fish_hilsa";
        public const string FishMudCrab = "fish_mud_crab";

        // ---- Cured & Sun-Dried Seafood -------------------------------------
        public const string CuredMullet = "cured_karuvadu_mullet";
        public const string CuredPearlspot = "cured_karuvadu_pearlspot";
        public const string CuredPrawns = "cured_prawn_jar";
        public const string CuredHilsa = "cured_hilsa_fillet";

        // ---- Drying Rack Recipes -------------------------------------------
        public const string RecipeDryMullet = "recipe_dry_mullet";
        public const string RecipeDryPearlspot = "recipe_dry_pearlspot";
        public const string RecipeCurePrawns = "recipe_cure_prawns";
        public const string RecipeSmokeHilsa = "recipe_smoke_hilsa";

        private static bool initialized;

        private static readonly string[] OrderedGearIds =
        {
            GearBambooRod,
            GearCastNet
        };

        private static readonly string[] OrderedBaitIds =
        {
            BaitEarthworm,
            BaitPrawnPaste
        };

        private static readonly string[] OrderedCureRecipeIds =
        {
            RecipeDryMullet,
            RecipeDryPearlspot,
            RecipeCurePrawns,
            RecipeSmokeHilsa
        };

        private static readonly HashSet<string> RawCatchIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            FishMullet, FishPearlspot, FishTigerPrawn, FishHilsa, FishMudCrab
        };

        private static readonly HashSet<string> CuredCatchIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            CuredMullet, CuredPearlspot, CuredPrawns, CuredHilsa
        };

        public static bool IsInitialized => initialized;

        public static void EnsureInitialized()
        {
            if (initialized && GameDataCatalog.GetItem(GearBambooRod) != null && GameDataCatalog.GetRecipe(RecipeDryMullet) != null)
            {
                return;
            }
            initialized = true;

            RegisterGearAndSupplies();
            RegisterFreshCatch();
            RegisterCuredSeafood();
            RegisterDryingRecipes();
        }

        public static bool IsGear(string itemId) =>
            !string.IsNullOrEmpty(itemId) &&
            (string.Equals(itemId, GearBambooRod, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(itemId, GearCastNet, StringComparison.OrdinalIgnoreCase));

        public static bool IsBait(string itemId) =>
            !string.IsNullOrEmpty(itemId) &&
            (string.Equals(itemId, BaitEarthworm, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(itemId, BaitPrawnPaste, StringComparison.OrdinalIgnoreCase));

        public static bool IsRawCatch(string itemId) => !string.IsNullOrEmpty(itemId) && RawCatchIds.Contains(itemId);
        public static bool IsCuredCatch(string itemId) => !string.IsNullOrEmpty(itemId) && CuredCatchIds.Contains(itemId);
        public static bool IsSellableSeafood(string itemId) => IsRawCatch(itemId) || IsCuredCatch(itemId);

        public static IReadOnlyList<string> GetOrderedGearIds() => OrderedGearIds;
        public static IReadOnlyList<string> GetOrderedBaitIds() => OrderedBaitIds;
        public static IReadOnlyList<string> GetOrderedCureRecipeIds() => OrderedCureRecipeIds;

        private static void RegisterGearAndSupplies()
        {
            GameDataCatalog.RegisterItem(
                GearBambooRod,
                "Bamboo Creek Rod", "மூங்கில் தூண்டில்",
                "Flexible split-bamboo fishing rod suited for mangrove backwaters and sheltered creek banks.",
                "சதுப்புநிலக் கால்வாய்கள் மற்றும் ஓடைக் கரைகளுக்கு ஏற்ற வளைந்து கொடுக்கும் மூங்கில் தூண்டில்.",
                ItemCategory.Tool, baseValue: 40, maxStack: 1, weightKg: 0.7f);

            GameDataCatalog.RegisterItem(
                GearCastNet,
                "Weighted Cast Net", "வீசு வலை",
                "Hand-knotted circular cotton cast net with lead sinkers for wide sweeps across estuaries.",
                "கால்வாய்களில் அகலமாக வீசி மீன் பிடிக்கக் கூடிய ஈய எடை கொண்ட கைப்பின்னல் வீசு வலை.",
                ItemCategory.Tool, baseValue: 120, maxStack: 1, weightKg: 1.5f);

            GameDataCatalog.RegisterItem(
                BaitEarthworm,
                "Creek Earthworm Bait", "மண்புழு இரை",
                "Moist clay-bank earthworms packed in a coconut husk cup for attracting mullet and pearlspot.",
                "மடவை மற்றும் கரிமீனை ஈர்க்கத் தேங்காய் மட்டையில் வைக்கப்பட்ட ஈர மண்புழு இரை.",
                ItemCategory.Material, baseValue: 6, maxStack: 30, weightKg: 0.05f);

            GameDataCatalog.RegisterItem(
                BaitPrawnPaste,
                "Spiced Prawn Bait", "இறால் பசை இரை",
                "Richly scented minced prawn bait that draws Hilsa shad and mangrove mud crabs.",
                "உள்ளம் மீன் மற்றும் கழி நண்டுகளைக் கவரும் மணமிக்க இறால் பசை இரை.",
                ItemCategory.Material, baseValue: 14, maxStack: 20, weightKg: 0.1f);

            GameDataCatalog.RegisterItem(
                SaltPack,
                "Coastal Sea Salt Pack", "கடல் உப்பு பொட்டலம்",
                "Coarse Marakkanam pan sea salt used to cure fresh fish into traditional Tamil karuvadu.",
                "மீன்களை உப்பிட்டுப் பாரம்பரிய கருவாடாகப் பதப்படுத்தும் மரக்காணம் கடல் உப்பு.",
                ItemCategory.Material, baseValue: 10, maxStack: 30, weightKg: 0.3f);

            GameDataCatalog.RegisterItem(
                CrabTrap,
                "Woven Mud Crab Trap", "நண்டு கூடு",
                "Split-palmyra basket trap set among submerged mangrove roots to catch tidal mud crabs.",
                "சதுப்பு வேர்களின் இடையே வைத்து நண்டு பிடிக்கும் பனைநார் கூடு.",
                ItemCategory.Material, baseValue: 35, maxStack: 5, weightKg: 0.9f);
        }

        private static void RegisterFreshCatch()
        {
            GameDataCatalog.RegisterItem(
                FishMullet,
                "Estuary Grey Mullet", "மடவை மீன்",
                "Silver-scaled estuarine mullet plentiful along Pichavaram shallows at flood tide.",
                "ஏற்ற ஓதத்தில் பிச்சாவரம் ஆழமற்ற நீரில் அதிகம் கிடைக்கும் வெள்ளிச் செதில் மடவை மீன்.",
                ItemCategory.Material, baseValue: 18, maxStack: 20, weightKg: 0.5f);

            GameDataCatalog.RegisterItem(
                FishPearlspot,
                "Backwater Pearlspot", "கரிமீன்",
                "Prized green-banded pearlspot cichlid sheltered beneath rhizophora mangrove roots.",
                "சதுப்பு வேர்களின் நிழலில் வாழும் சுவையான பச்சைப் பட்டைக் கரிமீன்.",
                ItemCategory.Material, baseValue: 26, maxStack: 20, weightKg: 0.45f);

            GameDataCatalog.RegisterItem(
                FishTigerPrawn,
                "Pichavaram Tiger Prawn", "வரி இறால்",
                "Firm striped brackish-water prawn sought after by coastal markets.",
                "கடற்கரைச் சந்தைகளில் அதிகம் விரும்பப்படும் உறுதியான வரி இறால்.",
                ItemCategory.Material, baseValue: 34, maxStack: 20, weightKg: 0.35f);

            GameDataCatalog.RegisterItem(
                FishHilsa,
                "Kaveri Hilsa Shad", "உள்ளம் மீன்",
                "Migratory silver shad running up deep tidal channels during cool mornings and monsoon tides.",
                "குளிர் காலை மற்றும் பருவமழை ஓதத்தில் ஆழ்கால்வாய்களில் நீந்தும் மதிப்புமிக்க உள்ளம் மீன்.",
                ItemCategory.Material, baseValue: 55, maxStack: 12, weightKg: 0.9f);

            GameDataCatalog.RegisterItem(
                FishMudCrab,
                "Mangrove Mud Crab", "கழி நண்டு",
                "Heavy dark-shelled crab trapped among submerged mangrove mud flats.",
                "சதுப்பு சேற்றுப் பகுதிகளில் கூடு வைத்துப் பிடிக்கப்படும் தடிமனான கழி நண்டு.",
                ItemCategory.Material, baseValue: 48, maxStack: 12, weightKg: 0.7f);
        }

        private static void RegisterCuredSeafood()
        {
            GameDataCatalog.RegisterItem(
                CuredMullet,
                "Sun-Dried Mullet Karuvadu", "மடவை கருவாடு",
                "Salt-cured and sun-dried mullet fillets prized across delta and village kitchens.",
                "உப்பிட்டு வெயிலில் உலர்த்தப்பட்ட சுவையான மடவை கருவாடு.",
                ItemCategory.Consumable, baseValue: 52, maxStack: 20, weightKg: 0.4f,
                consumable: true, staminaRestore: 28f, hydrationRestore: 4f);

            GameDataCatalog.RegisterItem(
                CuredPearlspot,
                "Cured Karimeen Cutlet", "கரிமீன் கருவாடு",
                "Brined and dried mangrove pearlspot ready for travel rations or harbor trade.",
                "உப்பு தடவி உலர்த்தப்பட்ட கரிமீன்; நீண்ட பயணத்திற்கும் சந்தை வணிகத்திற்கும் ஏற்றது.",
                ItemCategory.Consumable, baseValue: 74, maxStack: 20, weightKg: 0.4f,
                consumable: true, staminaRestore: 35f, hydrationRestore: 6f);

            GameDataCatalog.RegisterItem(
                CuredPrawns,
                "Salt-Pickled Prawns", "உப்பு இறால்",
                "Clay-cured brackish prawns preserved with sea salt on the wooden dock racks.",
                "மரக் கயிறு மேடையில் கடல் உப்பில் பதப்படுத்தப்பட்ட சுவையான இறால்.",
                ItemCategory.Consumable, baseValue: 92, maxStack: 20, weightKg: 0.35f,
                consumable: true, staminaRestore: 38f, hydrationRestore: 6f);

            GameDataCatalog.RegisterItem(
                CuredHilsa,
                "Cured Hilsa Fillet", "பதப்படுத்திய உள்ளம் மீன்",
                "Rich salted Hilsa shad fillet fetching top coin at Tamil Nadu fish depots.",
                "மீன் சந்தைகளில் உயர்ந்த விலைக்கு விற்கப்படும் பதப்படுத்திய உள்ளம் மீன் துண்டு.",
                ItemCategory.Consumable, baseValue: 132, maxStack: 12, weightKg: 0.6f,
                consumable: true, staminaRestore: 48f, hydrationRestore: 8f);
        }

        private static void RegisterDryingRecipes()
        {
            GameDataCatalog.RegisterRecipe(
                RecipeDryMullet,
                "Cure Mullet Karuvadu", "மடவை கருவாடு உலர்த்துதல்",
                "Brine two estuary mullets with coastal sea salt and dry them on the dock rack.",
                "இரண்டு மடவை மீன்களை கடல் உப்பில் ஊறவைத்து மேடையில் உலர்த்தவும்.",
                CuredMullet, 1,
                new[] { (FishMullet, 2), (SaltPack, 1) });

            GameDataCatalog.RegisterRecipe(
                RecipeDryPearlspot,
                "Cure Backwater Pearlspot", "கரிமீன் உலர்த்துதல்",
                "Cure two backwater pearlspot fish with sea salt for coastal trade.",
                "இரண்டு கரிமீன்களை கடல் உப்புடன் பதப்படுத்தவும்.",
                CuredPearlspot, 1,
                new[] { (FishPearlspot, 2), (SaltPack, 1) });

            GameDataCatalog.RegisterRecipe(
                RecipeCurePrawns,
                "Salt-Cure Tiger Prawns", "இறால் பதப்படுத்துதல்",
                "Preserve two tiger prawns in coastal sea salt.",
                "இரண்டு வரி இறால்களை கடல் உப்பால் பதப்படுத்தவும்.",
                CuredPrawns, 1,
                new[] { (FishTigerPrawn, 2), (SaltPack, 1) });

            GameDataCatalog.RegisterRecipe(
                RecipeSmokeHilsa,
                "Cure Kaveri Hilsa Fillet", "உள்ளம் மீன் பதப்படுத்துதல்",
                "Preserve a prized Hilsa shad with coarse Marakkanam sea salt.",
                "மதிப்புமிக்க உள்ளம் மீனை கடல் உப்பு சேர்த்து பதப்படுத்தவும்.",
                CuredHilsa, 1,
                new[] { (FishHilsa, 1), (SaltPack, 1) });
        }
    }
}
