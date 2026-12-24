using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperingWilds.Localization
{
    /// <summary>
    /// Supported interface languages. Tamil is a first-class language, not a transliteration
    /// layer: every entry stores real Tamil Unicode text (U+0B80..U+0BFF).
    /// </summary>
    public enum Language
    {
        English = 0,
        Tamil = 1
    }

    /// <summary>
    /// A single bilingual entry. <see cref="tamil"/> may be intentionally empty; lookups then
    /// fall back to <see cref="english"/> rather than returning an empty UI label.
    /// </summary>
    [Serializable]
    public struct LocalizationEntry
    {
        public string key;
        public string english;
        public string tamil;

        public LocalizationEntry(string key, string english, string tamil)
        {
            this.key = key;
            this.english = english;
            this.tamil = tamil;
        }
    }

    /// <summary>
    /// Centralized bilingual string table. Hard-coded English/Tamil conditionals are banned
    /// across the project; all UI reads <see cref="LocalizationManager.Get"/> instead.
    /// </summary>
    public class LocalizationDatabase
    {
        public const string FallbackKeyPrefix = "missing.";

        private static readonly List<LocalizationEntry> Entries = new List<LocalizationEntry>
        {
            // ---- Title menu -------------------------------------------------
            new LocalizationEntry("menu.login",           "Login",                "\u0B89\u0BB3\u0BCD\u0BA8\u0BC1\u0BB4\u0BC8\u0BB5\u0BC1"),
            new LocalizationEntry("menu.new_game",        "New Game",            "\u0BAA\u0BC1\u0BA4\u0BBF\u0BAF \u0BB5\u0BBF\u0BB3\u0BC8\u0BAF\u0BBE\u0B9F\u0BCD\u0B9F\u0BC1"),
            new LocalizationEntry("menu.continue",        "Continue",             "\u0BA4\u0BCA\u0B9F\u0BB0\u0BCD"),
            new LocalizationEntry("menu.settings",        "SETTINGS",             "\u0B85\u0BAE\u0BC8\u0BAA\u0BCD\u0BAA\u0BC1\u0B95\u0BB3\u0BCD"),
            new LocalizationEntry("menu.quit",            "QUIT GAME",            "\u0BB5\u0BC6\u0BB3\u0BBF\u0BAF\u0BC7\u0BB1\u0BC1"),
            new LocalizationEntry("menu.back",            "Back",                 "\u0BAA\u0BBF\u0BA9\u0BCD\u0B9A\u0BC6\u0BB2\u0BCD"),
            new LocalizationEntry("menu.apply",           "Apply",                "\u0B9A\u0BC6\u0BAF\u0BB2\u0BCD\u0BAA\u0B9F\u0BC1\u0BA4\u0BCD\u0BA4\u0BC1"),
            new LocalizationEntry("menu.title",           "THE WHISPERING WILDS", "\u0B95\u0BBE\u0B9F\u0BCD\u0B9F\u0BC1 \u0BB5\u0BB4\u0BBF \u2022 \u0BA4\u0B9F\u0BAE\u0BCD"),
            new LocalizationEntry("menu.subtitle",        "A Living Exploration & Cultural Investigation of Tamil Nadu", "\u0BA4\u0BAE\u0BBF\u0BB4\u0BCD\u0BA8\u0BBE\u0B9F\u0BCD\u0B9F\u0BBF\u0BA9\u0BCD \u0B89\u0BAF\u0BBF\u0BB0\u0BCD\u0BAA\u0BCD\u0BAA\u0BC1 \u0B86\u0BAF\u0BCD\u0BB5\u0BC1\u0BAE\u0BCD \u0BAA\u0BA3\u0BCD\u0BAA\u0BBE\u0B9F\u0BCD\u0B9F\u0BC1\u0BAA\u0BCD \u0BAA\u0BAF\u0BA3\u0BAE\u0BC1\u0BAE\u0BCD"),
            new LocalizationEntry("menu.new_game_confirm", "Start a new game? Unsaved progress will be lost.",
                                                        "புதிய ஆட்டத்தைத் தொடங்கவா? சேமிக்கப்படாத முன்னேற்றம் இழக்கப்படும்."),
            new LocalizationEntry("menu.coop",            "Co-op Expedition",     "கூட்டுப் பயணம்"),
            new LocalizationEntry("menu.saved_games",     "Load Game",            "விளையாட்டை ஏற்று"),
            new LocalizationEntry("menu.load_game",       "Load Game",            "விளையாட்டை ஏற்று"),
            new LocalizationEntry("menu.exit_game",       "Exit Game",            "வெளியேறு"),
            new LocalizationEntry("menu.credits",         "DEVELOPER CREDITS",    "\u0B89\u0BB0\u0BC1\u0BB5\u0BBE\u0B95\u0BCD\u0B95\u0BC1\u0BA8\u0BB0\u0BCD \u0BA8\u0BA9\u0BCD\u0BB1\u0BBF\u0B95\u0BB3\u0BCD"),
            new LocalizationEntry("menu.guest",           "Play Offline / Guest", "\u0B86\u0BAB\u0BCD\u0BB2\u0BC8\u0BA9\u0BCD \u0BB5\u0BBF\u0BB3\u0BC8\u0BAF\u0BBE\u0B9F\u0BCD\u0B9F\u0BC1 / \u0BB5\u0BBF\u0BB0\u0BC1\u0BA8\u0BCD\u0BA4\u0BBF\u0BA9\u0BB0\u0BCD"),
            new LocalizationEntry("saved_games.title",    "Saved Campaigns",      "சேமிக்கப்பட்ட பயணங்கள்"),
            new LocalizationEntry("saved_games.no_saves", "No saved campaigns found.", "சேமிக்கப்பட்ட பயணங்கள் ஏதுமில்லை."),
            new LocalizationEntry("saved_games.current_region", "Current Region", "தற்போதைய பகுதி"),
            new LocalizationEntry("saved_games.saved_on", "Saved",                "சேமிக்கப்பட்ட நேரம்"),
            new LocalizationEntry("saved_games.clues_found", "Clues Discovered",  "கண்டறியப்பட்ட குறிப்புகள்"),
            new LocalizationEntry("saved_games.quests_done", "Quests Completed",  "முடிக்கப்பட்ட பணிகள்"),
            new LocalizationEntry("saved_games.delete_confirm", "Delete this saved campaign? This cannot be undone.",
                                                        "இந்த சேமிக்கப்பட்ட பயணத்தை நீக்கவா? இதை மீட்டெடுக்க முடியாது."),
            new LocalizationEntry("credits.title",        "Credits & Heritage Acknowledgements", "பங்களிப்பாளர்கள் & கலாச்சார நன்றிகள்"),
            // ---- Redesigned Main Menu, Mode Selection & Management ----------
            new LocalizationEntry("menu.begin_game",       "BEGIN GAME",           "\u0BB5\u0BBF\u0BB3\u0BC8\u0BAF\u0BBE\u0B9F\u0BCD\u0B9F\u0BC8\u0BA4\u0BCD \u0BA4\u0BCA\u0B9F\u0B99\u0BCD\u0B95\u0BC1"),
            new LocalizationEntry("menu.previous_journey", "CONTINUE JOURNEY",     "\u0BAA\u0BAF\u0BA3\u0BA4\u0BCD\u0BA4\u0BC8\u0BA4\u0BCD \u0BA4\u0BCA\u0B9F\u0BB0\u0BB5\u0BC1\u0BAE\u0BCD"),
            new LocalizationEntry("menu.backups_saves",    "BACKUPS & SAVES",      "\u0B95\u0BBE\u0BAA\u0BCD\u0BAA\u0BC1\u0BAA\u0BCD\u0BAA\u0BBF\u0BB0\u0BA4\u0BBF\u0B95\u0BB3\u0BCD & \u0B9A\u0BC7\u0BAE\u0BBF\u0BAA\u0BCD\u0BAA\u0BC1\u0B95\u0BB3\u0BCD"),
            new LocalizationEntry("menu.account_signin",   "ACCOUNT / SIGN IN",    "\u0B95\u0BA3\u0B95\u0BCD\u0B95\u0BC1 / \u0B89\u0BB3\u0BCD\u0BA8\u0BC1\u0BB4\u0BC8"),
            new LocalizationEntry("menu.account_guest",    "Guest (Offline)",      "\u0BB5\u0BBF\u0BB0\u0BC1\u0BA8\u0BCD\u0BA4\u0BBF\u0BA9\u0BB0\u0BCD (\u0B86\u0BAB\u0BCD\u0BB2\u0BC8\u0BA9\u0BCD)"),
            new LocalizationEntry("gamemode.title",        "EXPEDITION MODE",      "பயண முறை"),
            new LocalizationEntry("gamemode.subtitle",     "Select your journey across Tamil Nadu", "தமிழ்நாட்டில் உங்கள் ஆய்வுப் பயணத்தைத் தேர்ந்தெடுக்கவும்"),
            new LocalizationEntry("gamemode.solo_title",   "SOLO EXPEDITION",      "தனிநபர் பயணம்"),
            new LocalizationEntry("gamemode.solo_desc",    "Explore Tamil Nadu alone. Discover living culture, solve mysteries, and traverse ancient regions in single-player.", "தமிழ்நாட்டை தனியாக ஆராயுங்கள். கலாச்சாரக் களங்களையும் மர்மங்களையும் தனியாக அனுபவியுங்கள்."),
            new LocalizationEntry("gamemode.multi_title",  "MULTIPLAYER EXPEDITION", "கூட்டுப் பயணம்"),
            new LocalizationEntry("gamemode.multi_desc",   "Explore together with other players. Host or join an online expedition using a numeric invitation code.", "மற்ற வீரர்களுடன் இணைந்து ஆராயுங்கள். எண் அழைப்புக் குறியீட்டைக் கொண்டு கூட்டுப் பயணத்தில் இணையுங்கள்."),
            new LocalizationEntry("gamemode.back",         "Back to Menu",         "முதன்மை மெனுவுக்குத் திரும்பு"),
            new LocalizationEntry("backup.title",          "BACKUPS & SAVES",      "காப்புப்பிரதிகள் & சேமிப்புகள்"),
            new LocalizationEntry("backup.tab_local",      "Local Saves",          "உள்ளூர் சேமிப்புகள்"),
            new LocalizationEntry("backup.tab_restore",    "Restore Backup",       "காப்புப்பிரதியை மீட்டெடு"),
            new LocalizationEntry("backup.tab_cloud",      "Cloud Saves",          "மேகக்கணி சேமிப்புகள்"),
            new LocalizationEntry("backup.create_backup",  "Create New Backup",    "புதிய காப்புப்பிரதி உருவாக்கு"),
            new LocalizationEntry("backup.export_save",    "Export Save",          "சேமிப்பை ஏற்றுமதி செய்"),
            new LocalizationEntry("backup.import_save",    "Import Save",          "சேமிப்பை இறக்குமதி செய்"),
            new LocalizationEntry("backup.restore_button", "Restore Selected",     "மீட்டெடு"),
            new LocalizationEntry("backup.restore_confirm","Are you sure you want to restore this backup? Your current active save will be preserved first.", "இந்தக் காப்புப்பிரதியை மீட்டெடுக்கவா? தற்போதைய சேமிப்பு முதலில் பாதுகாக்கப்படும்."),
            new LocalizationEntry("backup.cloud_sync_now", "Sync Now",             "இப்போதே ஒத்திசை"),
            new LocalizationEntry("backup.cloud_download", "Download Cloud Save",  "மேகக்கணி சேமிப்பைப் பதிவிறக்கு"),
            new LocalizationEntry("backup.active_none",    "Active Save: <b>None</b> (No campaign started)", "செயலில் சேமிப்பு: <b>இல்லை</b> (பயணம் தொடங்கப்படவில்லை)"),
            new LocalizationEntry("backup.last_saved_na",   "Last Saved: N/A",      "கடைசியாக சேமிக்கப்பட்டது: இல்லை"),
            new LocalizationEntry("backup.integrity_na",   "Integrity: N/A",       "ஒருமைப்பாடு: இல்லை"),
            new LocalizationEntry("credits.title_main",    "THE WHISPERING WILDS", "காட்டு வழி • தடம்"),
            new LocalizationEntry("credits.solo_developer","SOLO DEVELOPER",       "தனிநபர் உருவாக்குநர்"),
            new LocalizationEntry("credits.developer_name","MOHANRAJ",             "மோகன்ராஜ்"),
            new LocalizationEntry("credits.instagram",     "Instagram: @itz_me_mtmohan", "Instagram: @itz_me_mtmohan"),
            new LocalizationEntry("credits.youtube",       "YouTube: @its_me_fakemask",   "YouTube: @its_me_fakemask"),
            new LocalizationEntry("dialog.quit_confirm",   "Are you sure you want to quit The Whispering Wilds?", "தி விஸ்பரிங் வைல்ட்ஸ் விளையாட்டிலிருந்து நிச்சயமாக வெளியேற விரும்புகிறீர்களா?"),
            new LocalizationEntry("dialog.quit_btn",       "QUIT",                 "வெளியேறு"),
            new LocalizationEntry("dialog.cancel_btn",     "CANCEL",               "ரத்துசெய்"),

            // ---- In-Game Pause Menu -------------------------------------------
            new LocalizationEntry("menu.pause_title",      "PAUSED",               "இடைநிறுத்தப்பட்டது"),
            new LocalizationEntry("menu.resume",           "Resume Game",          "தொடரவும்"),
            new LocalizationEntry("menu.save_game",        "Save Progress",        "சேமிக்கவும்"),
            new LocalizationEntry("menu.save_success",     "Progress saved successfully.", "விளையாட்டு சேமிக்கப்பட்டது."),
            new LocalizationEntry("menu.return_to_main",   "Return to Main Menu",  "முதன்மை மெனுவுக்கு செல்லவும்"),
            new LocalizationEntry("menu.return_confirm",   "Return to Main Menu? Progress is saved.", "முதன்மை மெனுவிற்கு செல்லவா? முன்னேற்றம் சேமிக்கப்படும்."),

            // ---- Step 3: Campaign Flow & Objective Tracker -----------------------
            new LocalizationEntry("objective.tracker_title",  "ACTIVE OBJECTIVE",       "தற்போதைய குறிக்கோள்"),
            new LocalizationEntry("objective.no_active",      "Explore the region",     "புதிய இடங்களை ஆராயுங்கள்"),
            new LocalizationEntry("objective.completed_toast","Objective Complete!",    "குறிக்கோள் முடிந்தது!"),
            new LocalizationEntry("objective.quest_complete", "Quest Complete!",        "முழுமையான தேடல் முடிந்தது!"),
            new LocalizationEntry("objective.stage_label",    "Stage {0}: {1}",         "நிலை {0}: {1}"),
            new LocalizationEntry("region.travel_prompt",     "Travel to {0}",          "{0} நோக்கிப் பயணம்"),


            // ---- Guided Introduction Tutorial ---------------------------------
            new LocalizationEntry("tutorial.title",          "EXPLORER GUIDE",          "ஆய்வாளர் வழிகாட்டி"),
            new LocalizationEntry("tutorial.move",           "Walk using [W, A, S, D] or Left Stick", "நடப்பதற்கு [W, A, S, D] அல்லது இடது ஸ்டிக்கைப் பயன்படுத்தவும்"),
            new LocalizationEntry("tutorial.look",           "Look around with Mouse or Right Stick", "சுற்றிலும் பார்க்க மவுஸ் அல்லது வலது ஸ்டிக்கைப் பயன்படுத்தவும்"),
            new LocalizationEntry("tutorial.sprint_crouch",  "Hold [Shift] to Sprint, [C] to Crouch", "வேகமாக ஓட [Shift], குனிய [C] அழுத்தவும்"),
            new LocalizationEntry("tutorial.interact",       "Approach Murugan at the Tea Kadai and press [E]", "தேநீர்க்கடையில் முருகனை அணுகி [E] அழுத்தவும்"),
            new LocalizationEntry("tutorial.journal_pause",  "Press [J] for Field Journal, [Esc] for Pause Menu", "ஆய்வுக் குறிப்பேட்டிற்கு [J], இடைநிறுத்த மெனுவிற்கு [Esc] அழுத்தவும்"),
            new LocalizationEntry("tutorial.complete",       "Introduction complete! Explore George Town.", "வழிகாட்டுதல் முடிந்தது! ஜார்ஜ் டவுனை ஆராயுங்கள்."),
            new LocalizationEntry("tutorial.dismiss",        "Dismiss Guide",          "வழிகாட்டியை மூடு"),

            // ---- Co-op lobby -------------------------------------------------
            new LocalizationEntry("coop.title",           "Co-op Expedition",     "கூட்டுப் பயணம்"),
            new LocalizationEntry("coop.name",            "Explorer name",        "ஆய்வாளர் பெயர்"),
            new LocalizationEntry("coop.code",            "Invite Code (4–6 digits)", "அழைப்புக் குறியீடு (4–6 இலக்கங்கள்)"),
            new LocalizationEntry("coop.host",            "Host Expedition",      "பயணத்தைத் தொடங்கு"),
            new LocalizationEntry("coop.join",            "Join Expedition",      "பயணத்தில் இணை"),
            new LocalizationEntry("coop.solo",            "Play Offline (Solo)",  "தனியாக விளையாடு"),
            new LocalizationEntry("coop.leave",           "Leave Room",           "அறையை விட்டு வெளியேறு"),
            new LocalizationEntry("coop.copy",            "Copy Code",            "குறியீட்டை நகலெடு"),
            new LocalizationEntry("coop.close",           "Close",                "மூடு"),
            new LocalizationEntry("coop.offline",         "Offline single-player", "இணையமில்லா தனி விளையாட்டு"),
            new LocalizationEntry("coop.connecting",      "Connecting...",        "இணைக்கிறது..."),
            new LocalizationEntry("coop.room",            "Room",                 "அறை"),
            new LocalizationEntry("coop.role",            "Role",                 "பங்கு"),
            new LocalizationEntry("coop.role.host",       "Host",                 "தொகுப்பாளர்"),
            new LocalizationEntry("coop.role.explorer",   "Explorer",             "ஆய்வாளர்"),
            new LocalizationEntry("coop.players",         "Explorers",            "ஆய்வாளர்கள்"),
            new LocalizationEntry("coop.host_hint",       "Share this code with your party.", "இந்தக் குறியீட்டை உங்கள் குழுவுடன் பகிரவும்."),
            new LocalizationEntry("coop.joined_hint",     "You joined the expedition.", "நீங்கள் பயணத்தில் இணைந்துள்ளீர்கள்."),
            new LocalizationEntry("coop.synced_world",    "Shared world {0} · {1}", "பகிரப்பட்ட உலகம் {0} · {1}"),
            new LocalizationEntry("coop.synced_world_pending", "Shared world synchronizing...", "பகிரப்பட்ட உலகம் ஒத்திசைக்கப்படுகிறது..."),
            new LocalizationEntry("coop.copied",          "Invite code copied.",  "அழைப்புக் குறியீடு நகலெடுக்கப்பட்டது."),
            new LocalizationEntry("coop.invalid_code",    "Enter a valid 4 to 6-digit numeric code.", "செல்லுபடியாகும் 4 முதல் 6 இலக்க எண்ணை உள்ளிடவும்."),
            new LocalizationEntry("coop.join_failed",     "Could not join the expedition.", "பயணத்தில் இணைய முடியவில்லை."),
            new LocalizationEntry("coop.full",            "That expedition lobby is full.", "அந்தப் பயண அறை நிரம்பியுள்ளது."),
            new LocalizationEntry("coop.not_found",       "No expedition found with that code.", "அந்தக் குறியீட்டில் பயணம் எதுவும் இல்லை."),

            // ---- Confirmation dialog -----------------------------------------
            new LocalizationEntry("dialog.confirm",       "Confirm",              "\u0B89\u0BB1\u0BC1\u0BA4\u0BBF\u0BAA\u0BCD\u0BAA\u0B9F\u0BC1\u0BA4\u0BCD\u0BA4\u0BC1"),
            new LocalizationEntry("dialog.cancel",        "Cancel",               "\u0BB0\u0BA4\u0BCD\u0BA4\u0BC1"),

            // ---- Cinematic intro ---------------------------------------------
            new LocalizationEntry("intro.skip",           "Press Any Key to Skip", "\u0BA4\u0BB5\u0BBF\u0BB0\u0BCD\u0B95\u0BCD\u0B95 \u0B8E\u0BA8\u0BCD\u0BA4 \u0BB5\u0BBF\u0B9A\u0BC8\u0BAF\u0BC8\u0BAF\u0BC1\u0BAE\u0BCD \u0B85\u0BB4\u0BC1\u0BA4\u0BCD\u0BA4\u0BB5\u0BC1\u0BAE\u0BCD"),
            new LocalizationEntry("intro.skip_btn",       "SKIP INTRO",            "\u0B85\u0BB1\u0BBF\u0BAE\u0BC1\u0B95\u0BA4\u0BCD\u0BA4\u0BC8\u0BA4\u0BCD \u0BA4\u0BB5\u0BBF\u0BB0\u0BCD"),
            new LocalizationEntry("title.start",          "START",                 "\u0BA4\u0BCA\u0B9F\u0B99\u0BCD\u0B95\u0BC1"),
            new LocalizationEntry("intro.replay",         "Replay Intro",          "\u0B85\u0BB1\u0BBF\u0BAE\u0BC1\u0B95\u0BA4\u0BCD\u0BA4\u0BC8 \u0BAE\u0BC0\u0BA3\u0BCD\u0B9F\u0BC1\u0BAE\u0BCD \u0B95\u0BBE\u0B9F\u0BCD\u0B9F\u0BC1"),
            new LocalizationEntry("intro.subtitle_tamil",  "காட்டு வழி • தடம்", "\u0B95\u0BBE\u0B9F\u0BCD\u0B9F\u0BC1 \u0BB5\u0BB4\u0BBF \u2022 \u0BA4\u0B9F\u0BAE\u0BCD"),
            new LocalizationEntry("intro.scene.dawn",      "Dawn Breaks Over Ancient Dravidian Gopurams", "பழம்பெரும் திராவிட கோபுரங்களின் மேல் விடியல் மலர்கிறது"),
            new LocalizationEntry("intro.scene.delta",     "Across the Cauvery Delta's Emerald Paddy Fields", "காவிரிப் படுகையின் பசுமை நெல்வயல்கள் வழியே"),
            new LocalizationEntry("intro.scene.coast",     "Along Coastal Harbors, Mangroves & Sacred Shores", "கடற்கரைத் துறைமுகங்கள், சதுப்புநிலங்கள் மற்றும் புனிதக் கரைகளில்"),
            new LocalizationEntry("intro.scene.villages",  "Where Farmers, Fishermen & Artisans Awaken", "உழவர்கள், மீனவர்கள் மற்றும் கைவினைஞர்கள் விழித்தெழும் இடம்"),

            // ---- Settings ----------------------------------------------------
            new LocalizationEntry("settings.language",        "Language",           "\u0BAE\u0BCA\u0BB4\u0BBF"),
            new LocalizationEntry("settings.language.english", "English",           "\u0B86\u0B99\u0BCD\u0B95\u0BBF\u0BB2\u0BAE\u0BCD"),
            new LocalizationEntry("settings.language.tamil",   "Tamil",             "\u0BA4\u0BAE\u0BBF\u0BB4\u0BCD"),
            new LocalizationEntry("settings.ui_scale",         "UI Scale",           "\u0B87\u0B9F\u0BC8\u0BAE\u0BC1\u0B95 \u0B85\u0BB3\u0BB5\u0BC1"),
            new LocalizationEntry("settings.ui_scale.small",   "Small",              "சிறியது"),
            new LocalizationEntry("settings.ui_scale.medium",  "Medium",             "நடுத்தரம்"),
            new LocalizationEntry("settings.ui_scale.large",   "Large",              "பெரியது"),
            new LocalizationEntry("settings.display",          "Display",            "\u0B95\u0BBE\u0B9F\u0BCD\u0B9A\u0BBF"),
            new LocalizationEntry("settings.resolution",       "Resolution",         "\u0BA4\u0BC6\u0BB3\u0BBF\u0BB5\u0BC1\u0BA4\u0BCD\u0BA4\u0BBF\u0BB1\u0BA9\u0BCD"),
            new LocalizationEntry("settings.fullscreen",       "Window Mode",        "\u0B9A\u0BBE\u0BB3\u0BB0 \u0BAA\u0BAF\u0BA9\u0BCD\u0BAE\u0BC1\u0BB1\u0BC8"),
            new LocalizationEntry("settings.windowed",         "Windowed",           "\u0B9A\u0BBE\u0BB3\u0BB0\u0BAE\u0BCD"),
            new LocalizationEntry("settings.borderless",       "Borderless",         "\u0B8E\u0BB2\u0BCD\u0BB2\u0BC8\u0BAF\u0BB1\u0BCD\u0BB1 \u0B9A\u0BBE\u0BB3\u0BB0\u0BAE\u0BCD"),
            new LocalizationEntry("settings.fullscreen_exclusive", "Fullscreen",     "\u0BAE\u0BC1\u0BB4\u0BC1\u0BA4\u0BCD\u0BA4\u0BBF\u0BB0\u0BC8"),
            new LocalizationEntry("settings.vsync",            "VSync",              "\u0BB5\u0BBF-\u0B9A\u0BBF\u0B99\u0BCD\u0B95\u0BCD"),
            new LocalizationEntry("settings.frame_limit",      "Frame Rate Limit",   "\u0BAA\u0BBF\u0BB0\u0BC7\u0BAE\u0BCD \u0BB5\u0BC0\u0BA4 \u0BB5\u0BB0\u0BAE\u0BCD\u0BAA\u0BC1"),
            new LocalizationEntry("settings.quality",          "Graphics Quality",   "\u0B95\u0BBF\u0BB0\u0BBE\u0BAA\u0BBF\u0B95\u0BCD\u0BB8\u0BCD \u0BA4\u0BB0\u0BAE\u0BCD"),
            new LocalizationEntry("settings.quality.very_low", "Very Low",           "மிகக் குறைந்தது"),
            new LocalizationEntry("settings.quality.low",      "Low",                "குறைவு"),
            new LocalizationEntry("settings.quality.medium",   "Medium",             "நடுத்தரம்"),
            new LocalizationEntry("settings.quality.high",     "High",               "உயர்ந்தது"),
            new LocalizationEntry("settings.quality.ultra",    "Ultra",              "அதிநவீனம்"),
            new LocalizationEntry("settings.quality.high_hint",
                                                        "Higher tiers raise shadows, effects, and lighting quality.",
                                                        "அதிக தரம் நிலைகள் நிழல்கள், விளைவுகள் மற்றும் ஒளி தரத்தை அதிகரிக்கும்."),
            new LocalizationEntry("settings.fov",              "Field of View",      "காட்சிப் புலம்"),
            new LocalizationEntry("settings.on",               "On",                 "\u0B87\u0BAF\u0B95\u0BCD\u0B95\u0BC1"),
            new LocalizationEntry("settings.off",              "Off",                "\u0B85\u0BA3\u0BC8"),
            new LocalizationEntry("settings.unlimited",        "Unlimited",          "\u0BB5\u0BB0\u0BAE\u0BCD\u0BAA\u0BBF\u0BA9\u0BCD\u0BB1\u0BBF"),
            new LocalizationEntry("hud.rule_notice",     "Rule: A strict maximum of 5 permanent character appearance changes is allowed across the entire journey.",
                                                        "விதிமுறை: முழு பயணத்திலும் அதிகபட்சம் 5 நிரந்தர தோற்ற மாற்றங்கள் மட்டுமே அனுமதிக்கப்படும்."),
            new LocalizationEntry("settings.unavailable",      "Not available on this device", "இந்தச் சாதனத்தில் கிடைக்கவில்லை"),
            new LocalizationEntry("settings.disabled",         "Disabled",           "முடக்கப்பட்டது"),

            // ---- Audio Settings (7 Channels) -----------------
            new LocalizationEntry("settings.audio",            "Audio",              "\u0B92\u0BB2\u0BBF"),
            new LocalizationEntry("settings.audio.mute",       "Mute",               "\u0B92\u0BB2\u0BBF\u0BAF\u0B9F\u0B95\u0BCD\u0B95\u0BC1"),
            new LocalizationEntry("settings.audio.unmute",     "Unmute",             "\u0B92\u0BB2\u0BBF\u0BAF\u0BBF\u0BAF\u0B95\u0BCD\u0B95\u0BC1"),
            new LocalizationEntry("settings.audio.muted",      "Muted",              "\u0B92\u0BB2\u0BBF\u0BAF\u0B9F\u0B95\u0BCD\u0B95\u0BAE\u0BCD"),
            new LocalizationEntry("settings.audio.master",     "Master Volume",      "முதன்மை ஒலி"),
            new LocalizationEntry("settings.audio.music",      "Music",              "இசை"),
            new LocalizationEntry("settings.audio.ambience",   "Ambience",           "சுற்றுப்புற ஒலி"),
            new LocalizationEntry("settings.audio.sfx",        "Sound Effects",      "விளைவு ஒலிகள்"),
            new LocalizationEntry("settings.audio.voice",      "Dialogue",           "உரையாடல் ஒலி"),
            new LocalizationEntry("settings.audio.cinematic",  "Cinematic & Intro Audio", "அறிமுக ஒலி"),
            new LocalizationEntry("settings.audio.ui",         "UI Sounds",          "இடைமுக ஒலி"),

            // ---- Controls & Camera ---------------------------
            new LocalizationEntry("settings.controls",         "Controls",           "\u0B95\u0B9F\u0BCD\u0B9F\u0BC1\u0BAA\u0BCD\u0BAA\u0BBE\u0B9F\u0BC1\u0B95\u0BB3\u0BCD"),
            new LocalizationEntry("settings.controls.sensitivity", "Mouse Sensitivity", "சுட்டி உணர்திறன்"),
            new LocalizationEntry("settings.controls.sensitivity_y", "Vertical Sensitivity", "செங்குத்து உணர்திறன்"),
            new LocalizationEntry("settings.controls.invert_y", "Invert Y-Axis",     "செங்குத்து அச்சு தலைகீழ்"),
            new LocalizationEntry("settings.controls.invert_x", "Invert X-Axis",     "கிடைமட்ட அச்சு தலைகீழ்"),
            new LocalizationEntry("settings.controls.camera_smoothing", "Camera Smoothing", "கேமரா மென்மைப்படுத்தல்"),
            new LocalizationEntry("settings.controls.sprint_mode", "Sprint Mode",    "விரைவோட்ட முறை"),
            new LocalizationEntry("settings.controls.crouch_mode", "Crouch Mode",    "குனிதல் முறை"),
            new LocalizationEntry("settings.controls.hold",    "Hold",               "பிடி"),
            new LocalizationEntry("settings.controls.toggle",  "Toggle",             "மாற்று"),
            new LocalizationEntry("settings.controls.reset_defaults", "Reset to Default", "இயல்புநிலைக்கு மீட்டமை"),

            // ---- Accessibility -------------------------------
            new LocalizationEntry("settings.accessibility",    "Accessibility",      "\u0B85\u0BA3\u0BC1\u0B95\u0BB2\u0BCD"),
            new LocalizationEntry("settings.accessibility.subtitles", "Subtitles",   "வசனங்கள்"),
            new LocalizationEntry("settings.accessibility.subtitle_bg", "Subtitle Background", "வசன பின்னணி"),
            new LocalizationEntry("settings.accessibility.subtitle_size", "Subtitle Size", "வசன அளவு"),
            new LocalizationEntry("settings.accessibility.screen_shake", "Screen Shake", "திரை அதிர்வு"),
            new LocalizationEntry("settings.accessibility.motion_blur", "Motion Blur", "இயக்க மங்கலாக்கம்"),
            new LocalizationEntry("settings.accessibility.colorblind", "Colorblind Filter", "வண்ணக்குருடு வடிகட்டி"),
            new LocalizationEntry("settings.accessibility.colorblind.none", "Off",   "நிறுத்து"),
            new LocalizationEntry("settings.accessibility.colorblind.protanopia", "Protanopia", "புரோட்டனோபியா"),
            new LocalizationEntry("settings.accessibility.colorblind.deuteranopia", "Deuteranopia", "டியூட்டரனோபியா"),
            new LocalizationEntry("settings.accessibility.colorblind.tritanopia", "Tritanopia", "ட்ரிட்டானோபியா"),

            // ---- Action Bindings -----------------------------
            new LocalizationEntry("action.move_forward",       "Move Forward",       "முன்னேறு"),
            new LocalizationEntry("action.move_backward",      "Move Backward",      "பின்னேறு"),
            new LocalizationEntry("action.move_left",          "Move Left",          "இடப்பக்கம்"),
            new LocalizationEntry("action.move_right",         "Move Right",         "வலப்பக்கம்"),
            new LocalizationEntry("action.sprint",             "Sprint",             "விரைவோட்டம்"),
            new LocalizationEntry("action.jump",               "Jump",               "குதி"),
            new LocalizationEntry("action.crouch",             "Crouch",             "குனி"),
            new LocalizationEntry("action.interact",           "Interact",           "தொடர்புகொள்"),
            new LocalizationEntry("action.primary",            "Primary Action",     "முதன்மை செயல்"),
            new LocalizationEntry("action.secondary",          "Secondary Action",   "இரண்டாம் செயல்"),
            new LocalizationEntry("action.reload",             "Reload",             "மீண்டும் ஏற்று"),
            new LocalizationEntry("action.swap_tool",          "Swap Tool",          "கருவி மாற்று"),
            new LocalizationEntry("action.quick_item",         "Quick Item",         "விரைவுப் பொருள்"),
            new LocalizationEntry("action.pause",              "Pause Menu",         "இடைநிறுத்து"),
            new LocalizationEntry("action.inventory",          "Inventory",          "பொருளடக்கம்"),
            new LocalizationEntry("action.map",                "Map",                "வரைபடம்"),
            new LocalizationEntry("action.journal",            "Journal",            "குறிப்பேடு"),

            // ---- HUD ---------------------------------------------------------
            new LocalizationEntry("hud.clock",               "Time",                   "நேரம்"),
            new LocalizationEntry("hud.currency",            "Coins",                  "காசுகள்"),
            new LocalizationEntry("hud.currency_value",      "Coins: {0}",             "காசுகள்: {0}"),
            new LocalizationEntry("hud.region",              "Region",                 "பகுதி"),
            new LocalizationEntry("hud.region_chennai_georgetown", "George Town, Chennai", "சென்னை ஜார்ஜ் டவுன்"),
            new LocalizationEntry("hud.appearance_changes",  "Appearance Changes",     "தோற்ற மாற்றங்கள்"),
            new LocalizationEntry("hud.appearance_value",     "Appearance Changes: {0}/{1}", "தோற்ற மாற்றங்கள்: {0}/{1}"),
            new LocalizationEntry("hud.press_to_interact",   "Press {0}",              "{0} அழுத்தவும்"),
            new LocalizationEntry("hud.am",                  "AM",                     "காலை"),
            new LocalizationEntry("hud.pm",                  "PM",                     "மாலை"),

            // ---- Antigravity field (schema v3 physics feature) --------------
            new LocalizationEntry("hud.gravity.inverted",   "Gravity Field Inverted",        "புவிஈர்ப்பு விசை மாற்றமடைந்துள்ளது"),
            new LocalizationEntry("hud.gravity.descend",    "C: Descend / Sink",             "C: கீழிறங்கு / மூழ்கு"),
            new LocalizationEntry("hud.gravity.energy",     "Field Energy",                  "விசை ஆற்றல்"),
            new LocalizationEntry("hud.gravity.bodies",     "Floating Objects: {0}",          "மிதிர்வு பொருட்கள்: {0}"),

            // ---- Main character interaction prompts -------------------------
new LocalizationEntry("talk.default",      "Talk to {0}",        "{0} பேசுவதற்கு"),
new LocalizationEntry("talk.meenakshi", "Talk to Meenakshi", "மீனாட்சி பேசுவதற்கு"),
new LocalizationEntry("talk.murugan", "Talk to Murugan", "முருகன் பேசுவதற்கு"),

            // ---- NPC Names ---------------------------------------------------
            new LocalizationEntry("npc.murugan",               "Murugan",              "முருகன்"),
            new LocalizationEntry("npc.velu",                  "Velu",                 "வேலு"),

            // ---- Step 6.1: Persistent NPC Relationships -----------------------
            new LocalizationEntry("relationship.stranger",     "Stranger",             "அந்நியர்"),
            new LocalizationEntry("relationship.acquaintance", "Acquaintance",         "அறிமுகமானவர்"),
            new LocalizationEntry("relationship.familiar",     "Familiar",             "பழகியவர்"),
            new LocalizationEntry("relationship.trusted",      "Trusted",              "நம்பகமானவர்"),
            new LocalizationEntry("relationship.close_ally",   "Close Ally",           "நெருங்கிய தோழர்"),
new LocalizationEntry("talk.selvam", "Talk to Selvam", "செல்வம் பேசுவதற்கு"),
new LocalizationEntry("talk.velu", "Talk to Velu", "வேலு பேசுவதற்கு"),
new LocalizationEntry("talk.kannan", "Talk to Kannan", "கண்ணனுடன் பேசுவதற்கு"),

// Every NPC placed in 02_Chennai_GeorgeTown, plus every role key MainCharacterRegistry.MakeResident()
// generates, so an interaction prompt never falls back to English or to a missing-key placeholder.
new LocalizationEntry("talk.ammu", "Talk to Ammu", "அம்மு பேசுவதற்கு"),
new LocalizationEntry("talk.balan", "Talk to Balan", "பாலன் பேசுவதற்கு"),
new LocalizationEntry("talk.devi", "Talk to Devi", "தேவி பேசுவதற்கு"),
new LocalizationEntry("talk.gopi", "Talk to Gopi", "கோபி பேசுவதற்கு"),
new LocalizationEntry("talk.hari", "Talk to Hari", "ஹரி பேசுவதற்கு"),
new LocalizationEntry("talk.kannammal", "Talk to Kannammal", "கண்ணம்மாள் பேசுவதற்கு"),
new LocalizationEntry("talk.radha", "Talk to Radha", "ராதா பேசுவதற்கு"),
new LocalizationEntry("talk.ravi", "Talk to Ravi", "ரவி பேசுவதற்கு"),
new LocalizationEntry("talk.selvaraj", "Talk to Selvaraj", "செல்வராஜ் பேசுவதற்கு"),
new LocalizationEntry("talk.siva", "Talk to Siva", "சிவா பேசுவதற்கு"),
new LocalizationEntry("talk.resident_01", "Talk to the Farmer", "விவசாயி பேசுவதற்கு"),
new LocalizationEntry("talk.resident_02", "Talk to the Shopkeeper", "கடைக்காரர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_03", "Talk to the Fisherman", "மீனவர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_04", "Talk to the Artisan", "கைப்பொழிலாளர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_05", "Talk to the Tea Worker", "தேயிலைப்பணியாளர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_06", "Talk to the Resident", "குடிமகர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_07", "Talk to the Elder", "முதிர்ந்தோர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_08", "Talk to the Delivery Worker", "குடிமகர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_09", "Talk to the Market Worker", "கடைக்காரர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_10", "Talk to the Craft Worker", "கைப்பொழிலாளர் பேசுவதற்கு"),
new LocalizationEntry("talk.resident_11", "Talk to the Farmer", "விவசாயி பேசுவதற்கு"),
new LocalizationEntry("talk.resident_12", "Talk to the Fisherman", "மீனவர் பேசுவதற்கு"),

            // ---- Phase 1B farmer daily life ----------------------------------
            new LocalizationEntry("farm.plot.claim",       "Claim this plot",             "இந்த வயலை உரிமையாக்கு"),
            new LocalizationEntry("farm.plot.prepare",     "Prepare the soil",            "மண்ணைத் தயார் செய்"),
            new LocalizationEntry("farm.plot.plant",       "Plant selected seed",         "தேர்ந்தெடுத்த விதையை நடு"),
            new LocalizationEntry("farm.plot.water",       "Water the crop",              "பயிருக்கு நீர்ப்பாய்ச்சு"),
            new LocalizationEntry("farm.plot.maintain",    "Maintain the crop",           "பயிரைப் பராமரி"),
            new LocalizationEntry("farm.plot.inspect",     "Inspect the plot",            "வயலை ஆய்வு செய்"),
            new LocalizationEntry("farm.plot.harvest",     "Harvest ripe crop",           "முதிர்ந்த பயிரை அறுவடை செய்"),
            new LocalizationEntry("farm.plot.no_seed",     "No seed available. Ask Arumugam for field supplies.", "விதை இல்லை. அருமுகத்திடம் வயல் பொருட்களைக் கேள்."),
            new LocalizationEntry("farm.plot.not_prepared", "The soil must be prepared first.", "முதலில் மண்ணைத் தயார் செய்ய வேண்டும்."),
            new LocalizationEntry("farm.plot.claimed",     "You now tend this plot.",     "இந்த வயலை நீங்கள் பராமரிக்கிறீர்கள்."),
            new LocalizationEntry("farm.plot.prepared",    "Soil prepared for planting.",  "நடுவதற்கு மண் தயாரானது."),
            new LocalizationEntry("farm.plot.planted",     "Planted {0} on day {1}.",     "{1}-ஆம் நாளில் {0} நடப்பட்டது."),
            new LocalizationEntry("farm.plot.watered",     "Watered the plot; soil moisture is now {0}%.", "வயலுக்கு நீர் பாய்ச்சப்பட்டது; மண் ஈரப்பதம் இப்போது {0}%."),
            new LocalizationEntry("farm.plot.composted",   "Compost improved soil fertility.", "உரம் மண் வளத்தை மேம்படுத்தியது."),
            new LocalizationEntry("farm.plot.protected",   "Straw mulch will shield the crop from harsh weather.", "வைக்கோல் மூடு பயிரைக் கடுமையான வானிலையிலிருந்து காப்பதற்கு."),
            new LocalizationEntry("farm.plot.tended",      "You tended the crop; fertility {0}%.", "பயிரைப் பராமரித்தீர்கள்; வளம் {0}%."),
            new LocalizationEntry("farm.plot.harvested",   "Stored {0}x {1} in your bag.", "{0}x {1} பையில் சேமிக்கப்பட்டது."),
            new LocalizationEntry("farm.plot.harvested_none", "Nothing is ready to harvest yet.", "இதுவரை அறுவடைக்குத் தயாரானதில்லை."),
            new LocalizationEntry("farm.seed.select",      "Select seed: {0}",            "விதை தேர்வு: {0}"),
            new LocalizationEntry("farm.seed.starter",     "Arumugam gave you starter seeds and field supplies.", "அருமுகம் உங்களுக்கு விதைகளும் வயல் பொருட்களும் கொடுத்தார்."),
            new LocalizationEntry("farm.sell.crate",       "Sell all produce to Arumugam", "அனைத்து விளைபொருட்களையும் அருமுகத்திற்கு விறு"),
            new LocalizationEntry("farm.sell.result",      "Sold {0} produce for {1} coins.", "{0} விளைபொருட்களை {1} நாணயங்களுக்கு விற்றீர்கள்."),
            new LocalizationEntry("farm.sell.none",        "You have no produce to sell.", "விற்க விளைபொருட்கள் இல்லை."),
            new LocalizationEntry("farm.supply.buy",       "Buy field supplies from Arumugam", "அருமுகத்திடமிருந்து வயல் பொருட்களை வாங்கு"),
            new LocalizationEntry("farm.supply.bought",    "Bought field supplies from Arumugam.", "அருமுகத்திடமிருந்து வயல் பொருட்கள் வாங்கப்பட்டன."),
            new LocalizationEntry("farm.supply.none",      "You already carry enough field supplies.", "உங்களிடம் போதுமான வயல் பொருட்கள் உள்ளன."),
            new LocalizationEntry("farm.plot.harvested_regrow", "Stored {0}x {1}. Plant will regrow.", "{0}x {1} சேமிக்கப்பட்டது. பயிர் மீண்டும் வளரும்."),
            new LocalizationEntry("farm.plot.protected_yes", "Protected (Mulch)", "பாதுகாக்கப்பட்டது (வைக்கோல்)"),
            new LocalizationEntry("farm.plot.protected_no",  "Exposed", "பாதுகாப்பில்லை"),
            new LocalizationEntry("farm.plot.weather_risk",  "Harsh Weather - Apply Mulch [F]!", "கடுமையான வானிலை - வைக்கோல் [F] இடு!"),
            new LocalizationEntry("farm.plot.water_low",     "Dry Soil (<30%) - Water Needed!", "வறண்ட மண் (<30%) - நீர் தேவை!"),
            new LocalizationEntry("farm.plot.care_hints",    "[Q] Seed: {0} | [F] Compost/Mulch", "[Q] விதை: {0} | [F] உரம்/வைக்கோல்"),
            new LocalizationEntry("farm.plot.no_care_needed","Soil fertility is high and crop is already protected.", "மண் வளம் அதிகம்; பயிர் பாதுகாக்கப்பட்டுள்ளது."),
            new LocalizationEntry("farm.plot.no_supplies_care","Need Field Compost or Straw Mulch for [F] care.", "[F] பராமரிப்புக்கு வயல் உரம் அல்லது வைக்கோல் தேவை."),
            new LocalizationEntry("farm.seed.cycled",        "Selected seed: {0} ({1} in bag)", "தேர்ந்தெடுத்த விதை: {0} (பையில் {1})"),
            new LocalizationEntry("farm.seed.none_owned",    "You carry no seeds yet. Visit Arumugam or the paddy bundle.", "உங்களிடம் விதைகள் இல்லை. அருமுகம் அல்லது நெற்கட்டை அணுகவும்."),
            new LocalizationEntry("farm.sluice.prompt",      "Open irrigation sluice for claimed plots", "உரிமையான வயல்களுக்கு வாய்க்கால் நீர் திற"),
            new LocalizationEntry("farm.sluice.watered",     "Canal irrigation hydrated {0} claimed plot(s).", "வாய்க்கால் நீர் {0} வயலுக்குப் பாய்ச்சப்பட்டது."),
            new LocalizationEntry("farm.sluice.no_plots",    "Claim a farmland plot first before opening the sluice.", "வாய்க்கால் திறக்கும் முன் ஒரு வயலை உரிமையாக்கவும்."),
            new LocalizationEntry("farm.house.afternoon",    "Rest until afternoon tending (14:00)", "மதியப் பராமரிப்பு (14:00) வரை ஓய்வெடு"),
            new LocalizationEntry("farm.house.evening",      "Rest until evening harvest (18:30)", "மாலை அறுவடை (18:30) வரை ஓய்வெடு"),
            new LocalizationEntry("farm.house.morning",      "Sleep until tomorrow morning (07:00)", "நாளை காலை (07:00) வரை உறங்கு"),
            new LocalizationEntry("farm.house.advanced",     "Advanced time to {0} (Day {1}).", "நேரம் {0}-க்கு முன்னேறியது (நாள் {1})."),
            new LocalizationEntry("farm.routine.morning",    "Morning: Inspect & Water Fields", "காலை: வயலைப் பார்த்து நீர் பாய்ச்சவும்"),
            new LocalizationEntry("farm.routine.afternoon",  "Afternoon: Tend Soil & Weather Shield", "மதியம்: உரம் மற்றும் வானிலை பாதுகாப்பு"),
            new LocalizationEntry("farm.routine.evening",    "Evening: Harvest & Sell Produce", "மாலை: அறுவடை செய்து விற்கவும்"),
            new LocalizationEntry("farm.routine.night",      "Night: Rest at Farmhouse for Dawn", "இரவு: பண்ணை வீட்டில் ஓய்வெடுக்கவும்"),
            new LocalizationEntry("farm.bundle.prompt",      "Select seed or buy supplies (Arumugam)", "விதை தேர்வு அல்லது பொருள் வாங்குதல் (அருமுகம்)"),

            // ---- Phase 1C Woodcutter Occupation -----------------------------
            new LocalizationEntry("talk.maruthan_forester", "Talk to Maruthan (Forester)", "மருதனுடன் (வனக்காவலர்) பேசுவதற்கு"),
            new LocalizationEntry("wood.starter.kit",       "Maruthan handed you a Forest Billhook, whetstones, and resin grip.", "மருதன் உங்களுக்கு காட்டு வெட்டுக்கத்தி, சாணைக்கல் மற்றும் பிசின் கொடுத்தார்."),
            new LocalizationEntry("wood.tree.prompt_chop",  "Chop {0} ({1}/{2} chops)", "{0} வெட்டு ({1}/{2} வெட்டுகள்)"),
            new LocalizationEntry("wood.tree.prompt_inspect","Inspect {0} ({1}, {2}%)", "{0} பார்வையிடு ({1}, {2}%)"),
            new LocalizationEntry("wood.tree.regrowing_status","{0} is regenerating ({1}, {2}% recovered). Rest or pass days to let it mature.", "{0} மீண்டும் வளர்கிறது ({1}, {2}% வளர்ச்சி). முழுமையாக வளர நாட்களைக் கடக்கவும்."),
            new LocalizationEntry("wood.tree.sap_tended",   "Cleared brush around {0} sapling to speed regrowth.", "{0} கன்றைச் சுற்றிய செடிகளை அகற்றி வளர்ச்சியைத் தூண்டினீர்கள்."),
            new LocalizationEntry("wood.stage.stump",       "Stump", "மரத்தண்டு"),
            new LocalizationEntry("wood.stage.sapling",     "Sapling", "இளங்கன்று"),
            new LocalizationEntry("wood.stage.young",       "Young Tree", "இளம் மரம்"),
            new LocalizationEntry("wood.stage.mature",      "Mature Timber", "முதிர்ந்த மரம்"),
            new LocalizationEntry("wood.axe.missing",       "You need a Forest Billhook or Iron Axe. Visit Maruthan's supply rack.", "காட்டு வெட்டுக்கத்தி அல்லது இரும்பு கோடரி தேவை. மருதனின் பொருள் அலமாரியை அணுகவும்."),
            new LocalizationEntry("wood.axe.equipped",      "Equipped {0} (Sharpness {1}%).", "{0} எடுக்கப்பட்டது (கூர்மை {1}%)."),
            new LocalizationEntry("wood.sharpen.stone",     "Honed the blade with a whetstone (100% sharpness).", "சாணைக்கல்லால் கூர்மைப்படுத்தப்பட்டது (100% கூர்மை)."),
            new LocalizationEntry("wood.sharpen.wheel",     "Sharpened axe on the camp whetstone wheel ({0}%).", "முகாம் சாணைச்சக்கரத்தில் கூர்மைப்படுத்தப்பட்டது ({0}%)."),
            new LocalizationEntry("wood.sharpen.field",     "Field-honed the blade ({0}%). Use a whetstone for full edge.", "களத்திலேயே சிறிது கூர்மையாக்கப்பட்டது ({0}%). முழு கூர்மைக்கு சாணைக்கல் பயன்படுத்தவும்."),
            new LocalizationEntry("wood.sharpen.already",   "Blade edge is already keen ({0}%).", "கத்தி ஏற்கனவே கூர்மையாக உள்ளது ({0}%)."),
            new LocalizationEntry("wood.sharpen.no_stone",  "Out of whetstones. Buy Silica Whetstones or use the camp stone.", "சாணைக்கல் இல்லை. மருதனிடம் சாணைக்கல் வாங்கவும் அல்லது முகாம் கல்லைப் பயன்படுத்தவும்."),
            new LocalizationEntry("wood.resin.applied",     "Applied pine resin grip — handle stays steady in rain and wind.", "பிசின் கைப்பிடியில் தடவப்பட்டது — மழையிலும் காற்றிலும் பிடி நழுவாது."),
            new LocalizationEntry("wood.resin.already",     "Pine resin grip is already sealed onto your handle.", "பிசின் கைப்பிடி ஏற்கனவே பூசப்பட்டுள்ளது."),
            new LocalizationEntry("wood.resin.missing",     "No Pine Resin Grip in bag. Buy resin from Maruthan.", "பையில் பிசின் இல்லை. மருதனிடம் வாங்கவும்."),
            new LocalizationEntry("wood.care.ready",        "Axe edge ({0}%) and grip are ready.", "கோடரி கூர்மை ({0}%) மற்றும் பிடி தயார் நிலையில் உள்ளன."),
            new LocalizationEntry("wood.chop.slipped",      "Rain-slick handle slipped! Apply Pine Resin Grip [F] or upgrade to an Iron Axe.", "மழை ஈரத்தில் பிடி நழுவியது! பிசின் [F] பூசவும் அல்லது இரும்பு கோடரி பயன்படுத்தவும்."),
            new LocalizationEntry("wood.chop.too_dull",     "Edge is too dull ({0}%) for {1}. Hone with a Whetstone [F]!", "{1} வெட்ட கூர்மை போதாது ({0}%). சாணைக்கல்லால் [F] தீட்டவும்!"),
            new LocalizationEntry("wood.chop.struck",       "Struck {0}: {1}/{2} chops remaining.", "{0} வெட்டப்பட்டது: இன்னும் {1}/{2} வெட்டுகள்."),
            new LocalizationEntry("wood.chop.struck_rain",  "Glancing wet strike on {0}: {1}/{2} chops left (Resin [F] helps).", "{0} ஈர வழுக்கல் வெட்டு: {1}/{2} மீதம் (பிசின் [F] உதவும்)."),
            new LocalizationEntry("wood.chop.felled",       "Felled {0}! Gathered {1}x {2}.", "{0} சாய்க்கப்பட்டது! {1}x {2} சேகரிக்கப்பட்டது."),
            new LocalizationEntry("wood.chop.inventory_full","Backpack full or overweight — process or sell logs first.", "பை நிரம்பியுள்ளது அல்லது எடை அதிகம் — முதலில் மரங்களைப் பதப்படுத்தவும் அல்லது விற்கவும்."),
            new LocalizationEntry("wood.station.prompt",    "Sawhorse: {0} ([Q] switch)", "மர அறுப்பு மேடை: {0} ([Q] மாற்று)"),
            new LocalizationEntry("wood.station.cycled",    "Sawhorse set to: {0}", "அறுப்பு மேடை தேர்வு: {0}"),
            new LocalizationEntry("wood.station.need_logs", "Need 2 matching raw logs to process at the sawhorse.", "அறுப்பு மேடையில் பதப்படுத்த 2 ஒத்த மரக்கட்டைகள் தேவை."),
            new LocalizationEntry("wood.station.crafted",   "Processed {0}x {1} at the sawhorse.", "அறுப்பு மேடையில் {0}x {1} பதப்படுத்தப்பட்டது."),
            new LocalizationEntry("wood.station.full",      "Not enough bag capacity for processed timber.", "பதப்படுத்திய மரத்தை வைக்கப் பையில் இடமில்லை."),
            new LocalizationEntry("wood.wheel.prompt",      "Sharpen axe at camp whetstone wheel", "முகாம் சாணைச்சக்கரத்தில் கோடரியைத் தீட்டு"),
            new LocalizationEntry("wood.camp.afternoon",    "Rest until afternoon sawmill shift (14:00)", "மதிய அறுப்பு வேலை (14:00) வரை ஓய்வெடு"),
            new LocalizationEntry("wood.camp.evening",      "Rest until evening depot trade (18:30)", "மாலை மரக்களஞ்சிய விற்பனை (18:30) வரை ஓய்வெடு"),
            new LocalizationEntry("wood.camp.morning",      "Sleep until next morning forest shift (07:00)", "நாளை காலை காட்டுப் பணி (07:00) வரை உறங்கு"),
            new LocalizationEntry("wood.camp.advanced",     "Forester camp advanced to {0} (Day {1}).", "வன முகாம் நேரம் {0}-க்கு முன்னேறியது (நாள் {1})."),
            new LocalizationEntry("wood.supply.buy",        "Buy forestry tools & supplies from Maruthan", "மருதனிடமிருந்து காட்டுக் கருவிகள் & பொருட்கள் வாங்கு"),
            new LocalizationEntry("wood.supply.bought",     "Bought forestry supplies from Maruthan.", "மருதனிடமிருந்து வனப் பொருட்கள் வாங்கப்பட்டன."),
            new LocalizationEntry("wood.supply.none",       "You already carry enough forestry supplies.", "உங்களிடம் போதுமான வனப் பொருட்கள் உள்ளன."),
            new LocalizationEntry("wood.sell.depot",        "Sell logs & timber at Maruthan's depot", "மருதனின் மரக்களஞ்சியத்தில் மரங்களை விறு"),
            new LocalizationEntry("wood.sell.result",       "Sold {0} timber units for {1} coins.", "{0} மர அலகுகள் {1} நாணயங்களுக்கு விற்கப்பட்டன."),
            new LocalizationEntry("wood.sell.none",         "You have no logs or timber to sell.", "விற்க மரக்கட்டைகளோ பலகைகளோ இல்லை."),
            new LocalizationEntry("wood.hud.resin_on",      "Resin Grip On", "பிசின் பிடி உள்ளது"),
            new LocalizationEntry("wood.hud.resin_off",     "No Resin", "பிசின் இல்லை"),
            new LocalizationEntry("wood.hud.hints",         "[E] Chop/Inspect | [Q] Switch Axe | [F] Hone/Resin/Tend", "[E] வெட்டு/பார் | [Q] கோடரி மாற்று | [F] தீட்டு/பிசின்/பராமரி"),
            new LocalizationEntry("wood.hud.dull_warn",     "Dull Edge - Use Whetstone [F]!", "மழுங்கிய கூர்மை - சாணைக்கல் [F] பயன்படுத்து!"),
            new LocalizationEntry("wood.hud.rain_warn",     "Rain Slip Risk - Apply Resin [F]!", "மழை வழுக்கல் - பிசின் [F] தடவு!"),
            new LocalizationEntry("wood.hud.sawhorse",      "Timber Sawhorse", "மர அறுப்பு மேடை"),
            new LocalizationEntry("wood.hud.station_hints", "[E] Process 2 Logs | [Q] Next Timber Recipe | [F] Hone/Resin", "[E] 2 மரங்கள் பதப்படுத்து | [Q] அடுத்த முறை | [F] தீட்டு/பிசின்"),
            new LocalizationEntry("wood.routine.morning",   "Morning: Inspect Timber & Felling Shift", "காலை: மரங்களைப் பார்வையிட்டு வெட்டவும்"),
            new LocalizationEntry("wood.routine.afternoon", "Afternoon: Sawmill & Blade Care", "மதியம்: மர அறுப்பு மற்றும் கத்தி பராமரிப்பு"),
            new LocalizationEntry("wood.routine.evening",   "Evening: Deliver Timber & Collect Coins", "மாலை: மரங்களை ஒப்படைத்து நாணயம் பெறவும்"),
            new LocalizationEntry("wood.routine.night",     "Night: Rest at Forester Camp for Dawn", "இரவு: வன முகாமில் ஓய்வெடுக்கவும்"),

            // ---- Phase 1D Fisherman Occupation -----------------------------
            new LocalizationEntry("talk.mani_fisher",       "Talk to Mani (Fisher)", "மணியுடன் (மீனவர்) பேசுவதற்கு"),
            new LocalizationEntry("fish.starter.kit",       "Mani handed you a Bamboo Creek Rod, earthworm bait, sea salt, and a mud-crab trap.", "மணி உங்களுக்கு மூங்கில் தூண்டில், மண்புழு இரை, கடல் உப்பு மற்றும் நண்டு கூடு கொடுத்தார்."),
            new LocalizationEntry("fish.tide.low",          "Low Tide", "வற்று ஓதம்"),
            new LocalizationEntry("fish.tide.flood",        "Flood Tide", "ஏற்ற ஓதம்"),
            new LocalizationEntry("fish.tide.high",         "High Tide", "உயர் ஓதம்"),
            new LocalizationEntry("fish.tide.ebb",          "Ebb Tide", "வடி ஓதம்"),
            new LocalizationEntry("fish.gear.missing",      "You need a Bamboo Rod or Cast Net. Visit Mani's dock rack.", "மூங்கில் தூண்டில் அல்லது வீசு வலை தேவை. மணியின் கப்பல் மேடை அலமாரியை அணுகவும்."),
            new LocalizationEntry("fish.gear.equipped",     "Equipped fishing gear: {0}.", "{0} எடுக்கப்பட்டது."),
            new LocalizationEntry("fish.gear.frayed",       "Line knots are too frayed ({0}%). Mend tackle with [F] or at the net bench.", "நூல் முடிச்சுகள் தேய்ந்துள்ளன ({0}%). [F] மூலம் அல்லது வலை மேடையில் சரிசெய்யவும்."),
            new LocalizationEntry("fish.repair.bench",      "Re-knotted lines and checked sinkers at the dock net bench (100%).", "துறைமுக வலை மேடையில் நூல் முடிச்சுகள் சரிசெய்யப்பட்டன (100%)."),
            new LocalizationEntry("fish.repair.field",      "Retied frayed line knots by hand (100% tackle condition).", "கையால் தேய்ந்த நூல் முடிச்சுகளைக் கட்டினீர்கள் (100% உறுதி)."),
            new LocalizationEntry("fish.repair.already",    "Your rod and net lines are already taut and well-knotted.", "தூண்டில் மற்றும் வலை நூல்கள் ஏற்கனவே உறுதியாக உள்ளன."),
            new LocalizationEntry("fish.bait.selected",     "Baited hook with {0} ({1} left).", "தூண்டிலில் {0} கோர்க்கப்பட்டது (மீதம் {1})."),
            new LocalizationEntry("fish.bait.none",         "No bait in pouch — you can still cast unbaited or buy bait from Mani.", "பையில் இரை இல்லை — இரையின்றியும் வீசலாம் அல்லது மணியிடம் வாங்கலாம்."),
            new LocalizationEntry("fish.spot.prompt_cast",  "Cast at {0} [E] | Gear [Q] | Bait/Care [F]", "{0} இல் தூண்டில் வீசு [E] | கருவி [Q] | இரை/பராமரிப்பு [F]"),
            new LocalizationEntry("fish.spot.prompt_waiting","{0} — Line in water... Wait for float dip", "{0} — தூண்டில் நீரில் உள்ளது... மிதவை அசையக் காத்திரு"),
            new LocalizationEntry("fish.spot.prompt_bite",  "{0} — BITE! Pull in catch [E]", "{0} — மீன் கவ்வுகிறது! பிடிக்க இழுக்கவும் [E]"),
            new LocalizationEntry("fish.spot.prompt_depleted","{0} — Waters Resting ({1}% restocked)", "{0} — நீர் ஓய்வில் ({1}% மீன் மீள்வு)"),
            new LocalizationEntry("fish.spot.depleted_msg", "{0} is fished out for now ({1}% recovered). Wait for the next tide.", "{0} இல் இப்போது மீன்கள் தீர்ந்துவிட்டன ({1}% மீள்வு). அடுத்த ஓதம் வரை காத்திருங்கள்."),
            new LocalizationEntry("fish.cast.started",      "Cast line into {0} ({1}). Wait for a nibble (~{2:F1}s).", "{0} ({1}) நீரில் தூண்டில் வீசப்பட்டது. கடி வரை காத்திருக்கவும் (~{2:F1}வி)."),
            new LocalizationEntry("fish.cast.baited",       "Cast baited line into {0} ({1}). Wait for a bite (~{2:F1}s).", "{0} ({1}) இல் இரையுடன் தூண்டில் வீசப்பட்டது. கடி வரை காத்திருக்கவும் (~{2:F1}வி)."),
            new LocalizationEntry("fish.cast.still_waiting","Float is still drifting ({0:F1}s)... Watch for ripples before hauling.", "மிதவை இன்னும் அலைகிறது ({0:F1}வி)... இழுக்கும் முன் அலைகளைக் கவனிக்கவும்."),
            new LocalizationEntry("fish.bite.slipped",      "The bite slipped free before the line was hauled.", "இழுக்கும் முன்பே மீன் தூண்டிலிலிருந்து நழுவிவிட்டது."),
            new LocalizationEntry("fish.channel.need_net",  "Currents at {0} are too strong for a light bamboo rod right now. Use a Weighted Cast Net [Q] or fish a sheltered creek.", "{0} நீரோட்டம் இப்போது மூங்கில் தூண்டிலுக்கு மிகவும் வேகமாக உள்ளது. வீசு வலை [Q] பயன்படுத்தவும் அல்லது அமைதியான கால்வாயில் பிடிக்கவும்."),
            new LocalizationEntry("fish.catch.landed",      "Reeled in {0}x {1}! ({2} left in spot)", "{0}x {1} பிடிக்கப்பட்டது! (நீரில் மீதம் {2})"),
            new LocalizationEntry("fish.catch.inventory_full","Carry weight full — cure or sell fish at Mani's basket first.", "பையின் எடை நிரம்பியது — முதலில் மணியின் கூடையில் விற்கவும் அல்லது கருவாடு ஆக்கவும்."),
            new LocalizationEntry("fish.trap.prompt_set",   "Bait & Set Crab Trap [E]", "இரை வைத்து நண்டு கூடு அமைக்கவும் [E]"),
            new LocalizationEntry("fish.trap.prompt_soaking","Crab Trap Soaking ({0}%) — Check after tide shifts", "நண்டு கூடு நீரில் ஊறுகிறது ({0}%) — ஓதம் மாறியபின் பார்க்கவும்"),
            new LocalizationEntry("fish.trap.prompt_haul",  "Haul Mangrove Crab Trap ({0} crabs) [E]", "சதுப்பு நண்டு கூட்டை இழுக்கவும் ({0} நண்டுகள்) [E]"),
            new LocalizationEntry("fish.trap.set",          "Baited and lowered the crab trap beside the mangrove roots.", "சதுப்பு வேர்களின் அருகே இரை வைத்து நண்டு கூடு இறக்கப்பட்டது."),
            new LocalizationEntry("fish.trap.still_soaking","Crab trap is still soaking in the roots ({0}%). Wait for the next tide.", "நண்டு கூடு இன்னும் வேர்களில் ஊறுகிறது ({0}%). அடுத்த ஓதம் வரை காத்திருங்கள்."),
            new LocalizationEntry("fish.trap.hauled",       "Hauled trap and collected {0}x {1}!", "கூட்டை இழுத்து {0}x {1} சேகரிக்கப்பட்டது!"),
            new LocalizationEntry("fish.trap.need_gear",    "Buy a Woven Crab Trap or Bait from Mani's dock rack before setting.", "அமைப்பதற்கு முன் மணியிடம் நண்டு கூடு அல்லது இரை வாங்கவும்."),
            new LocalizationEntry("fish.rack.prompt",       "Drying Rack: {0} ([Q] switch)", "கருவாடு உலர் மேடை: {0} ([Q] மாற்று)"),
            new LocalizationEntry("fish.rack.cycled",       "Drying rack set to: {0}", "உலர் மேடை தேர்வு: {0}"),
            new LocalizationEntry("fish.rack.need_materials","Need matching fresh fish and a Coastal Sea Salt Pack to cure on the rack.", "பதப்படுத்தப் பொருந்தும் பச்சை மீன் மற்றும் கடல் உப்பு பொட்டலம் தேவை."),
            new LocalizationEntry("fish.rack.crafted",      "Cured {0}x {1} on the dock drying rack.", "கப்பல் மேடை உலர் மேடையில் {0}x {1} கருவாடு பதப்படுத்தப்பட்டது."),
            new LocalizationEntry("fish.rack.full",         "Not enough bag capacity for cured seafood.", "பதப்படுத்திய மீனை வைக்கப் பையில் இடமில்லை."),
            new LocalizationEntry("fish.bench.prompt",      "Mend rods & cast net at the dock bench", "துறைமுக மேடையில் தூண்டில் மற்றும் வலையைச் சரிசெய்"),
            new LocalizationEntry("fish.shelter.afternoon", "Rest at tide bell until afternoon drying shift (14:00)", "மதிய உலர்த்தும் பணி (14:00) வரை ஓத மணியில் ஓய்வெடு"),
            new LocalizationEntry("fish.shelter.evening",   "Rest until evening harbor auction & trap haul (18:30)", "மாலை மீன் ஏலம் மற்றும் கூடு இழுப்பு (18:30) வரை ஓய்வெடு"),
            new LocalizationEntry("fish.shelter.morning",   "Sleep in boat shelter until dawn tide (06:00)", "விடியல் ஓதம் (06:00) வரை படகு கொட்டகையில் உறங்கு"),
            new LocalizationEntry("fish.shelter.advanced",  "Tide shifted to {0} — {1} (Day {2}).", "ஓதம் {0} ஆக மாறியது — {1} (நாள் {2})."),
            new LocalizationEntry("fish.supply.buy",        "Buy fishing gear, bait & sea salt from Mani", "மணியிடமிருந்து தூண்டில், வலை, இரை & கடல் உப்பு வாங்கு"),
            new LocalizationEntry("fish.supply.bought",     "Bought tackle, bait, and salt supplies from Mani.", "மணியிடமிருந்து மீன்பிடி பொருட்கள் வாங்கப்பட்டன."),
            new LocalizationEntry("fish.supply.none",       "Your tackle pouch already carries plenty of gear and bait.", "உங்களிடம் போதுமான மீன்பிடி கருவிகள் மற்றும் இரை உள்ளது."),
            new LocalizationEntry("fish.sell.basket",       "Sell fresh & dried fish at Mani's dock basket", "மணியின் கூடையில் பச்சை மீன் மற்றும் கருவாடு விறு"),
            new LocalizationEntry("fish.sell.result",       "Sold {0} seafood units for {1} coins.", "{0} கடல் உணவு அலகுகள் {1} நாணயங்களுக்கு விற்கப்பட்டன."),
            new LocalizationEntry("fish.sell.none",         "You have no fresh catch or karuvadu to sell.", "விற்க மீனோ கருவாடோ இல்லை."),
            new LocalizationEntry("fish.hud.no_bait",       "No Bait", "இரை இல்லை"),
            new LocalizationEntry("fish.hud.bite_ready",    "BITE ON LINE! Pull catch now [E]", "மீன் கவ்வுகிறது! இப்போது இழு [E]"),
            new LocalizationEntry("fish.hud.waiting",       "Float drifting... watching ripples", "மிதவை அலைகிறது... அலைகளைக் கவனி"),
            new LocalizationEntry("fish.hud.hints",         "[E] Cast/Reel | [Q] Switch Gear | [F] Bait/Mend", "[E] வீசு/இழு | [Q] கருவி மாற்று | [F] இரை/சரிசெய்"),
            new LocalizationEntry("fish.hud.frayed_warn",   "Frayed Tackle - Mend Line [F]!", "தேய்ந்த நூல் - சரிசெய் [F]!"),
            new LocalizationEntry("fish.hud.net_warn",      "Strong Current - Switch to Cast Net [Q]!", "வலுவான நீரோட்டம் - வீசு வலை [Q] பயன்படுத்து!"),
            new LocalizationEntry("fish.hud.crab_trap",     "Mangrove Mud Crab Trap", "சதுப்பு கழி நண்டு கூடு"),
            new LocalizationEntry("fish.hud.trap_ready",    "Crabs caught! Press [E] to haul basket.", "நண்டுகள் சிக்கின! கூட்டை இழுக்க [E] அழுத்து."),
            new LocalizationEntry("fish.hud.trap_unset",    "Press [E] to bait & set trap among mangrove roots.", "வேர்களில் இரை வைத்து கூடு அமைக்க [E] அழுத்து."),
            new LocalizationEntry("fish.hud.rack",          "Karuvadu Drying Rack", "கருவாடு உலர் மேடை"),
            new LocalizationEntry("fish.hud.rack_hints",    "[E] Cure with Sea Salt | [Q] Next Recipe | [F] Bait/Mend", "[E] கடல் உப்பால் பதப்படுத்து | [Q] அடுத்த முறை | [F] இரை/சரிசெய்"),
            new LocalizationEntry("fish.routine.morning",   "Morning: Dawn Flood Tide & Creek Cast", "காலை: விடியல் ஓதத்தில் தூண்டில் வீச்சு"),
            new LocalizationEntry("fish.routine.afternoon", "Afternoon: Karuvadu Sun-Drying & Net Care", "மதியம்: கருவாடு உலர்த்துதல் & வலை பராமரிப்பு"),
            new LocalizationEntry("fish.routine.evening",   "Evening: Trap Haul & Coastal Basket Trade", "மாலை: நண்டு கூடு இழுப்பு & மீன் விற்பனை"),
            new LocalizationEntry("fish.routine.night",     "Night: Rest at Boat Shelter for Dawn Tide", "இரவு: விடியல் ஓதத்திற்காகப் படகு கொட்டகையில் ஓய்வு"),

            // ---- Phase 1E Livestock & Dairy Occupation -----------------------
            new LocalizationEntry("talk.kalaiyarasi_herder","Talk to Kalaiyarasi (Dairy Keeper)", "கலையரசியுடன் (பால் பண்ணையாளர்) பேசுவதற்கு"),
            new LocalizationEntry("livestock.starter.kit",  "Kalaiyarasi handed you a Brass Milk Kudam, paddy straw fodder, poultry grain, and Siddha shed tonic.", "கலையரசி உங்களுக்குப் பித்தளைப் பால் குடம், வைக்கோல் தீவனம், குருணைத் தீவனம் மற்றும் மூலிகை மருந்து கொடுத்தார்."),
            new LocalizationEntry("livestock.pen.prompt_harvest", "{0} — Collect {1}x {2} [E] | Shelter [Q] | Tonic/Care [F]", "{0} — {1}x {2} சேகரி [E] | கொட்டகை [Q] | மருந்து/பராமரிப்பு [F]"),
            new LocalizationEntry("livestock.pen.prompt_feed",    "{0} — Feed {1} [E] | Shelter [Q] | Tonic/Care [F]", "{0} — {1} தீவனம் கொடு [E] | கொட்டகை [Q] | மருந்து/பராமரிப்பு [F]"),
            new LocalizationEntry("livestock.pen.prompt_tend",    "{0} ({1}%) — Tend [E] | Shelter [Q] | Tonic/Care [F]", "{0} ({1}%) — பராமரி [E] | கொட்டகை [Q] | மருந்து/பராமரிப்பு [F]"),
            new LocalizationEntry("livestock.harvest.not_ready",  "{0} has no milk or eggs ready yet ({1}%).", "{0} இடம் பால் அல்லது முட்டை இன்னும் தயாராகவில்லை ({1}%)."),
            new LocalizationEntry("livestock.harvest.ok",         "Collected {0}x {1} from {2}.", "{2}-இலிருந்து {0}x {1} சேகரிக்கப்பட்டது."),
            new LocalizationEntry("livestock.harvest.with_manure","Collected {0}x {1} and {2}x Dried Shed Manure from {3}.", "{3}-இலிருந்து {0}x {1} மற்றும் {2}x சாண உரம் சேகரிக்கப்பட்டது."),
            new LocalizationEntry("livestock.bag_full",           "Pack is full — store or sell goods on the bullock cart first.", "பை நிரம்பியுள்ளது — முதலில் வணிக வண்டியில் விற்கவும் அல்லது சேமிக்கவும்."),
            new LocalizationEntry("livestock.need_pail",          "Need a Brass Milk Kudam to milk {0}. Get one at Kalaiyarasi's fodder rack.", "{0} பால் கறக்க பித்தளைப் பால் குடம் தேவை. கலையரசியின் தீவன அலமாரியில் வாங்கவும்."),
            new LocalizationEntry("livestock.feed.full",          "{0} is already well fed.", "{0} ஏற்கனவே நன்கு உண்டுள்ளது."),
            new LocalizationEntry("livestock.feed.missing",       "Need {0} to feed {1}. Buy fodder at the cattle shed rack.", "{1}-க்குத் தீவனமிட {0} தேவை. மாட்டுத் தொழுவ அலமாரியில் வாங்கவும்."),
            new LocalizationEntry("livestock.feed.ok",            "Fed {0} to {1}.", "{1}-க்கு {0} கொடுக்கப்பட்டது."),
            new LocalizationEntry("livestock.water.full",         "{0} is already hydrated.", "{0} தாகம் தணிந்துள்ளது."),
            new LocalizationEntry("livestock.trough.empty",       "Cattle-shed water trough is dry! Refill it beside the shed.", "மாட்டுத் தொழுவத் தண்ணீர்த் தொட்டி வறண்டுள்ளது! தொழுவத்தின் அருகே நிரப்பவும்."),
            new LocalizationEntry("livestock.water.ok",           "Watered {0} from the cattle-shed stone trough.", "தொழுவக் கற்றொட்டியிலிருந்து {0}-க்குத் தண்ணீர் காட்டப்பட்டது."),
            new LocalizationEntry("livestock.groom.ok",           "Brushed and settled {0} cleanly.", "{0} சுத்தமாகத் துடைத்துப் பராமரிக்கப்பட்டது."),
            new LocalizationEntry("livestock.shelter.in",         "{0} brought inside the thatched cattle shed.", "{0} கூரை மாட்டுத் தொழுவத்திற்குள் கொண்டுவரப்பட்டது."),
            new LocalizationEntry("livestock.shelter.out",        "{0} let out into the open green pasture.", "{0} திறந்தவெளிப் பசும்புல் மேய்ச்சலுக்கு விடப்பட்டது."),
            new LocalizationEntry("livestock.tonic.ok",           "Gave Siddha Herbal Tonic to {0}. Health restored!", "{0}-க்குச் சித்த மூலிகை மருந்து கொடுக்கப்பட்டது. நலம் மீண்டது!"),
            new LocalizationEntry("livestock.churn.prompt",       "Dairy Churn: {0} ([Q] switch)", "தயிர்/நெய் கடைவான்: {0} ([Q] மாற்று)"),
            new LocalizationEntry("livestock.churn.cycled",       "Dairy vat set to: {0}", "பால் பாண்டம் தேர்வு: {0}"),
            new LocalizationEntry("livestock.churn.need_materials","Need matching fresh milk, churned butter, or shed manure + fodder to process here.", "பதப்படுத்தப் பொருத்தமான பசும்பால், வெண்ணெய் அல்லது சாண உரம் + வைக்கோல் தேவை."),
            new LocalizationEntry("livestock.churn.crafted",      "Prepared {0}x {1} at the dairy vat.", "பால் பாண்டத்தில் {0}x {1} தயாரிக்கப்பட்டது."),
            new LocalizationEntry("livestock.trough.prompt",      "Refill Stone Water Trough ({0}% full)", "கல் தண்ணீர்த் தொட்டியை நிரப்பு ({0}% நிரம்பல்)"),
            new LocalizationEntry("livestock.trough.refilled",    "Filled the stone cattle trough with cool water ({0} pens hydrated).", "குளிர்ந்த நீரால் கற்றொட்டி நிரப்பப்பட்டது ({0} கொட்டில்கள் நீர் அருந்தின)."),
            new LocalizationEntry("livestock.routine.morning",    "Complete morning milking & turnout — advance to Afternoon Shade", "காலை பால் கறவை & மேய்ச்சலை முடி — மதிய நிழல் நேரத்திற்குச் செல்"),
            new LocalizationEntry("livestock.routine.afternoon",  "Complete afternoon watering & churn — advance to Evening Milking", "மதியத் தண்ணீர் & தயிர் கடைதலை முடி — மாலை கறவைக்குச் செல்"),
            new LocalizationEntry("livestock.routine.evening",    "Lock poultry coop & shelter cattle for night — wake at Dawn Milking", "கோழிக்கூடு & மாட்டுத் தொழுவத்தைப் பூட்டு — விடியலில் எழுந்திரு"),
            new LocalizationEntry("livestock.shed.afternoon",     "Midday heat arrived — check shade and refill the stone water trough.", "மதிய வெயில் வந்தது — நிழல் கொட்டகையைப் பார்த்து நீர்த் தொட்டியை நிரப்புங்கள்."),
            new LocalizationEntry("livestock.shed.evening",       "Evening milking hour — gather warm milk, lock up hens, and churn butter or ghee.", "மாலைப் பால் கறக்கும் நேரம் — பால் கறந்து, கோழிகளை அடைத்து, வெண்ணெய் அல்லது நெய் கடைந்து எடுக்கவும்."),
            new LocalizationEntry("livestock.shed.morning",       "Dawn milking bell — feed the shed herd and gather fresh morning yield.", "விடியற்காலைப் பால் கறவை மணி — கால்நடைகளுக்குத் தீவனமிட்டுக் காலை விளைச்சலைச் சேகரியுங்கள்."),
            new LocalizationEntry("livestock.supply.buy",         "Buy fodder, grain, herbal tonic & milk kudam", "வைக்கோல், தீவனம், மூலிகை மருந்து & பால் குடம் வாங்கு"),
            new LocalizationEntry("livestock.supply.bought",      "Stocked up fodder, poultry grain, and Siddha shed tonic from Kalaiyarasi.", "கலையரசியிடமிருந்து தீவனம், குருணை மற்றும் சித்த மருந்து வாங்கப்பட்டது."),
            new LocalizationEntry("livestock.supply.none",        "Your shed feed loft already has plenty of fodder and grain.", "உங்கள் தொழுவத்தில் ஏற்கனவே போதுமான தீவனம் உள்ளது."),
            new LocalizationEntry("livestock.sell.cart",          "Sell milk, eggs, curd, butter & ghee on bullock cart", "மாட்டு வண்டியில் பால், முட்டை, தயிர், வெண்ணெய் & நெய் விறு"),
            new LocalizationEntry("livestock.sell.result",        "Loaded bullock cart: sold {0} dairy/farmyard items for {1} coins.", "மாட்டு வண்டியில் ஏற்றப்பட்டது: {0} பண்ணைப் பொருட்கள் {1} நாணயங்களுக்கு விற்கப்பட்டன."),
            new LocalizationEntry("livestock.sell.none",          "You have no milk, eggs, curd, butter, or ghee ready to sell.", "விற்கப் பால், முட்டை, தயிர், வெண்ணெய் அல்லது நெய் எதுவும் இல்லை."),
            new LocalizationEntry("livestock.hud.in_shed",        "In Shed", "தொழுவத்தில்"),
            new LocalizationEntry("livestock.hud.pasture",        "Open Pasture", "திறந்த மேய்ச்சல்"),
            new LocalizationEntry("livestock.hud.ready",          "Ready!", "தயார்!"),
            new LocalizationEntry("livestock.hud.harvest_hint",   "Yield ready! Press [E] to collect.", "பால்/முட்டை தயார்! சேகரிக்க [E] அழுத்தவும்."),
            new LocalizationEntry("livestock.hud.hints",          "[E] Milk/Feed/Care | [Q] Shed/Pasture | [F] Tonic/Water", "[E] கற/உணவிடு | [Q] தொழுவம்/மேய்ச்சல் | [F] மருந்து/நீர்"),
            new LocalizationEntry("livestock.hud.storm_warn",     "Harsh Weather - Shelter Herd in Shed [Q]!", "கடும் வானிலை - கால்நடைகளைத் தொழுவத்தில் [Q] அடைக்கவும்!"),
            new LocalizationEntry("livestock.hud.sick_warn",      "Low Animal Health - Apply Herbal Tonic [F]!", "நலம் குறைவு - மூலிகை மருந்து [F] கொடுங்கள்!"),
            new LocalizationEntry("livestock.hud.trough_warn",    "Stone Trough Dry - Refill Beside Shed!", "நீர்த் தொட்டி வறண்டது - தொழுவம் அருகே நிரப்புங்கள்!"),
            new LocalizationEntry("livestock.hud.churn",          "Dairy Churn & Compost Vat", "தயிர்/நெய் கடைவான் & உரத் தொட்டி"),
            new LocalizationEntry("livestock.hud.churn_hints",    "[E] Churn Dairy / Blend Compost | [Q] Switch Recipe", "[E] கடை/உரம் கல | [Q] செய்முறை மாற்று"),

            new LocalizationEntry("season.summer",           "Summer",            "கோடை காலம்"),
            new LocalizationEntry("season.sw_monsoon",       "SW Monsoon",        "தென்மேற்குப் பருவமழை"),
            new LocalizationEntry("season.ne_monsoon",       "NE Monsoon",        "வடகிழக்குப் பருவமழை"),
            new LocalizationEntry("season.winter",           "Winter",            "குளிர்காலம்"),
            new LocalizationEntry("weather.clear",           "Clear",             "தெளிவு"),
            new LocalizationEntry("weather.partly_cloudy",   "Partly Cloudy",     "பகுதி மேகம்"),
            new LocalizationEntry("weather.cloudy",          "Cloudy",            "மேகமூட்டம்"),
            new LocalizationEntry("weather.light_rain",      "Light Rain",        "லேசான மழை"),
            new LocalizationEntry("weather.heavy_rain",      "Heavy Rain",        "கனமழை"),
            new LocalizationEntry("weather.thunderstorm",    "Thunderstorm",      "இடிமின்னல் மழை"),
            new LocalizationEntry("weather.mist",            "Mist",              "பனிமூட்டம்"),
            new LocalizationEntry("weather.fog",             "Fog",               "அடர் பனி"),
            new LocalizationEntry("weather.windy",           "Windy",             "காற்று"),
            new LocalizationEntry("weather.hot_clear",       "Hot Sun",           "கடும் வெயில்"),
            new LocalizationEntry("weather.cool_clear",      "Cool Breeze",       "குளிர் தென்றல்"),

            // ---- Notifications / save-load -----------------------------------
            new LocalizationEntry("notify.game_saved",    "Game Saved",    "விளையாட்டு சேமிக்கப்பட்டது"),
            new LocalizationEntry("notify.game_loaded",   "Game Loaded",   "விளையாட்டு ஏற்றப்பட்டது"),
            new LocalizationEntry("notify.region_entered","Entered {0}",   "{0} பகுதியில் நுழைந்தீர்கள்"),
            new LocalizationEntry("notify.item_added",    "Acquired {0}",  "{0} பெறப்பட்டது"),
            new LocalizationEntry("notify.save_recovered_backup", "Save recovered from backup", "சேமிப்பு காப்புப் பிரதியிலிருந்து மீட்டெடுக்கப்பட்டது"),
            new LocalizationEntry("notify.save_corrupt",  "Save file is unreadable", "சேமிப்புக் கோப்பு வாசிக்க முடியவில்லை"),
            new LocalizationEntry("notify.save_none_continue", "No save to continue", "தொடர வேண்டிய சேமிப்பு இல்லை"),
            new LocalizationEntry("notify.save_none_to_load",   "No save to load",     "ஏற்ற விளையாட்டு இல்லை"),

            // ---- Gameplay ----------------------------------------------------
            new LocalizationEntry("dialogue.continue",    "Continue",      "தொடர"),
            new LocalizationEntry("dialogue.talk",        "Talk",          "பேசு"),
            new LocalizationEntry("vegetation.stage",     "{0} ({1})",     "{0} ({1})"),
            new LocalizationEntry("investigation.clue",   "Clue",          "குறிப்பு"),
            new LocalizationEntry("quest.title",          "Quest",         "நோக்கம்"),
            new LocalizationEntry("inventory.items",      "Items",         "பொருட்கள்"),
            new LocalizationEntry("interaction.examine",  "Examine",       "ஆராய்கு"),
            new LocalizationEntry("interaction.harvest",  "Harvest",       "அறுவடு"),
            new LocalizationEntry("interaction.pluck",     "Pluck",         "பறி"),
            new LocalizationEntry("veg.stage.seed",        "Seed",          "விதை"),
            new LocalizationEntry("veg.stage.sprout",      "Sprout",        "தளிர்"),
            new LocalizationEntry("veg.stage.growing",     "Growing",       "வளரும்"),
            new LocalizationEntry("veg.stage.young",       "Young",         "இளம் பயிர்"),
            new LocalizationEntry("veg.stage.mature",      "Mature",        "முதிர்ந்தது"),
            new LocalizationEntry("veg.stage.flowering",   "Flowering",     "பூக்கும்"),
            new LocalizationEntry("veg.stage.fruiting",    "Fruiting",      "காய்க்கும்"),
            new LocalizationEntry("veg.stage.harvestable", "Harvestable",   "அறுவடைக்குத் தயார்"),
            new LocalizationEntry("veg.stage.regrowing",   "Regrowing",     "மீண்டும் வளரும்"),
            new LocalizationEntry("veg.stage.dormant",     "Dormant",       "செயலற்றது"),
            new LocalizationEntry("veg.stage.developing_fruit", "Developing Fruit", "காய்கள் வளர்கின்றன"),
            new LocalizationEntry("veg.stage.ripe",        "Ripe",          "பழுத்தது"),
            new LocalizationEntry("veg.stage.harvested",   "Harvested",     "அறுவடை செய்யப்பட்டது"),
            new LocalizationEntry("interaction.water",    "Water",         "நீர்"),
            new LocalizationEntry("interaction.investigate","Investigate",   "ஆராய்கு"),
            new LocalizationEntry("interaction.collect",   "Collect",        "சேகரி"),
            new LocalizationEntry("interaction.read",      "Read",           "படி"),
            new LocalizationEntry("interaction.pickup",    "Pick up",        "எடு"),

            // ---- Field journal & crafting bench -------------------------------
            new LocalizationEntry("journal.title",       "Field Journal",    "களப்பேணி"),
            new LocalizationEntry("journal.quests",      "Quests",           "நோக்கங்கள்"),
            new LocalizationEntry("journal.clues",       "Recorded Clues",   "பதிவுசெய்த சான்றுகள்"),
            new LocalizationEntry("journal.deductions",  "Deductions",       "முடிவுகள்"),
            new LocalizationEntry("journal.contacts",    "People Met",       "சந்தித்தவர்கள்"),
            new LocalizationEntry("journal.no_quests",    "No active quests.",   "செயலூக்க நோக்கங்கள் இல்லை."),
            new LocalizationEntry("journal.no_clues",     "Nothing recorded yet.", "இன்னும் எதுவும் பதிவு செய்யப்படவில்லை."),
            new LocalizationEntry("journal.no_deductions","Link two records to form a deduction.", "முடிவை உருவாக்க இரு பதிவுகளை இணையுங்கள்."),
            new LocalizationEntry("journal.no_contacts",  "You have not spoken to anyone yet.", "நீங்கள் யாருடனும் பேசவில்லை."),
            new LocalizationEntry("crafting.title",       "Crafting",          "தயாரிப்பு"),
            new LocalizationEntry("crafting.craft",       "Craft",             "தயாரி"),
            new LocalizationEntry("crafting.no_recipes",  "No recipes known.",  "செய்முறைகள் தெரியவில்லை."),
            new LocalizationEntry("crafting.unavailable", "Crafting is unavailable in this region.", "இந்தப் பகுதியில் தயாரிப்பு இல்லை."),

            // ---- Region display names ----------------------------------------
            new LocalizationEntry("region.chennai",      "Chennai George Town",  "சென்னை ஜார்ஜ் டவுன்"),
            new LocalizationEntry("region.pichavaram",   "Pichavaram Wetlands", "பிச்சாவரம் ஈரநிலங்கள்"),
            new LocalizationEntry("region.thanjavur",    "Thanjavur Delta",      "தஞ்சாவூர் டெல்டா"),
            new LocalizationEntry("region.chettinad",    "Chettinad Mansion",    "செட்டிநாடு அரண்மனை"),
            new LocalizationEntry("region.mamallapuram", "Mamallapuram Shore",   "மாமல்லபுரம் கடற்கரை"),
            new LocalizationEntry("region.nilgiris",     "Nilgiris Sanctuary",   "நீலகிரி சரணக் காடு"),
        new LocalizationEntry("place.chennai",            "Chennai",            "சென்னை"),
            new LocalizationEntry("place.madurai",            "Madurai",            "மதுரை"),
            new LocalizationEntry("place.coimbatore",         "Coimbatore",         "கோயம்புத்தூர்"),
            new LocalizationEntry("place.thanjavur",          "Thanjavur",          "தஞ்சாவூர்"),
            new LocalizationEntry("place.mamallapuram",       "Mamallapuram",       "மாமல்லபுரம்"),
            new LocalizationEntry("place.mahabalipuram",      "Mahabalipuram",      "மகாபலிபுரம்"),
            new LocalizationEntry("place.pichavaram",         "Pichavaram",         "பிச்சாவரம்"),
            new LocalizationEntry("place.chettinad",          "Chettinad",          "செட்டிநாடு"),
            new LocalizationEntry("place.nilgiris",           "Nilgiris",           "நீலகிரி"),
            new LocalizationEntry("place.cuddalore",          "Cuddalore",          "கடலூர்"),
            new LocalizationEntry("place.kumbakonam",         "Kumbakonam",         "கும்பகோணம்"),
            new LocalizationEntry("place.karaikudi",          "Karaikudi",          "காரைக்குடி"),
            new LocalizationEntry("place.ooty",               "Ooty",               "ஊட்டி"),
            new LocalizationEntry("place.valparai",           "Valparai",           "வால்பரை"),
            new LocalizationEntry("place.tiruchirappalli",    "Tiruchirappalli",    "திருச்சிராப்பள்ளி"),
            new LocalizationEntry("place.salem",              "Salem",              "சேலம்"),
            new LocalizationEntry("place.tirunelveli",        "Tirunelveli",        "திருநெல்வேலி"),
            new LocalizationEntry("place.tiruppur",           "Tiruppur",           "திருப்பூர்"),
            new LocalizationEntry("place.dindigul",           "Dindigul",           "திண்டுக்கல்"),
            new LocalizationEntry("place.nagercoil",          "Nagercoil",          "நாகர்கோவில்"),
            new LocalizationEntry("place.thoothukudi",        "Thoothukudi",        "தூத்துக்குடி"),
            new LocalizationEntry("place.vellore",            "Vellore",            "வேலூர்"),
            new LocalizationEntry("place.rajapalayam",        "Rajapalayam",        "ராஜபாளையம்"),
            new LocalizationEntry("place.puducherry",         "Puducherry (Union Territory, not Tamil Nadu)", "புதுச்சேரி (ஒரே சுயாதீனப் பிரதேசம், தமிழ்நாடு அல்ல)"),

            // ---- Destination unlock gate -------------------------------------
            new LocalizationEntry("region.unlocked",         "{0} Unlocked",                   "{0} திறக்கப்பட்டது"),
            new LocalizationEntry("region.locked",           "{0} is not available yet",       "{0} இன்னும் கிடைக்கவில்லை"),
            new LocalizationEntry("region.locked_hint",      "Keep exploring to open new destinations.", "புதிய இடங்களைத் திறக்க ஆராய்வைத் தொடரவும்."),
            new LocalizationEntry("region.deferred",       "{0} is not part of this story yet.", "{0} இன்னும் இக்கதையின் பகுதியல்ல."),

            // ---- Investigation feedback --------------------------------------
            // The exact wording the Chettinad investigation brief requires. Keyed rather than
            // hardcoded so the toast follows the active language with no per-object duplication.
            new LocalizationEntry("investigate.important",   "Something about this seems important.",
                                                                          "இதில் ஏதோ முக்கியமான விஷயம் இருக்கிறது."),
            new LocalizationEntry("investigate.already_recorded", "Already recorded.",
                                                                          "ஏற்கனவே பதிவு செய்யப்பட்டுள்ளது."),
            new LocalizationEntry("investigate.clue_recorded",  "Recorded: {0}",
                                                                          "பதிவு செய்யப்பட்டது: {0}"),
            new LocalizationEntry("investigate.item_taken",     "Taken: {0}",
                                                                          "எடுத்துக்கொண்டது: {0}"),

            // ---- Chettinad mansion interactables ------------------------------
            new LocalizationEntry("chettinad.inspect.hall",      "Investigate the main hall",        "முதன்மை மண்டபத்தை ஆராய்க"),
            new LocalizationEntry("chettinad.inspect.shelf",     "Examine the hall shelf",          "மண்டப அலமரத்தைப் பார்க்க"),
            new LocalizationEntry("chettinad.inspect.side_room", "Search the side room",            "பக்க அறையைத் தேடுக"),
            new LocalizationEntry("chettinad.inspect.chest",     "Open the chest in the side room", "பக்க அறையிலுள்ள பெட்டியைத் திறக்க"),
            new LocalizationEntry("chettinad.inspect.mark_sun",     "Examine the medallion above the north colonnade", "வடக்கு மேடையின் மேலுள்ள மொடியைப் பார்க்க"),
            new LocalizationEntry("chettinad.inspect.mark_serpent", "Examine the carving on the east gutter",           "கிழக்கு வடிகாலின் வெட்டைப் பார்க்க"),
            new LocalizationEntry("chettinad.inspect.mark_wheel",   "Examine the carving over the dry well",            "வறண்ட கிணற்றின் மேலுள்ள வெட்டைப் பார்க்க"),
            new LocalizationEntry("chettinad.inspect.photo",     "Take down the framed photograph",  "சாட்டையிலுள்ள படத்தை எடுக்க"),
            new LocalizationEntry("chettinad.inspect.letter",    "Read the sealed letter",           "மூடிய கடிதத்தைப் படிக்க"),
            new LocalizationEntry("chettinad.inspect.desk",      "Record what you found",            "நீங்கள் கண்டதைப் பதிவு செய்க"),
            new LocalizationEntry("chettinad.door.family_room",  "Locked family room door",          "மூடப்பட்ட குடும்ப அறைக் கதவு"),

            // ---- Mamallapuram shore interactables -----------------------------
            // BuildMamallapuramShore writes these keys onto the five investigation
            // boxes. Without the entries ResolvePromptLabel would render the
            // "missing.<key>" placeholder in both languages, since Get() returns that
            // placeholder rather than an empty string.
            new LocalizationEntry("mamallapuram.inspect.fisher_lantern", "Take the fisher's lantern",        "மீனவரின் விளக்கை எடுங்கள்"),
            new LocalizationEntry("mamallapuram.inspect.tally_stone",    "Read the carved tally",            "வெட்டப்பட்ட எண்ணடைப் படியுங்கள்"),
            new LocalizationEntry("mamallapuram.inspect.stone_blocks",   "Examine the half-worked blocks",   "நிறைவில்லாத கட்டைகளை ஆராயுங்கள்"),
            new LocalizationEntry("mamallapuram.inspect.carving_yard",   "Examine the sheltered stone face", "பாதுகாப்பான கல் மேற்பரப்பை ஆராயுங்கள்"),
            new LocalizationEntry("mamallapuram.inspect.signal_post",    "Read the signal post",             "அச்சுக் கம்பத்தைப் படியுங்கள்"),

            // ---- Chettinad medallion lock -------------------------------------
            new LocalizationEntry("chettinad.puzzle.dial",             "Turn the dial ({0})",           "சக்கரத்தைச் சுழற்றுக ({0})"),
            // The combination readout replaces a submit button: three dials cannot each hold a
            // toast, and the player needs the whole reading to reason about the order.
            new LocalizationEntry("chettinad.puzzle.dials",            "Dials: {0} / {1} / {2}",       "சக்கரங்கள்: {0} / {1} / {2}"),
            new LocalizationEntry("chettinad.puzzle.needs_clues",
                "Three dials, and the lock does not move. It wants an order, and this courtyard holds it.",
                "மூன்று சக்கரங்கள், பூட்டு நகரவில்லை. ஒரு வரிசை வேண்டும், அது இந்த முற்றாவீட்டில் உள்ளது."),
            new LocalizationEntry("chettinad.puzzle.wrong",
                // The dials keep the values the player set: the lock judges and refuses, it does not
                // silently rewind them, so this text must not claim it does.
                "The lock does not move. Nothing opens.",
                "பூட்டு நகரவில்லை. எதுவும் திறக்கவில்லை."),
            new LocalizationEntry("chettinad.puzzle.hint_1",
                "Each number is somewhere in this courtyard. Count what the medallions show.",
                "ஒவ்வொரு எண்ணும் இந்த முற்றாவீட்டிலே உள்ளது. மொடிகள் என்ன காட்டுகின்றன என்பதை எண்ணுங்கள்."),
            new LocalizationEntry("chettinad.puzzle.hint_2",
                "The house was walked from the first light to the last. Smallest to largest.",
                "இந்த வீட்டை முதல் வெளிச்சத்திலிருந்து கடைசி வெளிச்சம் வரை நடந்தார்கள். சிறியதிலிருந்து பெரியது வரை."),
            new LocalizationEntry("chettinad.puzzle.solved",
                "The wall moves. There is a room behind it.",
                "சுவர் நகருகிறது. அதற்குப் பின்புறம் ஒரு அறை உள்ளது."),

            // ---- Chettinad locked door ---------------------------------------
            new LocalizationEntry("chettinad.door.needs_key",
                "Painted shut and wired. Something small must open it.",
                "சாமத்தால் அடைக்கப்பட்டு இலச்சிக்கப்பட்டுள்ளது. சிறிய ஒரு உருப்பு ஏதோ திறக்க வேண்டும்."),
            new LocalizationEntry("chettinad.door.unlocked_key",
                "The old key fits.",
                "பழைய சாவி பொருந்துகிறது."),
            new LocalizationEntry("chettinad.door.open",
                "The family room is open.",
                "குடும்ப அறை திறந்துவிட்டது."),

            // ---- Discovery log -------------------------------------------------
            new LocalizationEntry("journal.discoveries",     "Important Discoveries",   "முக்கியக் கண்டுபிடிப்புகள்"),
            new LocalizationEntry("journal.no_discoveries",  "Nothing resolved yet.",   "இன்னும் எதுவும் தீர்மானிக்கப்படவில்லை."),

            // ---- Login / Account Modal (PRO Experience) -----------------------
            new LocalizationEntry("login.title",            "EXPLORER AUTHENTICATION", "ஆய்வாளர் உள்நுழைவு"),
            new LocalizationEntry("login.subtitle",         "Sign in to your explorer profile to access your account and continue your journey across Tamil Nadu", "உங்கள் ஆய்வாளர் கணக்கை இணைத்து மேகக்கணி சேமிப்புகள், கலாச்சார கண்டுபிடிப்புகள் மற்றும் கூட்டு பயணங்களை ஒத்திசைக்கவும்"),
            new LocalizationEntry("login.sign_in",          "Sign In",              "உள்நுழைவு"),
            new LocalizationEntry("login.sign_out",         "Sign Out",             "வெளியேறு"),
            new LocalizationEntry("login.back",             "Back",                 "பின்செல்"),
            new LocalizationEntry("login.no_account",       "Don't have an account? Sign up", "கணக்கு இல்லையா? புதிய கணக்கு உருவாக்கு"),
            new LocalizationEntry("login.have_account",     "Already have an account? Sign in", "கணக்கு உள்ளதா? உள்நுழைவு"),
            new LocalizationEntry("login.create_account",   "Create Account",       "கணக்கு உருவாக்கு"),
            new LocalizationEntry("login.email_placeholder", "Email Address",        "மின்னஞ்சல் முகவரி"),
            new LocalizationEntry("login.password_placeholder", "Password",         "கடவுச்சொல்"),
            new LocalizationEntry("login.name_placeholder",  "Explorer Display Name", "ஆய்வாளர் பெயர்"),
            new LocalizationEntry("login.confirm_password_placeholder", "Confirm Password", "கடவுச்சொல் உறுதிப்படுத்து"),
            new LocalizationEntry("login.signed_in_as",     "Signed in as",         "உள்நுழைந்தவர்"),
            new LocalizationEntry("login.show_password",    "Show Password",        "கடவுச்சொல்லைக் காட்டு"),
            new LocalizationEntry("login.hide_password",    "Hide Password",        "கடவுச்சொல்லை மறை"),
            new LocalizationEntry("login.remember_email",   "Remember Email",       "மின்னஞ்சலை நினைவில் கொள்"),
            new LocalizationEntry("login.forgot_password",  "Forgot Password?",     "கடவுச்சொல்லை மறந்துவிட்டீர்களா?"),
            new LocalizationEntry("login.reset_password",   "Reset Password",       "கடவுச்சொல்லை மாற்று"),
            new LocalizationEntry("login.recovery_token",   "Recovery Token",       "மீட்புக் குறியீடு"),
            new LocalizationEntry("login.recovery_token_placeholder", "Paste recovery token", "மீட்புக் குறியீட்டை ஒட்டவும்"),
            new LocalizationEntry("login.send_recovery",    "Send Recovery Link",   "மீட்பு இணைப்பை அனுப்பு"),
            new LocalizationEntry("login.password_strength", "Password Strength",   "கடவுச்சொல் வலிமை"),
            new LocalizationEntry("login.password_strength_weak", "Weak (min 8 chars, mixed case & numbers)", "பலவீனமானது (8+ எழுத்துகள், எண்கள் தேவை)"),
            new LocalizationEntry("login.password_strength_medium", "Medium (good, add special char)", "நடுத்தரமானது (சிறப்பு எழுத்து சேர்க்கவும்)"),
            new LocalizationEntry("login.password_strength_strong", "Strong Password", "வலுவான கடவுச்சொல்"),
            new LocalizationEntry("login.password_requirements", "Password must have at least 8 characters, uppercase, lowercase, and numbers", "குறைந்தது 8 எழுத்துகள், பெரிய/சிறிய எழுத்து மற்றும் எண் தேவை"),
            new LocalizationEntry("login.guest_mode",       "Play Offline (Guest)", "இணையமில்லாப் பயணம் (விருந்தினர்)"),
            new LocalizationEntry("login.account_status",   "Explorer Status: Authenticated", "ஆய்வாளர் நிலை: அங்கீகரிக்கப்பட்டது"),
            new LocalizationEntry("login.cloud_sync_active", "Account connected", "மேகக்கணி சேமிப்பு ஒத்திசைவு செயலில் உள்ளது"),
            new LocalizationEntry("login.connecting",       "Connecting to server...", "இணைக்கிறது..."),
            new LocalizationEntry("login.forgot_desc",      "Enter your registered email to receive password reset instructions.", "கடவுச்சொல் மீட்டமைப்பு வழிமுறைகளைப் பெற பதிவுசெய்த மின்னஞ்சலை உள்ளிடவும்."),
            new LocalizationEntry("login.reset_desc",       "Enter the recovery token from your email and your new password.", "மின்னஞ்சலில் பெறப்பட்ட மீட்புக் குறியீடு மற்றும் புதிய கடவுச்சொல்லை உள்ளிடவும்."),
            new LocalizationEntry("login.reset_submit",     "Update Password",      "கடவுச்சொல்லைப் புதுப்பி"),
            new LocalizationEntry("login.back_to_sign_in",  "Back to Sign In",      "உள்நுழைவிற்குத் திரும்பு"),
            new LocalizationEntry("login.have_token",       "Have a recovery token? Reset Password", "மீட்புக் குறியீடு உள்ளதா? கடவுச்சொல்லை மாற்றவும்"),
            new LocalizationEntry("login.continue_to_game", "Continue to Game",     "விளையாட்டைத் தொடரவும்"),

            // ---- Vendor trade UI ---------------------------------------------
            new LocalizationEntry("vendor.sell_to_player",   "Buy from vendor",          "வணிகரிடமிருந்து வாங்கு"),
            new LocalizationEntry("vendor.buy_from_player",  "Sell to vendor",           "வணிகருக்கு விற்பனை"),
            new LocalizationEntry("vendor.coins",            "Vendor Coins",             "வணிகர் காசுகள்"),
            new LocalizationEntry("vendor.coins_value",      "Coins: {0}",               "காசுகள்: {0}"),
            new LocalizationEntry("vendor.buy_success",      "Bought {0}",               "{0} வாங்கப்பட்டது"),
            new LocalizationEntry("vendor.sell_success",     "Sold {0}",                 "{0} விற்பனை செய்யப்பட்டது"),
            new LocalizationEntry("vendor.invalid_quantity", "Invalid quantity",         "தவறான அளவு"),
            new LocalizationEntry("vendor.item_not_found",   "Item not available",       "பொருள் கிடைக்கவில்லை"),
            new LocalizationEntry("vendor.not_enough_coins", "Not enough coins",         "போதுமான காசுகள் இல்லை"),
            new LocalizationEntry("vendor.not_enough_stock", "Vendor out of stock",      "வணிகர் இருப்பு இல்லை"),
            new LocalizationEntry("vendor.inventory_full",   "Inventory full",           "பொருளடக்கம் நிரம்பியது"),
            new LocalizationEntry("vendor.item_not_bought",  "Vendor does not buy this", "வணிகர் இதை வாங்குவதில்லை"),
            new LocalizationEntry("vendor.insufficient_stock", "Not enough stock available", "போதுமான இருப்பு இல்லை"),
            new LocalizationEntry("vendor.insufficient_funds", "Not enough coins", "போதுமான காசுகள் இல்லை"),
            new LocalizationEntry("vendor.wont_buy_item",     "Vendor won't buy this item", "வணிகர் இந்தப் பொருளை வாங்கமாட்டார்"),
            new LocalizationEntry("vendor.inventory_unavailable", "Inventory unavailable", "பொருளடக்கம் கிடைக்கவில்லை"),
            new LocalizationEntry("vendor.insufficient_items", "You do not have enough items.", "உங்களிடம் போதுமான பொருட்கள் இல்லை."),
            new LocalizationEntry("vendor.insufficient_vendor_funds", "Vendor does not have enough coins.", "வணிகரிடம் போதுமான காசுகள் இல்லை."),
            new LocalizationEntry("vendor.purchase_ok",     "Purchase complete.",           "வாங்குதல் நிறைவடைந்தது."),
            new LocalizationEntry("vendor.sale_ok",         "Sale complete.",               "விற்பனை நிறைவடைந்தது."),
            new LocalizationEntry("30", "30", "30"),
            new LocalizationEntry("1366 x 768", "1366 x 768", "1366 x 768"),

            // ---- Phase 1F: Other Working Occupations (Stone Carver, Tile Artisan, Garland Weaver) ----
            new LocalizationEntry("talk.sundaram",               "Talk to Sundaram (Stone Carver)", "சுந்தரத்துடன் (கற்சிற்பி) பேசுவதற்கு"),
            new LocalizationEntry("talk.meenakshi_weaver",       "Talk to Meenakshi (Flower Weaver)", "மீனாட்சியுடன் (பூக்கட்டும் கலைஞர்) பேசுவதற்கு"),
            new LocalizationEntry("artisan.starter.carver",      "Sundaram gave you a Tempered Granite Chisel, whetstones, and gingelly seasoning oil.", "சுந்தரம் உங்களுக்குப் பதப்படுத்திய கல் உளி, சாணைக்கல் மற்றும் நல்லெண்ணெய் வழங்கினார்."),
            new LocalizationEntry("artisan.starter.tile",        "Velu gave you an Athangudi Brass Mould, mineral oxides, and linseed teak polish.", "வேலு உங்களுக்கு ஆத்தங்குடி பித்தளை அச்சு, வண்ணப்பொடி மற்றும் தேக்கு எண்ணெய் வழங்கினார்."),
            new LocalizationEntry("artisan.starter.weaver",      "Meenakshi gave you a Brass Paneer Atomizer and natural banana-fibre twine.", "மீனாட்சி உங்களுக்குப் பித்தளை பன்னீர் தெளிப்பான் மற்றும் வாழைநார் நூல் வழங்கினார்."),
            new LocalizationEntry("artisan.node.depleted",       "{0} (Restocking {1}%)", "{0} (மீள்நிரப்பல் {1}%)"),
            new LocalizationEntry("artisan.node.quarry",         "Quarry {0} ({1}/{2})", "{0} கல் பிள ({1}/{2})"),
            new LocalizationEntry("artisan.node.gather",         "Gather {0} ({1}/{2})", "{0} சேகரி ({1}/{2})"),
            new LocalizationEntry("artisan.node.empty_wait",     "{0} is temporarily depleted ({1}% replenished). Advance a shift or visit another vein.", "{0} தற்காலிகமாகத் தீர்ந்துவிட்டது ({1}% நிரம்பியது). அடுத்த வேலை நேரத்திற்குச் செல்லவும்."),
            new LocalizationEntry("artisan.node.need_tool",      "You need {0} to work {1}.", "{1} இடத்தில் பணியாற்ற {0} தேவை."),
            new LocalizationEntry("artisan.node.gathered",       "Collected {0} x{1} from {2}.", "{2}-இலிருந்து {0} x{1} சேகரிக்கப்பட்டது."),
            new LocalizationEntry("artisan.inventory_full",      "Your carry satchel is full. Store or sell crafted goods first.", "பொருளடக்கம் நிரம்பியுள்ளது. தயாரான பொருட்களை முதலில் விற்கவும்."),
            new LocalizationEntry("artisan.care.hint_hone",      "Hone chisel", "உளியைத் தீட்டு"),
            new LocalizationEntry("artisan.care.hint_rinse",     "Rinse mould", "அச்சைக் கழுவு"),
            new LocalizationEntry("artisan.care.hint_mist",      "Mist blooms", "பன்னீர் தெளி"),
            new LocalizationEntry("artisan.care.chisel_whetstone", "Honed your granite chisel on a fresh shore whetstone (100%).", "சாணைக்கல்லில் கல் உளியைக் கூர்மைப்படுத்தினீர்கள் (100%)."),
            new LocalizationEntry("artisan.care.chisel_dry",     "Dressed the chisel edge manually (55%). Buy a whetstone from Sundaram for full edge.", "உளியின் முனையைச் சரி செய்தீர்கள் (55%). முழுக் கூர்மைக்குச் சுந்தரத்திடம் சாணைக்கல் வாங்கவும்."),
            new LocalizationEntry("artisan.care.chisel_dull",    "Your chisel edge is dull ({0}%). Press [F] to hone on a whetstone first.", "உளியின் கூர்மை குறைந்துள்ளது ({0}%). முதலில் [F] அழுத்தித் தீட்டவும்."),
            new LocalizationEntry("artisan.care.mould_cleaned",  "Rinsed lime slurry off your Athangudi brass mould and wiped the frame clean (100%).", "ஆத்தங்குடி பித்தளை அச்சைச் சுத்தமாகக் கழுவித் துடைத்தீர்கள் (100%)."),
            new LocalizationEntry("artisan.care.flower_misted",  "Misted fresh malli and marigold buds with chilled paneer rosewater (100%).", "புதிய மல்லி மற்றும் செண்டுமல்லிப் பூக்களில் பன்னீர் தெளித்தீர்கள் (100%)."),
            new LocalizationEntry("artisan.bench.default",       "Craft Workpiece", "கைவினைப் பொருள் செய்"),
            new LocalizationEntry("artisan.bench.prompt",        "[E] {0} | [Q] Switch Pattern", "[E] {0} | [Q] வடிவம் மாற்று"),
            new LocalizationEntry("artisan.bench.switched",      "Selected craft pattern: {0}.", "தேர்ந்தெடுக்கப்பட்ட கைவினை: {0}."),
            new LocalizationEntry("artisan.bench.missing",       "Missing materials for {0}. Gather raw supplies or restock from the regional craftsperson.", "{0} செய்யப் பொருட்கள் போதவில்லை. மூலப்பொருள் சேகரிக்கவும் அல்லது வாங்கவும்."),
            new LocalizationEntry("artisan.bench.crafted",       "Crafted {0}!", "{0} வெற்றிகரமாகத் தயாரிக்கப்பட்டது!"),
            new LocalizationEntry("artisan.curing.covered",      "Tarp Closed", "தார்பாய் மூடப்பட்டது"),
            new LocalizationEntry("artisan.curing.open",         "Open Air", "திறந்த வெளி"),
            new LocalizationEntry("artisan.curing.ready_prompt", "[E] Collect {0} finished ({1}) | [Q] {2}", "[E] தயாரான {0} பொருட்களை எடு ({1}) | [Q] {2}"),
            new LocalizationEntry("artisan.curing.progress_prompt", "{0}: Curing x{1} ({2}%) | [Q] {3}", "{0}: பதப்படுத்துதல் x{1} ({2}%) | [Q] {3}"),
            new LocalizationEntry("artisan.curing.load_prompt",  "[E] Load batch into {0} | [Q] {1}", "[E] {0}-இல் பதப்படுத்த வை | [Q] {1}"),
            new LocalizationEntry("artisan.curing.tarp_on",      "Spread protective shade tarp over the curing station.", "பதன மேடையின் மீது மழை-வெயில் பாதுகாப்புத் தார்பாய் போடப்பட்டது."),
            new LocalizationEntry("artisan.curing.tarp_off",     "Rolled back protective tarp for open air flow.", "காற்றோட்டத்திற்காகத் தார்பாய் திறக்கப்பட்டது."),
            new LocalizationEntry("artisan.curing.collected",    "Collected {0} x{1} from {2}.", "{2}-இலிருந்து {0} x{1} எடுக்கப்பட்டது."),
            new LocalizationEntry("artisan.curing.still_curing", "{0}: batch x{1} is {2}% cured. Let game hours pass naturally.", "{0}: x{1} தொகுப்பு {2}% பதமாகியுள்ளது. சிறிது நேரம் காத்திருக்கவும்."),
            new LocalizationEntry("artisan.curing.need_input",   "Prepare {0} at the workbench first before curing.", "பதப்படுத்தும் முன் பணிமேசையில் {0} தயார் செய்யவும்."),
            new LocalizationEntry("artisan.curing.loaded",       "Placed {0} x{1} into {2} to cure over time.", "{2}-இல் பதப்படுத்த {0} x{1} வைக்கப்பட்டது."),
            new LocalizationEntry("artisan.depot.buy_carver",    "Buy chisels, whetstones & seasoning oil (Sundaram)", "உளி, சாணைக்கல், நல்லெண்ணெய் வாங்கு (சுந்தரம்)"),
            new LocalizationEntry("artisan.depot.sell_carver",   "Deliver granite lamps, mortars & Nandi reliefs (Sell)", "கருங்கல் விளக்கு, அம்மிக்கல், நந்தி சிற்பம் விற்றுவிடு"),
            new LocalizationEntry("artisan.depot.buy_tile",      "Buy brass moulds, mineral oxide & teak polish (Velu)", "பித்தளை அச்சு, தாதுப்பொடி, தேக்கு எண்ணெய் வாங்கு (வேலு)"),
            new LocalizationEntry("artisan.depot.sell_tile",     "Deliver cured Athangudi tiles & teak rosettes (Sell)", "பதப்படுத்திய ஆத்தங்குடி ஓடு, தேக்குப் பூ விற்றுவிடு"),
            new LocalizationEntry("artisan.depot.buy_garland",   "Buy paneer atomizer & banana-fibre twine (Meenakshi)", "பன்னீர் தெளிப்பான், வாழைநார் நூல் வாங்கு (மீனாட்சி)"),
            new LocalizationEntry("artisan.depot.sell_garland",  "Deliver woven malli, marigold & kadambam garlands (Sell)", "தொடுத்த மல்லி, செண்டுமல்லி, கதம்ப மாலை விற்றுவிடு"),
            new LocalizationEntry("artisan.supply.bought",       "Restocked regional craft supplies ({0} items).", "கைவினைப் பொருட்கள் ({0}) வாங்கப்பட்டன."),
            new LocalizationEntry("artisan.supply.full",         "You already carry plenty of craft tools and materials.", "உங்களிடம் தேவையான கருவிகள் ஏற்கனவே உள்ளன."),
            new LocalizationEntry("artisan.sell.result",         "Sold {0} handcrafted items for {1} coins.", "{0} கைவினைப் பொருட்கள் {1} காசுகளுக்கு விற்கப்பட்டன."),
            new LocalizationEntry("artisan.sell.none",           "You have no regional craft goods ready to deliver.", "விற்பனை செய்யத் தயாரான கைவினைப் பொருட்கள் இல்லை."),
            new LocalizationEntry("artisan.bell.morning",        "Ring Afternoon Shift Bell (advance to Afternoon craft & curing)", "பிற்பகல் வேலை மணி அடி (மதியப் பணிக்குச் செல்)"),
            new LocalizationEntry("artisan.bell.afternoon",      "Ring Evening Bazaar Bell (advance to Evening deliveries)", "மாலைச் சந்தை மணி அடி (மாலை விற்பனைக்குச் செல்)"),
            new LocalizationEntry("artisan.bell.evening",        "Close Workshop for Night (rest until crisp Dawn shift)", "இரவு பட்டறையை மூடு (அதிகாலை வரை ஓய்வெடு)"),
            new LocalizationEntry("artisan.shift.afternoon",     "Afternoon work bell — check curing racks and keep blades honed.", "பிற்பகல் மணி — பதனத் தட்டுகளைச் சரிபார்த்துக் கருவிகளைத் தீட்டவும்."),
            new LocalizationEntry("artisan.shift.evening",       "Evening delivery hour — collect finished work and trade at the depot.", "மாலை விற்பனை நேரம் — தயாரான பொருட்களைச் சந்தையில் விற்கவும்."),
            new LocalizationEntry("artisan.shift.dawn",          "Fresh dawn shift — veins restocked and morning jasmine blooms are crisp.", "அதிகாலை வேலை நேரம் — பாறைகளும் புதிய மல்லிப் பூக்களும் தயாராக உள்ளன."),
            new LocalizationEntry("artisan.hud.node_stats",      "Stock: {0}/{1} | Tool/Care: {2}%", "இருப்பு: {0}/{1} | கருவி நிலை: {2}%"),
            new LocalizationEntry("artisan.hud.node_actions",    "[E] Gather/Quarry | [F] Tool Care & Maintenance", "[E] சேகரி | [F] கருவி பராமரிப்பு"),
            new LocalizationEntry("artisan.hud.bench_stats",     "Workbench Pattern | Condition: {0}%", "பணிமேசை | கருவி நிலை: {0}%"),
            new LocalizationEntry("artisan.hud.bench_actions",   "[E] Craft | [Q] Switch Pattern | [F] Maintain Tool", "[E] செய் | [Q] வடிவம் மாற்று | [F] பராமரிப்பு"),
            new LocalizationEntry("artisan.hud.curing_stats",    "Curing: x{0} ({1}%) | Ready: x{2}", "பதனம்: x{0} ({1}%) | தயார்: x{2}"),
            new LocalizationEntry("artisan.hud.curing_actions",  "[E] Load/Collect | [Q] Shelter ({0})", "[E] வை/எடு | [Q] கூரை ({0})"),

            // ---- Phase 2: Cooking, Culinary Quality, Storage & Player Vitals ----
            new LocalizationEntry("cooking.quality.simple",      "Simple", "எளிய தரம்"),
            new LocalizationEntry("cooking.quality.home",        "Home-Style", "வீட்டுச் சுவை"),
            new LocalizationEntry("cooking.quality.masterwork",  "Masterwork", "சிறப்புத் தரம்"),
            new LocalizationEntry("cooking.starter.kit",         "Received kitchen provisions: black gram, toor dhal, tamarind, masala spices, clay-pot water, split firewood & hot idli sambar.", "சமையல் பொருட்கள் கிடைத்தன: உளுந்து, துவரம் பருப்பு, புளி, மசாலா, மண்பானை நீர், விறகு & இட்லி சாம்பார்."),
            new LocalizationEntry("cooking.inventory_full",      "Your satchel cannot hold any more weight or slots.", "உங்கள் பையில் இனி இடமில்லை."),
            new LocalizationEntry("cooking.prep.prompt_collect", "[E] Collect Prepared {0} (x{1}) | [Q] Switch Prep", "[E] தயாரான {0} எடு (x{1}) | [Q] வகை மாற்று"),
            new LocalizationEntry("cooking.prep.prompt_step2",   "[E] {0} | [F] Rinse Stone", "[E] {0} | [F] கல்லைக் கழுவு"),
            new LocalizationEntry("cooking.prep.prompt_step3",   "[E] {0} | [F] Rinse Stone", "[E] {0} | [F] கல்லைக் கழுவு"),
            new LocalizationEntry("cooking.prep.prompt_start",   "[E] Prep {0} (Wash & Soak) | [Q] Switch | [F] Wash Stone", "[E] {0} (கழுவி ஊறவை) | [Q] மாற்று | [F] கழுவு"),
            new LocalizationEntry("cooking.prep.finish_active_first", "Finish or collect the current preparation on the ammi-kallu first.", "அம்மிக்கல்லில் உள்ள தயாரிப்பை முதலில் முடிக்கவும்."),
            new LocalizationEntry("cooking.prep.switched",       "Selected kitchen prep: {0}.", "சமையல் தயாரிப்பு: {0}."),
            new LocalizationEntry("cooking.prep.rinsed_water",   "Washed the ammi-kallu and cutting plank sparkling clean with earthen-pot water (100%).", "மண்பானை நீரால் அம்மிக்கல்லைத் தூய்மையாகக் கழுவினீர்கள் (100%)."),
            new LocalizationEntry("cooking.prep.rinsed_scrub",   "Wiped the ammi-kallu clean ({0}%). Keep Clay-Pot Water for full sanitation.", "அம்மிக்கல்லைத் துடைத்தீர்கள் ({0}%). முழுத் தூய்மைக்குக் குடிநீர் தேவை."),
            new LocalizationEntry("cooking.prep.collected",      "Collected {0} x{1} ({2}).", "{0} x{1} ({2}) சேகரிக்கப்பட்டது."),
            new LocalizationEntry("cooking.prep.missing_ingredients", "Missing raw ingredients to prepare {0}. Harvest, fish, or buy dal & spices first.", "{0} தயாரிக்க மூலப்பொருட்கள் போதவில்லை."),
            new LocalizationEntry("cooking.prep.step1_done",     "{0} complete. Press [E] next to chop/grind.", "{0} முடிந்தது. அடுத்து வெட்ட/அரைக்க [E] அழுத்தவும்."),
            new LocalizationEntry("cooking.prep.step2_done",     "{0} complete. Press [E] to finish mixing.", "{0} முடிந்தது. கலக்க [E] அழுத்தவும்."),
            new LocalizationEntry("cooking.prep.finished",       "Prepared {0} x{1} ({2}) cleanly!", "{0} x{1} ({2}) சிறப்பாகத் தயாரிக்கப்பட்டது!"),
            new LocalizationEntry("cooking.prep.board_ready",    "Prepared {0} x{1} waiting on the board (satchel full).", "{0} x{1} பலகையில் தயாராக உள்ளது (பை நிரம்பியது)."),
            new LocalizationEntry("cooking.hearth.prompt_ready", "[E] Serve {0} ({1}) | [Q] Canopy", "[E] பரிமாறு {0} ({1}) | [Q] கூரை"),
            new LocalizationEntry("cooking.hearth.prompt_burned","[E] Scrape Burned Pot ({0}) | [F] Add Fuel", "[E] கருகிய பானையைச் சுரண்டு ({0}) | [F] விறகு வை"),
            new LocalizationEntry("cooking.hearth.prompt_cooking","[E] Stir & Tend ({0}: {1}%) | [Q] Canopy | [F] Stoke", "[E] கிளறி கவனி ({0}: {1}%) | [Q] கூரை | [F] விறகு"),
            new LocalizationEntry("cooking.hearth.prompt_idle",  "[E] Cook {0} (Fuel {1}%) | [Q] Next Dish | [F] Add Wood", "[E] சமை {0} (விறகு {1}%) | [Q] அடுத்த உணவு | [F] விறகு வை"),
            new LocalizationEntry("cooking.hearth.prompt_rain_idle", "[Q] Close Rain Hood to Cook {0} | [F] Add Wood", "[Q] மழைக் கூரை மூடி {0} சமை | [F] விறகு வை"),
            new LocalizationEntry("cooking.hearth.canopy_closed","Pulled the thatched rain hood over the clay hearth.", "விறகு அடுப்பின் மீது மழைக் கூரை மூடப்பட்டது."),
            new LocalizationEntry("cooking.hearth.canopy_open",  "Opened hearth vent hood for brisk smoke draft.", "புகை வெளியேற அடுப்புக் கூரை திறக்கப்பட்டது."),
            new LocalizationEntry("cooking.hearth.switched",     "Selected hearth dish: {0}.", "தேர்ந்தெடுத்த சமையல்: {0}."),
            new LocalizationEntry("cooking.hearth.fuel_full",    "The clay hearth is already stacked with glowing embers.", "விறகு அடுப்பில் ஏற்கனவே தணல் நிறைந்துள்ளது."),
            new LocalizationEntry("cooking.hearth.fueled_bundle","Fed a Split Firewood Bundle into the clay hearth (Fuel: {0}%).", "உடைத்த விறகு அடுப்பில் சேர்க்கப்பட்டது (எரிபொருள்: {0}%)."),
            new LocalizationEntry("cooking.hearth.fueled_log",   "Added Dry Scrub Fuelwood to the hearth embers (Fuel: {0}%).", "காய்ந்த சுள்ளி அடுப்பில் போடப்பட்டது (எரிபொருள்: {0}%)."),
            new LocalizationEntry("cooking.hearth.need_fuel",    "You need Split Firewood or Dry Fuelwood (press [F] after buying or chopping in Agasthyamalai).", "சமைக்க உடைத்த விறகு அல்லது சுள்ளி தேவை."),
            new LocalizationEntry("cooking.hearth.busy",         "A pot is already on the hearth fire.", "அடுப்பில் ஏற்கனவே மண்பானை உள்ளது."),
            new LocalizationEntry("cooking.hearth.low_fuel",     "The hearth fire is too low ({0}%). Press [F] to add firewood before cooking.", "அடுப்புத் தீ குறைவாக உள்ளது ({0}%). சமைக்கும் முன் [F] அழுத்தி விறகு சேர்க்கவும்."),
            new LocalizationEntry("cooking.hearth.rain_doused",  "Monsoon rain is dousing the open hearth! Press [Q] to pull the thatched rain hood closed.", "பருவமழை அடுப்பை அணைக்கிறது! [Q] அழுத்தி மழைக் கூரையை மூடவும்."),
            new LocalizationEntry("cooking.hearth.missing_ingredients", "Missing ingredients for {0}. Prepare bases or gather farm, dairy & fishery produce.", "{0} சமைக்கத் தேவையான பொருட்கள் போதவில்லை."),
            new LocalizationEntry("cooking.hearth.started",      "Lit the earthen pot for {0}. Simmering over wood embers—tend the pot cleanly!", "{0} சமைக்க மண்பானை அடுப்பில் ஏற்றப்பட்டது!"),
            new LocalizationEntry("cooking.hearth.tended_ready", "Aromatic steam rises—{0} ({1}) is ready to serve! Press [E] to collect.", "நறுமணம் வீசுகிறது — {0} ({1}) பரிமாறத் தயார்! [E] அழுத்தவும்."),
            new LocalizationEntry("cooking.hearth.tended",       "Stirred gently & fanned embers ({0}%, Quality: {1}).", "மெதுவாகக் கிளறி அடுப்பை ஊதினீர்கள் ({0}%, தரம்: {1})."),
            new LocalizationEntry("cooking.hearth.served",       "Served {0} x{1} ({2}) hot off the clay hearth!", "சூடான {0} x{1} ({2}) மண்பானையில் இருந்து எடுக்கப்பட்டது!"),
            new LocalizationEntry("cooking.hearth.cleared_burned","Scraped the scorched pot ash cleanly and salvaged +1 Field Compost.", "கருகிய பானையைக் கழுவி +1 இயற்கை உரம் சேகரிக்கப்பட்டது."),
            new LocalizationEntry("cooking.storage.prompt",      "[E] Store Dish ({0} cooled) | [Q] Withdraw | [F] Compost Spoiled", "[E] உணவை சேமி ({0} பானையில்) | [Q] எடு | [F] உரமாக்கு"),
            new LocalizationEntry("cooking.storage.empty",       "This earthen cool-pot safe has no stored food.", "இந்த மண்பானைச் சேமிப்பில் உணவு எதுவும் இல்லை."),
            new LocalizationEntry("cooking.storage.nothing_to_store", "Carry cooked dishes or dairy/seafood in your satchel to store in the cool-pot safe.", "சேமிக்கத் தயாரான உணவுகளைப் பையில் வைத்திருக்கவும்."),
            new LocalizationEntry("cooking.storage.missing_item","You do not have that dish to store.", "சேமிக்க அந்த உணவு உங்களிடம் இல்லை."),
            new LocalizationEntry("cooking.storage.full",        "The earthen cool-pot safe is full. Withdraw or sell stored food first.", "மண்பானைச் சேமிப்பு நிரம்பிவிட்டது."),
            new LocalizationEntry("cooking.storage.stored",      "Stored {0} ({1}, {2}% fresh) in cool clay-pot storage.", "{0} ({1}, {2}% புத்துணர்வு) குளிர் மண்பானையில் சேமிக்கப்பட்டது."),
            new LocalizationEntry("cooking.storage.spoiled_withdraw_hint", "{0} inside storage has spoiled. Press [F] to compost spoiled food into farm fertilizer.", "{0} கெட்டுவிட்டது. [F] அழுத்தி உரமாக்கவும்."),
            new LocalizationEntry("cooking.storage.withdrew",    "Took {0} ({1}, {2}% fresh) from cool-pot storage.", "மண்பானையில் இருந்து {0} ({1}, {2}% புத்துணர்வு) எடுக்கப்பட்டது."),
            new LocalizationEntry("cooking.storage.no_spoiled",  "No spoiled food needs composting right now.", "உரமாக்க வேண்டிய கெட்டுப்போன உணவு இல்லை."),
            new LocalizationEntry("cooking.storage.composted",   "Composted {0} spoiled portions into +{1} Field Compost for your crops.", "{0} கெட்டுப்போன உணவுகள் +{1} இயற்கை உரமாக மாற்றப்பட்டன."),
            new LocalizationEntry("cooking.vendor.buy_prompt",   "[E] Buy Dals, Tamarind & Masala Spices", "[E] பருப்பு, புளி & மசாலா பொருட்கள் வாங்கு"),
            new LocalizationEntry("cooking.vendor.sell_prompt",  "[E] Sell Cooked Meals & Drinks at Eatery Counter", "[E] சமைத்த உணவுகள் & தேநீரை உணவகத்தில் விற்கவும்"),
            new LocalizationEntry("cooking.vendor.bought",       "Restocked {0} pantry spices & dals for cooking.", "{0} சமையல் பருப்பு & மசாலாக்கள் வாங்கப்பட்டன."),
            new LocalizationEntry("cooking.vendor.already_stocked","Your pantry satchel already carries plenty of dals, tamarind, and spices (or coins/stock insufficient).", "உங்களிடம் ஏற்கனவே போதுமான பருப்பு மற்றும் மசாலா உள்ளது."),
            new LocalizationEntry("cooking.vendor.none_to_sell", "You have no fresh cooked meals to sell right now (vendors refuse spoiled food).", "விற்கத் தகுந்த புதிய சமைத்த உணவுகள் இல்லை."),
            new LocalizationEntry("cooking.vendor.sold",         "Sold {0} fresh Tamil Nadu dishes for {1} coins!", "{0} சுவையான உணவுகள் {1} காசுகளுக்கு விற்கப்பட்டன!"),
            new LocalizationEntry("cooking.consume.not_edible",  "This item cannot be eaten or drunk directly.", "இதை நேரடியாக உண்ண முடியாது."),
            new LocalizationEntry("cooking.consume.missing",     "You do not have any {0} left.", "உங்களிடம் {0} இல்லை."),
            new LocalizationEntry("cooking.consume.spoiled",     "{0} has spoiled! Compost spoiled food at the cool-pot storage instead of eating it.", "{0} கெட்டுவிட்டது! உண்ணாமல் உரமாக்கவும்."),
            new LocalizationEntry("cooking.consume.ate",         "Enjoyed {0} ({1}): +{2} Energy, +{3} Fullness, +{4} Hydration.", "{0} ({1}) உண்டீர்கள்: +{2} ஆற்றல், +{3} பசித்தணிவு, +{4} நீர்ச்சத்து."),
            new LocalizationEntry("cooking.consume.none_carried","You carry no fresh cooked meals or drinks. Prepare ingredients and cook at a clay hearth.", "உண்ணத் தகுந்த புதிய உணவு அல்லது பானம் இல்லை."),
            new LocalizationEntry("cooking.hud.prep_stats",      "Ammi-Kallu Step {0}/3 | Hygiene: {1}% | Ready: x{2}", "அம்மிக்கல் நிலை {0}/3 | தூய்மை: {1}% | தயார்: x{2}"),
            new LocalizationEntry("cooking.hud.prep_actions",    "[E] Prep Step | [Q] Switch Prep | [F] Wash Stone", "[E] செய் | [Q] வகை மாற்று | [F] கழுவு"),
            new LocalizationEntry("cooking.hud.hearth_stats",    "Stage: {0} ({1}%) | Wood Fuel: {2}% | Quality: {3}", "நிலை: {0} ({1}%) | விறகு: {2}% | தரம்: {3}"),
            new LocalizationEntry("cooking.hud.hearth_actions",  "[E] Cook/Tend/Serve | [Q] Recipe/Canopy | [F] Add Firewood", "[E] சமை/எடு | [Q] சமையல்/கூரை | [F] விறகு"),
            new LocalizationEntry("cooking.hud.storage_title",   "Earthen Cool-Pot Pantry", "குளிர் மண்பானைச் சேமிப்பு"),
            new LocalizationEntry("cooking.hud.storage_stats",   "Stored Portions: {0}/{1} (0.35x Slow Spoilage)", "சேமிப்பு: {0}/{1} (மெதுவான கெடுதல் 0.35x)"),
            new LocalizationEntry("cooking.hud.storage_actions", "[E] Store Dish | [Q] Withdraw | [F] Compost Spoiled", "[E] சேமி | [Q] எடு | [F] உரமாக்கு"),
            new LocalizationEntry("cooking.hud.vendor_buy_title","Pantry Spices & Dal Stall", "மசாலா & பருப்புக் கடை"),
            new LocalizationEntry("cooking.hud.vendor_sell_title","Regional Eatery Counter", "தமிழக உணவக விற்பனை"),
            new LocalizationEntry("cooking.hud.vendor_stats",    "Merchant Coins: {0} | Region: {1}", "வணிகர் காசுகள்: {0} | பகுதி: {1}"),
            new LocalizationEntry("cooking.hud.vendor_buy_hint", "[E] Restock Black Gram, Tamarind, Masala & Pot Water", "[E] உளுந்து, புளி, மசாலா & குடிநீர் வாங்கு"),
            new LocalizationEntry("cooking.hud.vendor_sell_hint","[E] Sell Fresh Dishes (Quality & Regional Bonus)", "[E] புதிய உணவுகளை விற்கவும்"),
            new LocalizationEntry("vitals.hud.summary",          "E:{0}  F:{1}  H:{2}{3}", "ஆ:{0}  ப:{1}  நீ:{2}{3}"),
            new LocalizationEntry("vitals.hud.warm",             "Warm {0}s", "வெப்பம் {0}வி"),
            new LocalizationEntry("vitals.hud.hint",             "[H] Eat/Drink  |  [I] Satchel", "[H] உண்/குடி  |  [I] கைப்பை"),
            new LocalizationEntry("satchel.title",               "Carry Satchel & Provisions", "கைப்பை & உணவுப் பொருட்கள்"),
            new LocalizationEntry("satchel.subtitle",            "[I] Close  |  [H] Quick Eat/Drink", "[I] மூடு  |  [H] உடனே உண்ண [H]"),
            new LocalizationEntry("satchel.vitals",              "Body & Endurance", "உடல் ஆற்றல் & நலம்"),
            new LocalizationEntry("satchel.vitals_line",         "Energy: {0}/100  |  Fullness: {1}/100  |  Hydration: {2}/100{3}", "ஆற்றல்: {0}/100  |  பசித்தணிவு: {1}/100  |  நீர்ச்சத்து: {2}/100{3}"),
            new LocalizationEntry("satchel.provisions",          "Provisions & Harvested Goods", "சமையல் & அறுவடைப் பொருட்கள்"),
            new LocalizationEntry("satchel.empty",               "Satchel is empty.", "கைப்பையில் எதுவும் இல்லை."),
            new LocalizationEntry("satchel.spoiled",             "Spoiled", "கெட்டுப்போனது"),
            new LocalizationEntry("satchel.eat_btn",             "Eat / Drink", "உண் / குடி"),

            // ---- Phase 3: Santhai Shops, Wholesale Contracts & Player Trading ----
            new LocalizationEntry("market.stall.prompt_claim",   "[E] Claim Your Santhai Market Stall", "[E] உங்கள் சந்தைக் கடையைப் பெறுங்கள்"),
            new LocalizationEntry("market.stall.prompt_cashbox", "[E] Open Shop & Trade | [Q] Adjust Price | [F] Collect {0}c", "[E] கடை & வணிகம் | [Q] விலை மாற்று | [F] {0} காசு எடு"),
            new LocalizationEntry("market.stall.prompt_open",    "[E] Manage Santhai Shop ({0}/{1}) | [Q] Price Tier | [F] Stock Best", "[E] சந்தைக் கடை ({0}/{1}) | [Q] விலை நிலை | [F] பொருள் வை"),
            new LocalizationEntry("market.board.prompt",         "[E] Fulfill {0} | [Q] Next Order | [F] Open Market Ledger", "[E] {0} நிறைவேற்று | [Q] அடுத்த ஒப்பந்தம் | [F] சந்தைப் பதிவேடு"),
            new LocalizationEntry("market.board.switched",       "Viewing Wholesale Contract: {0}.", "மொத்த விற்பனை ஒப்பந்தம்: {0}."),
            new LocalizationEntry("market.shop.already_owned",   "You already hold a Santhai Merchant License ({0}).", "நீங்கள் ஏற்கனவே சந்தை வணிகர் உரிமம் ({0}) வைத்துள்ளீர்கள்."),
            new LocalizationEntry("market.shop.claimed",         "Claimed your Santhai Street Basket! Stock regional goods with [E] or [F] to welcome town customers.", "சந்தைக் கூடைக் கடை பெறப்பட்டது! [E] அல்லது [F] மூலம் பொருட்களை விற்க வையுங்கள்."),
            new LocalizationEntry("market.shop.max_tier",        "Your Santhai shop is already a Grand Heritage Emporium (Max Lv.4).", "உங்கள் கடை ஏற்கனவே உச்சபட்ச பாரம்பரியப் பெருங்கடையாக உள்ளது (நிலை 4)."),
            new LocalizationEntry("market.shop.need_rep",        "Need {0} Santhai Reputation to unlock {1} (currently {2}). Sell fairly priced goods or fulfill guild contracts!", "{1} பெற {0} சந்தை புகழ் தேவை (தற்போது {2}). நியாய விலையில் விற்றுப் புகழ் பெறுங்கள்!"),
            new LocalizationEntry("market.shop.need_coins",      "Need {0} coins to upgrade your stall to {1}.", "{1} நிலைக்கு உயர்த்த {0} காசுகள் தேவை."),
            new LocalizationEntry("market.shop.upgraded",        "Upgraded shop to {0}! ({1} stall slots, {2}% market tax, higher NPC footfall)", "கடை {0} நிலைக்கு உயர்த்தப்பட்டது! ({1} இடங்கள், {2}% சந்தை வரி)"),
            new LocalizationEntry("market.stock.invalid",        "Select a valid item and quantity to stock.", "சரியான பொருள் மற்றும் அளவைத் தேர்ந்தெடுக்கவும்."),
            new LocalizationEntry("market.stock.unknown",        "Unknown merchandise '{0}'.", "அறியப்படாத பொருள் '{0}'."),
            new LocalizationEntry("market.stock.missing",        "You only carry {0} x{1} to stock.", "உங்களிடம் {0} x{1} மட்டுமே உள்ளது."),
            new LocalizationEntry("market.stock.spoiled",        "Cannot put spoiled {0} on a public Santhai stall!", "கெட்டுப்போன {0} உணவைச் சந்தைக் கடையில் வைக்க முடியாது!"),
            new LocalizationEntry("market.stock.unpriceable",    "This item has no market valuation right now.", "இப்பொருளுக்கு இப்போது சந்தை மதிப்பு இல்லை."),
            new LocalizationEntry("market.stock.full",           "All {0} stall display slots are full. Withdraw stock or upgrade your shop tier.", "கடையின் {0} இடங்களும் நிரம்பிவிட்டன. கடையை மேம்படுத்துங்கள்."),
            new LocalizationEntry("market.stock.listed",         "Stocked {0} x{1} at {2} coins each ({3}).", "{0} x{1} ஒன்றுக்கு {2} காசு வீதம் வைக்கப்பட்டது ({3})."),
            new LocalizationEntry("market.stock.nothing_tradable", "Carry produce, fish, dairy, timber, crafts, or fresh cooked food in your satchel first.", "விற்கக்கூடிய பயிர்கள், மீன், பால், மரம், கைவினை அல்லது உணவுகளைப் பையில் வைத்திருக்கவும்."),
            new LocalizationEntry("market.withdraw.empty",       "That stall slot is empty.", "அந்தக் கடை இடம் காலியாக உள்ளது."),
            new LocalizationEntry("market.withdraw.done",        "Withdrew {0} x{1} back into your satchel.", "{0} x{1} மீண்டும் கைப்பைக்கு எடுக்கப்பட்டது."),
            new LocalizationEntry("market.pricing.no_slot",      "Stock an item in your stall first before adjusting prices.", "விலையை மாற்ற முதலில் கடையில் ஒரு பொருளை வையுங்கள்."),
            new LocalizationEntry("market.pricing.updated",      "Set {0} pricing to {1} ({2} coins each).", "{0} விலை {1} ({2} காசு) என மாற்றப்பட்டது."),
            new LocalizationEntry("market.cashbox.empty",        "Your stall cashbox is empty. Stock goods and welcome NPC buyers!", "கடைப் பணப்பெட்டி காலியாக உள்ளது. பொருட்களை வைத்து வாடிக்கையாளர்களை ஈர்க்கவும்!"),
            new LocalizationEntry("market.cashbox.collected",    "Collected {0} coins from your Santhai stall cashbox!", "சந்தைக் கடைப் பணப்பெட்டியில் இருந்து {0} காசுகள் எடுக்கப்பட்டன!"),
            new LocalizationEntry("market.order.unknown",        "Wholesale order does not exist.", "மொத்த விற்பனை ஒப்பந்தம் இல்லை."),
            new LocalizationEntry("market.order.already_done",   "This regional guild order is already completed today.", "இந்த ஒப்பந்தம் இன்று ஏற்கனவே நிறைவேற்றப்பட்டுவிட்டது."),
            new LocalizationEntry("market.order.missing_item",   "Need {0} ({1}/{2}) for {3}.", "{3} ஒப்பந்தத்திற்கு {0} ({1}/{2}) தேவை."),
            new LocalizationEntry("market.order.spoiled",        "Guild inspectors refuse spoiled {0}. Cook a fresh batch!", "கெட்டுப்போன {0} உணவை வணிகச் சங்கம் ஏற்காது."),
            new LocalizationEntry("market.order.fulfilled",      "Fulfilled '{0}' wholesale contract for {1} coins & +{2} Santhai Reputation!", "'{0}' மொத்த ஒப்பந்தம் {1} காசுகள் & +{2} புகழுடன் நிறைவேறியது!"),
            new LocalizationEntry("market.trade.need_multiplayer", "Join or host a co-op room in the Multiplayer Lobby to trade with another player.", "மற்ற வீரர்களுடன் வணிகம் செய்ய இணைய அறையில் இணையவும்."),
            new LocalizationEntry("market.trade.proposed",       "Sent trade invitation.", "வணிக அழைப்பு அனுப்பப்பட்டது."),
            new LocalizationEntry("market.trade.none_active",    "No active player trade right now.", "தற்போது செயலில் உள்ள வீரர் வணிகம் எதுவுமில்லை."),
            new LocalizationEntry("market.trade.offer_updated",  "Updated your trade offer.", "உங்கள் வணிகச் சலுகை புதுப்பிக்கப்பட்டது."),
            new LocalizationEntry("market.trade.confirmed_wait", "Confirmed your side—waiting for partner confirmation.", "உங்கள் ஒப்புதல் பதிவானது—மற்ற வீரரின் ஒப்புதலுக்காகக் காத்திருக்கிறது."),
            new LocalizationEntry("market.trade.buying_remote",  "Submitting co-op stall purchase...", "கூட்டாளர் கடையில் வாங்கும் கோரிக்கை அனுப்பப்படுகிறது..."),
            new LocalizationEntry("market.trade.completed",      "Player trade completed!", "வீரர்களுக்கிடையேயான வணிகம் வெற்றிகரமாக முடிந்தது!"),
            new LocalizationEntry("market.hud.unclaimed_title",  "Santhai Market Stall", "தமிழ்நாடு சந்தைக் கடை"),
            new LocalizationEntry("market.hud.unclaimed_stats",  "Free Starter License | Earn Coins & Reputation", "இலவசத் தொடக்க உரிமம் | காசு & புகழ் ஈட்டுங்கள்"),
            new LocalizationEntry("market.hud.unclaimed_hint",   "[E] Claim Stall  |  [B] Open Santhai Ledger", "[E] கடையைப் பெறு  |  [B] சந்தைப் பதிவேடு"),
            new LocalizationEntry("market.hud.stall_stats",      "Slots: {0}/{1} | Cashbox: {2}c | Tax: {3}%", "இடங்கள்: {0}/{1} | பணப்பெட்டி: {2}க | வரி: {3}%"),
            new LocalizationEntry("market.hud.board_fulfilled",  "Delivered Today! Next cycle resets tomorrow.", "இன்று வழங்கப்பட்டது! நாளை புதிய ஒப்பந்தம் வரும்."),
            new LocalizationEntry("market.hud.board_stats",      "Items Ready: {0}/{1} | Bonus: {2:0.00}x (+{3} Rep)", "தயார் பொருட்கள்: {0}/{1} | போனஸ்: {2:0.00}x (+{3} புகழ்)"),
            new LocalizationEntry("market.hud.board_ready_hint", "[E] Deliver Now (+{0}c) | [Q] Next Contract | [F] Open Ledger", "[E] இப்போதே வழங்கு (+{0}க) | [Q] அடுத்தது | [F] பதிவேடு"),
            new LocalizationEntry("market.hud.board_hint",       "[Q] Next Contract | [F] View Details", "[Q] அடுத்த ஒப்பந்தம் | [F] விவரம் பார்"),
            new LocalizationEntry("market.ui.title",             "Tamil Nadu Santhai Bazaar & Trade Guild   •   {0} Coins   •   Region: {1}", "தமிழ்நாடு சந்தை & வணிகச் சங்கம்   •   {0} காசுகள்   •   பகுதி: {1}"),
            new LocalizationEntry("market.ui.controls_hint",     "[B] / [Esc] Close{0}", "[B] / [Esc] மூடு{0}"),
            new LocalizationEntry("market.tab.my_shop",          "1. My Santhai Stall", "1. எனது சந்தைக் கடை"),
            new LocalizationEntry("market.tab.wholesale",        "2. Wholesale Contracts", "2. மொத்த ஒப்பந்தங்கள்"),
            new LocalizationEntry("market.tab.player_trade",     "3. Co-op & Player Trade", "3. நேரடி வீரர் வணிகம்"),
            new LocalizationEntry("market.ui.unclaimed",         "Claim your free Santhai Street Basket to display goods for town NPCs & co-op visitors.", "ஊர் மக்களுக்கும் நண்பர்களுக்கும் விற்க உங்கள் இலவசச் சந்தைக் கடையைப் பெறுங்கள்."),
            new LocalizationEntry("market.ui.claim_btn",         "Claim Free Stall", "இலவசக் கடை பெறு"),
            new LocalizationEntry("market.ui.collect_btn",       "Collect {0}c", "எடு {0}க"),
            new LocalizationEntry("market.ui.upgrade_btn",       "Upgrade ({0}c / {1}r)", "மேம்படுத்து ({0}க / {1}பு)"),
            new LocalizationEntry("market.ui.peak_prefix",       "Today's Peak Regional Demand: ", "இன்றைய அதிக தேவைப் பொருட்கள்: "),
            new LocalizationEntry("market.ui.stall_slots_heading", "YOUR DISPLAY SLOTS ({0}/{1})", "உங்கள் கடை இடங்கள் ({0}/{1})"),
            new LocalizationEntry("market.ui.no_slots",          "Your stall table is empty. Stock produce, fish, dairy, timber, crafts or cooked meals below!", "கடை மேசை காலியாக உள்ளது. கீழே உள்ள பொருட்களை விற்பனைக்கு வையுங்கள்!"),
            new LocalizationEntry("market.ui.cycle_price_btn",   "Cycle Price", "விலை மாற்று"),
            new LocalizationEntry("market.ui.withdraw_btn",      "Withdraw", "திரும்ப எடு"),
            new LocalizationEntry("market.ui.satchel_goods_heading", "STOCK FROM YOUR SATCHEL (ALL OCCUPATIONS)", "பையில் உள்ள அனைத்துத் தொழில் பொருட்களும்"),
            new LocalizationEntry("market.ui.list_1",            "List x1", "வை x1"),
            new LocalizationEntry("market.ui.list_5",            "List x5", "வை x5"),
            new LocalizationEntry("market.ui.no_tradables",      "Carry farm crops, timber, fish, dairy, artisan crafts or fresh meals to stock your stall.", "விற்க பயிர்கள், மரம், மீன், பால், கைவினை அல்லது உணவுகளை எடுத்து வாருங்கள்."),
            new LocalizationEntry("market.ui.recent_buyers_heading", "RECENT SANTHAI BUYERS & GUILD LOG", "சமீபத்திய வாடிக்கையாளர் & வணிகப் பதிவு"),
            new LocalizationEntry("market.ui.wholesale_heading", "TAMIL NADU REGIONAL WHOLESALE GUILD CONTRACTS", "தமிழ்நாடு பிராந்திய மொத்த விற்பனை ஒப்பந்தங்கள்"),
            new LocalizationEntry("market.ui.delivered_tag",     "Delivered Today", "இன்று வழங்கப்பட்டது"),
            new LocalizationEntry("market.ui.fulfill_btn",       "Deliver (+{0}c)", "வழங்கு (+{0}க)"),
            new LocalizationEntry("market.ui.need_items_btn",    "Missing Goods", "பொருட்கள் தேவை"),
            new LocalizationEntry("market.ui.coop_peers_heading", "CO-OP EXPLORERS IN ROOM", "அறையில் உள்ள கூட்டாளர்கள்"),
            new LocalizationEntry("market.ui.no_peers",          "No other players in room {0} yet. Share the invite code to trade!", "{0} அறையில் இன்னும் பிற வீரர்கள் இல்லை."),
            new LocalizationEntry("market.ui.invite_trade_btn",  "Propose Trade", "வணிக அழைப்பு"),
            new LocalizationEntry("market.ui.active_trade_heading", "PLAYER-TO-PLAYER TRADE SESSION", "வீரர்-வீரர் நேரடி வணிகம்"),
            new LocalizationEntry("market.ui.no_active_trade",   "No active trade session.", "செயலில் உள்ள வணிகம் இல்லை."),
            new LocalizationEntry("market.ui.accept_btn",        "Accept Invite", "ஏற்றுக்கொள்"),
            new LocalizationEntry("market.ui.decline_btn",       "Decline", "நிராகரி"),
            new LocalizationEntry("market.ui.confirm_trade_btn", "Confirm Trade", "உறுதிப்படுத்து"),
            new LocalizationEntry("market.ui.cancel_trade_btn",  "Cancel", "ரத்து செய்"),
            new LocalizationEntry("market.ui.remote_stalls_heading", "CO-OP PLAYER SANTHAI STALLS IN THIS ROOM", "அறையில் உள்ள நண்பர்களின் சந்தைக் கடைகள்"),
            new LocalizationEntry("market.ui.no_remote_stalls",  "No remote player stalls published in this room yet.", "பிற வீரர்களின் கடைகள் இன்னும் திறக்கப்படவில்லை."),
            new LocalizationEntry("market.ui.buy_1_btn",         "Buy x1 ({0}c)", "வாங்கு x1 ({0}க)"),

            // ---- Phase 4: NPC Daily Routines & Living Community --------------
            new LocalizationEntry("social.no_npc_nearby",        "No villager nearby to greet.", "அருகில் வரவேற்க யாரும் இல்லை."),
            new LocalizationEntry("social.npc_sleeping",         "{0} is resting for the night.", "{0} இரவு ஓய்வில் உள்ளார்."),
            new LocalizationEntry("social.greet_success",        "{0} (+{1} Trust • {2} {3}/100)", "{0} (+{1} நம்பிக்கை • {2} {3}/100)"),
            new LocalizationEntry("social.greet_repeat",         "{0} ({1} {2}/100)", "{0} ({1} {2}/100)"),
            new LocalizationEntry("social.feed_greeted",         "Exchanged daily greetings with {0} ({1}).", "{0} ({1}) உடன் நலம் விசாரித்தீர்கள்."),
            new LocalizationEntry("social.inventory_unavailable","Inventory not ready for gifting.", "அன்பளிப்பு வழங்கப் பை தயாராக இல்லை."),
            new LocalizationEntry("social.no_gift_items",        "No giftable produce, food, or craft carried. ({0} loves {1}!)", "பரிசுப் பொருள் எதுவும் இல்லை. ({0} விரும்புவது: {1}!)"),
            new LocalizationEntry("social.not_giftable",         "That item isn't suited as a neighborly gift.", "இந்தப் பொருள் அன்பளிப்பிற்கு ஏற்றதல்ல."),
            new LocalizationEntry("social.missing_gift_item",    "You don't have {0} in your bag.", "உங்கள் பையில் {0} இல்லை."),
            new LocalizationEntry("social.gift_daily_cap",       "{0} already received your kind gift today.", "{0} இன்று ஏற்கனவே உங்கள் அன்பளிப்பைப் பெற்றுவிட்டார்."),
            new LocalizationEntry("social.gift_favorite",        "{0} beams warmly at your {1}! \"Just what I hoped for!\" (+{2} Trust • {3} {4}/100)", "{0} உங்கள் {1}-ஐ மகிழ்ச்சியுடன் ஏற்கிறார்! (+{2} நம்பிக்கை • {3} {4}/100)"),
            new LocalizationEntry("social.gift_liked",           "{0} smiles receiving {1}. \"Romba nandri!\" (+{2} Trust • {3} {4}/100)", "{0} {1}-ஐப் புன்னகையுடன் ஏற்கிறார். \"ரொம்ப நன்றி!\" (+{2} நம்பிக்கை • {3} {4}/100)"),
            new LocalizationEntry("social.gift_neutral",         "{0} thanks you politely for {1}. (+{2} Trust • {3} {4}/100)", "{0} {1}-க்கு நன்றி கூறுகிறார். (+{2} நம்பிக்கை • {3} {4}/100)"),
            new LocalizationEntry("social.feed_gifted",          "Gifted {0} to {1} (+{2} Trust).", "{1}-க்கு {0} அன்பளிப்பு வழங்கப்பட்டது (+{2} நம்பிக்கை)."),
            new LocalizationEntry("social.hud.routine",          "Routine: {0}", "வழக்கம்: {0}"),
            new LocalizationEntry("social.hud.trust",            "{0} ({1}/100) • Loves: {2}", "{0} ({1}/100) • விருப்பம்: {2}"),
            new LocalizationEntry("social.hud.greeted_today",    "[E] Talk • [Q] Chat • [F] Gift • [N] Community", "[E] பேசு • [Q] உரையாடு • [F] அன்பளிப்பு • [N] ஊர் மக்கள்"),
            new LocalizationEntry("social.hud.greet_ready",      "[E] Talk • [Q] Greet (+3) • [F] Gift Best • [N] Community", "[E] பேசு • [Q] வணக்கம் (+3) • [F] பரிசு • [N] ஊர் மக்கள்"),
            new LocalizationEntry("social.ui.title",             "Tamil Nadu Community & Neighbors [N]", "தமிழ்நாடு ஊர் மக்களும் அயலாரும் [N]"),
            new LocalizationEntry("social.ui.tab_neighbors",     "Neighbors & Routines", "அயலார் & அன்றாட வழக்கம்"),
            new LocalizationEntry("social.ui.tab_chatter",       "Village Chatter Feed", "ஊர் உரையாடல் பதிவு"),
            new LocalizationEntry("social.ui.header_stats",      "Region: {0}  •  Avg Trust: {1:F0}/100  •  Santhai Demand Bonus: +{2}%  •  {3:00}:00 ({4})", "பகுதி: {0}  •  சராசரி நம்பிக்கை: {1:F0}/100  •  சந்தை தேவை போனஸ்: +{2}%  •  {3:00}:00 ({4})"),
            new LocalizationEntry("social.ui.no_residents",      "No neighbors found in this district yet.", "இந்தப் பகுதியில் அயலார் இன்னும் இல்லை."),
            new LocalizationEntry("social.ui.out_district",      "Elsewhere in Tamil Nadu", "தமிழ்நாட்டின் பிற பகுதியில்"),
            new LocalizationEntry("social.ui.empty_feed",        "No village chatter yet. Walk near neighbors or greet villagers with [Q]!", "இன்னும் ஊர் உரையாடல் இல்லை. அயலாரை [Q] மூலம் வரவேற்கவும்!"),

            // ---- Phase 5: Multiplayer Nearby Chat, Friends & Expedition Groups ----
            new LocalizationEntry("chat.title",                  "Co-op Explorer Chat [T]", "கூட்டுப் பயண உரையாடல் [T]"),
            new LocalizationEntry("chat.nearby",                 "Nearby (25m)", "அருகில் (25மீ)"),
            new LocalizationEntry("chat.group",                  "Group", "குழு"),
            new LocalizationEntry("chat.room",                   "Room", "அறை"),
            new LocalizationEntry("chat.whisper",                "Whisper", "தனிப்பேச்சு"),
            new LocalizationEntry("chat.send",                   "Send", "அனுப்பு"),
            new LocalizationEntry("chat.need_group",             "Join or create an expedition group before using Group chat.", "குழு உரையாடலைப் பயன்படுத்த முதலில் ஒரு குழுவில் இணையவும்."),
            new LocalizationEntry("chat.need_whisper_target",    "Select a nearby or room explorer to whisper.", "தனிப்பேச்சுக்கு அருகிலுள்ள ஒரு வீரரைத் தேர்ந்தெடுக்கவும்."),
            new LocalizationEntry("chat.placeholder",            "Type message to explorers...", "வீரர்களுக்குச் செய்தி தட்டச்சு செய்க..."),
            new LocalizationEntry("chat.callout_vanakkam",       "Vanakkam!", "வணக்கம்!"),
            new LocalizationEntry("chat.callout_trade",          "Let's trade!", "வணிகம் செய்வோமா?"),
            new LocalizationEntry("chat.callout_help",           "Over here!", "இங்கே வாருங்கள்!"),
            new LocalizationEntry("friends.title",               "Explorer Friends Roster", "நண்பர்கள் பட்டியல்"),
            new LocalizationEntry("friends.add",                 "Add Explorer", "நண்பர் சேர்"),
            new LocalizationEntry("friends.invalid_name",        "Enter at least 2 characters for an explorer name.", "நண்பர் பெயருக்கு குறைந்தது 2 எழுத்துகளை உள்ளிடவும்."),
            new LocalizationEntry("friends.request_sent",        "Friend request sent to {0}.", "{0} என்பவருக்கு நண்பர் கோரிக்கை அனுப்பப்பட்டது."),
            new LocalizationEntry("friends.already_added",       "{0} is already on your friends list.", "{0} ஏற்கனவே உங்கள் நண்பர்கள் பட்டியலில் உள்ளார்."),
            new LocalizationEntry("friends.added_offline",       "Saved {0} to your explorer friends roster.", "{0} உங்கள் நண்பர்கள் பட்டியலில் சேர்க்கப்பட்டார்."),
            new LocalizationEntry("friends.accepted",            "Accepted friend request from {0}.", "{0} அனுப்பிய நண்பர் கோரிக்கை ஏற்கப்பட்டது."),
            new LocalizationEntry("friends.declined",            "Declined friend request from {0}.", "{0} அனுப்பிய நண்பர் கோரிக்கை நிராகரிக்கப்பட்டது."),
            new LocalizationEntry("friends.removed",             "Removed {0} from friends.", "{0} நண்பர்கள் பட்டியலிலிருந்து நீக்கப்பட்டார்."),
            new LocalizationEntry("friends.not_found",           "Explorer not found in your friends list.", "உங்கள் நண்பர்கள் பட்டியலில் இந்த வீரர் இல்லை."),
            new LocalizationEntry("friends.invite_room",         "Invite to Room", "அறைக்கு அழை"),
            new LocalizationEntry("friends.need_room_invite",    "Host or join a co-op room before inviting a friend.", "நண்பரை அழைக்க முதலில் கூட்டு அறையில் இணையவும்."),
            new LocalizationEntry("friends.room_invite_sent",    "Invited {0} to room {1}.", "{0} என்பவருக்கு அறை {1} அழைப்பு அனுப்பப்பட்டது."),
            new LocalizationEntry("friends.joining_room",        "Joining {0}'s expedition ({1})...", "{0} பயணத்தில் ({1}) இணைகிறது..."),
            new LocalizationEntry("friends.incoming_toast",      "Incoming friend request from {0}!", "{0} உங்களை நண்பராகக் கோருகிறார்!"),
            new LocalizationEntry("friends.room_invite_toast",   "{0} invited you to Co-op Room {1}!", "{0} உங்களைக் கூட்டு அறை {1}-க்கு அழைக்கிறார்!"),
            new LocalizationEntry("friends.empty",               "No saved friends yet. Add an explorer by name or meet nearby peers!", "நண்பர்கள் இன்னும் இல்லை. பெயர் மூலம் சேர்க்கவும்!"),
            new LocalizationEntry("group.title",                 "Expedition Party (Max 5)", "பயணக் குழு (அதிகபட்சம் 5)"),
            new LocalizationEntry("group.default_objective",     "Gather & trade across Tamil Nadu", "தமிழ்நாடு முழுவதும் சேகரித்து வணிகம் செய்"),
            new LocalizationEntry("group.create",                "Create Group", "குழு உருவாக்கு"),
            new LocalizationEntry("group.leave",                 "Leave Group", "குழுவிலிருந்து வெளியேறு"),
            new LocalizationEntry("group.ready",                 "Ready", "தயார்"),
            new LocalizationEntry("group.not_ready",             "Preparing", "தயாராகிறது"),
            new LocalizationEntry("group.leader",                "Leader", "குழுத் தலைவர்"),
            new LocalizationEntry("group.objective",             "Objective", "பயண இலக்கு"),
            new LocalizationEntry("group.created",               "Created expedition group: {0}", "பயணக் குழு உருவாக்கப்பட்டது: {0}"),
            new LocalizationEntry("group.already_in",            "Leave your current expedition group first.", "முதலில் தற்போதைய குழுவிலிருந்து வெளியேறவும்."),
            new LocalizationEntry("group.create_first",          "Create an expedition group before inviting explorers.", "வீரர்களை அழைப்பதற்கு முன் ஒரு பயணக் குழுவை உருவாக்கவும்."),
            new LocalizationEntry("group.invite_sent",           "Sent party invite to {0}.", "{0} என்பவருக்குக் குழு அழைப்பு அனுப்பப்பட்டது."),
            new LocalizationEntry("group.need_online_invite",    "Connect to Co-op to invite online explorers.", "இணைய வீரர்களை அழைக்கக் கூட்டு அறையில் இணையவும்."),
            new LocalizationEntry("group.left",                  "Left the expedition group.", "பயணக் குழுவிலிருந்து வெளியேறினீர்கள்."),
            new LocalizationEntry("group.invite_toast",          "{0} invited you to group '{1}'!", "{0} உங்களை '{1}' குழுவிற்கு அழைக்கிறார்!"),
            new LocalizationEntry("group.empty",                 "Not in an expedition group yet. Create one to coordinate across regions!", "நீங்கள் இன்னும் பயணக் குழுவில் இல்லை. ஒன்றை உருவாக்குங்கள்!"),
            new LocalizationEntry("social.hub_title",            "Co-op Friends, Nearby Peers & Expedition Party [G]", "நண்பர்கள், அருகிலுள்ள வீரர்கள் & பயணக் குழு [G]"),
            new LocalizationEntry("social.peers_tab",            "Nearby & Room Peers", "அருகிலுள்ள வீரர்கள்"),
            new LocalizationEntry("social.friends_tab",          "Friends", "நண்பர்கள்"),
            new LocalizationEntry("social.group_tab",            "Expedition Group", "பயணக் குழு"),
            new LocalizationEntry("social.trade_btn",            "Trade", "வணிகம்"),
            new LocalizationEntry("social.whisper_btn",          "Whisper", "தனிப்பேச்சு"),
            new LocalizationEntry("social.friend_btn",           "Add Friend", "நண்பர்"),
            new LocalizationEntry("social.party_btn",            "Invite Group", "குழு அழை"),
            new LocalizationEntry("social.trade_opened",         "Opened Player Trade guild desk—select or adjust your offer.", "நேரடி வீரர் வணிக மேசை திறக்கப்பட்டது."),

            // ---- Phase 6: Living NPC Society & Town Economy -----------------
            new LocalizationEntry("social.society.ui_tab",       "Town Economy", "ஊர் பொருளாதாரம்"),
            new LocalizationEntry("social.society.hud_line",     "Wallet: {0}c  •  Hunger: {1:F0}%  •  Energy: {2:F0}%", "பணப்பை: {0} நாணயம்  •  பசி: {1:F0}%  •  ஆற்றல்: {2:F0}%"),
            new LocalizationEntry("social.society.economy_summary", "Active Villagers: {0}  •  Village Coins: {1}c  •  Daily Ledger Entries: {2}", "செயலில் உள்ள ஊரார்கள்: {0}  •  ஊர் நாணயம்: {1}  •  பரிவர்த்தனைகள்: {2}"),
            new LocalizationEntry("social.society.no_transactions", "No village market transactions recorded yet today. Villagers shop as shifts change!", "இன்று ஊர் சந்தை பரிவர்த்தனைகள் ஏதுமில்லை. பணி நேர மாற்றத்தில் ஊரார்கள் வாங்குவார்கள்!"),
            new LocalizationEntry("social.society.tx_row",       "Day {0} {1:00}:00  •  {2} bought {3} x{4} from {5} for {6}c ({7})", "நாள் {0} {1:00}:00  •  {2}, {5}-இடமிருந்து {3} x{4} ({6} நாணயம்) வாங்கினார்"),
            new LocalizationEntry("social.society.shift_summary", "Shift Focus ({0}): {1}", "பணி நிலை ({0}): {1}"),
        };

        private static readonly Dictionary<string, LocalizationEntry> Lookup = BuildLookup();

        private static Dictionary<string, LocalizationEntry> BuildLookup()
        {
            var map = new Dictionary<string, LocalizationEntry>(Entries.Count, StringComparer.Ordinal);
            foreach (var entry in Entries)
            {
                if (string.IsNullOrEmpty(entry.key)) continue;
                map[entry.key] = entry;
            }
            return map;
        }

        public static int Count => Lookup.Count;

        public static bool Has(string key)
        {
            return !string.IsNullOrEmpty(key) && Lookup.ContainsKey(key);
        }

        public static IEnumerable<string> AllKeys => Lookup.Keys;

        /// <summary>
        /// Every entry in declaration order. Exposed so content-validation tooling and tests can
        /// audit the whole database rather than only the keys it happens to know about.
        /// </summary>
        public static IReadOnlyList<LocalizationEntry> AllEntries => Entries;

        public static LocalizationDatabase Instance { get; } = new LocalizationDatabase();

        public string Get(string key, string language) => GetEntryString(key, language);

        public static string GetEntryString(string key, string language)
        {
            if (TryGetEntry(key, out var entry))
            {
                if (string.Equals(language, "Tamil", System.StringComparison.OrdinalIgnoreCase))
                    return entry.tamil;
                return entry.english;
            }
            return string.Empty;
        }

        /// <summary>Reads a single entry. Used by content-validation tooling and tests.</summary>
        public static bool TryGetEntryForTests(string key, out LocalizationEntry entry) => TryGetEntry(key, out entry);

        public static bool TryGetEntry(string key, out LocalizationEntry entry)
        {
            entry = default;
            if (string.IsNullOrEmpty(key)) return false;
            return Lookup.TryGetValue(key, out entry);
        }
    }

    /// <summary>
    /// Runtime language authority. Owns the active <see cref="Language"/>, persists the choice,
    /// fires a change event so every UI surface updates immediately without a scene reload, and
    /// reports missing keys once in development builds rather than spamming every frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class LocalizationManager : MonoBehaviour
    {
        public const string PlayerPrefsKey = "WW_Language";

        public static LocalizationManager Instance { get; private set; }

        private static readonly HashSet<string> ReportedMissingKeys = new HashSet<string>(StringComparer.Ordinal);

        public Language CurrentLanguage { get; private set; } = Language.English;

        /// <summary>Raised after the active language changes. Subscribers should re-read their text.</summary>
        public event Action<Language> OnLanguageChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy only the duplicate component. Destroy(gameObject) here would take
                // every sibling manager on the shared '--- MANAGERS ---' object with it.
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Loaded here rather than in Start: UI components can run their own Start and read
            // CurrentLanguage before this component's Start, which left the persisted language
            // showing English on first boot and never fired a change event to correct it.
            CurrentLanguage = LoadPersistedLanguage();
        }

        private void Start()
        {
            Debug.Log($"<color=#00D2FF><b>[LocalizationManager]</b></color> Active language: {CurrentLanguage} ({LocalizationDatabase.Count} keys loaded)");

            if (!LocalizedFontProvider.HasTamilCoverage)
            {
                Debug.LogWarning("<color=#FFCC00><b>[LocalizationManager]</b></color> Tamil is selected but no Tamil-capable font is installed. Add one under Assets/_Project/Fonts; see its README.");
            }
        }

        /// <summary>Central lookup. Falls back to English when a Tamil string is absent.</summary>
        public string Get(string key)
        {
            if (LocalizationDatabase.TryGetEntry(key, out var entry))
            {
                if (CurrentLanguage == Language.Tamil && !string.IsNullOrEmpty(entry.tamil))
                {
                    return entry.tamil;
                }
                if (!string.IsNullOrEmpty(entry.english))
                {
                    return entry.english;
                }
                return entry.tamil;
            }

            ReportMissingKey(key);
            return LocalizationDatabase.FallbackKeyPrefix + key;
        }

        /// <summary>Lookup with positional formatting, e.g. Get("hud.press_to_interact", "E").</summary>
        public string Get(string key, params object[] args)
        {
            string template = Get(key);
            if (args == null || args.Length == 0) return template;
            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                // A malformed format string must never take down the UI.
                return template;
            }
        }

        /// <summary>
        /// Display-safe lookup for anything a player can actually read.
        ///
        /// <see cref="Get"/> intentionally returns the <c>missing.</c> placeholder so that
        /// developers notice gaps during testing. That placeholder is an internal identifier,
        /// so UI must never surface it: a missing key is reported once and then rendered as a
        /// neutral label instead.
        /// </summary>
        public string GetForDisplay(string key, string safeFallback = "")
        {
            if (LocalizationDatabase.TryGetEntry(key, out var entry))
            {
                if (CurrentLanguage == Language.Tamil && !string.IsNullOrEmpty(entry.tamil)) return entry.tamil;
                if (!string.IsNullOrEmpty(entry.english)) return entry.english;
                if (!string.IsNullOrEmpty(entry.tamil)) return entry.tamil;
            }

            ReportMissingKey(key);
            return safeFallback ?? string.Empty;
        }

        public bool HasKey(string key) => LocalizationDatabase.Has(key);

        public void SetLanguage(Language language)
        {
            if (CurrentLanguage == language)
            {
                PersistLanguage(language);
                return;
            }

            CurrentLanguage = language;
            PersistLanguage(language);
            OnLanguageChanged?.Invoke(language);
            Debug.Log($"<color=#00FF99><b>[LocalizationManager]</b></color> Language changed to {language}");
        }

        public void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == Language.English ? Language.Tamil : Language.English);
        }

        private static Language LoadPersistedLanguage()
        {
            if (!PlayerPrefs.HasKey(PlayerPrefsKey)) return Language.English;
            int raw = PlayerPrefs.GetInt(PlayerPrefsKey, (int)Language.English);
            return Enum.IsDefined(typeof(Language), raw) ? (Language)raw : Language.English;
        }

        private static void PersistLanguage(Language language)
        {
            PlayerPrefs.SetInt(PlayerPrefsKey, (int)language);
            PlayerPrefs.Save();
        }

        private static void ReportMissingKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return;

            // One report per key per session: a UI element calling Get() every frame must not
            // flood the log in development builds.
            if (!ReportedMissingKeys.Add(key)) return;

            Debug.LogWarning($"<color=#FFCC00><b>[LocalizationManager]</b></color> Missing localization key: '{key}'. Falling back to the key placeholder. Add it to LocalizationDatabase.");
        }

        /// <summary>Clears the missing-key report set. Intended for automated validation tests.</summary>
        public static void ResetMissingKeyReports() => ReportedMissingKeys.Clear();
    }

    public static class LocalizedWeatherAndSeason
    {
        public static string SeasonName(WhisperingWilds.World.TamilNaduSeason season)
        {
            string key = season switch
            {
                WhisperingWilds.World.TamilNaduSeason.Summer => "season.summer",
                WhisperingWilds.World.TamilNaduSeason.SouthwestMonsoon => "season.sw_monsoon",
                WhisperingWilds.World.TamilNaduSeason.NortheastMonsoon => "season.ne_monsoon",
                WhisperingWilds.World.TamilNaduSeason.Winter => "season.winter",
                _ => "season.ne_monsoon"
            };
            var mgr = LocalizationManager.Instance;
            return mgr != null ? mgr.GetForDisplay(key, season.ToString()) : season.ToString();
        }

        public static string WeatherName(WhisperingWilds.World.WeatherType weather)
        {
            string key = weather switch
            {
                WhisperingWilds.World.WeatherType.Clear => "weather.clear",
                WhisperingWilds.World.WeatherType.PartlyCloudy => "weather.partly_cloudy",
                WhisperingWilds.World.WeatherType.Cloudy => "weather.cloudy",
                WhisperingWilds.World.WeatherType.LightRain => "weather.light_rain",
                WhisperingWilds.World.WeatherType.HeavyRain => "weather.heavy_rain",
                WhisperingWilds.World.WeatherType.Thunderstorm => "weather.thunderstorm",
                WhisperingWilds.World.WeatherType.Mist => "weather.mist",
                WhisperingWilds.World.WeatherType.Fog => "weather.fog",
                WhisperingWilds.World.WeatherType.Windy => "weather.windy",
                WhisperingWilds.World.WeatherType.HotClear => "weather.hot_clear",
                WhisperingWilds.World.WeatherType.CoolClear => "weather.cool_clear",
                _ => "weather.clear"
            };
            var mgr = LocalizationManager.Instance;
            return mgr != null ? mgr.GetForDisplay(key, weather.ToString()) : weather.ToString();
        }

        public static string RoutineName(WhisperingWilds.World.DayPhase phase)
        {
            string key = phase switch
            {
                WhisperingWilds.World.DayPhase.Dawn or WhisperingWilds.World.DayPhase.Morning => "farm.routine.morning",
                WhisperingWilds.World.DayPhase.Noon or WhisperingWilds.World.DayPhase.Afternoon => "farm.routine.afternoon",
                WhisperingWilds.World.DayPhase.Sunset or WhisperingWilds.World.DayPhase.Evening => "farm.routine.evening",
                _ => "farm.routine.night"
            };
            var mgr = LocalizationManager.Instance;
            return mgr != null ? mgr.GetForDisplay(key, phase.ToString()) : phase.ToString();
        }
    }
}
