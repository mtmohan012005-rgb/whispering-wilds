using System;
using System.Collections.Generic;
using WhisperingWilds.Data;

namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Code-authored Phase 2 Tamil Nadu Cooking &amp; Food Production catalog.
    /// Bridges Farmer produce (<see cref="FarmContent"/>), Woodcutter firewood (<see cref="WoodcutterContent"/>),
    /// Fisherman seafood &amp; salt (<see cref="FishermanContent"/>), Livestock dairy &amp; eggs (<see cref="LivestockContent"/>),
    /// and Artisan utensils (<see cref="ArtisanContent"/>) into culinary preparation bases, cooked meals,
    /// warm beverages, and regional bazaar commerce.
    /// </summary>
    public static class CookingContent
    {
        // ---- Pantry Staples & Spices ----------------------------------------
        public const string BlackGram = "cook_black_gram";         // Urad dal for Idli / Dosa batter
        public const string PigeonPea = "cook_pigeon_pea";         // Toor dal for Sambar / Pongal
        public const string TamarindPulp = "cook_tamarind";        // Tamarind for Sambar & Meen Kuzhambu
        public const string RoastedMasala = "cook_masala_spices";  // Turmeric, pepper, cumin, curry leaf spice mix
        public const string CleanPotWater = "cook_clean_water";    // Filtered earthen-pot water for washing/steaming

        // ---- Prepared Culinary Bases (Prep Bench / Ammikallu) ----------------
        public const string PrepIdliDosaBatter = "prep_idli_dosa_batter";
        public const string PrepChoppedVeg = "prep_chopped_veg";
        public const string PrepGroundMasala = "prep_ground_masala";
        public const string PrepCleanedSeafood = "prep_cleaned_seafood";

        // ---- Cooked Traditional Tamil Nadu Dishes & Drinks -------------------
        public const string DishIdliSambar = "dish_idli_sambar";
        public const string DishNaatiDosa = "dish_naati_dosa";
        public const string DishVenPongal = "dish_ven_pongal";
        public const string DishCurdRice = "dish_curd_rice";
        public const string DishThanjavurMeal = "dish_thanjavur_meals";
        public const string DishMeenKuzhambu = "dish_meen_kuzhambu";
        public const string DishPrawnRoast = "dish_prawn_chettinad_roast";
        public const string DishEggMasala = "dish_masala_egg_roast";
        public const string DishMasalaChai = "dish_nilgiris_masala_chai";
        public const string DishPanchamirtham = "dish_banana_payasam";

        // ---- Crafting & Hearth Recipe IDs -----------------------------------
        public const string RecipePrepBatter = "recipe_prep_idli_dosa_batter";
        public const string RecipePrepVeg = "recipe_prep_chopped_veg";
        public const string RecipePrepMasala = "recipe_prep_ground_masala";
        public const string RecipePrepSeafood = "recipe_prep_cleaned_seafood";

        public const string RecipeCookIdliSambar = "recipe_cook_idli_sambar";
        public const string RecipeCookNaatiDosa = "recipe_cook_naati_dosa";
        public const string RecipeCookVenPongal = "recipe_cook_ven_pongal";
        public const string RecipeCookCurdRice = "recipe_cook_curd_rice";
        public const string RecipeCookThanjavurMeal = "recipe_cook_thanjavur_meal";
        public const string RecipeCookMeenKuzhambu = "recipe_cook_meen_kuzhambu";
        public const string RecipeCookPrawnRoast = "recipe_cook_prawn_roast";
        public const string RecipeCookEggMasala = "recipe_cook_egg_roast";
        public const string RecipeCookMasalaChai = "recipe_cook_masala_chai";
        public const string RecipeCookPanchamirtham = "recipe_cook_panchamirtham";

        private static bool initialized;

        private static readonly string[] OrderedSupplyIds =
        {
            BlackGram,
            PigeonPea,
            TamarindPulp,
            RoastedMasala,
            CleanPotWater
        };

        private static readonly string[] OrderedPrepBaseIds =
        {
            PrepIdliDosaBatter,
            PrepChoppedVeg,
            PrepGroundMasala,
            PrepCleanedSeafood
        };

        private static readonly string[] OrderedDishIds =
        {
            DishIdliSambar,
            DishNaatiDosa,
            DishVenPongal,
            DishCurdRice,
            DishThanjavurMeal,
            DishMeenKuzhambu,
            DishPrawnRoast,
            DishEggMasala,
            DishMasalaChai,
            DishPanchamirtham
        };

        private static readonly HashSet<string> SupplySet = new HashSet<string>(OrderedSupplyIds, StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> PrepBaseSet = new HashSet<string>(OrderedPrepBaseIds, StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> DishSet = new HashSet<string>(OrderedDishIds, StringComparer.OrdinalIgnoreCase);

        public static bool IsInitialized => initialized;

        public static IReadOnlyList<string> GetOrderedSupplyIds() => OrderedSupplyIds;
        public static IReadOnlyList<string> GetOrderedPrepBaseIds() => OrderedPrepBaseIds;
        public static IReadOnlyList<string> GetOrderedDishIds() => OrderedDishIds;

        public static bool IsCulinarySupply(string itemId) => !string.IsNullOrEmpty(itemId) && SupplySet.Contains(itemId);
        public static bool IsPreparedBase(string itemId) => !string.IsNullOrEmpty(itemId) && PrepBaseSet.Contains(itemId);
        public static bool IsCookedDish(string itemId) => !string.IsNullOrEmpty(itemId) && DishSet.Contains(itemId);

        public static bool IsCookingFuel(string itemId) =>
            string.Equals(itemId, WoodcutterContent.TimberFirewoodBundle, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(itemId, WoodcutterContent.LogFuelwood, StringComparison.OrdinalIgnoreCase);

        public static void EnsureInitialized()
        {
            ChennaiOpeningContent.EnsureInitialized();
            FarmContent.EnsureInitialized();
            WoodcutterContent.EnsureInitialized();
            FishermanContent.EnsureInitialized();
            LivestockContent.EnsureInitialized();
            ArtisanContent.EnsureInitialized();

            if (initialized &&
                GameDataCatalog.GetItem(BlackGram) != null &&
                GameDataCatalog.GetItem(DishIdliSambar) != null &&
                GameDataCatalog.GetRecipe(RecipeCookIdliSambar) != null)
            {
                return;
            }

            initialized = true;
            RegisterSupplies();
            RegisterPreparedBases();
            RegisterCookedDishes();
            RegisterRecipes();
        }

        private static void RegisterSupplies()
        {
            GameDataCatalog.RegisterItem(
                BlackGram,
                "Husked Black Gram (Urad)", "உளுத்தம் பருப்பு",
                "Split ivory urad dal soaked with delta rice to grind airy idli and crispy dosa batter.",
                "பஞ்சு போன்ற இட்லி மற்றும் மொறுமொறு தோசை மாவு அரைக்கப் பயன்படும் உளுத்தம் பருப்பு.",
                ItemCategory.Material, baseValue: 18, maxStack: 30, weightKg: 0.15f);

            GameDataCatalog.RegisterItem(
                PigeonPea,
                "Delta Toor Dal", "துவரம் பருப்பு",
                "Sun-cured yellow pigeon peas simmered into comforting Tamil sambar and temple pongal.",
                "சாம்பார் மற்றும் வெண்பொங்கல் சமைக்கப் பயன்படும் சுத்தமான துவரம் பருப்பு.",
                ItemCategory.Material, baseValue: 16, maxStack: 30, weightKg: 0.15f);

            GameDataCatalog.RegisterItem(
                TamarindPulp,
                "Seasoned Tamarind Pulp", "பழைய புளி",
                "Dark aged tamarind pods giving sharp coastal tang to sambar and earthen-pot fish curry.",
                "சாம்பார் மற்றும் மண்சட்டி மீன் குழம்பிற்குச் சுவை கூட்டும் பழைய புளி.",
                ItemCategory.Material, baseValue: 14, maxStack: 25, weightKg: 0.12f);

            GameDataCatalog.RegisterItem(
                RoastedMasala,
                "Roasted Chettinad Spices", "வறுத்த மசாலா பொடி",
                "Fragrant peppercorns, turmeric, coriander seed, and crisp curry leaves roasted in small pans.",
                "மிளகு, மஞ்சள், கொத்தமல்லி மற்றும் கறிவேப்பிலை வறுத்துத் தயாரித்த மசாலாப் பொடி.",
                ItemCategory.Material, baseValue: 20, maxStack: 30, weightKg: 0.10f);

            GameDataCatalog.RegisterItem(
                CleanPotWater,
                "Clay-Pot Drinking Water", "மண்பானை குடிநீர்",
                "Cool earthen-pot filtered water for washing greens, soaking rice, and quenching thirst.",
                "காய்கறி கழுவவும், மாவு அரைக்கவும், தாகம் தணிக்கவும் பயன்படும் மண்பானை நீர்.",
                ItemCategory.Consumable, baseValue: 6, maxStack: 25, weightKg: 0.40f,
                consumable: true, staminaRestore: 4f, hydrationRestore: 32f);
        }

        private static void RegisterPreparedBases()
        {
            GameDataCatalog.RegisterItem(
                PrepIdliDosaBatter,
                "Stone-Ground Idli-Dosa Batter", "அரைத்த இட்லி-தோசை மாவு",
                "Washed samba rice and soaked urad dal stone-ground silky smooth and fermented for fluffy idli and dosa.",
                "கழுவிய அரிசியும் ஊறவைத்த உளுந்தும் சேர்த்துப் புளிக்க வைத்த மென்மையான இட்லி-தோசை மாவு.",
                ItemCategory.Material, baseValue: 48, maxStack: 15, weightKg: 0.60f);

            GameDataCatalog.RegisterItem(
                PrepChoppedVeg,
                "Washed & Cut Garden Veg", "நறுக்கிய நாட்டு காய்கறி",
                "Rinsed, trimmed, and cleanly diced country brinjal and tomato ready for simmering sambar pots.",
                "கழுவி, தோல் நீக்கி நேர்த்தியாக நறுக்கிய நாட்டு கத்தரிக்காய் மற்றும் தக்காளி.",
                ItemCategory.Material, baseValue: 38, maxStack: 15, weightKg: 0.35f);

            GameDataCatalog.RegisterItem(
                PrepGroundMasala,
                "Ammi-Ground Spice Paste", "அம்மியில் அரைத்த மசாலா விழுது",
                "Rich red spice and tamarind paste stone-ground on an ammi-kallu for deep aroma.",
                "அம்மிக்கல்லில் புளியும் வறுத்த மசாலாவும் சேர்த்து அரைத்த நறுமண விழுது.",
                ItemCategory.Material, baseValue: 42, maxStack: 15, weightKg: 0.25f);

            GameDataCatalog.RegisterItem(
                PrepCleanedSeafood,
                "Cleaned & Spiced Seafood", "சுத்தம் செய்த மசாலா மீன்",
                "Freshly scaled estuarine fish marinated in sea salt and turmeric ready for a clay curry pot.",
                "செதில் நீக்கிக் கழுவி, உப்பு மற்றும் மசாலா தடவிய புதிய மீன் துண்டுகள்.",
                ItemCategory.Material, baseValue: 54, maxStack: 15, weightKg: 0.50f);
        }

        private static void RegisterCookedDishes()
        {
            GameDataCatalog.RegisterItem(
                DishIdliSambar,
                "Mallipoo Idli & Sambar", "மல்லிப்பூ இட்லி & சாம்பார்",
                "Soft steamed jasmine-white rice cakes paired with hot drumstick-tomato lentil sambar.",
                "சூடான துவரம்பருப்பு சாம்பாருடன் பரிமாறப்படும் பஞ்சு போன்ற மல்லிப்பூ இட்லி.",
                ItemCategory.Consumable, baseValue: 96, maxStack: 12, weightKg: 0.45f,
                consumable: true, staminaRestore: 42f, hydrationRestore: 18f, coldResistanceDuration: 45f);

            GameDataCatalog.RegisterItem(
                DishNaatiDosa,
                "Ghee Naati Roast Dosa", "நெய் நாட்டு தோசை",
                "Golden crisp fermented rice crepe roasted over a hot iron kal with pure golden ghee.",
                "இரும்புக் கல்லில் சுத்தமான நெய் ஊற்றி மொறுமொறுப்பாகச் சுட்ட நாட்டு தோசை.",
                ItemCategory.Consumable, baseValue: 112, maxStack: 12, weightKg: 0.40f,
                consumable: true, staminaRestore: 48f, hydrationRestore: 10f, coldResistanceDuration: 30f);

            GameDataCatalog.RegisterItem(
                DishVenPongal,
                "Temple Ghee Ven Pongal", "நெய் வெண்பொங்கல்",
                "Silky rice and dal cooked slow with aromatic crushed peppercorn and golden Kangayam ghee.",
                "மிளகு, சீரகம் மற்றும் காங்கேயம் நெய் தாளித்துச் சமைத்த மணமணக்கும் வெண்பொங்கல்.",
                ItemCategory.Consumable, baseValue: 128, maxStack: 10, weightKg: 0.50f,
                consumable: true, staminaRestore: 56f, hydrationRestore: 12f, coldResistanceDuration: 90f);

            GameDataCatalog.RegisterItem(
                DishCurdRice,
                "Thayir Sadam (Curd Rice)", "தாளித்த தயிர் சாதம்",
                "Cooling mashed samba rice folded with clay-pot farm curd—the classic noon heat reliever.",
                "மண்பானைத் தயிரும் அரிசியும் கலந்து தாளித்த குளிர்ச்சியான மதிய உணவு.",
                ItemCategory.Consumable, baseValue: 88, maxStack: 12, weightKg: 0.45f,
                consumable: true, staminaRestore: 36f, hydrationRestore: 42f);

            GameDataCatalog.RegisterItem(
                DishThanjavurMeal,
                "Thanjavur Banana-Leaf Meal", "தஞ்சாவூர் வாழைஇலை சாப்பாடு",
                "Complete farmer feast of steamed rice, garden vegetable sambar, cool curd, and melted ghee.",
                "சூடான சோறு, காய்கறி சாம்பார், தயிர் மற்றும் நெய் இணைந்த முழுமையான தஞ்சை விருந்து.",
                ItemCategory.Consumable, baseValue: 175, maxStack: 8, weightKg: 0.75f,
                consumable: true, staminaRestore: 75f, hydrationRestore: 30f, coldResistanceDuration: 60f);

            GameDataCatalog.RegisterItem(
                DishMeenKuzhambu,
                "Clay-Pot Meen Kuzhambu", "மண்சட்டி மீன் குழம்பு சாதம்",
                "Tangy tamarind and ammi-ground masala fish curry simmered with rice in a seasoned clay chatti.",
                "மண்சட்டியில் புளி மற்றும் அம்மியில் அரைத்த மசாலா சேர்த்து சமைத்த மீன் குழம்பு.",
                ItemCategory.Consumable, baseValue: 188, maxStack: 8, weightKg: 0.65f,
                consumable: true, staminaRestore: 68f, hydrationRestore: 22f, coldResistanceDuration: 120f);

            GameDataCatalog.RegisterItem(
                DishPrawnRoast,
                "Karaikudi Pepper Prawn Fry", "காரைக்குடி மிளகு இறால் வறுவல்",
                "Fiery Chettinad spice-crusted tiger prawns pan-roasted in golden ghee.",
                "செட்டிநாடு வறுத்த மசாலா மற்றும் நெய்யில் வறுத்த சுவையான வரி இறால்.",
                ItemCategory.Consumable, baseValue: 215, maxStack: 10, weightKg: 0.45f,
                consumable: true, staminaRestore: 64f, hydrationRestore: 8f, coldResistanceDuration: 110f);

            GameDataCatalog.RegisterItem(
                DishEggMasala,
                "Country Egg Masala Roast", "நாட்டுக்கோழி முட்டை வறுவல்",
                "Farm-fresh Siruvidai eggs tossed on a sizzling pan with country tomato and roasted pepper.",
                "நாட்டுத் தக்காளி மற்றும் மிளகு மசாலா சேர்த்துத் தாளித்த நாட்டுக்கோழி முட்டை வறுவல்.",
                ItemCategory.Consumable, baseValue: 82, maxStack: 15, weightKg: 0.30f,
                consumable: true, staminaRestore: 38f, hydrationRestore: 10f, coldResistanceDuration: 45f);

            GameDataCatalog.RegisterItem(
                DishMasalaChai,
                "Nilgiris Spiced Masala Chai", "நீலகிரி மசாலா தேநீர்",
                "Steaming highland tea leaves boiled with Kangayam milk, palm jaggery, and warming mountain spice.",
                "பசும்பால், கருப்பட்டி மற்றும் மலை மசாலா சேர்த்துக் கொதிக்க வைத்த சூடான நீலகிரி தேநீர்.",
                ItemCategory.Consumable, baseValue: 74, maxStack: 15, weightKg: 0.30f,
                consumable: true, staminaRestore: 28f, hydrationRestore: 34f, coldResistanceDuration: 240f);

            GameDataCatalog.RegisterItem(
                DishPanchamirtham,
                "Karuppatti Banana Panchamirtham", "கருப்பட்டி வாழைப்பழ பஞ்சாமிர்தம்",
                "Mashed country banana folded with palm jaggery syrup and fragrant golden ghee.",
                "நாட்டு வாழைப்பழம், பனை கருப்பட்டி மற்றும் நெய் கலந்த சத்தான பஞ்சாமிர்தம்.",
                ItemCategory.Consumable, baseValue: 135, maxStack: 12, weightKg: 0.40f,
                consumable: true, staminaRestore: 52f, hydrationRestore: 20f);
        }

        private static void RegisterRecipes()
        {
            // ---- Prep Station Recipes ----
            GameDataCatalog.RegisterRecipe(
                RecipePrepBatter,
                "Grind Idli-Dosa Batter", "இட்லி-தோசை மாவு அரைத்தல்",
                "Wash delta rice and urad dal, soak with earthen-pot water, and grind silky smooth.",
                "பச்சரிசி மற்றும் உளுந்தைக் கழுவி ஊறவைத்து மண்பானை நீரில் மென்மையாக அரைக்கவும்.",
                PrepIdliDosaBatter, 2,
                new[] { (FarmContent.ProduceRice, 1), (BlackGram, 1), (CleanPotWater, 1) }, 1.0f);

            GameDataCatalog.RegisterRecipe(
                RecipePrepVeg,
                "Wash & Cut Vegetables", "காய்கறி கழுவி நறுக்குதல்",
                "Wash, peel, and neatly dice fresh country brinjal and tomato for curry & sambar pots.",
                "புதிய கத்தரிக்காய் மற்றும் தக்காளியைக் கழுவித் தோல் சீவி நறுக்கவும்.",
                PrepChoppedVeg, 2,
                new[] { (FarmContent.ProduceBrinjal, 1), (FarmContent.ProduceTomato, 1), (CleanPotWater, 1) }, 1.0f);

            GameDataCatalog.RegisterRecipe(
                RecipePrepMasala,
                "Grind Ammi Spice Paste", "அம்மி மசாலா அரைத்தல்",
                "Crush roasted Chettinad spices and aged tamarind into thick culinary paste on stone.",
                "வறுத்த மசாலாவும் புளியும் சேர்த்து அம்மிக்கல்லில் கெட்டியான விழுதாக அரைக்கவும்.",
                PrepGroundMasala, 2,
                new[] { (RoastedMasala, 1), (TamarindPulp, 1) }, 1.0f);

            GameDataCatalog.RegisterRecipe(
                RecipePrepSeafood,
                "Clean & Spice Catch", "மீன் சுத்தம் செய்து மசாலா தடவுதல்",
                "Clean fresh catch thoroughly, rub with sea salt and spices for cooking.",
                "புதிய மீனைச் சுத்தம் செய்து கடல் உப்பு மற்றும் மசாலா தடவித் தயாராக்கவும்.",
                PrepCleanedSeafood, 2,
                new[] { (FishermanContent.FishPearlspot, 1), (FishermanContent.SaltPack, 1), (RoastedMasala, 1) }, 1.0f);

            // ---- Hearth Cooking Recipes ----
            GameDataCatalog.RegisterRecipe(
                RecipeCookIdliSambar,
                "Steam Idli & Sambar", "இட்லி & சாம்பார் சமைத்தல்",
                "Steam fermented batter while simmering toor dal, tamarind, and cut vegetables into sambar.",
                "புளித்த மாவை ஆவியில் வேகவைத்துத் துவரம் பருப்பு காய்கறி சாம்பாருடன் தயாரிக்கவும்.",
                DishIdliSambar, 2,
                new[] { (PrepIdliDosaBatter, 1), (PigeonPea, 1), (PrepChoppedVeg, 1), (TamarindPulp, 1) }, 2.0f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookNaatiDosa,
                "Roast Ghee Naati Dosa", "நெய் நாட்டு தோசை சுடுதல்",
                "Crisp stone-ground batter over an oiled tawa with golden ghee and ground spice chutney.",
                "அரைத்த மாவைக் கல்லில் வார்த்து நெய் மற்றும் மசாலா விழுதுடன் மொறுமொறுப்பாகச் சுடவும்.",
                DishNaatiDosa, 2,
                new[] { (PrepIdliDosaBatter, 1), (LivestockContent.GoldenGhee, 1), (PrepGroundMasala, 1) }, 1.5f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookVenPongal,
                "Simmer Ghee Ven Pongal", "நெய் வெண்பொங்கல் சமைத்தல்",
                "Slow-simmer rice and toor dal until creamy, tempered with pepper spices and golden ghee.",
                "அரிசியும் துவரம்பருப்பும் குழைய வேகவைத்து மிளகு மசாலா, நெய் தாளிக்கவும்.",
                DishVenPongal, 1,
                new[] { (FarmContent.ProduceRice, 1), (PigeonPea, 1), (LivestockContent.GoldenGhee, 1), (RoastedMasala, 1) }, 2.0f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookCurdRice,
                "Mix Clay-Pot Curd Rice", "மண்பானை தயிர் சாதம் கிளறுதல்",
                "Mash warm delta rice into cool earthen-pot curd with fresh garden tomato.",
                "சூடான அரிசியை மண்பானைத் தயிர் மற்றும் தக்காளியுடன் குளிர்ச்சியாகக் கிளறவும்.",
                DishCurdRice, 1,
                new[] { (FarmContent.ProduceRice, 1), (LivestockContent.ClayPotCurd, 1), (FarmContent.ProduceTomato, 1) }, 1.2f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookThanjavurMeal,
                "Prepare Thanjavur Rice Meal", "தஞ்சாவூர் சாப்பாடு தயாரித்தல்",
                "Assemble a full banana-leaf rice feast uniting farmer veg, dal, curd, and ghee.",
                "அரிசி, காய்கறி, பருப்பு, தயிர் மற்றும் நெய் இணைந்த முழுமையான தஞ்சை விருந்து சமைக்கவும்.",
                DishThanjavurMeal, 1,
                new[] { (FarmContent.ProduceRice, 1), (PrepChoppedVeg, 1), (PigeonPea, 1), (LivestockContent.ClayPotCurd, 1), (LivestockContent.GoldenGhee, 1) }, 2.5f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookMeenKuzhambu,
                "Simmer Clay-Pot Meen Kuzhambu", "மண்சட்டி மீன் குழம்பு சமைத்தல்",
                "Bubble marinated backwater catch with ammi spice paste and hot steamed rice.",
                "மசாலா தடவிய மீனை அம்மியில் அரைத்த விழுதுடன் மண்சட்டியில் கொதிக்க வைத்துச் சோற்றுடன் பரிமாறவும்.",
                DishMeenKuzhambu, 1,
                new[] { (PrepCleanedSeafood, 1), (PrepGroundMasala, 1), (FarmContent.ProduceRice, 1) }, 2.2f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookPrawnRoast,
                "Roast Karaikudi Prawn Fry", "காரைக்குடி இறால் வறுவல்",
                "Sizzle brackish tiger prawns in roasted spice paste and golden clarified ghee.",
                "வரி இறாலை அரைத்த காரைக்குடி மசாலா மற்றும் நெய்யில் வறுத்தெடுக்கவும்.",
                DishPrawnRoast, 1,
                new[] { (FishermanContent.FishTigerPrawn, 1), (PrepGroundMasala, 1), (LivestockContent.GoldenGhee, 1) }, 1.8f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookEggMasala,
                "Fry Country Egg Masala", "நாட்டுக்கோழி முட்டை வறுவல்",
                "Whip country hen eggs on a hot hearth skillet with tomato and roasted spice mix.",
                "நாட்டுக்கோழி முட்டையைத் தக்காளி மற்றும் வறுத்த மசாலாவுடன் வறுத்தெடுக்கவும்.",
                DishEggMasala, 1,
                new[] { (LivestockContent.CountryEggs, 2), (FarmContent.ProduceTomato, 1), (RoastedMasala, 1) }, 1.2f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookMasalaChai,
                "Brew Nilgiris Masala Chai", "நீலகிரி மசாலா தேநீர் காய்ச்சுதல்",
                "Steep fresh tea leaves in simmering Kangayam milk sweetened with palm jaggery and spice.",
                "புதிய தேயிலையைப் பசும்பால், கருப்பட்டி மற்றும் மசாலாவுடன் கொதிக்க வைக்கவும்.",
                DishMasalaChai, 2,
                new[] { (ChennaiOpeningContent.ItemTeaLeaves, 1), (LivestockContent.FreshMilk, 1), (ChennaiOpeningContent.ItemPalmJaggery, 1), (RoastedMasala, 1) }, 1.2f);

            GameDataCatalog.RegisterRecipe(
                RecipeCookPanchamirtham,
                "Simmer Banana Panchamirtham", "வாழைப்பழ பஞ்சாமிர்தம்",
                "Fold ripe country bananas into palm jaggery syrup and fragrant golden ghee.",
                "பழுத்த வாழைப்பழத்தைக் கருப்பட்டிப் பாகு மற்றும் நெய்யுடன் கலந்து சமைக்கவும்.",
                DishPanchamirtham, 1,
                new[] { (FarmContent.ProduceBanana, 1), (ChennaiOpeningContent.ItemPalmJaggery, 1), (LivestockContent.GoldenGhee, 1) }, 1.4f);
        }
    }
}
