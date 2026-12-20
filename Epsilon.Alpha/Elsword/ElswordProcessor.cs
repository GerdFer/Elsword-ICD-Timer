using Epsilon.Alpha.Configuration;
using Epsilon.Alpha.Controls;
using Epsilon.Alpha.Elsword.Title;
using Epsilon.Alpha.Hooks;
using Epsilon.Alpha.WinApis.Structures;
using Epsilon.Alpha.WinApis;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Epsilon.Alpha.Elsword.Buff;

namespace Epsilon.Alpha.Elsword
{
    internal class ElswordProcessor
    {
        private const int IconSizeStep = 4;

        private bool _active;
        private ElswordTitleStateMachine _titleStateMachine;
        private ElswordBuffs _buffs;
        private EpsilonConfig _config = new EpsilonConfig();
        private EpsilonConfigurationController _configController;
        private KeyboardHook _keyboardHook;
        private ForegroundHook _foregroundHook;
        private Overlay _overlay;
        private NotifyIcon _notifyIcon;
        private IntPtr _last;
        private readonly HashSet<uint> _heldKeys = new HashSet<uint>();
        private bool _awakeningPending;
        private long _awakeningTimestamp;
        private readonly System.Windows.Forms.Timer _longPressTimer;
        private bool _transcendencePressPending;
        private bool _transcendenceLongFired;
        private bool _gameSuspended;
        private bool _hasGameWindow;
        private bool _overlayHidden;
        private ToolStripMenuItem? _hideOverlayMenuItem;

        public ElswordProcessor(EpsilonConfigurationController configController, KeyboardHook keyboardHook, ForegroundHook foregroundHook, Overlay overlay, NotifyIcon notifyIcon)
        {
            _active = false;
            _titleStateMachine = new ElswordTitleStateMachine();
            _buffs = new ElswordBuffs();
            _configController = configController;
            _keyboardHook = keyboardHook;
            _foregroundHook = foregroundHook;
            _overlay = overlay;
            _notifyIcon = notifyIcon;
            _last = IntPtr.Zero;
            _longPressTimer = new System.Windows.Forms.Timer() { Interval = 500 };
            _longPressTimer.Tick += LongPressTimer_Tick;

            AttachBuffs();
            InitializeEvents();
        }

        private void AttachBuffs()
        {
            _overlay.AddDraw(_buffs.RaidPattern);
            _overlay.AddDraw(_buffs.NightParade);
            _overlay.AddDraw(_buffs.TheSettingSun);
            _overlay.AddDraw(_buffs.Transcendence);
        }

        private void InitializeEvents()
        {
            _overlay.HandleCreated += Overlay_HandleCreated;
            _overlay.OnMoved += Overlay_OnMoved;

            _keyboardHook.KeyDown += KeyboardHook_KeyDown;
            _keyboardHook.KeyUp += KeyboardHook_KeyUp;

            _foregroundHook.WindowActivated += ForegroundHook_WindowActivated;
            _foregroundHook.WindowMoveSizeStart += ForegroundHook_WindowMoveSizeStart;
            _foregroundHook.WindowMoveSizeEnd += ForegroundHook_WindowMoveSizeEnd;
            _foregroundHook.WindowMinimizeStart += ForegroundHook_WindowMinimizeStart;
            _foregroundHook.WindowMinimizeEnd += ForegroundHook_WindowMinimizeEnd;
        }

        private void CreateNotifyIconMenu()
        {
            ContextMenuStrip cms = new ContextMenuStrip() { ShowCheckMargin = true, ShowImageMargin = false };

            cms.Items.Add(new ToolStripMenuItem("Allow Relocation", null, AllowRelocationMenuItem_Click) { CheckOnClick = true });
            cms.Items.Add(new ToolStripMenuItem("Vertical Layout", null, VerticalLayoutMenuItem_Click) { CheckOnClick = true, Checked = _config.BuffOrientation == OverlayOrientation.Vertical });

            ToolStripMenuItem sizeMenu = new ToolStripMenuItem("Icon Size");
            sizeMenu.DropDownItems.Add(new ToolStripMenuItem("Larger", null, (sender, e) => ChangeLayout(_config.BuffOrientation, _config.BuffIconSize + IconSizeStep)));
            sizeMenu.DropDownItems.Add(new ToolStripMenuItem("Smaller", null, (sender, e) => ChangeLayout(_config.BuffOrientation, _config.BuffIconSize - IconSizeStep)));
            sizeMenu.DropDownItems.Add(new ToolStripSeparator());
            sizeMenu.DropDownItems.Add(new ToolStripMenuItem("Reset Size", null, (sender, e) => ChangeLayout(_config.BuffOrientation, Overlay.DefaultIconSize)));
            cms.Items.Add(sizeMenu);

            cms.Items.Add(new ToolStripSeparator());
            cms.Items.Add(new ToolStripMenuItem("Show Outside Game Window", null, ShowOutsideGameMenuItem_Click) { CheckOnClick = true, Checked = _config.ShowOutsideGame });

            _hideOverlayMenuItem = new ToolStripMenuItem("Hide Overlay", null, HideOverlayMenuItem_Click) { CheckOnClick = true, Checked = _overlayHidden };
            cms.Items.Add(_hideOverlayMenuItem);

            cms.Items.Add(new ToolStripSeparator());
            cms.Items.Add(new ToolStripMenuItem("Exit", null, ExitMenuItem_Click));

            _notifyIcon.ContextMenuStrip = cms;
            _notifyIcon.Visible = true;
        }

        private async void ShowOutsideGameMenuItem_Click(object? sender, EventArgs e)
        {
            if (sender is not ToolStripMenuItem tsmi)
                return;

            _config.ShowOutsideGame = tsmi.Checked;
            UpdateOverlayVisibility();
            await _configController.WriteAsync(_config);
        }

        private void HideOverlayMenuItem_Click(object? sender, EventArgs e)
        {
            if (sender is ToolStripMenuItem tsmi)
                SetOverlayHidden(tsmi.Checked);
        }

        // Hiding is session-only, so the overlay cannot remain hidden after a restart.
        private void SetOverlayHidden(bool hidden)
        {
            _overlayHidden = hidden;
            if (_hideOverlayMenuItem != null)
                _hideOverlayMenuItem.Checked = hidden;

            UpdateOverlayVisibility();
        }

        private void VerticalLayoutMenuItem_Click(object? sender, EventArgs e)
        {
            ToolStripMenuItem? tsmi = sender as ToolStripMenuItem;

            if (tsmi != null)
                ChangeLayout(tsmi.Checked ? OverlayOrientation.Vertical : OverlayOrientation.Horizontal, _config.BuffIconSize);
        }

        private async void ChangeLayout(OverlayOrientation orientation, int iconSize)
        {
            iconSize = Math.Clamp(iconSize, Overlay.MinIconSize, Overlay.MaxIconSize);

            _config.BuffOrientation = orientation;
            _config.BuffIconSize = iconSize;
            _overlay.SetLayout(orientation, iconSize);

            await _configController.WriteAsync(_config);
        }

        private void InitializeHooks()
        {
            _keyboardHook.Hook();
            _foregroundHook.Hook();
        }

        private void AllowRelocationMenuItem_Click(object? sender, EventArgs e)
        {
            ToolStripMenuItem? tsmi = sender as ToolStripMenuItem;

            if (tsmi != null)
            {
                if (tsmi.Checked)
                    _overlay.Materialize();
                else
                    _overlay.Dematerialize();
            }
        }

        private void ExitMenuItem_Click(object? sender, EventArgs e)
        {
            _overlay.Close();
        }

        private async void Overlay_HandleCreated(object? sender, EventArgs e)
        {
            AppLog.Log("Overlay handle created");

            try
            {
                _config = await _configController.ReadAsync();
                AppLog.Log("Config loaded");
            }
            catch (Exception ex)
            {
                AppLog.LogException("Reading config", ex);
                return;
            }

            // Each step is independent: a failure in one is logged and must not stop the others
            // (in particular the tray icon and the key hooks).
            RunStartupStep("Apply config", ApplyConfig);
            RunStartupStep("Tray menu", CreateNotifyIconMenu);
            RunStartupStep("Hooks", InitializeHooks);
        }

        private static void RunStartupStep(string name, Action step)
        {
            try
            {
                step();
                AppLog.Log(name + " OK");
            }
            catch (Exception ex)
            {
                AppLog.LogException(name, ex);
            }
        }

        private async void Overlay_OnMoved(object? sender, EventArgs e)
        {
            AdjustConfigLocation(_overlay.Handle);
            await _configController.WriteAsync(_config);
        }

        private void ApplyConfig()
        {
            _buffs.RaidPattern.MaxCounter = _config.RaidPatternDurationSeconds > 0 ? _config.RaidPatternDurationSeconds : ElswordBuffs.DefaultRaidPatternSeconds;
            _longPressTimer.Interval = Math.Max(100, _config.LongPressMs);
            _overlay.SetLayout(_config.BuffOrientation, _config.BuffIconSize);
        }

        private void KeyboardHook_KeyUp(uint key)
        {
            _heldKeys.Remove(key);

            if (_transcendencePressPending && (Keys)key == _config.ResetTranscendenceKey)
                EndTranscendenceKeyPress();
        }

        private void KeyboardHook_KeyDown(uint key)
        {
            // Tracked even while inactive so a held key is not mistaken for a new press later.
            bool isRepeat = !_heldKeys.Add(key);

            if (isRepeat)
                return;

            Keys keys = (Keys)key;

            // Allow toggling the overlay outside the game only when "Show Outside Game Window" is active.
            if (_config.ToggleOverlayKey != Keys.None && keys == _config.ToggleOverlayKey)
            {
                if (_active || (_config.ShowOutsideGame && _hasGameWindow && !_gameSuspended))
                    SetOverlayHidden(!_overlayHidden);
            }

            if (!_active)
                return;

            long timestamp = Stopwatch.GetTimestamp();

            // Each kind of input is handled independently (deliberately no else-if chain), so a
            // title swap can never swallow a skill/awakening event and vice versa.
            HandleTitleKey(keys, timestamp);

            if (_config.SpecialActiveSkillKeys.Contains(keys))
                HandleSpecialActive(timestamp);

            if (_config.AwakeningKeys.Contains(keys))
                HandleAwakening(timestamp);

            if (keys == _config.RaidPatternKey)
                _buffs.RaidPattern.Start();

            if (keys == _config.ResetTranscendenceKey)
                BeginTranscendenceKeyPress();

            if (keys == _config.TranscendenceToggleKey)
                _buffs.Transcendence.TogglePause();
        }

        // ResetTranscendenceKey has two actions, told apart by how long it is held:
        //   long press  -> reset Transcendence to its default WAITING state, e.g. when back in the lobby
        //   quick press -> restart Transcendence from its full duration, to calibrate it
        // The long press fires as soon as the hold time is reached; the quick press fires on release.
        private void BeginTranscendenceKeyPress()
        {
            _transcendencePressPending = true;
            _transcendenceLongFired = false;
            _longPressTimer.Stop();
            _longPressTimer.Start();
        }

        private void LongPressTimer_Tick(object? sender, EventArgs e)
        {
            _longPressTimer.Stop();

            if (!_transcendencePressPending || _transcendenceLongFired)
                return;

            _transcendenceLongFired = true;
            _buffs.Transcendence.Reset();
        }

        private void EndTranscendenceKeyPress()
        {
            _longPressTimer.Stop();

            bool longPressHandled = _transcendenceLongFired;
            _transcendencePressPending = false;
            _transcendenceLongFired = false;

            if (!longPressHandled)
                _buffs.Transcendence.Start();
        }

        private void HandleTitleKey(Keys keys, long timestamp)
        {
            if (keys == _config.TitleSwapKey)
            {
                _titleStateMachine.MoveNext(ElswordTitleCommand.TitleSwap, timestamp);
                return;
            }

            if (_titleStateMachine.CurrentState != ElswordTitleState.TitleSwapping)
                return;

            ElswordTitleCommand command;

            if (keys == _config.NightParadeArrowKey)
                command = ElswordTitleCommand.SelectNightParade;
            else if (keys == _config.TheSettingSunArrowKey)
                command = ElswordTitleCommand.SelectTheSettingSun;
            else if (_config.OtherTitleArrowKeys.Contains(keys))
                command = ElswordTitleCommand.SelectOtherTitle;
            else
                return;

            ElswordTitleState committed = _titleStateMachine.MoveNext(command, timestamp);
            OnTitleCommitted(committed, timestamp);
        }

        // Night Parade ICD: the first special active under Night Parade starts it. Skills while it is
        // running are ignored (no reset), and title swaps never touch it.
        private void HandleSpecialActive(long timestamp)
        {
            if (_titleStateMachine.WasActive(ElswordTitleState.NightParade, timestamp, _config.SwapSyncWindowMs))
                _buffs.NightParade.StartIfIdle();
        }

        private void HandleAwakening(long timestamp)
        {
            // Transcendence: only the first awakening (WAITING -> RUNNING) does anything.
            _buffs.Transcendence.StartIfIdle();

            // The Setting Sun: every awakening under the title (re)starts its timer.
            if (_titleStateMachine.WasActive(ElswordTitleState.TheSettingSun, timestamp, _config.SwapSyncWindowMs))
            {
                _buffs.TheSettingSun.Start();
                _awakeningPending = false;
            }
            else
            {
                // Title is not (yet) The Setting Sun. Remember this awakening in case the swap to
                // The Setting Sun completes right after it.
                _awakeningPending = true;
                _awakeningTimestamp = timestamp;
            }
        }

        private void OnTitleCommitted(ElswordTitleState committed, long timestamp)
        {
            if (committed == ElswordTitleState.TheSettingSun && _awakeningPending)
            {
                double elapsedMs = (timestamp - _awakeningTimestamp) * 1000.0 / Stopwatch.Frequency;

                if (elapsedMs >= 0 && elapsedMs <= _config.SwapSyncWindowMs)
                    _buffs.TheSettingSun.Start();
            }

            _awakeningPending = false;
        }

        private void ForegroundHook_WindowActivated(IntPtr hwnd, string title)
        {
            if (title.StartsWith(_config.ElswordTitle))
            {
                AttachToGame(hwnd);
            }
            else
            {
                StopListening();
            }
        }

        private void ForegroundHook_WindowMoveSizeStart(IntPtr hwnd, string title)
        {
            if (title.StartsWith(_config.ElswordTitle))
                SuspendGame();
        }

        private void ForegroundHook_WindowMoveSizeEnd(IntPtr hwnd, string title)
        {
            if (title.StartsWith(_config.ElswordTitle))
            {
                AttachToGame(hwnd);
            }
        }

        private void ForegroundHook_WindowMinimizeStart(IntPtr hwnd, string title)
        {
            if (title.StartsWith(_config.ElswordTitle))
                SuspendGame();
        }

        private void ForegroundHook_WindowMinimizeEnd(IntPtr hwnd, string title)
        {
            if (title.StartsWith(_config.ElswordTitle))
            {
                AttachToGame(hwnd);
            }
        }

        private void AdjustOverlayLocation(IntPtr hwnd)
        {
            _last = hwnd;

            WindowRect windowFrame = new WindowRect();
            int result = DwmApi.DwmGetWindowAttribute(hwnd, 9, out windowFrame, Marshal.SizeOf<WindowRect>());

            if (result == 0)
            {
                lock (_config)
                {
                    int width = windowFrame.Right - windowFrame.Left;
                    int height = windowFrame.Bottom - windowFrame.Top;

                    _overlay.Location = new Point(windowFrame.Left + (int)(_config.BuffLocationX / 100.0 * width), windowFrame.Top + (int)(_config.BuffLocationY / 100.0 * height));
                }
            }
        }

        private void AdjustConfigLocation(IntPtr hwnd)
        {
            WindowRect windowFrame = new WindowRect();
            int result = DwmApi.DwmGetWindowAttribute(_last, 9, out windowFrame, Marshal.SizeOf<WindowRect>());

            if (result == 0)
            {
                lock (_config)
                {
                    int width = windowFrame.Right - windowFrame.Left;
                    int height = windowFrame.Bottom - windowFrame.Top;

                    _config.BuffLocationX = 100.0 * (_overlay.Location.X - windowFrame.Left) / width;
                    _config.BuffLocationY = 100.0 * (_overlay.Location.Y - windowFrame.Top) / height;
                }
            }
        }

        // The game window is in front: place the overlay and enable game hotkeys.
        private void AttachToGame(IntPtr hwnd)
        {
            AdjustOverlayLocation(hwnd);
            _hasGameWindow = true;
            _gameSuspended = false;
            _active = true;
            UpdateOverlayVisibility();
        }

        // The game is moving, resizing, or minimizing; its position is unreliable.
        private void SuspendGame()
        {
            _gameSuspended = true;
            StopListening();
        }

        // Hotkeys remain active only while the game is in front; the overlay can remain visible
        // outside the game when configured to do so.
        private void StopListening()
        {
            _active = false;
            _awakeningPending = false;
            _longPressTimer.Stop();
            _transcendencePressPending = false;
            _transcendenceLongFired = false;
            UpdateOverlayVisibility();
        }

        private void UpdateOverlayVisibility()
        {
            bool show = !_overlayHidden && !_gameSuspended && (_active || (_config.ShowOutsideGame && _hasGameWindow));

            if (show)
            {
                _overlay.ShowDraw();
                _overlay.Visible = true;
            }
            else
            {
                _overlay.HideDraw();
                _overlay.Visible = false;
            }
        }
    }
}