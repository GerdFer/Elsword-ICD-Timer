using Epsilon.Alpha.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Epsilon.Alpha.Configuration
{
    internal class EpsilonConfig
    {
        public EpsilonConfig()
        {
            this.ElswordTitle = string.Empty;
            this.SpecialActiveSkillKeys = new HashSet<Keys>();
            this.AwakeningKeys = new HashSet<Keys>();
            this.OtherTitleArrowKeys = new HashSet<Keys>();

            // Defaults for settings added later, so older config.json files keep working.
            this.RaidPatternKey = Keys.NumPad1;
            this.RaidPatternDurationSeconds = 180;
            this.TranscendenceToggleKey = Keys.NumPad5;
            this.SwapSyncWindowMs = 300;
            this.LongPressMs = 500;
            this.ToggleOverlayKey = Keys.NumPad0;
            this.BuffOrientation = OverlayOrientation.Horizontal;
            this.BuffIconSize = Overlay.DefaultIconSize;
        }

        public string ElswordTitle { get; set; }

        public double BuffLocationX { get; set; }

        public double BuffLocationY { get; set; }

        /// <summary>Lay the timer icons out in a row (Horizontal) or a column (Vertical).</summary>
        [JsonConverter(typeof(JsonStringEnumConverter<OverlayOrientation>))]
        public OverlayOrientation BuffOrientation { get; set; }

        /// <summary>Size of each timer icon in pixels.</summary>
        public int BuffIconSize { get; set; }

        /// <summary>Keep the overlay visible when the game window is not active.</summary>
        public bool ShowOutsideGame { get; set; }

        /// <summary>Hides / shows the whole overlay for this session. Use None to disable.</summary>
        public Keys ToggleOverlayKey { get; set; }

        public HashSet<Keys> SpecialActiveSkillKeys { get; set; }

        public HashSet<Keys> AwakeningKeys { get; set; }

        public Keys TitleSwapKey { get; set; }

        public Keys NightParadeArrowKey { get; set; }

        /// <summary>Legacy (Freed Shadow was removed). Migrated into OtherTitleArrowKeys on load and no longer written.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public Keys FreedShadowArrowKey { get; set; }

        public Keys TheSettingSunArrowKey { get; set; }

        public HashSet<Keys> OtherTitleArrowKeys { get; set; }

        /// <summary>Starts the Raid Pattern timer; pressing it again restarts it.</summary>
        public Keys RaidPatternKey { get; set; }

        /// <summary>Raid Pattern duration in seconds.</summary>
        public int RaidPatternDurationSeconds { get; set; }

        /// <summary>Quick press restarts Transcendence; long press returns it to the default WAITING state.</summary>
        public Keys ResetTranscendenceKey { get; set; }

        /// <summary>Pauses or resumes Transcendence with a plain press.</summary>
        public Keys TranscendenceToggleKey { get; set; }

        /// <summary>How long (ms) <see cref="ResetTranscendenceKey"/> must be held to count as a long press.</summary>
        public int LongPressMs { get; set; }

        /// <summary>
        /// How close (ms) a skill/awakening and a title swap must be to count as simultaneous.
        /// 0 disables the tolerance.
        /// </summary>
        public int SwapSyncWindowMs { get; set; }
    }
}
