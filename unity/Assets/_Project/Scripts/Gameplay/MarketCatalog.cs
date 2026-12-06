using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperingWilds.Data;
using WhisperingWilds.Localization;
using WhisperingWilds.World;

namespace WhisperingWilds.Gameplay
{
    public enum OccupationSector
    {
        General = 0,
        Farmer = 1,
        Woodcutter = 2,
        Fisherman = 3,
        Livestock = 4,
        Artisan = 5,
        Cooking = 6
    }

    public enum ShopTier
    {
        StreetBasket = 0,          // Lv 1: 3 slots, 10% tax, 1.0x footfall
        VillageStall = 1,          // Lv 2: 5 slots, 6% tax, 1.3x footfall
        SanthaiMerchant = 2,       // Lv 3: 7 slots, 3% tax, 1.6x footfall
        GrandHeritageEmporium = 3  // Lv 4: 10 slots, 0% tax, 2.0x footfall
    }

    public enum PricingTier
    {
        Bargain = 0,   // 0.90x price, +50% rep gain, +30% NPC conversion
        Fair = 1,      // 1.05x price, standard rep & conversion
        Boutique = 2   // 1.25x price, higher profit, requires reputation
    }

    public sealed class WholesaleRequirement
    {
        public readonly string itemId;
        public readonly int count;

        public WholesaleRequirement(string itemId, int count)
        {
            this.itemId = itemId;
            this.count = count;
        }
    }

    public sealed class WholesaleOrderDefinition
    {
        public readonly string orderId;
        public readonly string titleEn;
        public readonly string titleTa;
        public readonly string regionId;
        public readonly WholesaleRequirement[] requirements;
        public readonly float payoutMultiplier;
        public readonly int reputationReward;

        public WholesaleOrderDefinition(
            string orderId,
            string titleEn,
            string titleTa,
            string regionId,
            WholesaleRequirement[] requirements,
            float payoutMultiplier,
            int reputationReward)
        {
            this.orderId = orderId;
            this.titleEn = titleEn;
            this.titleTa = titleTa;
            this.regionId = regionId;
            this.requirements = requirements ?? Array.Empty<WholesaleRequirement>();
            this.payoutMultiplier = payoutMultiplier;
            this.reputationReward = reputationReward;
        }
    }

    public readonly struct DemandQuote
    {
        public readonly string itemId;
        public readonly float multiplier;
        public readonly int marketUnitPrice;

        public DemandQuote(string itemId, float multiplier, int marketUnitPrice)
        {
            this.itemId = itemId;
            this.multiplier = multiplier;
            this.marketUnitPrice = marketUnitPrice;
        }
    }

    /// <summary>
    /// Authoritative regional market definitions, tier progression, dynamic seasonal/weather/regional
    /// demand pricing across all Tamil Nadu occupations, and bulk wholesale trade contracts.
    /// </summary>
    public static class MarketCatalog
    {
        private static readonly string[] TradableItemIds =
        {
            // Farmer produce
            FarmContent.ProduceRice,
            FarmContent.ProduceBrinjal,
            FarmContent.ProduceTomato,
            FarmContent.ProduceTea,
            FarmContent.ProduceBanana,
            FarmContent.ProducePalmyra,

            // Woodcutter outputs
            WoodcutterContent.TimberFirewoodBundle,
            WoodcutterContent.TimberBambooPoles,
            WoodcutterContent.TimberTeakPlank,
            WoodcutterContent.TimberVengaiBeam,
            WoodcutterContent.LogTeak,
            WoodcutterContent.LogVengai,

            // Fisherman catches & cured goods
            FishermanContent.FishMullet,
            FishermanContent.FishPearlspot,
            FishermanContent.FishTigerPrawn,
            FishermanContent.FishHilsa,
            FishermanContent.FishMudCrab,
            FishermanContent.CuredMullet,
            FishermanContent.CuredPearlspot,
            FishermanContent.CuredPrawns,
            FishermanContent.CuredHilsa,

            // Livestock & dairy
            LivestockContent.FreshMilk,
            LivestockContent.BuffaloMilk,
            LivestockContent.GoatMilk,
            LivestockContent.CountryEggs,
            LivestockContent.ClayPotCurd,
            LivestockContent.ChurnedButter,
            LivestockContent.GoldenGhee,

            // Artisan crafts & temple florals
            ArtisanContent.StoneLamp,
            ArtisanContent.MortarPestle,
            ArtisanContent.CuredNandiRelief,
            ArtisanContent.AthangudiFloralTile,
            ArtisanContent.TeakDoorRosette,
            ArtisanContent.MalliGarland,
            ArtisanContent.MarigoldFestoon,
            ArtisanContent.KadambamStrand,

            // Cooking prepared bases & dishes
            CookingContent.PrepIdliDosaBatter,
            CookingContent.PrepGroundMasala,
            CookingContent.DishIdliSambar,
            CookingContent.DishNaatiDosa,
            CookingContent.DishVenPongal,
            CookingContent.DishCurdRice,
            CookingContent.DishThanjavurMeal,
            CookingContent.DishMeenKuzhambu,
            CookingContent.DishPrawnRoast,
            CookingContent.DishEggMasala,
            CookingContent.DishMasalaChai,
            CookingContent.DishPanchamirtham
        };

        private static readonly WholesaleOrderDefinition[] WholesaleOrders =
        {
            new WholesaleOrderDefinition(
                "order_chennai_tiffin",
                "George Town Morning Tiffin Guild",
                "ஜார்ஜ் டவுன் காலை சிற்றுண்டி ஒப்பந்தம்",
                CookingCatalog.RegionChennai,
                new[]
                {
                    new WholesaleRequirement(CookingContent.DishIdliSambar, 2),
                    new WholesaleRequirement(CookingContent.DishNaatiDosa, 2),
                    new WholesaleRequirement(LivestockContent.FreshMilk, 3)
                },
                payoutMultiplier: 1.35f,
                reputationReward: 18),

            new WholesaleOrderDefinition(
                "order_thanjavur_temple",
                "Thanjavur Temple Annadhanam Supply",
                "தஞ்சாவூர் கோவில் அன்னதான ஒப்பந்தம்",
                CookingCatalog.RegionThanjavur,
                new[]
                {
                    new WholesaleRequirement(CookingContent.DishThanjavurMeal, 2),
                    new WholesaleRequirement(ArtisanContent.MalliGarland, 2),
                    new WholesaleRequirement(LivestockContent.GoldenGhee, 2)
                },
                payoutMultiplier: 1.40f,
                reputationReward: 24),

            new WholesaleOrderDefinition(
                "order_chettinad_mansion",
                "Chettinad Heritage Restoration Crate",
                "செட்டிநாடு பாரம்பரிய கட்டிடப் பொருள் ஒப்பந்தம்",
                CookingCatalog.RegionChettinad,
                new[]
                {
                    new WholesaleRequirement(ArtisanContent.AthangudiFloralTile, 3),
                    new WholesaleRequirement(WoodcutterContent.TimberTeakPlank, 3),
                    new WholesaleRequirement(ArtisanContent.TeakDoorRosette, 2)
                },
                payoutMultiplier: 1.38f,
                reputationReward: 22),

            new WholesaleOrderDefinition(
                "order_mamallapuram_harbor",
                "Mamallapuram Stone & Coastal Trade",
                "மாமல்லபுரம் சிற்பம் & கடலோர வணிகம்",
                "mamallapuram",
                new[]
                {
                    new WholesaleRequirement(ArtisanContent.StoneLamp, 2),
                    new WholesaleRequirement(FishermanContent.CuredPrawns, 3),
                    new WholesaleRequirement(FishermanContent.CuredHilsa, 2)
                },
                payoutMultiplier: 1.36f,
                reputationReward: 20),

            new WholesaleOrderDefinition(
                "order_nilgiris_monsoon",
                "Nilgiris Misty Estate Provisions",
                "நீலகிரி மலைப்பகுதி மழைக்கால ஒப்பந்தம்",
                CookingCatalog.RegionNilgiris,
                new[]
                {
                    new WholesaleRequirement(CookingContent.DishMasalaChai, 3),
                    new WholesaleRequirement(WoodcutterContent.TimberFirewoodBundle, 4),
                    new WholesaleRequirement(CookingContent.DishVenPongal, 2)
                },
                payoutMultiplier: 1.42f,
                reputationReward: 22),

            new WholesaleOrderDefinition(
                "order_madurai_fest",
                "Madurai Meenakshi Garland & Feast",
                "மதுரை மீனாட்சி பூமாலை & விருந்து",
                "madurai",
                new[]
                {
                    new WholesaleRequirement(ArtisanContent.MalliGarland, 3),
                    new WholesaleRequirement(ArtisanContent.MarigoldFestoon, 3),
                    new WholesaleRequirement(CookingContent.DishPanchamirtham, 2)
                },
                payoutMultiplier: 1.40f,
                reputationReward: 24),

            new WholesaleOrderDefinition(
                "order_pichavaram_catch",
                "Pichavaram Estuary Export Basket",
                "பிச்சாவரம் நண்டு & இறால் ஏற்றுமதி",
                CookingCatalog.RegionPichavaram,
                new[]
                {
                    new WholesaleRequirement(FishermanContent.FishMudCrab, 2),
                    new WholesaleRequirement(FishermanContent.FishTigerPrawn, 3),
                    new WholesaleRequirement(CookingContent.DishMeenKuzhambu, 2)
                },
                payoutMultiplier: 1.35f,
                reputationReward: 18),

            new WholesaleOrderDefinition(
                "order_agasthiyar_guild",
                "Agasthyamalai Timber & Country Produce",
                "அகத்தியமலை தேக்கு & நாட்டு உணவு ஒப்பந்தம்",
                "agasthyamalai",
                new[]
                {
                    new WholesaleRequirement(WoodcutterContent.TimberVengaiBeam, 2),
                    new WholesaleRequirement(WoodcutterContent.TimberBambooPoles, 4),
                    new WholesaleRequirement(FarmContent.ProduceRice, 4)
                },
                payoutMultiplier: 1.35f,
                reputationReward: 18)
        };

        public static IReadOnlyList<string> GetAllTradableItemIds() => TradableItemIds;
        public static IReadOnlyList<WholesaleOrderDefinition> GetAllWholesaleOrders() => WholesaleOrders;

        public static string GetItemDisplayName(ItemData item, string fallback = "")
        {
            if (item == null) return fallback ?? string.Empty;
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            if (tamil && !string.IsNullOrEmpty(item.itemNameTa)) return item.itemNameTa;
            return !string.IsNullOrEmpty(item.itemNameEn) ? item.itemNameEn : (!string.IsNullOrEmpty(item.itemId) ? item.itemId : (fallback ?? string.Empty));
        }

        public static WholesaleOrderDefinition GetWholesaleOrder(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return null;
            for (int i = 0; i < WholesaleOrders.Length; i++)
            {
                if (string.Equals(WholesaleOrders[i].orderId, orderId, StringComparison.OrdinalIgnoreCase))
                {
                    return WholesaleOrders[i];
                }
            }
            return null;
        }

        public static string NormalizeRegionId(string rawRegion)
        {
            if (string.IsNullOrWhiteSpace(rawRegion)) return "chennai";
            string clean = rawRegion.Trim().ToLowerInvariant();
            if (clean == "delta" || clean.Contains("thanjavur")) return "thanjavur";
            if (clean.Contains("chennai") || clean.Contains("george")) return "chennai";
            if (clean.Contains("pichavaram")) return "pichavaram";
            if (clean.Contains("chettinad")) return "chettinad";
            if (clean.Contains("mamallapuram")) return "mamallapuram";
            if (clean.Contains("nilgiris")) return "nilgiris";
            if (clean.Contains("madurai")) return "madurai";
            if (clean.Contains("agasthyamalai")) return "agasthyamalai";
            if (clean.Contains("kanyakumari")) return "kanyakumari";
            return clean;
        }

        public static OccupationSector GetSectorForItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return OccupationSector.General;

            if (FarmContent.IsSeed(itemId) || FarmContent.IsProduce(itemId) ||
                string.Equals(itemId, FarmContent.FertilizerCompost, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(itemId, FarmContent.WeatherProtection, StringComparison.OrdinalIgnoreCase))
            {
                return OccupationSector.Farmer;
            }

            if (itemId.StartsWith("log_", StringComparison.OrdinalIgnoreCase) ||
                itemId.StartsWith("timber_", StringComparison.OrdinalIgnoreCase) ||
                itemId.StartsWith("wood_", StringComparison.OrdinalIgnoreCase))
            {
                return OccupationSector.Woodcutter;
            }

            if (itemId.StartsWith("fish_", StringComparison.OrdinalIgnoreCase) ||
                itemId.StartsWith("cured_", StringComparison.OrdinalIgnoreCase) ||
                itemId.StartsWith("bait_", StringComparison.OrdinalIgnoreCase))
            {
                return OccupationSector.Fisherman;
            }

            if (itemId.StartsWith("dairy_", StringComparison.OrdinalIgnoreCase) ||
                itemId.StartsWith("livestock_", StringComparison.OrdinalIgnoreCase))
            {
                return OccupationSector.Livestock;
            }

            if (itemId.StartsWith("artisan_", StringComparison.OrdinalIgnoreCase))
            {
                return OccupationSector.Artisan;
            }

            if (CookingContent.IsCookedDish(itemId) ||
                CookingContent.IsPreparedBase(itemId) ||
                CookingContent.IsCulinarySupply(itemId))
            {
                return OccupationSector.Cooking;
            }

            return OccupationSector.General;
        }

        public static int GetMaxStallSlots(ShopTier tier)
        {
            return tier switch
            {
                ShopTier.StreetBasket => 3,
                ShopTier.VillageStall => 5,
                ShopTier.SanthaiMerchant => 7,
                ShopTier.GrandHeritageEmporium => 10,
                _ => 3
            };
        }

        public static float GetMarketTaxRate(ShopTier tier)
        {
            return tier switch
            {
                ShopTier.StreetBasket => 0.10f,
                ShopTier.VillageStall => 0.06f,
                ShopTier.SanthaiMerchant => 0.03f,
                ShopTier.GrandHeritageEmporium => 0.00f,
                _ => 0.10f
            };
        }

        public static float GetFootfallMultiplier(ShopTier tier)
        {
            return tier switch
            {
                ShopTier.StreetBasket => 1.00f,
                ShopTier.VillageStall => 1.30f,
                ShopTier.SanthaiMerchant => 1.60f,
                ShopTier.GrandHeritageEmporium => 2.00f,
                _ => 1.00f
            };
        }

        public static int GetUpgradeCost(ShopTier targetTier)
        {
            return targetTier switch
            {
                ShopTier.StreetBasket => 0,
                ShopTier.VillageStall => 180,
                ShopTier.SanthaiMerchant => 480,
                ShopTier.GrandHeritageEmporium => 960,
                _ => 960
            };
        }

        public static int GetRequiredReputation(ShopTier targetTier)
        {
            return targetTier switch
            {
                ShopTier.StreetBasket => 0,
                ShopTier.VillageStall => 25,
                ShopTier.SanthaiMerchant => 75,
                ShopTier.GrandHeritageEmporium => 160,
                _ => 160
            };
        }

        public static float GetPricingTierMultiplier(PricingTier tier)
        {
            return tier switch
            {
                PricingTier.Bargain => 0.90f,
                PricingTier.Fair => 1.05f,
                PricingTier.Boutique => 1.25f,
                _ => 1.05f
            };
        }

        public static string GetShopTierTitle(ShopTier tier)
        {
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            return tier switch
            {
                ShopTier.StreetBasket => tamil ? "கூடை வியாபாரம் (நிலை 1)" : "Street Basket (Lv.1)",
                ShopTier.VillageStall => tamil ? "சந்தைக் கடை (நிலை 2)" : "Village Stall (Lv.2)",
                ShopTier.SanthaiMerchant => tamil ? "பெரிய சந்தை வணிகர் (நிலை 3)" : "Santhai Merchant (Lv.3)",
                ShopTier.GrandHeritageEmporium => tamil ? "பாரம்பரியப் பெருங்கடை (நிலை 4)" : "Heritage Emporium (Lv.4)",
                _ => "Santhai Stall"
            };
        }

        public static string GetPricingTierLabel(PricingTier tier)
        {
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            return tier switch
            {
                PricingTier.Bargain => tamil ? "சலுகை விலை (0.90x)" : "Bargain (0.90x)",
                PricingTier.Fair => tamil ? "நியாய விலை (1.05x)" : "Fair (1.05x)",
                PricingTier.Boutique => tamil ? "சிறப்பு விலை (1.25x)" : "Boutique (1.25x)",
                _ => "Fair"
            };
        }

        public static string GetSectorLabel(OccupationSector sector)
        {
            bool tamil = LocalizationManager.Instance != null && LocalizationManager.Instance.CurrentLanguage == Language.Tamil;
            return sector switch
            {
                OccupationSector.Farmer => tamil ? "உழவு" : "Farm",
                OccupationSector.Woodcutter => tamil ? "மரம்" : "Timber",
                OccupationSector.Fisherman => tamil ? "மீன்" : "Fishery",
                OccupationSector.Livestock => tamil ? "பால்" : "Dairy",
                OccupationSector.Artisan => tamil ? "கைவினை" : "Artisan",
                OccupationSector.Cooking => tamil ? "உணவு" : "Cooking",
                _ => tamil ? "சந்தை" : "Market"
            };
        }

        /// <summary>
        /// Computes realistic Tamil Nadu supply-and-demand pricing multiplier from region scarcity,
        /// climate/monsoon weather, seasonal festivals, and bounded daily fluctuation.
        /// Encourages carrying specialty produce from producing regions to urban/distant Santhais!
        /// </summary>
        public static float ComputeRegionalDemandMultiplier(
            string itemId,
            string regionId,
            TamilNaduSeason season,
            WeatherType weather,
            int worldDay)
        {
            if (string.IsNullOrEmpty(itemId)) return 1.0f;

            string normRegion = NormalizeRegionId(regionId);
            OccupationSector sector = GetSectorForItem(itemId);
            float mult = 1.0f;

            // 1. Cross-regional trade scarcity vs local abundance
            switch (normRegion)
            {
                case "chennai":
                    if (sector == OccupationSector.Artisan) mult += 0.30f;
                    if (sector == OccupationSector.Cooking) mult += 0.25f;
                    if (sector == OccupationSector.Farmer) mult += 0.20f;
                    if (string.Equals(itemId, LivestockContent.GoldenGhee, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(itemId, FishermanContent.FishTigerPrawn, StringComparison.OrdinalIgnoreCase))
                    {
                        mult += 0.15f;
                    }
                    break;

                case "nilgiris":
                    if (sector == OccupationSector.Fisherman) mult += 0.35f; // Coastal seafood rare in hills
                    if (string.Equals(itemId, FarmContent.ProduceRice, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(itemId, FarmContent.ProduceBanana, StringComparison.OrdinalIgnoreCase))
                    {
                        mult += 0.25f;
                    }
                    if (string.Equals(itemId, CookingContent.DishMasalaChai, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(itemId, CookingContent.DishVenPongal, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(itemId, WoodcutterContent.TimberFirewoodBundle, StringComparison.OrdinalIgnoreCase))
                    {
                        mult += 0.30f;
                    }
                    if (string.Equals(itemId, FarmContent.ProduceTea, StringComparison.OrdinalIgnoreCase))
                    {
                        mult -= 0.12f; // Estate tea is locally abundant
                    }
                    break;

                case "thanjavur":
                    if (sector == OccupationSector.Artisan || sector == OccupationSector.Woodcutter) mult += 0.25f;
                    if (sector == OccupationSector.Fisherman) mult += 0.22f;
                    if (string.Equals(itemId, FarmContent.ProduceRice, StringComparison.OrdinalIgnoreCase)) mult -= 0.10f;
                    break;

                case "pichavaram":
                    if (sector == OccupationSector.Farmer || sector == OccupationSector.Livestock) mult += 0.25f;
                    if (sector == OccupationSector.Cooking) mult += 0.22f;
                    if (sector == OccupationSector.Fisherman && !itemId.StartsWith("cured_", StringComparison.OrdinalIgnoreCase))
                    {
                        mult -= 0.12f;
                    }
                    break;

                case "chettinad":
                    if (sector == OccupationSector.Fisherman || sector == OccupationSector.Livestock) mult += 0.28f;
                    if (sector == OccupationSector.Cooking) mult += 0.22f;
                    if (string.Equals(itemId, ArtisanContent.AthangudiFloralTile, StringComparison.OrdinalIgnoreCase)) mult -= 0.10f;
                    break;

                case "mamallapuram":
                    if (sector == OccupationSector.Farmer || sector == OccupationSector.Livestock) mult += 0.25f;
                    if (string.Equals(itemId, WoodcutterContent.TimberTeakPlank, StringComparison.OrdinalIgnoreCase)) mult += 0.22f;
                    break;

                case "madurai":
                    if (sector == OccupationSector.Livestock || sector == OccupationSector.Fisherman) mult += 0.24f;
                    if (string.Equals(itemId, CookingContent.DishPanchamirtham, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(itemId, ArtisanContent.MalliGarland, StringComparison.OrdinalIgnoreCase))
                    {
                        mult += 0.20f;
                    }
                    break;

                case "agasthyamalai":
                    if (sector == OccupationSector.Farmer || sector == OccupationSector.Fisherman || sector == OccupationSector.Artisan)
                    {
                        mult += 0.28f;
                    }
                    if (sector == OccupationSector.Woodcutter) mult -= 0.10f;
                    break;
            }

            // 2. Weather & Monsoon effects
            if (weather == WeatherType.LightRain || weather == WeatherType.HeavyRain || weather == WeatherType.Thunderstorm)
            {
                if (string.Equals(itemId, WoodcutterContent.TimberFirewoodBundle, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, CookingContent.DishMasalaChai, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, CookingContent.DishVenPongal, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, CookingContent.DishMeenKuzhambu, StringComparison.OrdinalIgnoreCase))
                {
                    mult += 0.22f;
                }
                else if (itemId.StartsWith("cured_", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(itemId, ArtisanContent.AthangudiFloralTile, StringComparison.OrdinalIgnoreCase))
                {
                    mult += 0.12f; // Sheltered dried food & monsoon tiles
                }
            }

            // 3. Seasonal Tamil Nadu demand shifts
            if (season == TamilNaduSeason.Summer)
            {
                if (string.Equals(itemId, CookingContent.DishCurdRice, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, LivestockContent.ClayPotCurd, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, LivestockContent.FreshMilk, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, FarmContent.ProducePalmyra, StringComparison.OrdinalIgnoreCase))
                {
                    mult += 0.24f;
                }
            }
            else if (season == TamilNaduSeason.NortheastMonsoon || season == TamilNaduSeason.Winter)
            {
                if (string.Equals(itemId, CookingContent.DishIdliSambar, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, CookingContent.DishNaatiDosa, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, FarmContent.ProduceTea, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, ArtisanContent.StoneLamp, StringComparison.OrdinalIgnoreCase))
                {
                    mult += 0.18f;
                }
            }
            else if (season == TamilNaduSeason.SouthwestMonsoon)
            {
                if (string.Equals(itemId, ArtisanContent.MalliGarland, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, ArtisanContent.MarigoldFestoon, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(itemId, LivestockContent.GoldenGhee, StringComparison.OrdinalIgnoreCase))
                {
                    mult += 0.15f;
                }
            }

            // 4. Deterministic daily market pulse (±8%)
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + itemId.GetHashCode(StringComparison.OrdinalIgnoreCase);
                hash = hash * 31 + normRegion.GetHashCode(StringComparison.OrdinalIgnoreCase);
                hash = hash * 31 + worldDay * 13;
                float pulse = Mathf.Sin((hash & 1023) * 0.01745f) * 0.08f;
                mult += pulse;
            }

            return Mathf.Clamp(mult, 0.75f, 1.75f);
        }

        public static int ComputeDynamicMarketUnitPrice(
            string itemId,
            string regionId,
            TamilNaduSeason season,
            WeatherType weather,
            int worldDay,
            CulinaryQuality quality = CulinaryQuality.Home,
            float freshness = 1.0f,
            PricingTier pricingTier = PricingTier.Fair)
        {
            ItemData item = GameDataCatalog.GetItem(itemId);
            if (item == null) return 0;

            float baseVal = Mathf.Max(2, item.baseValue);
            float demand = ComputeRegionalDemandMultiplier(itemId, regionId, season, weather, worldDay);
            float pricingMult = GetPricingTierMultiplier(pricingTier);

            float price = baseVal * demand * pricingMult;

            if (CookingContent.IsCookedDish(itemId) || CookingContent.IsPreparedBase(itemId))
            {
                if (CookingCatalog.IsSpoiled(freshness)) return 0;
                float qMult = quality switch
                {
                    CulinaryQuality.Simple => 0.90f,
                    CulinaryQuality.Home => 1.05f,
                    CulinaryQuality.Masterwork => 1.30f,
                    _ => 1.0f
                };
                float fMult = Mathf.Lerp(0.55f, 1.10f, Mathf.Clamp01(freshness));
                price *= qMult * fMult;
            }

            return Mathf.Max(1, Mathf.RoundToInt(price));
        }

        public static List<DemandQuote> GetTopDemandItems(
            string regionId,
            TamilNaduSeason season,
            WeatherType weather,
            int worldDay,
            int maxCount = 3)
        {
            var quotes = new List<DemandQuote>(TradableItemIds.Length);
            for (int i = 0; i < TradableItemIds.Length; i++)
            {
                string id = TradableItemIds[i];
                if (GameDataCatalog.GetItem(id) == null) continue;
                float mult = ComputeRegionalDemandMultiplier(id, regionId, season, weather, worldDay);
                int price = ComputeDynamicMarketUnitPrice(id, regionId, season, weather, worldDay);
                quotes.Add(new DemandQuote(id, mult, price));
            }

            quotes.Sort((a, b) => b.multiplier.CompareTo(a.multiplier));
            if (quotes.Count > maxCount) quotes.RemoveRange(maxCount, quotes.Count - maxCount);
            return quotes;
        }
    }
}
