using System.IO;
using Jotunn.Entities;
using Jotunn.Managers;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Sharpshooter, the Amazon's passive that replaces Decoy (Krogon, 2026-12-06, decision 16; Diablo 3's demon hunter
    ///     passive). On the local player's game only: the bonus builds every second, in and out of a fight (S3), while they
    ///     have points in it; <see cref="Passives" /> adds it to Critical Strike's chance on their own hits (S2, S5; never their
    ///     Valkyrie's, S6) and reports the crit that starts the grace window (S4). A buff icon shows the bonus, gold during the
    ///     window (S7). Dying or logging out resets it (S9). Rules: <see cref="SharpshooterState" />.
    /// </summary>
    internal static class Sharpshooter
    {
        public const string SkillId = "Sharpshooter";
        public const string EffectName = "Orlog_Sharpshooter";
        public static readonly int EffectHash = EffectName.GetStableHashCode();

        private static readonly SharpshooterState s_state = new SharpshooterState();
        private static long s_playerId;
        private static int s_level;
        private static float s_grace = 1f;

        /// <summary>True while the local player has points in it: their hits use <see cref="Bonus" />.</summary>
        public static bool Active => s_level > 0;

        public static float Bonus => Active ? s_state.Bonus : 0f;

        public static bool InGrace => s_state.InGrace;

        public static void RegisterStatusEffect()
        {
            var effect = ScriptableObject.CreateInstance<SharpshooterEffect>();
            effect.name = EffectName;
            effect.m_name = "Sharpshooter";
            effect.m_ttl = 0f;
            effect.m_icon = Icon();
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, false));
        }

        /// <summary>Each frame (plugin update): build the bonus, end the grace window, keep the icon.</summary>
        public static void Tick()
        {
            var player = Player.m_localPlayer;
            if (!player || player.GetPlayerID() != s_playerId || player.IsDead())
            {
                s_state.Reset();
                s_playerId = player && !player.IsDead() ? player.GetPlayerID() : 0L;
                s_level = 0;
                return;
            }
            s_level = SkillBar.LevelOf(player, SkillId);
            var seman = player.GetSEMan();
            if (s_level < 1)
            {
                s_state.Reset();
                if (seman.HaveStatusEffect(EffectHash))
                {
                    seman.RemoveStatusEffect(EffectHash, true);
                }
                return;
            }
            var v = SkillBar.ValuesFor(Attributes.ClassOf(player));
            float gain = v != null ? v.Get(SkillId, "crit_per_s", s_level) : 4f;
            float max = v != null ? v.Get(SkillId, "max_bonus_pct", s_level) : SharpshooterState.Cap;
            s_grace = v != null ? v.Get(SkillId, "grace_s", s_level) : 1f;
            bool wasInGrace = s_state.InGrace;
            s_state.Tick(Time.time, Time.deltaTime, gain, max);
            if (wasInGrace && !s_state.InGrace)
            {
                Passives.Tell("Sharpshooter reset");
            }
            if (!seman.HaveStatusEffect(EffectHash))
            {
                seman.AddStatusEffect(EffectHash, true);
            }
        }

        /// <summary>One of the local player's own hits was a critical hit (S4).</summary>
        public static void OnCrit()
        {
            if (!Active)
            {
                return;
            }
            if (!s_state.InGrace)
            {
                Passives.Tell($"Sharpshooter: {s_state.Bonus:0}% used, resets in {s_grace:0.##} s");
            }
            s_state.OnCrit(Time.time, s_grace);
        }

        /// <summary>The buff icon's text: the bonus, gold during the grace window (S7).</summary>
        internal static string IconText()
        {
            string percent = $"{Mathf.FloorToInt(Bonus)}%";
            return InGrace ? $"<color=#FFD24A>{percent}</color>" : percent;
        }

        /// <summary>
        ///     The skill's own icon (<c>CraftingOverhaul/Assets/Skills/Sharpshooter.rgba</c>, drawn by
        ///     <c>tools/make_skill_icons.py</c>, embedded in Orlog too): 8-byte width/height header, rows bottom to top.
        /// </summary>
        private static Sprite Icon()
        {
            try
            {
                using (var stream = typeof(Sharpshooter).Assembly.GetManifestResourceStream("Orlog.Assets.Sharpshooter.rgba"))
                {
                    if (stream == null)
                    {
                        Jotunn.Logger.LogWarning("Orlog: Sharpshooter's icon isn't in the DLL; the buff shows without one.");
                        return null;
                    }
                    var reader = new BinaryReader(stream);
                    int width = reader.ReadInt32();
                    int height = reader.ReadInt32();
                    byte[] pixels = reader.ReadBytes(width * height * 4);
                    var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Orlog_Sharpshooter" };
                    texture.LoadRawTextureData(pixels);
                    texture.Apply();
                    return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
                }
            }
            catch (System.Exception e)
            {
                Jotunn.Logger.LogWarning("Orlog: couldn't load Sharpshooter's icon: " + e.Message);
                return null;
            }
        }

        /// <summary>The buff: never runs out by itself (removed when the points go), shows the bonus.</summary>
        internal sealed class SharpshooterEffect : StatusEffect
        {
            public override string GetIconText()
            {
                return IconText();
            }

            public override bool IsDone()
            {
                return false;
            }
        }
    }
}
