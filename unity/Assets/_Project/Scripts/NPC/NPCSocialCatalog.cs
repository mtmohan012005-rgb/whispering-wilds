using System;
using System.Collections.Generic;
using WhisperingWilds.Campaign;
using WhisperingWilds.Characters;
using WhisperingWilds.Data;
using WhisperingWilds.Gameplay;
using WhisperingWilds.World;

namespace WhisperingWilds.NPC
{
    public enum GiftAffinity
    {
        Neutral = 0,
        Liked = 1,
        Favorite = 2
    }

    [Serializable]
    public sealed class RegionalVillagerTemplate
    {
        public string npcId;
        public string displayNameEn;
        public string displayNameTa;
        public NPCOccupation occupation;
        public string professionEn;
        public string professionTa;
        public string modelKey;
        public string workAnchorId;
        public string homeAnchorId;
        public string socialAnchorId;
        public string[] favoriteGifts;
        public string[] likedGifts;
        public string bioEn;
        public string bioTa;
    }

    /// <summary>
    /// Authoritative Phase 4 social catalog mapping Tamil Nadu residents across all 9 regions
    /// to weather/season-aware daily routines, gift affinities, bilingual village chatter,
    /// trust-tier benefits, and community rosters.
    /// </summary>
    public static class NPCSocialCatalog
    {
        public const int MaxDailyGreetTrustGain = 3;
        public const int FavoriteGiftTrustGain = 10;
        public const int LikedGiftTrustGain = 6;
        public const int NeutralGiftTrustGain = 4;
        public const int WeatherFavorBonusTrust = 2;

        private static readonly string[] GeneralFoodGifts =
        {
            CookingContent.DishIdliSambar,
            CookingContent.DishNaatiDosa,
            CookingContent.DishVenPongal,
            CookingContent.DishCurdRice,
            CookingContent.DishThanjavurMeal,
            CookingContent.DishMasalaChai,
            CookingContent.DishPanchamirtham,
            FarmContent.ProduceBanana,
            FarmContent.ProducePalmyra
        };

        private static readonly Dictionary<string, RegionalVillagerTemplate> Profiles =
            new Dictionary<string, RegionalVillagerTemplate>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, List<RegionalVillagerTemplate>> RegionalRosters =
            new Dictionary<string, List<RegionalVillagerTemplate>>(StringComparer.OrdinalIgnoreCase);

        private static bool initialized;

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            RegisterProfile(new RegionalVillagerTemplate
            {
                npcId = "murugan",
                displayNameEn = "Murugan",
                displayNameTa = "முருகன்",
                occupation = NPCOccupation.Shopkeeper,
                professionEn = "Tea Kadai Owner",
                professionTa = "தேய்க்கடை உரிமையாளர்",
                modelKey = "murugan",
                workAnchorId = "chennai_tea_kadai",
                socialAnchorId = "chennai_tea_kadai",
                homeAnchorId = "chennai_home_murugan",
                favoriteGifts = new[] { CookingContent.DishMasalaChai, FarmContent.ProduceTea, LivestockContent.FreshMilk, CookingContent.DishVenPongal },
                likedGifts = new[] { LivestockContent.GoldenGhee, FarmContent.ProduceBanana, CookingContent.DishIdliSambar },
                bioEn = "Serves boiling brass-tumbler chai at dawn and swaps George Town gossip with passing auto drivers.",
                bioTa = "அதிகாலையில் வெண்கலக் குவளையில் சூடான தேநீர் வழங்கி ஜார்ஜ் டவுன் செய்திகளைப் பகிர்கிறார்."
            });

            RegisterProfile(new RegionalVillagerTemplate
            {
                npcId = "velu",
                displayNameEn = "Velu",
                displayNameTa = "வேலு",
                occupation = NPCOccupation.Resident,
                professionEn = "Auto Driver & District Guide",
                professionTa = "ஆட்டோ ஓட்டுநர் & வழிகாட்டி",
                modelKey = "velu",
                workAnchorId = "chennai_tea_kadai",
                socialAnchorId = "chennai_social_bench_east",
                homeAnchorId = "chennai_home_velu",
                favoriteGifts = new[] { CookingContent.DishIdliSambar, CookingContent.DishEggMasala, CookingContent.DishMasalaChai },
                likedGifts = new[] { CookingContent.DishNaatiDosa, FarmContent.ProducePalmyra, ArtisanContent.StoneLamp },
                bioEn = "Knows every lane from Parry's Corner to the Marina docks and checks road drainage during monsoon squalls.",
                bioTa = "பாரிஸ் முதல் மெரினா வரை உள்ள எல்லா சாலைகளையும் அறிந்து மழைக்காலத்தில் பாதைகளைக் கண்காணிக்கிறார்."
            });

            RegisterProfile(new RegionalVillagerTemplate
            {
                npcId = "meenakshi",
                displayNameEn = "Meenakshi",
                displayNameTa = "மீனாட்சி",
                occupation = NPCOccupation.CraftWorker,
                professionEn = "Field Reporter & Chronicler",
                professionTa = "கள செய்தியாளர் & பதிவாளர்",
                modelKey = "meenakshi",
                workAnchorId = "chennai_high_court_plaza",
                socialAnchorId = "chennai_social_bench_east",
                homeAnchorId = "chennai_home_meenakshi",
                favoriteGifts = new[] { ArtisanContent.MalliGarland, CookingContent.DishCurdRice, CookingContent.DishMasalaChai },
                likedGifts = new[] { CookingContent.DishThanjavurMeal, ArtisanContent.AthangudiFloralTile, FarmContent.ProduceTea },
                bioEn = "Cross-checks coastal land ledgers at High Court Plaza by day and interviews elders by dusk.",
                bioTa = "பகலில் உயர்நீதிமன்ற ஆவணங்களைப் பரிசீலித்து மாலையில் ஊர் பெரியவர்களிடம் உரையாடுகிறார்."
            });

            RegisterProfile(new RegionalVillagerTemplate
            {
                npcId = "selvam",
                displayNameEn = "Selvam",
                displayNameTa = "செல்வம்",
                occupation = NPCOccupation.Fisherman,
                professionEn = "Catamaran Boatman",
                professionTa = "கட்டுமர மீனவர்",
                modelKey = "selvam",
                workAnchorId = "chennai_fish_market",
                socialAnchorId = "chennai_dock_gate",
                homeAnchorId = "chennai_home_selvam",
                favoriteGifts = new[] { CookingContent.DishMeenKuzhambu, CookingContent.DishPrawnRoast, WoodcutterContent.TimberBambooPoles },
                likedGifts = new[] { FishermanContent.BaitPrawnPaste, CookingContent.DishCurdRice, FarmContent.ProduceRice },
                bioEn = "Reads Bay of Bengal swells before sunrise and tracks estuarine water clarity along the coast.",
                bioTa = "சூரிய உதயத்திற்கு முன் கடல் அலைகளைக் கணித்து கடலோர நீரின் தூய்மையைக் கண்காணிக்கிறார்."
            });

            // ---- Additional regional community villagers across Tamil Nadu ----
            RegisterRegionalTemplate("chennai", Profiles["murugan"]);
            RegisterRegionalTemplate("chennai", Profiles["velu"]);
            RegisterRegionalTemplate("chennai", Profiles["meenakshi"]);
            RegisterRegionalTemplate("chennai", Profiles["selvam"]);
            RegisterRegionalTemplate("chennai", new RegionalVillagerTemplate
            {
                npcId = "anitha_cook",
                displayNameEn = "Anitha Akka",
                displayNameTa = "அனிதா அக்கா",
                occupation = NPCOccupation.Cook,
                professionEn = "George Town Tiffin Cook",
                professionTa = "ஜார்ஜ் டவுன் டிபன் சமையல்காரர்",
                modelKey = "meenakshi",
                workAnchorId = "chennai_tea_kadai",
                socialAnchorId = "chennai_social_bench_east",
                homeAnchorId = "chennai_home_meenakshi",
                favoriteGifts = new[] { FarmContent.ProduceRice, LivestockContent.FreshMilk, WoodcutterContent.TimberFirewoodBundle },
                likedGifts = new[] { FarmContent.ProduceBanana, LivestockContent.GoldenGhee, CookingContent.DishMasalaChai },
                bioEn = "Steams idlis before sunrise on clay stoves and shuts the thatched rain hood the moment Bay showers blow in.",
                bioTa = "சூரிய உதயத்திற்கு முன் மண் அடுப்பில் இட்லி அவித்து மழை மேகம் வந்தால் கூரையை மூடுகிறார்."
            });
            RegisterRegionalTemplate("chennai", new RegionalVillagerTemplate
            {
                npcId = "karthik_seller",
                displayNameEn = "Karthik",
                displayNameTa = "கார்த்திக்",
                occupation = NPCOccupation.MarketSeller,
                professionEn = "Kothawal Bazaar Provision Seller",
                professionTa = "கொத்தவால் சாவடி சந்தை வியாபாரி",
                modelKey = "velu",
                workAnchorId = "chennai_fish_market",
                socialAnchorId = "chennai_tea_kadai",
                homeAnchorId = "chennai_home_velu",
                favoriteGifts = new[] { CookingContent.DishCurdRice, FarmContent.ProduceRice, FishermanContent.FishPearlspot },
                likedGifts = new[] { CookingContent.DishIdliSambar, FarmContent.ProducePalmyra, ArtisanContent.MalliGarland },
                bioEn = "Tracks wholesale grain baskets across Kothawal Chavadi and adjusts stall prices by daily monsoon supply.",
                bioTa = "கொத்தவால் சாவடியில் தினசரி வரத்தைப் பொறுத்து நியாய விலையில் காய்கறி தானியங்களை விற்கிறார்."
            });

            RegisterRegionalTemplate("thanjavur", new RegionalVillagerTemplate
            {
                npcId = "kalaiyarasi_herder",
                displayNameEn = "Kalaiyarasi",
                displayNameTa = "கலையரசி",
                occupation = NPCOccupation.LivestockFarmer,
                professionEn = "Delta Dairy & Calf Keeper",
                professionTa = "டெல்டா பால்பண்ணை பராமரிப்பாளர்",
                modelKey = "meenakshi",
                workAnchorId = "thanjavur_paddy_anchor",
                socialAnchorId = "thanjavur_thinnai_social",
                homeAnchorId = "thanjavur_shelter_home",
                favoriteGifts = new[] { LivestockContent.GoldenGhee, CookingContent.DishVenPongal, LivestockContent.FodderBundle },
                likedGifts = new[] { FarmContent.ProduceRice, CookingContent.DishCurdRice, ArtisanContent.MalliGarland },
                bioEn = "Tends Umblachery cattle at dawn, churns golden ghee at midday, and shelters calves inside during heat or squalls.",
                bioTa = "உம்பளாச்சேரி மாடுகளை அதிகாலையில் பராமரித்து வெயில் அல்லது மழையில் கொட்டிலில் பாதுகாக்கிறார்."
            });
            RegisterRegionalTemplate("thanjavur", new RegionalVillagerTemplate
            {
                npcId = "arumugam_farmer",
                displayNameEn = "Arumugam",
                displayNameTa = "ஆறுமுகம்",
                occupation = NPCOccupation.Farmer,
                professionEn = "Kaveri Paddy Farmer",
                professionTa = "காவிரி நெல் விவசாயி",
                modelKey = "farmer",
                workAnchorId = "thanjavur_paddy_anchor",
                socialAnchorId = "thanjavur_thinnai_social",
                homeAnchorId = "thanjavur_shelter_home",
                favoriteGifts = new[] { CookingContent.DishThanjavurMeal, FarmContent.FertilizerCompost, CookingContent.DishCurdRice },
                likedGifts = new[] { FarmContent.SeedPaddy, WoodcutterContent.TimberBambooPoles, LivestockContent.ClayPotCurd },
                bioEn = "Guards the sluice gates along the Cauvery channels and shares heirloom Samba paddy wisdom.",
                bioTa = "காவிரி கால்வாய்களைப் பராமரித்து பாரம்பரிய சம்பா நெல் சாகுபடி அறிவைப் பகிர்கிறார்."
            });
            RegisterRegionalTemplate("thanjavur", new RegionalVillagerTemplate
            {
                npcId = "annamalai_elder",
                displayNameEn = "Annamalai Thatha",
                displayNameTa = "அண்ணாமலை தாத்தா",
                occupation = NPCOccupation.Elder,
                professionEn = "Temple Granary Elder",
                professionTa = "கோயில் களஞ்சியப் பெரியவர்",
                modelKey = "siddhar",
                workAnchorId = "thanjavur_temple_mandapam",
                socialAnchorId = "thanjavur_thinnai_social",
                homeAnchorId = "thanjavur_shelter_home",
                favoriteGifts = new[] { CookingContent.DishPanchamirtham, ArtisanContent.MalliGarland, LivestockContent.GoldenGhee },
                likedGifts = new[] { FarmContent.ProduceBanana, CookingContent.DishVenPongal, FarmContent.ProduceRice },
                bioEn = "Leads early-morning prayers at the Brihadeeswarar shrine steps and tracks monsoon harvests.",
                bioTa = "அதிகாலை கோயில் வழிபாட்டை வழிநடத்தி மழைக்கால அறுவடைகளைக் கணிக்கிறார்."
            });
            RegisterRegionalTemplate("thanjavur", new RegionalVillagerTemplate
            {
                npcId = "lakshmi_cook",
                displayNameEn = "Lakshmi Amma",
                displayNameTa = "லட்சுமி அம்மா",
                occupation = NPCOccupation.Cook,
                professionEn = "Delta Kitchen & Meal Cook",
                professionTa = "டெல்டா அன்னதான சமையல்காரர்",
                modelKey = "meenakshi",
                workAnchorId = "thanjavur_thinnai_social",
                socialAnchorId = "thanjavur_thinnai_social",
                homeAnchorId = "thanjavur_shelter_home",
                favoriteGifts = new[] { FarmContent.ProduceRice, LivestockContent.GoldenGhee, WoodcutterContent.TimberFirewoodBundle },
                likedGifts = new[] { LivestockContent.ClayPotCurd, FarmContent.ProduceBanana, CookingContent.DishCurdRice },
                bioEn = "Simmers banana-leaf delta lunches from fresh Samba grain and feeds farmers after morning field shifts.",
                bioTa = "சம்பா அரிசியால் மதிய உணவு சமைத்து காலை வயல் பணி முடிந்த விவசாயிகளுக்குப் பரிமாறுகிறார்."
            });

            RegisterRegionalTemplate("pichavaram", new RegionalVillagerTemplate
            {
                npcId = "mani_boatman",
                displayNameEn = "Mani",
                displayNameTa = "மணி",
                occupation = NPCOccupation.Fisherman,
                professionEn = "Mangrove Canoe Skipper",
                professionTa = "சதுப்புநிலப் படகு மாலுமி",
                modelKey = "fisher",
                workAnchorId = "pichavaram_jetty_anchor",
                socialAnchorId = "pichavaram_social_verandah",
                homeAnchorId = "pichavaram_shelter_hut",
                favoriteGifts = new[] { CookingContent.DishPrawnRoast, FishermanContent.GearCastNet, CookingContent.DishMeenKuzhambu },
                likedGifts = new[] { WoodcutterContent.TimberBambooPoles, CookingContent.DishMasalaChai, FarmContent.ProducePalmyra },
                bioEn = "Navigates submerged Rhizophora tunnels by tide bell and shelters crew beneath palm eaves in storms.",
                bioTa = "அலையோட்டத்தை அறிந்து சதுப்புநிலக் கால்வாய்களில் படகு செலுத்தி புயலில் குழுவைக் காக்கிறார்."
            });
            RegisterRegionalTemplate("pichavaram", new RegionalVillagerTemplate
            {
                npcId = "kaveri_fisher",
                displayNameEn = "Kaveri Akka",
                displayNameTa = "காவிரி அக்கா",
                occupation = NPCOccupation.MarketSeller,
                professionEn = "Solar Salt & Dry-Fish Seller",
                professionTa = "உப்பு & கருவாடு சந்தை வியாபாரி",
                modelKey = "artisan",
                workAnchorId = "pichavaram_jetty_anchor",
                socialAnchorId = "pichavaram_social_verandah",
                homeAnchorId = "pichavaram_shelter_hut",
                favoriteGifts = new[] { CookingContent.DishThanjavurMeal, FarmContent.ProduceRice, CookingContent.DishCurdRice },
                likedGifts = new[] { FishermanContent.SaltPack, CookingContent.DishMasalaChai, LivestockContent.ClayPotCurd },
                bioEn = "Dries pearlspot fillets on woven bamboo racks and sells cured fish beside the jetty stalls.",
                bioTa = "மூங்கில் தட்டுகளில் மீன்களை உலர்த்தி துறைமுக சந்தையில் விற்கிறார்."
            });
            RegisterRegionalTemplate("pichavaram", new RegionalVillagerTemplate
            {
                npcId = "natesan_mangrove",
                displayNameEn = "Natesan",
                displayNameTa = "நடேசன்",
                occupation = NPCOccupation.Forester,
                professionEn = "Estuary Mangroves Watcher",
                professionTa = "சதுப்புநிலக் காவலர்",
                modelKey = "forest-guide",
                workAnchorId = "pichavaram_jetty_anchor",
                socialAnchorId = "pichavaram_social_verandah",
                homeAnchorId = "pichavaram_shelter_hut",
                favoriteGifts = new[] { CookingContent.DishVenPongal, FarmContent.ProducePalmyra, CookingContent.DishMasalaChai },
                likedGifts = new[] { CookingContent.DishIdliSambar, FarmContent.ProduceBanana, LivestockContent.FreshMilk },
                bioEn = "Inspects nursery propagules every morning and gathers families inside the community hall during cyclones.",
                bioTa = "கண்டல் கன்றுகளை தினமும் கண்காணித்து புயலில் ஊராரை பாதுகாப்பகத்தில் ஒருங்கிணைக்கிறார்."
            });

            RegisterRegionalTemplate("chettinad", new RegionalVillagerTemplate
            {
                npcId = "velu_artisan",
                displayNameEn = "Athangudi Velu",
                displayNameTa = "ஆத்தங்குடி வேலு",
                occupation = NPCOccupation.CraftWorker,
                professionEn = "Athangudi Master Tilemaker",
                professionTa = "ஆத்தங்குடி கல் பதிப்பாளர்",
                modelKey = "artisan",
                workAnchorId = "chettinad_kiln_anchor",
                socialAnchorId = "chettinad_courtyard_thinnai",
                homeAnchorId = "chettinad_mansion_shelter",
                favoriteGifts = new[] { ArtisanContent.TeakDoorRosette, CookingContent.DishPrawnRoast, CookingContent.DishMasalaChai },
                likedGifts = new[] { CookingContent.DishThanjavurMeal, LivestockContent.GoldenGhee, WoodcutterContent.TimberTeakPlank },
                bioEn = "Presses glass-smooth floral tiles by morning sun and brings batches under colonnades if clouds gather.",
                bioTa = "காலை வெயிலில் ஆத்தங்குடி பூக்கற்களை வார்த்து மழை மேகம் வந்தால் மண்டபத்திற்குள் பாதுகாக்கிறார்."
            });
            RegisterRegionalTemplate("chettinad", new RegionalVillagerTemplate
            {
                npcId = "nachiyar_patrician",
                displayNameEn = "Nachiyar Aachi",
                displayNameTa = "நாச்சியார் ஆச்சி",
                occupation = NPCOccupation.Elder,
                professionEn = "Heritage Mansion Matriarch",
                professionTa = "செட்டிநாடு மாளிகைப் பெரியவர்",
                modelKey = "meenakshi",
                workAnchorId = "chettinad_courtyard_thinnai",
                socialAnchorId = "chettinad_courtyard_thinnai",
                homeAnchorId = "chettinad_mansion_shelter",
                favoriteGifts = new[] { CookingContent.DishPanchamirtham, ArtisanContent.MalliGarland, LivestockContent.GoldenGhee },
                likedGifts = new[] { CookingContent.DishVenPongal, CookingContent.DishThanjavurMeal, FarmContent.ProduceRice },
                bioEn = "Keeps bronze spice chests gleaming and hosts evening neighborhood stories around the courtyard pillars.",
                bioTa = "செம்பு மசாலாப் பெட்டிகளைப் பராமரித்து மாலை நேரங்களில் முற்றத் தூண்களருகே கதைகள் பகிர்கிறார்."
            });
            RegisterRegionalTemplate("chettinad", new RegionalVillagerTemplate
            {
                npcId = "kumaran_caravan",
                displayNameEn = "Kumaran",
                displayNameTa = "குமரன்",
                occupation = NPCOccupation.Shopkeeper,
                professionEn = "Karaikudi Spice Merchant",
                professionTa = "காரைக்குடி மசாலா வணிகர்",
                modelKey = "kumaran",
                workAnchorId = "chettinad_kiln_anchor",
                socialAnchorId = "chettinad_courtyard_thinnai",
                homeAnchorId = "chettinad_mansion_shelter",
                favoriteGifts = new[] { CookingContent.DishEggMasala, CookingContent.RoastedMasala, CookingContent.DishPrawnRoast },
                likedGifts = new[] { ArtisanContent.AthangudiFloralTile, CookingContent.DishMasalaChai, LivestockContent.BuffaloMilk },
                bioEn = "Compares pepper harvests with traveling carts and checks Karaikudi market wholesale postings.",
                bioTa = "வணிக வண்டிகளுடன் மிளகு விலையை ஒப்பிட்டு மொத்த ஆர்டர்களை ஒருங்கிணைக்கிறார்."
            });

            RegisterRegionalTemplate("mamallapuram", new RegionalVillagerTemplate
            {
                npcId = "sundaram_sculptor",
                displayNameEn = "Sundaram Sthapathi",
                displayNameTa = "சுந்தரம் ஸ்தபதி",
                occupation = NPCOccupation.CraftWorker,
                professionEn = "Master Granite Sculptor",
                professionTa = "கலைக் கல் ஸ்தபதி",
                modelKey = "artisan",
                workAnchorId = "mamallapuram_quarry_anchor",
                socialAnchorId = "mamallapuram_shore_mandapam",
                homeAnchorId = "mamallapuram_workshop_shelter",
                favoriteGifts = new[] { WoodcutterContent.Whetstone, CookingContent.DishVenPongal, ArtisanContent.StoneLamp },
                likedGifts = new[] { CookingContent.DishMasalaChai, CookingContent.DishCurdRice, FarmContent.ProduceBanana },
                bioEn = "Tunes iron chisels before coastal mist lifts and teaches apprentice carvers Pallava relief proportions.",
                bioTa = "கடல் பனி விலகும் முன் உளிகளைத் தீட்டி பல்லவ சிற்ப இலக்கணத்தைக் கற்பிக்கிறார்."
            });
            RegisterRegionalTemplate("mamallapuram", new RegionalVillagerTemplate
            {
                npcId = "kavitha_shore",
                displayNameEn = "Kavitha",
                displayNameTa = "கவிதா",
                occupation = NPCOccupation.Resident,
                professionEn = "Shell Craft & Guide",
                professionTa = "சங்கு கைவினை & வழிகாட்டி",
                modelKey = "meenakshi",
                workAnchorId = "mamallapuram_shore_mandapam",
                socialAnchorId = "mamallapuram_shore_mandapam",
                homeAnchorId = "mamallapuram_workshop_shelter",
                favoriteGifts = new[] { ArtisanContent.MalliGarland, CookingContent.DishIdliSambar, CookingContent.DishMasalaChai },
                likedGifts = new[] { FishermanContent.FishPearlspot, CookingContent.DishPanchamirtham, FarmContent.ProduceTea },
                bioEn = "Welcomes travelers at the shore mandapam and alerts quarrymen ahead of gusty bay squalls.",
                bioTa = "கடற்கரை மண்டபத்தில் பயணிகளை வரவேற்று புயல் காற்று வரும் முன் சிற்பிகளுக்குத் தெரிவிக்கிறார்."
            });
            RegisterRegionalTemplate("mamallapuram", new RegionalVillagerTemplate
            {
                npcId = "rajan_shore_fisher",
                displayNameEn = "Rajan",
                displayNameTa = "ராஜன்",
                occupation = NPCOccupation.Fisherman,
                professionEn = "Shore Temple Net Caster",
                professionTa = "கடற்கரை வலை வீசும் மீனவர்",
                modelKey = "selvam",
                workAnchorId = "mamallapuram_quarry_anchor",
                socialAnchorId = "mamallapuram_shore_mandapam",
                homeAnchorId = "mamallapuram_workshop_shelter",
                favoriteGifts = new[] { CookingContent.DishMeenKuzhambu, FishermanContent.BaitEarthworm, CookingContent.DishNaatiDosa },
                likedGifts = new[] { CookingContent.DishMasalaChai, WoodcutterContent.TimberFirewoodBundle, LivestockContent.FreshMilk },
                bioEn = "Ties evening nets beside the lighthouse boulders and joins the mandapam bench after sunset.",
                bioTa = "மாலையில் கலங்கரை விளக்கப் பாறைகளருகே வலைகளைச் சீராக்கி மண்டபத்தில் கூடுகிறார்."
            });

            RegisterRegionalTemplate("nilgiris", new RegionalVillagerTemplate
            {
                npcId = "nilgiris_tea_stall_keeper",
                displayNameEn = "Selvi",
                displayNameTa = "செல்வி",
                occupation = NPCOccupation.Shopkeeper,
                professionEn = "Highland Tea Stall Keeper",
                professionTa = "நீலகிரி தேநீர்க்கடைக்காரர்",
                modelKey = "tea-worker",
                workAnchorId = "nilgiris_tea_kadai_anchor",
                socialAnchorId = "nilgiris_hearth_verandah",
                homeAnchorId = "nilgiris_cottage_shelter",
                favoriteGifts = new[] { FarmContent.ProduceTea, CookingContent.DishMasalaChai, LivestockContent.FreshMilk },
                likedGifts = new[] { CookingContent.DishVenPongal, LivestockContent.GoldenGhee, WoodcutterContent.TimberFirewoodBundle },
                bioEn = "Simmers Nilgiris spiced chai against mountain chill and warms pluckers between mist waves.",
                bioTa = "மலைக் குளிரில் மசாலா தேநீர் காய்ச்சி தேயிலைத் தொழிலாளர்களுக்குச் சூடு தருகிறார்."
            });
            RegisterRegionalTemplate("nilgiris", new RegionalVillagerTemplate
            {
                npcId = "kannan_tea_plucker",
                displayNameEn = "Kannan",
                displayNameTa = "கண்ணன்",
                occupation = NPCOccupation.TeaWorker,
                professionEn = "Senior Tea Estate Plucker",
                professionTa = "மூத்த தேயிலைத் தோட்டப் பணியாளர்",
                modelKey = "kannan",
                workAnchorId = "nilgiris_estate_terrace",
                socialAnchorId = "nilgiris_hearth_verandah",
                homeAnchorId = "nilgiris_cottage_shelter",
                favoriteGifts = new[] { CookingContent.DishEggMasala, CookingContent.DishMasalaChai, WoodcutterContent.ResinGrip },
                likedGifts = new[] { CookingContent.DishIdliSambar, FarmContent.ProduceTea, CookingContent.DishVenPongal },
                bioEn = "Nips only two leaves and a bud along misty ridge terraces and gathers by Selvi's brazier at dusk.",
                bioTa = "பனி படர்ந்த சரிவுகளில் கொழுந்து தேயிலைகளைப் பறித்து மாலையில் செல்வி கடை அடுப்பருகே கூடுகிறார்."
            });
            RegisterRegionalTemplate("nilgiris", new RegionalVillagerTemplate
            {
                npcId = "vasanthi_botanist",
                displayNameEn = "Vasanthi",
                displayNameTa = "வசந்தி",
                occupation = NPCOccupation.Forester,
                professionEn = "Shola Sanctuary Watcher",
                professionTa = "சோலைக்காடு ஆய்வாளர்",
                modelKey = "forest-guide",
                workAnchorId = "nilgiris_estate_terrace",
                socialAnchorId = "nilgiris_hearth_verandah",
                homeAnchorId = "nilgiris_cottage_shelter",
                favoriteGifts = new[] { CookingContent.DishPanchamirtham, ArtisanContent.MalliGarland, CookingContent.DishMasalaChai },
                likedGifts = new[] { FarmContent.ProduceRice, FarmContent.ProduceBanana, LivestockContent.ClayPotCurd },
                bioEn = "Monitors Kurinji bloom slopes and coordinates highland frost & rain alerts with villagers.",
                bioTa = "குறிஞ்சிச் சரிவுகளைக் கண்காணித்து மலைப் பனி மற்றும் மழை எச்சரிக்கைகளைப் பகிர்கிறார்."
            });

            RegisterRegionalTemplate("madurai", new RegionalVillagerTemplate
            {
                npcId = "meenakshi_weaver",
                displayNameEn = "Meenakshi (Flower Weaver)",
                displayNameTa = "மீனாட்சி (பூக்கட்டி)",
                occupation = NPCOccupation.CraftWorker,
                professionEn = "Madurai Malli Garland Weaver",
                professionTa = "மதுரை மல்லி மாலை தொடுப்பவர்",
                modelKey = "meenakshi",
                workAnchorId = "madurai_flower_market_anchor",
                socialAnchorId = "madurai_temple_gopuram_steps",
                homeAnchorId = "madurai_weaver_shelter",
                favoriteGifts = new[] { ArtisanContent.MalliBuds, ArtisanContent.RosewaterAtomizer, ArtisanContent.MalliGarland },
                likedGifts = new[] { CookingContent.DishCurdRice, CookingContent.DishMasalaChai, CookingContent.DishPanchamirtham },
                bioEn = "Weaves fragrant Madurai malli knots at sunrise and carries misted garlands to the eastern gopuram.",
                bioTa = "அதிகாலையில் நறுமண மதுரை மல்லி மாலைகளைத் தொடுத்து கிழக்குக் கோபுர வாசலுக்கு எடுத்துச் செல்கிறார்."
            });
            RegisterRegionalTemplate("madurai", new RegionalVillagerTemplate
            {
                npcId = "pandian_priest",
                displayNameEn = "Pandian Ayya",
                displayNameTa = "பாண்டியன் ஐயா",
                occupation = NPCOccupation.Elder,
                professionEn = "Gopuram Lamp & Chime Elder",
                professionTa = "கோபுர விளக்குப் பெரியவர்",
                modelKey = "siddhar",
                workAnchorId = "madurai_temple_gopuram_steps",
                socialAnchorId = "madurai_temple_gopuram_steps",
                homeAnchorId = "madurai_weaver_shelter",
                favoriteGifts = new[] { ArtisanContent.MalliGarland, LivestockContent.GoldenGhee, CookingContent.DishPanchamirtham },
                likedGifts = new[] { ArtisanContent.MarigoldFestoon, FarmContent.ProduceBanana, CookingContent.DishVenPongal },
                bioEn = "Lights brass oil lamps at dusk and welcomes pilgrims sharing prasad along the mandapam pillars.",
                bioTa = "சந்தி வேளையில் வெண்கல விளக்குகளை ஏற்றி மண்டபத்தில் பக்தர்களை வரவேற்கிறார்."
            });
            RegisterRegionalTemplate("madurai", new RegionalVillagerTemplate
            {
                npcId = "thangam_vendor",
                displayNameEn = "Thangam",
                displayNameTa = "தங்கம்",
                occupation = NPCOccupation.MarketSeller,
                professionEn = "Jigarthanda & Flower Stall Seller",
                professionTa = "ஜிகர்தண்டா & பூ சந்தை வியாபாரி",
                modelKey = "murugan",
                workAnchorId = "madurai_flower_market_anchor",
                socialAnchorId = "madurai_temple_gopuram_steps",
                homeAnchorId = "madurai_weaver_shelter",
                favoriteGifts = new[] { LivestockContent.BuffaloMilk, CookingContent.DishCurdRice, FarmContent.ProducePalmyra },
                likedGifts = new[] { CookingContent.DishThanjavurMeal, ArtisanContent.MalliGarland, LivestockContent.FreshMilk },
                bioEn = "Keeps the temple street buzzing till late evening with chilled milk drinks and wholesale market news.",
                bioTa = "இரவு வரை கோயில் தெருவை கலகலப்பாக வைத்து சந்தைச் செய்திகளைப் பரிமாறுகிறார்."
            });

            RegisterRegionalTemplate("agasthyamalai", new RegionalVillagerTemplate
            {
                npcId = "maruthan_woodcutter",
                displayNameEn = "Maruthan",
                displayNameTa = "மருதன்",
                occupation = NPCOccupation.Woodcutter,
                professionEn = "Western Ghats Woodcutter & Forester",
                professionTa = "மேற்குத் தொடர்ச்சி மரவெட்டி & காப்பாளர்",
                modelKey = "forest-guide",
                workAnchorId = "agasthya_grove_anchor",
                socialAnchorId = "agasthya_ranger_hearth",
                homeAnchorId = "agasthya_hut_shelter",
                favoriteGifts = new[] { WoodcutterContent.Whetstone, WoodcutterContent.ResinGrip, CookingContent.DishVenPongal },
                likedGifts = new[] { CookingContent.DishMasalaChai, CookingContent.DishIdliSambar, FarmContent.ProduceBanana },
                bioEn = "Marks wind-felled timber responsibly and checks hillside trails after heavy mountain downpours.",
                bioTa = "வன மரங்களைப் பொறுப்புடன் பராமரித்து மழைக்குப் பின் மலைப் பாதைகளைச் சரிபார்க்கிறார்."
            });
            RegisterRegionalTemplate("agasthyamalai", new RegionalVillagerTemplate
            {
                npcId = "poongodi_herbalist",
                displayNameEn = "Poongodi",
                displayNameTa = "பூங்கொடி",
                occupation = NPCOccupation.CraftWorker,
                professionEn = "Siddha Herb Gatherer",
                professionTa = "சித்த மூலிகை சேகரிப்பாளர்",
                modelKey = "meenakshi",
                workAnchorId = "agasthya_grove_anchor",
                socialAnchorId = "agasthya_ranger_hearth",
                homeAnchorId = "agasthya_hut_shelter",
                favoriteGifts = new[] { FarmContent.ProduceTea, CookingContent.DishPanchamirtham, LivestockContent.GoldenGhee },
                likedGifts = new[] { CookingContent.DishCurdRice, ArtisanContent.MalliGarland, FarmContent.ProduceRice },
                bioEn = "Dries forest spices under thatched sheds and brews warm herbal decoctions during chill mist.",
                bioTa = "மூலிகைகளை நிழலில் உலர்த்தி குளிர்ந்த பனியில் சூடான கஷாயம் தயாரிக்கிறார்."
            });
            RegisterRegionalTemplate("agasthyamalai", new RegionalVillagerTemplate
            {
                npcId = "siddhar_agastya",
                displayNameEn = "Agathiyan Elder",
                displayNameTa = "அகத்தியன் பெரியவர்",
                occupation = NPCOccupation.Elder,
                professionEn = "Podhigai Shrine Keeper",
                professionTa = "பொதிகைச் சந்நிதிப் பெரியவர்",
                modelKey = "siddhar",
                workAnchorId = "agasthya_ranger_hearth",
                socialAnchorId = "agasthya_ranger_hearth",
                homeAnchorId = "agasthya_hut_shelter",
                favoriteGifts = new[] { CookingContent.DishPanchamirtham, ArtisanContent.StoneLamp, FarmContent.ProduceBanana },
                likedGifts = new[] { CookingContent.DishVenPongal, CookingContent.DishMasalaChai, LivestockContent.FreshMilk },
                bioEn = "Keeps Podhigai lore alive at the stone hearth and listens closely to mountain stream songs.",
                bioTa = "கல் அடுப்பு முற்றத்தில் பொதிகை வரலாற்றைப் பேசி மலை ஓடைகளின் மாற்றங்களை அறிகிறார்."
            });

            RegisterRegionalTemplate("kanyakumari", new RegionalVillagerTemplate
            {
                npcId = "mutthu_cape_fisher",
                displayNameEn = "Mutthu",
                displayNameTa = "முத்து",
                occupation = NPCOccupation.Fisherman,
                professionEn = "Three-Seas Boatman",
                professionTa = "முக்கடல் படகோட்டி",
                modelKey = "fisher",
                workAnchorId = "kanyakumari_cape_jetty",
                socialAnchorId = "kanyakumari_triveni_mandapam",
                homeAnchorId = "kanyakumari_cape_shelter",
                favoriteGifts = new[] { CookingContent.DishMeenKuzhambu, FishermanContent.GearCastNet, CookingContent.DishPrawnRoast },
                likedGifts = new[] { CookingContent.DishIdliSambar, FarmContent.ProducePalmyra, CookingContent.DishMasalaChai },
                bioEn = "Watches the confluence of Bay, Ocean, and Arabian currents at sunrise and rests by the mandapam at dusk.",
                bioTa = "சூரிய உதயத்தில் முக்கடல் நீரோட்டத்தைக் கணித்து மாலையில் மண்டபத்தில் ஓய்வெடுக்கிறார்."
            });
            RegisterRegionalTemplate("kanyakumari", new RegionalVillagerTemplate
            {
                npcId = "saradha_palm",
                displayNameEn = "Saradha",
                displayNameTa = "சாரதா",
                occupation = NPCOccupation.CraftWorker,
                professionEn = "Palmyra Basket Weaver",
                professionTa = "பனை ஓலை கூடை பின்னுபவர்",
                modelKey = "artisan",
                workAnchorId = "kanyakumari_cape_jetty",
                socialAnchorId = "kanyakumari_triveni_mandapam",
                homeAnchorId = "kanyakumari_cape_shelter",
                favoriteGifts = new[] { FarmContent.ProducePalmyra, ArtisanContent.MalliGarland, CookingContent.DishVenPongal },
                likedGifts = new[] { CookingContent.DishThanjavurMeal, CookingContent.DishMasalaChai, LivestockContent.FreshMilk },
                bioEn = "Weaves sea-breeze palm hampers for market stalls and shelters weavers indoors when squalls roll in.",
                bioTa = "சந்தைக் கடைகளுக்குப் பனை ஓலைக் கூடைகளைப் பின்னி கடல் புயலின்போது உள்ளே பாதுகாக்கிறார்."
            });
            RegisterRegionalTemplate("kanyakumari", new RegionalVillagerTemplate
            {
                npcId = "arputham_keeper",
                displayNameEn = "Arputham",
                displayNameTa = "அற்புதம்",
                occupation = NPCOccupation.Shopkeeper,
                professionEn = "Cape Spice & Fruit Vendor",
                professionTa = "முனை மசாலா & பழ வணிகர்",
                modelKey = "velu",
                workAnchorId = "kanyakumari_triveni_mandapam",
                socialAnchorId = "kanyakumari_triveni_mandapam",
                homeAnchorId = "kanyakumari_cape_shelter",
                favoriteGifts = new[] { CookingContent.DishPanchamirtham, FarmContent.ProduceBanana, CookingContent.DishCurdRice },
                likedGifts = new[] { CookingContent.DishIdliSambar, CookingContent.RoastedMasala, LivestockContent.GoldenGhee },
                bioEn = "Trades clove bundles and highland bananas while swapping monsoon sea tales with travelers.",
                bioTa = "கிராம்பு மற்றும் மலை வாழைப்பழங்களை விற்றுப் பயணிகளுடன் கடற்கரைக் கதைகளைப் பகிர்கிறார்."
            });
        }

        private static void RegisterProfile(RegionalVillagerTemplate profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.npcId)) return;
            Profiles[profile.npcId] = profile;
        }

        private static void RegisterRegionalTemplate(string regionId, RegionalVillagerTemplate profile)
        {
            if (profile == null) return;
            RegisterProfile(profile);
            string key = MarketCatalog.NormalizeRegionId(regionId);
            if (!RegionalRosters.TryGetValue(key, out var list))
            {
                list = new List<RegionalVillagerTemplate>();
                RegionalRosters[key] = list;
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].npcId, profile.npcId, StringComparison.OrdinalIgnoreCase)) return;
            }
            list.Add(profile);
        }

        public static RegionalVillagerTemplate GetProfile(string npcId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(npcId)) return null;
            return Profiles.TryGetValue(npcId, out var p) ? p : null;
        }

        public static IReadOnlyList<RegionalVillagerTemplate> GetRegionalRoster(string regionId)
        {
            EnsureInitialized();
            string key = MarketCatalog.NormalizeRegionId(regionId);
            return RegionalRosters.TryGetValue(key, out var list) ? list : Array.Empty<RegionalVillagerTemplate>();
        }

        public static IReadOnlyCollection<RegionalVillagerTemplate> AllProfiles
        {
            get
            {
                EnsureInitialized();
                return Profiles.Values;
            }
        }

        public static GiftAffinity EvaluateGiftAffinity(string npcId, NPCOccupation occupation, string itemId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(itemId)) return GiftAffinity.Neutral;

            var profile = GetProfile(npcId);
            if (profile != null)
            {
                if (ContainsIgnoreCase(profile.favoriteGifts, itemId)) return GiftAffinity.Favorite;
                if (ContainsIgnoreCase(profile.likedGifts, itemId)) return GiftAffinity.Liked;
            }

            // Fallback heuristic by occupation when NPC has no explicit profile override
            switch (occupation)
            {
                case NPCOccupation.Farmer:
                case NPCOccupation.LivestockFarmer:
                    if (itemId == CookingContent.DishVenPongal || itemId == FarmContent.FertilizerCompost || itemId == LivestockContent.GoldenGhee)
                        return GiftAffinity.Favorite;
                    if (itemId == FarmContent.ProduceRice || itemId == CookingContent.DishCurdRice || itemId == LivestockContent.FodderBundle)
                        return GiftAffinity.Liked;
                    break;
                case NPCOccupation.Fisherman:
                    if (itemId == CookingContent.DishMeenKuzhambu || itemId == CookingContent.DishPrawnRoast)
                        return GiftAffinity.Favorite;
                    if (itemId == FishermanContent.BaitPrawnPaste || itemId == CookingContent.DishMasalaChai)
                        return GiftAffinity.Liked;
                    break;
                case NPCOccupation.TeaWorker:
                case NPCOccupation.Forester:
                case NPCOccupation.Woodcutter:
                    if (itemId == CookingContent.DishMasalaChai || itemId == FarmContent.ProduceTea || itemId == WoodcutterContent.Whetstone)
                        return GiftAffinity.Favorite;
                    if (itemId == CookingContent.DishIdliSambar || itemId == FarmContent.ProduceBanana)
                        return GiftAffinity.Liked;
                    break;
                case NPCOccupation.CraftWorker:
                    if (itemId == ArtisanContent.MalliGarland || itemId == ArtisanContent.AthangudiFloralTile || itemId == WoodcutterContent.Whetstone)
                        return GiftAffinity.Favorite;
                    if (itemId == CookingContent.DishVenPongal || itemId == CookingContent.DishMasalaChai)
                        return GiftAffinity.Liked;
                    break;
                case NPCOccupation.Cook:
                    if (itemId == FarmContent.ProduceRice || itemId == LivestockContent.GoldenGhee || itemId == WoodcutterContent.TimberFirewoodBundle)
                        return GiftAffinity.Favorite;
                    if (itemId == LivestockContent.FreshMilk || itemId == FarmContent.ProduceBanana)
                        return GiftAffinity.Liked;
                    break;
                case NPCOccupation.Elder:
                    if (itemId == CookingContent.DishPanchamirtham || itemId == ArtisanContent.MalliGarland)
                        return GiftAffinity.Favorite;
                    if (itemId == LivestockContent.GoldenGhee || itemId == CookingContent.DishVenPongal)
                        return GiftAffinity.Liked;
                    break;
                case NPCOccupation.Shopkeeper:
                case NPCOccupation.MarketSeller:
                    if (itemId == CookingContent.DishMasalaChai || itemId == CookingContent.DishThanjavurMeal)
                        return GiftAffinity.Favorite;
                    if (itemId == FarmContent.ProduceRice || itemId == LivestockContent.FreshMilk)
                        return GiftAffinity.Liked;
                    break;
            }

            if (ContainsIgnoreCase(GeneralFoodGifts, itemId)) return GiftAffinity.Liked;
            return GiftAffinity.Neutral;
        }

        public static bool IsGiftableItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            return CookingContent.IsCookedDish(itemId)
                || FarmContent.IsProduce(itemId)
                || itemId.StartsWith("artisan_", StringComparison.OrdinalIgnoreCase)
                || itemId.StartsWith("dairy_", StringComparison.OrdinalIgnoreCase)
                || itemId.StartsWith("livestock_", StringComparison.OrdinalIgnoreCase)
                || itemId.StartsWith("fish_", StringComparison.OrdinalIgnoreCase)
                || itemId.StartsWith("cured_", StringComparison.OrdinalIgnoreCase)
                || itemId == WoodcutterContent.Whetstone
                || itemId == WoodcutterContent.ResinGrip
                || itemId == WoodcutterContent.TimberBambooPoles
                || itemId == WoodcutterContent.TimberTeakPlank
                || itemId == WoodcutterContent.TimberFirewoodBundle
                || itemId == FarmContent.FertilizerCompost
                || itemId == FishermanContent.GearCastNet
                || itemId == ArtisanContent.MalliBuds;
        }

        public static int ComputeGiftTrustGain(string npcId, NPCOccupation occupation, string itemId, WeatherType weather)
        {
            GiftAffinity affinity = EvaluateGiftAffinity(npcId, occupation, itemId);
            int baseTrust = affinity == GiftAffinity.Favorite
                ? FavoriteGiftTrustGain
                : (affinity == GiftAffinity.Liked ? LikedGiftTrustGain : NeutralGiftTrustGain);

            if (IsRainyWeather(weather))
            {
                baseTrust += WeatherFavorBonusTrust;
            }
            return baseTrust;
        }

        public static string GetPrimaryFavoriteHint(string npcId, NPCOccupation occupation)
        {
            EnsureInitialized();
            var profile = GetProfile(npcId);
            if (profile != null && profile.favoriteGifts != null && profile.favoriteGifts.Length > 0)
            {
                var item = GameDataCatalog.GetItem(profile.favoriteGifts[0]);
                return MarketCatalog.GetItemDisplayName(item, profile.favoriteGifts[0]);
            }

            switch (occupation)
            {
                case NPCOccupation.Fisherman: return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(CookingContent.DishMeenKuzhambu), "Meen Kuzhambu");
                case NPCOccupation.Farmer:
                case NPCOccupation.LivestockFarmer: return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(CookingContent.DishVenPongal), "Ven Pongal");
                case NPCOccupation.CraftWorker: return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(ArtisanContent.MalliGarland), "Madurai Malli Garland");
                case NPCOccupation.Woodcutter: return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(WoodcutterContent.Whetstone), "Grit Whetstone");
                case NPCOccupation.Cook: return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(FarmContent.ProduceRice), "Ponni Samba Rice");
                case NPCOccupation.Elder: return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(CookingContent.DishPanchamirtham), "Banana Payasam");
                default: return MarketCatalog.GetItemDisplayName(GameDataCatalog.GetItem(CookingContent.DishMasalaChai), "Nilgiris Masala Chai");
            }
        }

        public static bool IsRainyWeather(WeatherType weather)
        {
            return weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm;
        }

        public static bool IsSevereStorm(WeatherType weather)
        {
            return weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm;
        }

        public static bool IsMiddayHeatRisk(WeatherType weather, TamilNaduSeason season, int hour24)
        {
            int h = ((hour24 % 24) + 24) % 24;
            return h >= 14 && h < 16 && (weather == WeatherType.HotClear || (season == TamilNaduSeason.Summer && weather == WeatherType.Clear));
        }

        public static bool IsMerchantOccupation(NPCOccupation occupation)
        {
            return occupation == NPCOccupation.Shopkeeper || occupation == NPCOccupation.MarketSeller;
        }

        /// <summary>
        /// Resolves contextual state for an NPC accounting for hour of day, rain/storm shelter,
        /// summer heat siesta, market shopping visits, temple bells, midday meal, and socializing.
        /// </summary>
        public static NPCState ResolveContextualScheduleState(
            NPCOccupation occupation,
            int hour24,
            WeatherType weather,
            TamilNaduSeason season,
            bool isMandatorySlot = false)
        {
            return ResolveContextualScheduleState(occupation, hour24, weather, season, null, isMandatorySlot);
        }

        public static NPCState ResolveContextualScheduleState(
            NPCOccupation occupation,
            int hour24,
            WeatherType weather,
            TamilNaduSeason season,
            string regionId,
            bool isMandatorySlot = false)
        {
            int h = ((hour24 % 24) + 24) % 24;
            string region = string.IsNullOrEmpty(regionId) ? string.Empty : MarketCatalog.NormalizeRegionId(regionId);

            // Night rest (22:00 - 04:59)
            if (h >= 22 || h < 5)
                return NPCState.Sleeping;

            // Early morning waking commute (05:00)
            if (h == 5)
            {
                bool earlyShift = occupation == NPCOccupation.Fisherman
                    || occupation == NPCOccupation.Shopkeeper
                    || occupation == NPCOccupation.MarketSeller
                    || occupation == NPCOccupation.Cook
                    || ((region == "thanjavur" || region == "pichavaram") && (occupation == NPCOccupation.Farmer || occupation == NPCOccupation.LivestockFarmer));
                return earlyShift ? NPCState.Working : NPCState.ReturningHome;
            }

            // Rain / Monsoon shelter reactions during active hours
            if (!isMandatorySlot && IsSevereStorm(weather))
            {
                if (occupation == NPCOccupation.Elder) return NPCState.Prayer;
                if (occupation == NPCOccupation.Shopkeeper || occupation == NPCOccupation.MarketSeller) return NPCState.Serving;
                if (occupation == NPCOccupation.Cook) return NPCState.Working;
                return NPCState.Resting;
            }

            if (!isMandatorySlot && weather == WeatherType.LightRain && h >= 7 && h < 18)
            {
                if (occupation == NPCOccupation.TeaWorker || occupation == NPCOccupation.CraftWorker ||
                    occupation == NPCOccupation.Resident || occupation == NPCOccupation.Woodcutter)
                {
                    return NPCState.Resting;
                }
            }

            // Elders & pious morning/evening shrine hours (06:00-07:59 and 18:00-18:59)
            if (occupation == NPCOccupation.Elder && ((h >= 6 && h <= 7) || h == 18))
            {
                return NPCState.Prayer;
            }

            // Midday meal break (12:00 - 13:59)
            if (h >= 12 && h < 14)
                return NPCState.Eating;

            // Scorching Summer / HotClear midday siesta indoors (14:00 - 15:59) for outdoor manual occupations
            if (!isMandatorySlot && IsMiddayHeatRisk(weather, season, h))
            {
                if (occupation == NPCOccupation.Farmer || occupation == NPCOccupation.Woodcutter ||
                    occupation == NPCOccupation.LivestockFarmer || occupation == NPCOccupation.Fisherman ||
                    occupation == NPCOccupation.CraftWorker || occupation == NPCOccupation.TeaWorker)
                {
                    return NPCState.Resting;
                }
            }

            // Afternoon Santhai market shopping errand (16:00 for manual/resident villagers, 11:00 for Elders)
            if (!isMandatorySlot)
            {
                if (occupation == NPCOccupation.Elder && h == 11)
                    return NPCState.Shopping;
                if (!IsMerchantOccupation(occupation) && occupation != NPCOccupation.Cook && h == 16)
                    return NPCState.Shopping;
            }

            // Regional Bazaar extensions: Chennai & Madurai merchants stay serving till 19:59
            if (IsMerchantOccupation(occupation))
            {
                int marketClose = (region == "chennai" || region == "madurai") ? 20 : (season == TamilNaduSeason.Winter ? 17 : 18);
                if (h < marketClose) return NPCState.Serving;
                if (h < 21) return NPCState.Socializing;
                return NPCState.ReturningHome;
            }

            // Winter / Harvest evening (Pongal season) extends socializing earlier at 17:00
            int eveningStart = season == TamilNaduSeason.Winter ? 17 : 18;
            if (h >= eveningStart && h < 21)
                return NPCState.Socializing;

            // Winding home at 21:00
            if (h == 21)
                return NPCState.ReturningHome;

            return NPCState.Working;
        }

        public static void GetStateActivitySummary(NPCState state, NPCOccupation occupation, WeatherType weather, out string en, out string ta)
        {
            if (state == NPCState.Resting && IsRainyWeather(weather))
            {
                en = "Taking monsoon shelter";
                ta = "மழைக்கால நிழலில் ஓய்வெடுக்கிறார்";
                return;
            }
            if (state == NPCState.Resting && weather == WeatherType.HotClear)
            {
                en = "Taking midday shade against heat";
                ta = "மதிய வெயிலிலிருந்து நிழலில் ஓய்வெடுக்கிறார்";
                return;
            }

            switch (state)
            {
                case NPCState.Working:
                    en = occupation switch
                    {
                        NPCOccupation.Farmer => "Tending paddy plots & soil",
                        NPCOccupation.LivestockFarmer => "Tending cattle & dairy shed",
                        NPCOccupation.Woodcutter => "Clearing deadwood & tending groves",
                        NPCOccupation.Fisherman => "Casting nets & mending lines",
                        NPCOccupation.TeaWorker => "Plucking hillside tea leaves",
                        NPCOccupation.CraftWorker => "Crafting traditional wares",
                        NPCOccupation.Cook => "Simmering fresh village dishes",
                        NPCOccupation.Forester => "Watching woodland trails",
                        NPCOccupation.Elder => "Guarding heritage records",
                        _ => "Working at district duties"
                    };
                    ta = occupation switch
                    {
                        NPCOccupation.Farmer => "வயல் & பயிர் பராமரிப்பில்",
                        NPCOccupation.LivestockFarmer => "கால்நடை & பால்பண்ணை பணியில்",
                        NPCOccupation.Woodcutter => "மரம் & வனக் கழிவு சேகரிப்பில்",
                        NPCOccupation.Fisherman => "மீன்பிடி & வலைப் பணியில்",
                        NPCOccupation.TeaWorker => "தேயிலை பறிக்கும் பணியில்",
                        NPCOccupation.CraftWorker => "கைவினைப் பணியில்",
                        NPCOccupation.Cook => "மண் அடுப்பு சமையல் பணியில்",
                        NPCOccupation.Forester => "வனப் பாதுகாப்பு பணியில்",
                        NPCOccupation.Elder => "மரபுப் பதிவேடு பணியில்",
                        _ => "வழக்கப் பணியில்"
                    };
                    break;
                case NPCState.Serving:
                    en = occupation == NPCOccupation.MarketSeller
                        ? "Selling regional market wares"
                        : "Tending shop & pantry stall";
                    ta = occupation == NPCOccupation.MarketSeller
                        ? "சந்தைக் கடையில் பொருட்கள் விற்கிறார்"
                        : "கடையில் சேவை செய்கிறார்";
                    break;
                case NPCState.Shopping:
                    en = "Visiting market stalls for supplies";
                    ta = "சந்தையில் பொருட்கள் வாங்குகிறார்";
                    break;
                case NPCState.Eating:
                    en = "Having midday meal";
                    ta = "மதிய உணவு அருந்துகிறார்";
                    break;
                case NPCState.Socializing:
                    en = "Gathering & chatting with neighbors";
                    ta = "அயலாருடன் உரையாடுகிறார்";
                    break;
                case NPCState.Prayer:
                    en = "Offering shrine prayers";
                    ta = "கோயில் வழிபாட்டில்";
                    break;
                case NPCState.Sleeping:
                    en = "Resting indoors for the night";
                    ta = "இரவு ஓய்வில்";
                    break;
                case NPCState.ReturningHome:
                    en = "Walking back home";
                    ta = "வீடு திரும்புகிறார்";
                    break;
                case NPCState.GoToTarget:
                    en = "Heading to next routine spot";
                    ta = "அடுத்த இடத்திற்குச் செல்கிறார்";
                    break;
                case NPCState.Talking:
                    en = "Speaking with traveler";
                    ta = "பயணியுடன் பேசுகிறார்";
                    break;
                default:
                    en = "Relaxing nearby";
                    ta = "அருகில் ஓய்வெடுக்கிறார்";
                    break;
            }
        }

        public static string GetTierLabel(EndingController.NPCRelationshipTier tier, bool tamil)
        {
            return tier switch
            {
                EndingController.NPCRelationshipTier.CloseAlly => tamil ? "நெருங்கிய தோழர்" : "Close Ally",
                EndingController.NPCRelationshipTier.Trusted => tamil ? "நம்பிக்கைக்குரியவர்" : "Trusted",
                EndingController.NPCRelationshipTier.Familiar => tamil ? "பழக்கமானவர்" : "Familiar",
                EndingController.NPCRelationshipTier.Acquaintance => tamil ? "அறிமுகமானவர்" : "Acquaintance",
                _ => tamil ? "புதியவர்" : "Stranger"
            };
        }

        /// <summary>
        /// Vendor friendly barter bonus (%) unlocked as trust grows. Does not alter base barter unit prices
        /// for low-trust strangers; awards bonus coins when selling/trading to friendly merchants.
        /// </summary>
        public static int GetTrustBarterBonusPercent(int trust)
        {
            if (trust >= 80) return 15;
            if (trust >= 60) return 10;
            if (trust >= 40) return 6;
            if (trust >= 20) return 3;
            return 0;
        }

        public static void BuildPlayerGreetingMessage(
            string displayNameEn,
            string displayNameTa,
            NPCOccupation occupation,
            int trustAfter,
            WeatherType weather,
            int hour24,
            out string en,
            out string ta)
        {
            bool rain = IsRainyWeather(weather);
            if (trustAfter >= 60)
            {
                en = rain
                    ? $"{displayNameEn}: \"Come under the eaves, friend! Good tea weather, isn't it?\""
                    : $"{displayNameEn}: \"Always a joy seeing you, friend! The neighborhood thrives with you around.\"";
                ta = rain
                    ? $"{displayNameTa}: \"மழைக்கு நிழலில் வாருங்கள் நண்பா! சூடான தேநீர் நேரம் இது!\""
                    : $"{displayNameTa}: \"வணக்கம் நண்பா! உங்கள் வருகையால் ஊர் சிறப்பாக இருக்கிறது!\"";
                return;
            }

            if (rain)
            {
                en = $"{displayNameEn}: \"Watch the slick stones in this rain! Glad we both found dry ground.\"";
                ta = $"{displayNameTa}: \"மழையில் கவனமாக நடவுங்கள்! இருவரும் பாதுகாப்பாக இருப்பது மகிழ்ச்சி.\"";
                return;
            }

            if (hour24 < 11)
            {
                en = $"{displayNameEn}: \"Kaalai vanakkam! Fresh breeze this morning makes work light.\"";
                ta = $"{displayNameTa}: \"காலை வணக்கம்! இந்த இளங்காற்றில் வேலை சுறுசுறுப்பாகப் போகிறது.\"";
            }
            else if (hour24 < 17)
            {
                en = $"{displayNameEn}: \"Vanakkam! Midday sun is strong—remember to carry water and meals.\"";
                ta = $"{displayNameTa}: \"வணக்கம்! மதிய வெயில் கடுமையாக உள்ளது—தண்ணீரும் உணவும் மறக்காதீர்கள்.\"";
            }
            else
            {
                en = $"{displayNameEn}: \"Maalai vanakkam! Lamps are lighting up across the square.\"";
                ta = $"{displayNameTa}: \"மாலை வணக்கம்! சதுக்கத்தில் விளக்குகள் ஏற்றும் நேரம் வந்துவிட்டது.\"";
            }
        }

        public static void PickNpcSocialChatter(
            string nameAEn,
            string nameATa,
            string nameBEn,
            string nameBTa,
            WeatherType weather,
            int hour24,
            string topDemandItemName,
            int seed,
            out string en,
            out string ta)
        {
            if (IsRainyWeather(weather))
            {
                en = $"{nameAEn} & {nameBEn} share dry verandah space, swapping tips on protecting crops and tiles from rain.";
                ta = $"{nameATa} மற்றும் {nameBTa} மழை நிழலில் நின்று பயிர்களையும் பொருட்களையும் பாதுகாக்கும் வழிகளைப் பேசுகிறார்கள்.";
                return;
            }

            int idx = Math.Abs(seed) % 4;
            switch (idx)
            {
                case 0:
                    en = $"{nameAEn} tells {nameBEn} that {topDemandItemName} is fetching brisk bids at the local Santhai.";
                    ta = $"{nameATa}, {nameBTa}-இடம் உள்ளூர் சந்தையில் {topDemandItemName} நல்ல விலைக்குப் போகிறது என்கிறார்.";
                    break;
                case 1:
                    en = hour24 < 12
                        ? $"{nameAEn} & {nameBEn} share morning brass-tumbler tea before heading out to their daily work."
                        : $"{nameAEn} & {nameBEn} gather by the benches, comparing the day's catch, harvest, and crafts.";
                    ta = hour24 < 12
                        ? $"{nameATa} மற்றும் {nameBTa} காலைப் பணிக்கு முன் சூடான தேநீர் அருந்தி உரையாடுகிறார்கள்."
                        : $"{nameATa} மற்றும் {nameBTa} மாலை நேரத்தில் அன்றைய விளைச்சலையும் செய்திகளையும் பகிர்கிறார்கள்.";
                    break;
                case 2:
                    en = $"{nameAEn} & {nameBEn} check in on temple bell timings and community wholesale guild requests.";
                    ta = $"{nameATa} மற்றும் {nameBTa} கோயில் நேரத்தையும் கூட்டமைப்பு ஆர்டர்களையும் பற்றி பேசுகிறார்கள்.";
                    break;
                default:
                    en = $"{nameAEn} praises {nameBEn}'s steady hand and shares word of a traveler helping Tamil Nadu artisans.";
                    ta = $"{nameATa}, {nameBTa}-இன் உழைப்பைப் பாராட்டி தமிழ்நாட்டு கைவினைஞர்களுக்கு உதவும் பயணியைப் பற்றி பேசுகிறார்.";
                    break;
            }
        }

        private static bool ContainsIgnoreCase(string[] arr, string val)
        {
            if (arr == null || string.IsNullOrEmpty(val)) return false;
            for (int i = 0; i < arr.Length; i++)
            {
                if (string.Equals(arr[i], val, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
