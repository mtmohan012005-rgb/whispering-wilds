using System.Collections.Generic;
using WhisperingWilds.Data;
using WhisperingWilds.Inventory;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Code-authored Phase 1F catalogue for working regional occupations outside farming/timber/fishing/livestock:
    /// 1) Mamallapuram Stone Carver (Sundaram): Pallava granite quarrying, chiseling, oil seasoning & sales.
    /// 2) Chettinad Heritage Artisan (Velu): Athangudi oxide tile moulding, water-soak curing & Burmese teak joinery.
    /// 3) Madurai Jasmine Weaver (Meenakshi): Dawn flower harvesting, rosewater misting & temple garland weaving.
    /// Safe &amp; idempotent across scenes, PlayMode transitions, and EditMode tests.
    /// </summary>
    public static class ArtisanContent
    {
        // ---- Tools & Care Supplies --------------------------------------------
        public const string TemperedChisel = "artisan_tempered_chisel";
        public const string WhetstoneBlock = "artisan_whetstone";
        public const string CarvingOil = "artisan_carving_oil";

        public const string BrassTileMould = "artisan_brass_mould";
        public const string MineralOxide = "artisan_mineral_oxide";
        public const string TeakPolish = "artisan_teak_polish";

        public const string RosewaterAtomizer = "artisan_rosewater_atomizer";
        public const string CottonTwine = "artisan_cotton_twine";

        // ---- Raw & Semi-Processed Materials -----------------------------------
        public const string RawGranite = "artisan_raw_granite";
        public const string WetReliefSlab = "artisan_wet_relief_slab";

        public const string RiverSandLime = "artisan_river_sand_lime";
        public const string TeakScrap = "artisan_burmese_teak_scrap";
        public const string WetAthangudiTile = "artisan_wet_athangudi_tile";

        public const string MalliBuds = "artisan_malli_buds";
        public const string TempleMarigold = "artisan_temple_marigold";
        public const string SteepedPetalBundle = "artisan_steeped_petal_bundle";

        // ---- Finished Tradeable Goods -----------------------------------------
        public const string StoneLamp = "artisan_stone_lamp";
        public const string MortarPestle = "artisan_mortar_pestle";
        public const string CuredNandiRelief = "artisan_cured_relief";

        public const string AthangudiFloralTile = "artisan_athangudi_floral_tile";
        public const string TeakDoorRosette = "artisan_teak_rosette";

        public const string MalliGarland = "artisan_madurai_malli_garland";
        public const string MarigoldFestoon = "artisan_marigold_festoon";
        public const string KadambamStrand = "artisan_kadambam_strand";

        // ---- Crafting Recipes --------------------------------------------------
        public const string RecipeCarveStoneLamp = "recipe_carve_stone_lamp";
        public const string RecipeCarveMortar = "recipe_carve_mortar_pestle";
        public const string RecipeShapeRelief = "recipe_shape_wet_relief";

        public const string RecipePressTile = "recipe_press_wet_tile";
        public const string RecipeCarveTeak = "recipe_carve_teak_rosette";

        public const string RecipeWeaveMalli = "recipe_weave_malli_garland";
        public const string RecipeWeaveMarigold = "recipe_weave_marigold_festoon";
        public const string RecipePrepPetalBundle = "recipe_prep_petal_bundle";

        private static bool initialized;

        public static bool IsInitialized => initialized;

        public static void EnsureInitialized()
        {
            if (initialized && GameDataCatalog.GetItem(TemperedChisel) != null)
            {
                return;
            }

            initialized = true;
            RegisterItems();
            RegisterRecipes();
        }

        private static void RegisterItems()
        {
            // Tools & Supplies
            GameDataCatalog.RegisterItem(
                TemperedChisel,
                "Tempered Granite Chisel", "பதப்படுத்திய கல் உளி",
                "High-carbon Mamallapuram chisel & wooden mallet for splitting and detailing granite.",
                "மாமல்லபுரம் கருங்கல்லைச் செதுக்கப் பயன்படும் பதப்படுத்திய உளி மற்றும் சுத்தி.",
                ItemCategory.Tool, baseValue: 55, maxStack: 3, weightKg: 1.2f);

            GameDataCatalog.RegisterItem(
                WhetstoneBlock,
                "Shore Whetstone", "உளி தீட்டும் சாணைக்கல்",
                "Coarse river whetstone for honing dulled chisels and joinery blades.",
                "மழுங்கிய உளிகளையும் தச்சுக் கருவிகளையும் கூர்மைப்படுத்தும் சாணைக்கல்.",
                ItemCategory.Material, baseValue: 14, maxStack: 20, weightKg: 0.4f);

            GameDataCatalog.RegisterItem(
                CarvingOil,
                "Gingelly Seasoning Oil", "நல்லெண்ணெய் பதனம்",
                "Cold-pressed sesame oil brushed over carved stone to deepen dark Pallava patina.",
                "கருங்கல் சிற்பங்களுக்கு மெருகும் வலிமையும் தரும் சுத்தமான நல்லெண்ணெய்.",
                ItemCategory.Material, baseValue: 18, maxStack: 20, weightKg: 0.35f);

            GameDataCatalog.RegisterItem(
                BrassTileMould,
                "Athangudi Brass Frame", "ஆத்தங்குடி பித்தளை அச்சு",
                "Divided brass floral mould used to pour oxide pigment slurries for Chettinad tiles.",
                "செட்டிநாடு ஆத்தங்குடி பூப்பதிவு ஓடுகளை வார்க்கப் பயன்படும் பித்தளை அச்சு.",
                ItemCategory.Tool, baseValue: 60, maxStack: 3, weightKg: 1.1f);

            GameDataCatalog.RegisterItem(
                MineralOxide,
                "Chettinad Mineral Oxide", "செட்டிநாடு தாது வண்ணப்பொடி",
                "Natural terracotta red and ochre mineral oxide pigments for handmade tiles.",
                "கைவினை ஓடுகளுக்கு நிறமளிக்கும் இயற்கை சிவப்பு மற்றும் மஞ்சள் தாதுப் பொடி.",
                ItemCategory.Material, baseValue: 16, maxStack: 30, weightKg: 0.3f);

            GameDataCatalog.RegisterItem(
                TeakPolish,
                "Linseed Teak Polish", "தேக்கு மர மெருகெண்ணெய்",
                "Warm beeswax and linseed polish that protects Chettinad woodwork from dry cracks.",
                "பர்மா தேக்குச் சிற்பங்களை விரிசலிலிருந்து காக்கும் மர மெருகெண்ணெய்.",
                ItemCategory.Material, baseValue: 18, maxStack: 20, weightKg: 0.3f);

            GameDataCatalog.RegisterItem(
                RosewaterAtomizer,
                "Brass Paneer Atomizer", "பித்தளை பன்னீர் தெளிப்பான்",
                "Sprinkles fine mist over picked Madurai jasmine buds so petals stay crisp and fragrant.",
                "மதுரை மல்லி மொட்டுகள் வாடாமல் புத்துணர்ச்சியுடன் இருக்கப் பன்னீர் தெளிக்கும் கருவி.",
                ItemCategory.Tool, baseValue: 45, maxStack: 3, weightKg: 0.4f);

            GameDataCatalog.RegisterItem(
                CottonTwine,
                "Spun Banana-Fibre Twine", "வாழைநார் கயிறு",
                "Soft natural plant fibre thread for tying temple garlands cleanly.",
                "கோயில் பூமாலைகளைக் கட்டப் பயன்படும் மென்மையான வாழைநார் நூல்.",
                ItemCategory.Material, baseValue: 8, maxStack: 50, weightKg: 0.08f);

            // Raw & Semi-Processed
            GameDataCatalog.RegisterItem(
                RawGranite,
                "Pallava Blue Granite", "பல்லவ நீலக் கருங்கல்",
                "Dense speckled granite split from the Mamallapuram coastal boulders.",
                "மாமல்லபுரம் கடற்கரைப் பாறைகளிலிருந்து பிளந்தெடுத்த உறுதியான கருங்கல்.",
                ItemCategory.Material, baseValue: 22, maxStack: 30, weightKg: 2.0f);

            GameDataCatalog.RegisterItem(
                WetReliefSlab,
                "Oiled Rough Relief Slab", "எண்ணெய் பூசிய சிற்பப் பலகை",
                "Half-carved granite Nandi relief oiled and ready for shade seasoning.",
                "பதப்படுத்தத் தயாராக எண்ணெய் பூசப்பட்ட கருங்கல் நந்தி புடைப்புச் சிற்பம்.",
                ItemCategory.Material, baseValue: 55, maxStack: 10, weightKg: 2.2f);

            GameDataCatalog.RegisterItem(
                RiverSandLime,
                "Slaked Lime & River Sand", "சுண்ணாம்பு ஆற்று மணல் கலவை",
                "Sieved white sand and cured shell lime ready to pour into Athangudi brass frames.",
                "ஆத்தங்குடி ஓடு வார்க்கச் சலித்த ஆற்று மணல் மற்றும் சுண்ணாம்புக் கலவை.",
                ItemCategory.Material, baseValue: 14, maxStack: 40, weightKg: 0.8f);

            GameDataCatalog.RegisterItem(
                TeakScrap,
                "Seasoned Teak Timber", "பதப்படுத்திய தேக்கு மரம்",
                "Salvaged vintage Burmese teak wood block prized by Karaikudi joiners.",
                "காரைக்குடி தச்சர்கள் விரும்பும் பழமையான பதப்படுத்திய பர்மா தேக்குக் கட்டை.",
                ItemCategory.Material, baseValue: 24, maxStack: 30, weightKg: 1.0f);

            GameDataCatalog.RegisterItem(
                WetAthangudiTile,
                "Pressed Wet Tile", "ஈரமான ஆத்தங்குடி ஓடு",
                "Newly pressed cement-oxide tile; needs water-tank soaking and shade drying.",
                "புதிதாக அச்சிடப்பட்ட ஓடு; தண்ணீர்த் தொட்டியில் ஊறவைத்து நிழலில் உலர்த்த வேண்டும்.",
                ItemCategory.Material, baseValue: 26, maxStack: 20, weightKg: 0.7f);

            GameDataCatalog.RegisterItem(
                MalliBuds,
                "Fresh Madurai Malli Buds", "புதிய மதுரை மல்லி மொட்டுகள்",
                "Plump pearly jasmine buds harvested at dawn around the Vaigai plains.",
                "வைகை சமவெளியில் விடியற்காலையில் பறிக்கப்பட்ட நறுமண மதுரை மல்லி மொட்டுகள்.",
                ItemCategory.Material, baseValue: 18, maxStack: 50, weightKg: 0.1f);

            GameDataCatalog.RegisterItem(
                TempleMarigold,
                "Saffron Chendumalli", "காவிச் செண்டுமல்லி",
                "Bright orange marigold blooms favoured for festive Madurai temple festoons.",
                "மதுரைத் திருவிழாத் தோரணங்களுக்குப் பயன்படும் பொன்னிறச் செண்டுமல்லிப் பூக்கள்.",
                ItemCategory.Material, baseValue: 14, maxStack: 50, weightKg: 0.15f);

            GameDataCatalog.RegisterItem(
                SteepedPetalBundle,
                "Rosewater-Steeped Buds", "பன்னீர் நனைத்த மலர்த் தொகுப்பு",
                "Mixed jasmine, marigold, and tulasi chilled in a shallow tray for woven Kadambam garlands.",
                "கதம்ப மாலை தொடுக்கப் பன்னீரில் ஊறவைத்த மல்லி, செண்டுமல்லி மற்றும் துளசிப் பூக்கள்.",
                ItemCategory.Material, baseValue: 26, maxStack: 20, weightKg: 0.18f);

            // Finished Tradeable Goods
            GameDataCatalog.RegisterItem(
                StoneLamp,
                "Carved Granite Vilakku", "கருங்கல் குத்துவிளக்கு",
                "Smooth monolithic oil lamp chiseled by hand in Sundaram's shore workshop.",
                "சுந்தரத்தின் பட்டறையில் கையால் செதுக்கப்பட்ட அழகிய கருங்கல் தீப விளக்கு.",
                ItemCategory.Material, baseValue: 88, maxStack: 15, weightKg: 1.8f);

            GameDataCatalog.RegisterItem(
                MortarPestle,
                "Ammi-Kallu Spice Stone", "அம்மிக்கல் உரல்",
                "Traditional kitchen grinding stone dressed with crisp cross-hatched grooves.",
                "சமையல் மசாலா அரைக்கக் கொத்து வேலைப்பாட்டுடன் செதுக்கப்பட்ட அம்மிக்கல்.",
                ItemCategory.Material, baseValue: 74, maxStack: 15, weightKg: 2.0f);

            GameDataCatalog.RegisterItem(
                CuredNandiRelief,
                "Seasoned Relief Medallion", "பதப்படுத்திய நந்தி சிற்பம்",
                "Oil-cured Pallava granite medallion treasured by coastal shrines and collectors.",
                "நல்லெண்ணெயால் பதப்படுத்தப்பட்ட நேர்த்தியான பல்லவ சிற்பப் பதக்கம்.",
                ItemCategory.Material, baseValue: 195, maxStack: 10, weightKg: 2.0f);

            GameDataCatalog.RegisterItem(
                AthangudiFloralTile,
                "Cured Athangudi Tile", "பதப்படுத்திய ஆத்தங்குடி ஓடு",
                "Glass-smooth glazed red & ochre floral tile water-cured to heirloom strength.",
                "நீரில் ஊறி நிழலில் உலர்ந்து கண்ணாடி போல் மின்னும் ஆத்தங்குடி பூ ஓடு.",
                ItemCategory.Material, baseValue: 135, maxStack: 20, weightKg: 0.7f);

            GameDataCatalog.RegisterItem(
                TeakDoorRosette,
                "Carved Teak Door Rosette", "தேக்குக் கதவுப் பூ வேலைப்பாடு",
                "Polished Burmese teak lintel medallion carved in timeless Chettinad lotus symmetry.",
                "தாமரை வடிவில் மெருகேற்றப்பட்ட செட்டிநாடு தேக்குக் கதவுப் பூ வேலைப்பாடு.",
                ItemCategory.Material, baseValue: 110, maxStack: 15, weightKg: 0.8f);

            GameDataCatalog.RegisterItem(
                MalliGarland,
                "Madurai Malli String", "மதுரை மல்லிகை சரம்",
                "Tightly knotted pearly jasmine strand radiating sweet temple-courtyard fragrance.",
                "நெருக்கமாகத் தொடுக்கப்பட்ட நறுமணமிக்க மதுரை மல்லிகைப் பூச்சரம்.",
                ItemCategory.Material, baseValue: 64, maxStack: 25, weightKg: 0.12f);

            GameDataCatalog.RegisterItem(
                MarigoldFestoon,
                "Temple Marigold Toranam", "கோயில் செண்டுமல்லி தோரணம்",
                "Full saffron marigold garland ready to hang across gopuram mandapa pillars.",
                "மண்டபத் தூண்களில் கட்டத் தயாரான வண்ணமயமான செண்டுமல்லி தோரணம்.",
                ItemCategory.Material, baseValue: 58, maxStack: 25, weightKg: 0.25f);

            GameDataCatalog.RegisterItem(
                KadambamStrand,
                "Scented Kadambam Garland", "நறுமணக் கதம்ப மாலை",
                "Rosewater-chilled ceremonial garland blending jasmine, tulasi, and marigold petals.",
                "பன்னீர் வாசத்துடன் மல்லி, துளசி, செண்டுமல்லி இணைந்த கோயில் கதம்ப மாலை.",
                ItemCategory.Material, baseValue: 145, maxStack: 15, weightKg: 0.22f);
        }

        private static void RegisterRecipes()
        {
            RegisterRecipe(
                RecipeCarveStoneLamp,
                "Carve Granite Vilakku", "கருங்கல் விளக்கு செதுக்கு",
                StoneLamp, 1,
                (RawGranite, 2));

            RegisterRecipe(
                RecipeCarveMortar,
                "Dress Ammi-Kallu Stone", "அம்மிக்கல் செதுக்கு",
                MortarPestle, 1,
                (RawGranite, 2));

            RegisterRecipe(
                RecipeShapeRelief,
                "Shape Oiled Relief Slab", "எண்ணெய் பூசிய சிற்பம் தயார் செய்",
                WetReliefSlab, 1,
                (RawGranite, 2), (CarvingOil, 1));

            RegisterRecipe(
                RecipePressTile,
                "Press Wet Athangudi Tile", "ஆத்தங்குடி ஓடு அச்சிடு",
                WetAthangudiTile, 1,
                (RiverSandLime, 2), (MineralOxide, 1));

            RegisterRecipe(
                RecipeCarveTeak,
                "Carve Teak Door Rosette", "தேக்குப் பூ வேலைப்பாடு செய்",
                TeakDoorRosette, 1,
                (TeakScrap, 2), (TeakPolish, 1));

            RegisterRecipe(
                RecipeWeaveMalli,
                "Weave Malli String", "மல்லிகை சரம் தொடு",
                MalliGarland, 1,
                (MalliBuds, 2), (CottonTwine, 1));

            RegisterRecipe(
                RecipeWeaveMarigold,
                "Weave Marigold Toranam", "செண்டுமல்லி தோரணம் கட்டு",
                MarigoldFestoon, 1,
                (TempleMarigold, 2), (CottonTwine, 1));

            RegisterRecipe(
                RecipePrepPetalBundle,
                "Steep Kadambam Petals", "கதம்பப் பூக்கள் ஊறவை",
                SteepedPetalBundle, 1,
                (MalliBuds, 1), (TempleMarigold, 1));
        }

        private static void RegisterRecipe(
            string recipeId,
            string titleEn,
            string titleTa,
            string resultItemId,
            int resultCount,
            params (string itemId, int count)[] ingredients)
        {
            if (GameDataCatalog.GetItem(resultItemId) == null) return;
            for (int i = 0; i < ingredients.Length; i++)
            {
                if (GameDataCatalog.GetItem(ingredients[i].itemId) == null) return;
            }

            var recipe = GameDataCatalog.RegisterRecipe(
                recipeId,
                titleEn,
                titleTa,
                $"Regional artisan craft producing {titleEn}.",
                $"{titleTa} தயாரிக்கும் வட்டாரக் கைவினை.",
                resultItemId,
                resultCount,
                ingredients);

            if (recipe != null)
            {
                CraftingManager.Instance?.LearnRecipe(recipe);
            }
        }
    }
}
