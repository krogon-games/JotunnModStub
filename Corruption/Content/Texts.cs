using Jotunn.Entities;
using Jotunn.Managers;

namespace Corruption.Content
{
    /// <summary>Prefab names and English text for everything the mod adds.</summary>
    internal static class Texts
    {
        public const string ShardPrefab = Rules.ShardRules.ShardPrefab;
        public const string RiftforgePrefab = "piece_riftforge";
        public const string RipPrefab = "corruption_rip";
        public const string RipHeartPrefab = "corruption_rip_heart";

        public const string ShardName = "$item_corruptionshard";
        public const string ShardDescription = "$item_corruptionshard_description";
        public const string RiftforgeName = "$piece_riftforge";
        public const string RiftforgeDescription = "$piece_riftforge_description";
        public const string TalismanSubtitle = "$corruption_talisman_subtitle";
        public const string RavenTopic = "$raven_riftforge_topic";
        public const string RavenLabel = "$raven_riftforge_label";
        public const string RavenText = "$raven_riftforge_text";
        public const string MapSubtitle = "$corruption_map_subtitle";

        // Values are filled in with $1, $2... (Localization.InsertWords), not {0}.
        public static void Register()
        {
            CustomLocalization localization = LocalizationManager.Instance.GetLocalization();
            localization.AddTranslation("English", new System.Collections.Generic.Dictionary<string, string>
            {
                { "item_corruptionshard", "Corruption shard" },
                { "item_corruptionshard_description", "A splinter of Ginnungagap, the void before the world. It hums against your palm." },
                { "piece_riftforge", "Riftforge" },
                { "corruption_slot_talisman", "Talisman" },
                { "corruption_tab_bag", "Bag" },
                { "corruption_tab_currency", "Currencies" },
                { "corruption_tab_splinters", "Splinters" },
                { "corruption_tab_maps", "Maps" },
                { "corruption_tab_runes", "Runes" },
                { "corruption_tab_essences", "Essences" },
                { "corruption_tab_runes_note", "Runes are not available yet." },
                { "corruption_tab_runes_kept", "Rune data found in your save is kept untouched." },
                { "corruption_tab_none_left", "You have none left. Its place is kept for the next one." },
                // Three short lines: the game's centre message doesn't wrap (play-test 2026-11-07: one long line ran off the screen).
                { "corruption_tab_locked", "Your {0} tab couldn't be loaded and is locked.\nNothing in it was lost; it's kept in your save.\nNew pickups go to your bag." },
                { "corruption_talisman_subtitle", "Talisman: place in a Talisman slot" },
                { "piece_riftforge_description", "A forge that works the void itself. Here maps into the unknown are made." },
                { "corruption_map_subtitle", "Map: use it to open a rip" },
                { "corruption_rip", "Rip" },
                { "corruption_rip_heart", "Rip heart" },
                { "corruption_maddened", "Maddened" },
                { "corruption_maddened_tooltip", "Driven mad by the rip: hits harder, moves faster, never flees." },
                { "corruption_se_ripcurse", "Rip curse" },
                { "corruption_se_ripcurse_tooltip", "The rip's heart saps you while you are near it." },
                { "corruption_se_ripcurse_life", "You lose $1 health each second." },
                { "corruption_se_ripcurse_stamina", "You lose $1 stamina each second." },
                { "corruption_se_ripcurse_resist", "Your fire, frost, lightning and poison resistance is $1% lower." },
                { "corruption_rip_enter", "Enter" },
                { "corruption_rip_to", "Leads into the corrupted $1" },
                { "corruption_rip_home", "Leads home" },
                { "corruption_rip_closes", "Closes in $1" },
                { "corruption_rip_heart_hint", "Destroy it to open the way home" },
                { "corruption_rip_heart_guarded", "<color=#E04030>Guarded: kill the corrupted boss first</color>" },
                { "corruption_offering_mixed", "Every offering here must be corrupted, or none." },
                { "item_corruptedwishbone", "Corrupted wishbone" },
                { "item_corruptedwishbone_description", "A wishbone steeped in the void. Inside a rip it tugs towards the rip's heart, pulsing faster the closer you get." },
                { "se_corrupted_wishbone", "Corrupted wishbone" },
                { "se_corrupted_wishbone_tooltip", "Pulses towards the heart of the rip you came through, faster the closer you get." },
                { "se_corrupted_wishbone_start", "The wishbone strains towards the rip's heart" },
                { "corruption_rip_closed", "The rip has closed." },
                { "corruption_rip_searching", "The map stirs, searching for unexplored land..." },
                { "corruption_rip_busy", "The map is still searching." },
                { "corruption_rip_disabled", "Rips are turned off on this server." },
                { "corruption_rip_not_here", "The map won't open a rip here." },
                { "corruption_rip_no_land", "The map finds no flat $1 to open a rip on, explored or not. Try again." },
                { "corruption_rip_fallback", "No unexplored $1 is left: the rip opens on land you've explored, away from anything players built." },
                { "corruption_rip_only_bases", "Every spot of $1 the map found is too close to something players built. Try again." },
                { "corruption_rip_map_gone", "The map you used is gone. No rip opens." },
                { "corruption_rip_old_server", "The server's Corruption mod is older than yours: this map's tier can't open there. Update the server; the map is kept." },
                { "corruption_rip_no_answer", "The map falls silent. Try again." },
                { "corruption_rip_opened", "A rip tears open into the corrupted $1." },
                { "corruption_rip_home_opened", "The heart shatters. A way home opens." },
                { "corruption_se_shieldwall", "Shieldwall" },
                { "corruption_se_shieldwall_tooltip", "A parry steels you: more armour for a short time." },
                { "corruption_se_rallying", "Rallying" },
                { "corruption_se_rallying_tooltip", "A parry rallies you: your next hit deals more damage." },
                { "corruption_se_skalds", "Skald's song" },
                { "corruption_se_skalds_tooltip", "A parry quickens you: faster attacks for a short time." },
                { "corruption_se_steadfast", "Steadfast" },
                { "corruption_se_steadfast_tooltip", "A parry restores your stamina." },
                { "corruption_se_fenrir", "Fenrir's hunger" },
                { "corruption_se_fenrir_tooltip", "Each kill quickens your attacks for a short time, up to three times." },
                { "corruption_se_foraging", "Forager" },
                { "corruption_se_foraging_tooltip", "Fresh from foraging: you move faster for a short time." },
                { "corruption_se_deathless", "Deathless spent" },
                { "corruption_se_deathless_tooltip", "Death passed you by. Your Deathless gear can't save you again until this runs out." },
                { "corruption_deathless_saved", "Deathless! You cheat death." },
                { "corruption_se_shackled", "Shackled" },
                { "corruption_se_shackled_tooltip", "An elite's Jailer chains hold you in place: you can't walk, swim or jump." },
                { "raven_riftforge_topic", "The Riftforge" },
                { "raven_riftforge_label", "Riftforge" },
                { "raven_riftforge_text", "You have built a forge for the void itself. The shards you carry are splinters of Ginnungagap, the yawning gap that was before the world. Bind them with a slain guardian's essence, and the Riftforge will tear open a path to lands you have never seen. Go prepared, warrior. The way back must be earned." }
            });
        }
    }
}
