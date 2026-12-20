namespace Epsilon.Alpha.Elsword.Buff
{
    internal enum TimerStatus : byte
    {
        /// <summary>Not started yet; needs a trigger (Transcendence).</summary>
        Waiting = 0,

        /// <summary>Idle and available (cooldown over, or never started).</summary>
        Ready = 1,

        /// <summary>Counting down.</summary>
        Running = 2,

        /// <summary>Manually paused; remaining time is preserved.</summary>
        Paused = 3
    }
}
