using Epsilon.Alpha.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Epsilon.Alpha.Elsword.Buff
{
    internal class ElswordBuffs
    {
        public const int DefaultRaidPatternSeconds = 180;

        public ElswordBuffs()
        {
            // Text colours: white, turning yellow in the last few seconds.
            // READY / WAITING / cooldown are shown by the icon itself.

            // Replaces the old Freed Shadow timer. Single timer, manual start/restart, no auto-repeat.
            // Dimmed while idle, full colour while counting down.
            this.RaidPattern = new TimerBuff(TimerStatus.Ready) { Icon = LoadIcon("FreedShadow", () => Resources.FreedShadow), MaxCounter = DefaultRaidPatternSeconds, Warn = 10 };

            // Internal cooldown (ICD): READY icon -> cooldown icon on the first special active under Night Parade -> READY icon.
            Image? nightParadeIcon = LoadIcon("NightParade", () => Resources.NightParade);
            this.NightParade = new TimerBuff(TimerStatus.Ready) { Icon = nightParadeIcon, ReadyIcon = nightParadeIcon, RunningIcon = LoadIcon("NightParadeCD", () => Resources.NightParadeCD), MaxCounter = 25, Warn = 5 };

            Image? theSettingSunIcon = LoadIcon("TheSettingSun", () => Resources.TheSettingSun);
            this.TheSettingSun = new TimerBuff(TimerStatus.Ready) { Icon = theSettingSunIcon, ReadyIcon = theSettingSunIcon, RunningIcon = LoadIcon("TheSettingSunCD", () => Resources.TheSettingSunCD), MaxCounter = 30, Warn = 5 };

            // Dimmed while WAITING, full colour while running, grayscale while manually disabled.
            this.Transcendence = new TimerBuff(TimerStatus.Waiting, autoRepeat: true) { Icon = LoadIcon("Transcendence", () => Resources.Transcendence), MaxCounter = 20, Warn = 5 };
        }

        // A missing or unreadable icon must never stop the app from starting: log it and draw without that icon.
        private static Image? LoadIcon(string name, Func<Image> loader)
        {
            try
            {
                return loader();
            }
            catch (Exception ex)
            {
                AppLog.LogException("Loading icon " + name, ex);
                return null;
            }
        }

        public TimerBuff RaidPattern { get; }

        public TimerBuff NightParade { get; }

        public TimerBuff TheSettingSun { get; }

        public TimerBuff Transcendence { get; }
    }
}
