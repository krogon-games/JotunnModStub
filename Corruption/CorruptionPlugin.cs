using System;
using System.Linq;
using BepInEx;
using Corruption.Content;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;

namespace Corruption
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    // Talisman slots live in EquipmentAndQuickSlots' equipment panel; load after it when it's installed.
    [BepInDependency(TalismanSlots.EaqsGuid, BepInDependency.DependencyFlags.SoftDependency)]
    // Adds items and pieces, so the server and every player must run the same version.
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    internal class CorruptionPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.krogongames.corruption";
        public const string PluginName = "Corruption";
        public const string PluginVersion = "0.15.0";

        private Harmony _harmony;
        private KrogonGames.Shared.ConfigWatcher _configWatcher;

        private void Awake()
        {
            CorruptionConfig.Bind(Config);
            _configWatcher = new KrogonGames.Shared.ConfigWatcher(Config, Jotunn.Logger.LogInfo);
            Texts.Register();
            PrefabManager.OnVanillaPrefabsAvailable += RegisterContent;

            _harmony = new Harmony(PluginGUID);
            PatchAllSafely();
            Safe.Run("start the freeze watch", FreezeWatch.Start);
            Safe.Run("add talisman slots", TalismanSlots.Register);
            Safe.Run("add the co_corrupt command", CorruptedBosses.Register);
            Safe.Run("read the loot tables", Loot.Load);
            Safe.Run("read the map tier tables", MapTiers.Load);
            Safe.Run("read the elite tables", Elites.Load);
            Safe.Run("read the personal loot tables", PersonalLoot.Load);
            Safe.Run("add the co_loot command", Loot.Register);
            Safe.Run("add the co_personal command", PersonalLoot.RegisterCommand);
            Safe.Run("add the co_orbroll command", OrbDrops.RegisterCommand);
            Safe.Run("add the co_mapdrops command", MapDrops.RegisterCommand);
            Safe.Run("add the co_map and co_rip commands", RipCommands.Register);
            Safe.Run("add the co_affix command", LootProcs.RegisterCommand);
            Safe.Run("add the co_tabs_damage command", InventoryTabs.RegisterCommand);
            Safe.Run("add the co_own command", LootHarvest.RegisterCommand);
            Safe.Run("read the Orb of Chance table", RiftforgeCrafting.Load);
            Safe.Run("read the corruption and shattering tables", RiftforgeCrafting.LoadForgeTables);
            Safe.Run("add the co_craft command", RiftforgeCrafting.RegisterCommand);
            Safe.Run("add map rolling to the Riftforge", () => RiftforgeCrafting.Register(new MapForge()));

            Jotunn.Logger.LogInfo($"{PluginName} {PluginVersion} loaded (build: {BuildStamp()})");
        }

        /// <summary>The git branch and commit this DLL was built from (stamped by Corruption.csproj).</summary>
        internal static string BuildStamp()
        {
            var stamp = typeof(CorruptionPlugin).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
                .OfType<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "GitBuild");
            return stamp == null || string.IsNullOrWhiteSpace(stamp.Value) ? "unknown" : stamp.Value.Trim();
        }

        private void Update()
        {
            FreezeWatch.Beat(Player.m_localPlayer);
            _configWatcher?.Tick();
        }

        private void OnDestroy()
        {
            _configWatcher?.Dispose();
            _harmony?.UnpatchSelf();
        }

        /// <summary>Items and pieces are cloned from vanilla prefabs, which only exist once the game has loaded them.</summary>
        private static void RegisterContent()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= RegisterContent;
            Safe.Run("unlock the Odin (beta) items", BetaItems.Unlock);
            Safe.Run("register the corruption shard", ShardItem.Register);
            Safe.Run("find the stumps for the gathering affixes", LootGathering.CollectStumps);
            Safe.Run("find wood, seeds and ores for the harvest affixes", LootHarvest.CollectItems);
            Safe.Run("register the Riftforge", Riftforge.Register);
            Safe.Run("register the currency orbs", OrbItems.Register);
            Safe.Run("register the Affix Splinter", SplinterItem.Register);
            Safe.Run("register talismans", Talismans.Register);
            Safe.Run("register boss essences", EssenceItems.Register);
            // After essences: map recipes and colours use them.
            Safe.Run("register maps", MapItems.Register);
            Safe.Run("register rips", RipPrefabs.Register);
            Safe.Run("register the corrupted wishbone", CorruptedWishbone.Register);
            Safe.Run("register corrupted offerings", CorruptedOfferings.Register);
            Safe.Run("register the maddened effect", Maddened.RegisterEffect);
            Safe.Run("register the rip curse effect", RipCurse.RegisterEffect);
            Safe.Run("register the proc affix effects", LootProcs.RegisterEffects);
            Safe.Run("register the Shackled effect", EliteModifiers.RegisterEffects);
            Safe.Run("find the wild plants for Foraging", LootProcs.CollectWildPlants);
            Safe.Run("read the rip loot table", RipLoot.Load);
        }

        /// <summary>Applies each patch class on its own, so one broken by a game update only disables that feature.</summary>
        private void PatchAllSafely()
        {
            var patchClasses = typeof(CorruptionPlugin).Assembly.GetTypes()
                .Where(t => t.GetCustomAttributes(typeof(HarmonyPatch), false).Any());

            foreach (var type in patchClasses)
            {
                try
                {
                    _harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception ex)
                {
                    Jotunn.Logger.LogError($"Failed to apply patch {type.FullName}; that feature is disabled. {ex}");
                }
            }
        }
    }
}
