namespace WhisperingWilds.Gameplay
{
    /// <summary>
    /// Single entry point that guarantees every code-defined gameplay content registry has run.
    ///
    /// Content lives in static registries keyed by stable ids, and any of them can be asked for
    /// before the region scene that normally seeds them has started: an interactable reports an
    /// event, the journal builds its rows, a save is restored. Rather than have each of those
    /// callers remember which registries exist, they all call this.
    ///
    /// The individual registries stay idempotent, so calling this repeatedly costs one boolean
    /// check each and can never double-register.
    /// </summary>
    public static class GameplayContentRegistry
    {
        /// <summary>
        /// Registers all gameplay content. Safe from Awake, Start, tests, and editor tooling.
        /// </summary>
        public static void EnsureAllInitialized()
        {
            ChennaiOpeningContent.EnsureInitialized();
            FarmContent.EnsureInitialized();
            WoodcutterContent.EnsureInitialized();
            FishermanContent.EnsureInitialized();
            LivestockContent.EnsureInitialized();
            ArtisanContent.EnsureInitialized();
            CookingContent.EnsureInitialized();
            PichavaramContent.EnsureInitialized();
            ThanjavurDeltaContent.EnsureInitialized();
            ChettinadMansionContent.EnsureInitialized();
            MamallapuramShoreContent.EnsureInitialized();
            NilgirisSanctuaryContent.EnsureInitialized();
            SangamHorizonsContent.EnsureInitialized();
        }

        /// <summary>
        /// Registers the opening content plus the content of one region. Used by the region
        /// bootstrap so a region scene does not have to know which registries belong to which
        /// destination.
        /// </summary>
        public static void EnsureRegionInitialized(string regionId)
        {
            ChennaiOpeningContent.EnsureInitialized();

            // Farm produce, forestry supplies, fishing catches, livestock dairy, regional artisan goods, and cooking ingredients/dishes are save-persisted item ids, so they
            // must be resolvable in every region before inventory/vendor restoration runs.
            FarmContent.EnsureInitialized();
            WoodcutterContent.EnsureInitialized();
            FishermanContent.EnsureInitialized();
            LivestockContent.EnsureInitialized();
            ArtisanContent.EnsureInitialized();
            CookingContent.EnsureInitialized();

            if (regionId == PichavaramContent.RegionId)
            {
                PichavaramContent.EnsureInitialized();
            }
            else if (string.Equals(regionId, ThanjavurDeltaContent.RegionId, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, "delta", System.StringComparison.OrdinalIgnoreCase))
            {
                ThanjavurDeltaContent.EnsureInitialized();
            }
            else if (regionId == ChettinadMansionContent.RegionId)
            {
                ChettinadMansionContent.EnsureInitialized();
            }
            else if (regionId == MamallapuramShoreContent.RegionId)
            {
                MamallapuramShoreContent.EnsureInitialized();
            }
            else if (regionId == NilgirisSanctuaryContent.RegionId)
            {
                NilgirisSanctuaryContent.EnsureInitialized();
            }
            else if (string.Equals(regionId, SangamHorizonsContent.RegionMadurai, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, "madurai_meenakshi", System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, SangamHorizonsContent.RegionKanyakumari, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, "kanyakumari_cape", System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, SangamHorizonsContent.RegionAgasthyamalai, System.StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(regionId, "agasthyamalai_wilds", System.StringComparison.OrdinalIgnoreCase))
            {
                SangamHorizonsContent.EnsureInitialized();
            }
        }

        /// <summary>
        /// The signature quest of a destination region, or the opening quest for Chennai itself.
        /// </summary>
        public static string GetRegionQuestId(string regionId)
        {
            if (regionId == ChennaiOpeningContent.RegionId) return ChennaiOpeningContent.QuestFirstDayInGeorgeTown;
            if (regionId == PichavaramContent.RegionId) return PichavaramContent.QuestTheNightCurrent;
            if (string.Equals(regionId, ThanjavurDeltaContent.RegionId, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(regionId, "delta", System.StringComparison.OrdinalIgnoreCase))
            {
                return ThanjavurDeltaContent.QuestTheTempleRecord;
            }
            if (regionId == ChettinadMansionContent.RegionId) return ChettinadMansionContent.QuestTheHouseThatRemembers;
            if (regionId == MamallapuramShoreContent.RegionId) return MamallapuramShoreContent.QuestEchoesAlongTheShore;
            if (regionId == NilgirisSanctuaryContent.RegionId) return NilgirisSanctuaryContent.QuestNilgirisSanctuaryDestiny;
            if (string.Equals(regionId, SangamHorizonsContent.RegionMadurai, System.StringComparison.OrdinalIgnoreCase)) return SangamHorizonsContent.QuestMaduraiJasmine;
            if (string.Equals(regionId, SangamHorizonsContent.RegionKanyakumari, System.StringComparison.OrdinalIgnoreCase)) return SangamHorizonsContent.QuestKanyakumariTides;
            if (string.Equals(regionId, SangamHorizonsContent.RegionAgasthyamalai, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(regionId, "agasthyamalai_wilds", System.StringComparison.OrdinalIgnoreCase))
            {
                return SangamHorizonsContent.QuestAgasthyamalaiCodex;
            }
            return null;
        }
    }
}
