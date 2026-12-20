using System;
using System.Diagnostics;

namespace Epsilon.Alpha.Elsword.Buff
{
    /// <summary>
    /// A countdown timer driven by the monotonic <see cref="Stopwatch"/> clock.
    /// It only knows about its own state; it never looks at titles or skills, so title swaps
    /// cannot stop or alter a running timer.
    /// </summary>
    internal class TimerBuff : IBuff
    {
        private readonly object _sync = new object();
        private readonly TimerStatus _idleStatus;
        private readonly bool _autoRepeat;

        private TimerStatus _status;
        private long _endTimestamp;
        private long _pausedRemainingTicks;

        // Derived "idle"/"disabled" looks of Icon, built on demand.
        private Image? _effectSource;
        private Image? _dimIcon;
        private Image? _grayIcon;

        /// <param name="idleStatus">Status when not counting: <see cref="TimerStatus.Ready"/> or <see cref="TimerStatus.Waiting"/>.</param>
        /// <param name="autoRepeat">When true, a running timer restarts itself every time it reaches zero.</param>
        public TimerBuff(TimerStatus idleStatus, bool autoRepeat = false)
        {
            if (idleStatus != TimerStatus.Ready && idleStatus != TimerStatus.Waiting)
                throw new ArgumentException("Idle status must be Ready or Waiting.", nameof(idleStatus));

            _idleStatus = idleStatus;
            _autoRepeat = autoRepeat;
            _status = idleStatus;

            this.WaitColor = Color.DimGray;
            this.PausedColor = Color.LightGray;
            this.GoColor = Color.White;
            this.WarnColor = Color.Yellow;
            this.StopColor = Color.White;
        }

        public TimerStatus Status
        {
            get
            {
                lock (_sync)
                {
                    Update(Stopwatch.GetTimestamp());
                    return _status;
                }
            }
        }

        /// <summary>Starts the timer from the full duration, restarting it if it is already running.</summary>
        public void Start()
        {
            lock (_sync)
                StartCore(Stopwatch.GetTimestamp());
        }

        /// <summary>
        /// Starts the timer only if it is idle (READY or WAITING). Does nothing while running or paused,
        /// so repeated triggers can neither reset nor extend it.
        /// </summary>
        /// <returns>True if the timer was started.</returns>
        public bool StartIfIdle()
        {
            lock (_sync)
            {
                long now = Stopwatch.GetTimestamp();
                Update(now);

                if (_status != _idleStatus)
                    return false;

                StartCore(now);
                return true;
            }
        }

        /// <summary>Freezes a running timer and keeps the remaining time.</summary>
        public bool Pause()
        {
            lock (_sync)
            {
                long now = Stopwatch.GetTimestamp();
                Update(now);

                if (_status != TimerStatus.Running)
                    return false;

                _pausedRemainingTicks = Math.Max(0, _endTimestamp - now);
                _status = TimerStatus.Paused;
                return true;
            }
        }

        /// <summary>Continues a paused timer from the remaining time that was preserved.</summary>
        public bool Resume()
        {
            lock (_sync)
            {
                if (_status != TimerStatus.Paused)
                    return false;

                _endTimestamp = Stopwatch.GetTimestamp() + _pausedRemainingTicks;
                _status = TimerStatus.Running;
                return true;
            }
        }

        /// <summary>Pauses a running timer, or resumes a paused one. Does nothing in any other state.</summary>
        public void TogglePause()
        {
            lock (_sync)
            {
                if (_status == TimerStatus.Paused)
                    Resume();
                else
                    Pause();
            }
        }

        /// <summary>Returns the timer to its idle state (READY or WAITING).</summary>
        public void Reset()
        {
            lock (_sync)
                _status = _idleStatus;
        }

        public double GetTime()
        {
            Snapshot(out _, out double remaining);
            return remaining;
        }

        /// <summary>
        /// The icon for the current state. A state without a dedicated icon falls back to <see cref="Icon"/>:
        /// dimmed while idle/waiting, grayscale while paused, unchanged while running.
        /// </summary>
        public Image? GetIcon()
        {
            TimerStatus status = this.Status;

            lock (_sync)
            {
                switch (status)
                {
                    case TimerStatus.Running:
                        return this.RunningIcon ?? this.Icon;
                    case TimerStatus.Paused:
                        return this.PausedIcon ?? GetGrayIcon();
                    case TimerStatus.Waiting:
                        return this.WaitingIcon ?? GetDimIcon();
                    default:
                        return this.ReadyIcon ?? GetDimIcon();
                }
            }
        }

        /// <summary>Remaining seconds while running or paused; empty otherwise (the icon shows READY / WAITING).</summary>
        public string GetText()
        {
            Snapshot(out TimerStatus status, out double remaining);

            if (status == TimerStatus.Running || status == TimerStatus.Paused)
                return ((int)Math.Ceiling(remaining)).ToString();

            return string.Empty;
        }

        /// <summary>Colour of the countdown text.</summary>
        public Color GetColor()
        {
            Snapshot(out TimerStatus status, out double remaining);

            switch (status)
            {
                case TimerStatus.Paused:
                    return this.PausedColor;
                case TimerStatus.Running:
                    return remaining <= this.Warn ? this.WarnColor : this.StopColor;
                default:
                    return this.GoColor;
            }
        }

        /// <summary>Base icon; also used for any state that has no dedicated icon.</summary>
        public Image? Icon { get; set; }

        public Image? ReadyIcon { get; set; }

        public Image? RunningIcon { get; set; }

        public Image? WaitingIcon { get; set; }

        public Image? PausedIcon { get; set; }

        /// <summary>Duration in seconds.</summary>
        public int MaxCounter { get; set; }

        public int Warn { get; set; }

        /// <summary>Text colour when idle (normally no text is drawn).</summary>
        public Color GoColor { get; set; }

        /// <summary>Text colour while running with <see cref="Warn"/> seconds or less left.</summary>
        public Color WarnColor { get; set; }

        /// <summary>Text colour while running.</summary>
        public Color StopColor { get; set; }

        public Color WaitColor { get; set; }

        public Color PausedColor { get; set; }

        // Must be called with _sync held.
        private Image? GetDimIcon()
        {
            if (this.Icon == null)
                return null;

            RefreshEffectCache();
            return _dimIcon ??= IconEffects.Dim(this.Icon);
        }

        // Must be called with _sync held.
        private Image? GetGrayIcon()
        {
            if (this.Icon == null)
                return null;

            RefreshEffectCache();
            return _grayIcon ??= IconEffects.Gray(this.Icon);
        }

        private void RefreshEffectCache()
        {
            if (ReferenceEquals(_effectSource, this.Icon))
                return;

            _dimIcon?.Dispose();
            _grayIcon?.Dispose();
            _dimIcon = null;
            _grayIcon = null;
            _effectSource = this.Icon;
        }

        private long DurationTicks
        {
            get { return (long)(Math.Max(this.MaxCounter, 1) * (double)Stopwatch.Frequency); }
        }

        private void StartCore(long now)
        {
            _endTimestamp = now + this.DurationTicks;
            _status = TimerStatus.Running;
        }

        private void Snapshot(out TimerStatus status, out double remainingSeconds)
        {
            lock (_sync)
            {
                long now = Stopwatch.GetTimestamp();
                Update(now);

                status = _status;

                if (_status == TimerStatus.Running)
                    remainingSeconds = Math.Max(0, _endTimestamp - now) / (double)Stopwatch.Frequency;
                else if (_status == TimerStatus.Paused)
                    remainingSeconds = _pausedRemainingTicks / (double)Stopwatch.Frequency;
                else
                    remainingSeconds = 0;
            }
        }

        // Must be called with _sync held. Handles expiry lazily whenever the timer is observed.
        private void Update(long now)
        {
            if (_status != TimerStatus.Running || now < _endTimestamp)
                return;

            if (_autoRepeat)
            {
                long period = this.DurationTicks;
                long overshoot = now - _endTimestamp;
                _endTimestamp += (overshoot / period + 1) * period;
            }
            else
            {
                _status = TimerStatus.Ready;
            }
        }
    }
}
