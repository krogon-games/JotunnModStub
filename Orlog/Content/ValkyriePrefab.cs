using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     The Valkyrie's prefab (roadmap C7, #44; <c>docs/class-design.md</c> §5, "the player-clone prototype"): a copy of
    ///     the game's own <c>Player</c> prefab with its <see cref="Player" /> part swapped for <see cref="ValkyrieCharacter" />
    ///     (a <see cref="Humanoid" />, so the game treats her as a creature) and the friendly skeleton's creature brain
    ///     settings on <see cref="ValkyrieAI" />. The player model, its animations, its equipment visuals
    ///     (<see cref="VisEquipment" />, synced through her network object) and its movement all come with it, so she
    ///     walks, runs, thrusts, draws and shoots like a player and every player's game shows her gear.
    ///     <para>
    ///         Her network object isn't saved with the world and never changes owner (the game's rule for objects that
    ///         aren't persistent, like players): her caster's game always runs her, and she is gone when they log out.
    ///     </para>
    /// </summary>
    internal static class ValkyriePrefab
    {
        public const string Name = "Orlog_Valkyrie";
        /// <summary>The look (decision 2): the Drake Helmet's big horns, and bronze plate that reads as gold.</summary>
        public static readonly string[] Armour = { "HelmetDrake", "ArmorBronzeChest", "ArmorBronzeLegs" };

        /// <summary>Player parts that need the <see cref="Player" /> component; they go with it.</summary>
        private static readonly HashSet<string> PlayerOnly = new HashSet<string> { "PlayerController", "Skills", "Talker" };

        private static bool s_built;

        public static GameObject Prefab { get; private set; }

        public static void Build()
        {
            if (s_built)
            {
                return;
            }
            var player = PrefabManager.Instance.GetPrefab("Player");
            var skeleton = PrefabManager.Instance.GetPrefab("Skeleton_Friendly");
            var skeletonAI = skeleton ? skeleton.GetComponent<MonsterAI>() : null;
            if (!player || !player.GetComponent<Player>() || !skeletonAI)
            {
                Jotunn.Logger.LogWarning($"Orlog: Valkyrie can't be made (player prefab {(player ? "found" : "missing")}, friendly skeleton's brain {(skeletonAI ? "found" : "missing")}).");
                return;
            }
            s_built = true;
            var prefab = PrefabManager.Instance.CreateClonedPrefab(Name, player);
            var old = prefab.GetComponent<Player>();
            var before = string.Join(", ", prefab.GetComponents<Component>().Select(c => c ? c.GetType().Name : "?"));

            var valkyrie = prefab.AddComponent<ValkyrieCharacter>();
            CopyFields(old, valkyrie, typeof(Character));
            CopyFields(old, valkyrie, typeof(Humanoid));
            foreach (var part in prefab.GetComponents<Component>().ToArray())
            {
                if (part && PlayerOnly.Contains(part.GetType().Name))
                {
                    UnityEngine.Object.DestroyImmediate(part);
                }
            }
            UnityEngine.Object.DestroyImmediate(old);

            var ai = prefab.AddComponent<ValkyrieAI>();
            CopyFields(skeletonAI, ai, typeof(BaseAI));
            CopyFields(skeletonAI, ai, typeof(MonsterAI));
            Configure(valkyrie, ai, prefab.GetComponent<VisEquipment>());
            prefab.AddComponent<ValkyrieLook>();

            Prefab = prefab;
            PrefabManager.Instance.AddPrefab(new CustomPrefab(prefab, false));
            var after = string.Join(", ", prefab.GetComponents<Component>().Select(c => c ? c.GetType().Name : "?"));
            Jotunn.Logger.LogInfo($"Orlog: Valkyrie made from the player prefab. Parts before: {before}. After: {after}.");
        }

        private static void Configure(ValkyrieCharacter valkyrie, ValkyrieAI ai, VisEquipment vis)
        {
            valkyrie.m_name = "Valkyrie";
            valkyrie.m_faction = Character.Faction.Players;
            valkyrie.m_group = "";
            valkyrie.m_boss = false;
            valkyrie.m_health = 100f;
            // No healing over time (decision 4); the game heals creatures their whole health over this many seconds.
            valkyrie.m_regenAllHPTime = 1e9f;
            // She fades in a gold flash and leaves no body (decision 4): the player's ragdoll and tombstone don't come.
            valkyrie.m_deathEffects = new EffectList();
            valkyrie.m_defaultItems = Armour.Select(n => PrefabManager.Instance.GetPrefab(n)).Where(p => p).ToArray();
            valkyrie.m_randomWeapon = new GameObject[0];
            valkyrie.m_randomArmor = new GameObject[0];
            valkyrie.m_randomShield = new GameObject[0];
            valkyrie.m_randomSets = new Humanoid.ItemSet[0];
            valkyrie.m_randomItems = new Humanoid.RandomItem[0];
            valkyrie.m_unarmedWeapon = null;

            // A follower that keeps close and never wanders, flees or sleeps; the skeleton's rattle doesn't come.
            ai.m_idleSound = new EffectList();
            ai.m_alertedEffects = new EffectList();
            ai.m_wakeupEffects = new EffectList();
            ai.m_sleeping = false;
            ai.m_fleeIfLowHealth = 0f;
            ai.m_fleeIfNotAlerted = false;
            ai.m_fleeIfHurtWhenTargetCantBeReached = false;
            ai.m_afraidOfFire = false;
            ai.m_avoidFire = false;
            ai.m_avoidLand = false;
            ai.m_enableHuntPlayer = false;
            ai.m_huntPlayer = false;
            ai.m_consumeItems = new List<ItemDrop>();
            ai.m_circleTargetInterval = 0f;
            ai.m_viewRange = 30f;
            ai.m_hearRange = 30f;
            ai.m_spawnMessage = "";
            ai.m_deathMessage = "";

            if (vis)
            {
                // No random hair or beard: her owner's game sets the long braid (decision 2).
                vis.m_hairPrefabCount = 0;
                vis.m_beardPrefabCount = 0;
                vis.m_randomModelIndex = false;
            }
        }

        /// <summary>Copies every field <paramref name="declaring" /> declares (public or not) from one part to another.</summary>
        private static void CopyFields(Component from, Component to, Type declaring)
        {
            foreach (var field in declaring.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (field.IsLiteral || field.IsInitOnly)
                {
                    continue;
                }
                try
                {
                    field.SetValue(to, field.GetValue(from));
                }
                catch (Exception e)
                {
                    Jotunn.Logger.LogWarning($"Orlog: Valkyrie: couldn't copy {declaring.Name}.{field.Name}: {e.Message}");
                }
            }
        }
    }
}
