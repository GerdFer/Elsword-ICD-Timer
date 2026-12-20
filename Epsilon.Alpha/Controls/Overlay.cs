using Epsilon.Alpha.WinApis;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Epsilon.Alpha.Controls
{
    internal class Overlay : Form
    {
        public const int MinIconSize = 16;
        public const int MaxIconSize = 96;
        public const int DefaultIconSize = 32;

        private bool _draw;
        private readonly List<IOverlayDraw> _draws;
        private readonly Dictionary<Image, Bitmap> _scaledIcons;
        private readonly FontFamily _fontFamily;
        private OverlayOrientation _orientation;
        private int _iconSize;
        public event EventHandler? OnMoved;

        public Overlay()
        {
            _draw = false;
            _draws = new List<IOverlayDraw>();
            _scaledIcons = new Dictionary<Image, Bitmap>();
            _fontFamily = CreateFontFamily();
            _orientation = OverlayOrientation.Horizontal;
            _iconSize = DefaultIconSize;

            this.AutoScaleMode = AutoScaleMode.None;
            this.BackColor = Color.Fuchsia;
            this.DoubleBuffered = true;
            this.Font = new Font("Segoe UI", 9.75F);
            this.FormBorderStyle = FormBorderStyle.None;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.TransparencyKey = Color.Fuchsia;
            this.Refresh = 250;

            this.SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            ApplyLayout();

            _ = RefreshInvalidate();
        }

        private static FontFamily CreateFontFamily()
        {
            try
            {
                return new FontFamily("Segoe UI");
            }
            catch (ArgumentException)
            {
                return FontFamily.GenericSansSerif;
            }
        }

        private async Task RefreshInvalidate()
        {
            while (true)
            {
                await Task.Delay(this.Refresh);
                Invalidate();
            }
        }

        public void AddDraw(IOverlayDraw draw)
        {
            lock (_draws)
                _draws.Add(draw);

            ApplyLayout();
        }

        public void RemoveDraw(IOverlayDraw draw)
        {
            lock (_draws)
                _draws.Remove(draw);

            ApplyLayout();
        }

        public void HideDraw()
        {
            lock (_draws)
                _draw = false;
        }

        public void ShowDraw()
        {
            lock (_draws)
                _draw = true;
        }

        public void Materialize()
        {
            User32.SetWindowLong(this.Handle, -20, User32.GetWindowLong(this.Handle, -20) ^ 0x20);
        }

        public void Dematerialize()
        {
            User32.SetWindowLong(this.Handle, -20, User32.GetWindowLong(this.Handle, -20) | 0x20);
        }

        /// <summary>Sets the icon layout. The window shrinks/grows to fit, keeping its top-left corner.</summary>
        public void SetLayout(OverlayOrientation orientation, int iconSize)
        {
            iconSize = Math.Clamp(iconSize, MinIconSize, MaxIconSize);

            lock (_draws)
            {
                if (iconSize != _iconSize)
                    ClearScaledIcons();

                _orientation = orientation;
                _iconSize = iconSize;
            }

            ApplyLayout();
            Invalidate();
        }

        public OverlayOrientation Orientation
        {
            get { return _orientation; }
        }

        public int IconSize
        {
            get { return _iconSize; }
        }

        // Gap between icons, scaled with the icon size.
        private int ItemSpacing
        {
            get { return Math.Max(1, _iconSize / 16); }
        }

        private void ApplyLayout()
        {
            int count;

            lock (_draws)
                count = Math.Max(1, _draws.Count);

            int length = count * _iconSize + (count - 1) * this.ItemSpacing;

            this.ClientSize = _orientation == OverlayOrientation.Vertical ? new Size(_iconSize, length) : new Size(length, _iconSize);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            User32.SetWindowLong(this.Handle, -20, User32.GetWindowLong(this.Handle, -20) | 0x80000 | 0x20 | 0x80);
            this.TopMost = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                User32.ReleaseCapture();
                User32.SendMessage(Handle, 0xA1, 0x2, 0);
                OnMoved?.Invoke(this, EventArgs.Empty);
            }

            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            lock (_draws)
            {
                if (_draw)
                {
                    int step = _iconSize + this.ItemSpacing;

                    for (int i = 0; i < _draws.Count; i++)
                    {
                        IOverlayDraw draw = _draws[i];
                        Image? icon = draw.GetIcon();
                        string text = draw.GetText();
                        Color color = draw.GetColor();

                        Rectangle box = _orientation == OverlayOrientation.Vertical ? new Rectangle(0, i * step, _iconSize, _iconSize) : new Rectangle(i * step, 0, _iconSize, _iconSize);

                        if (icon != null)
                        {
                            Bitmap scaled = GetScaledIcon(icon);

                            // 1:1 pixel copy: no resampling, so the icon edge stays crisp.
                            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
                            e.Graphics.DrawImage(scaled, box, 0, 0, scaled.Width, scaled.Height, GraphicsUnit.Pixel);
                        }

                        if (!string.IsNullOrEmpty(text))
                            DrawCornerText(e.Graphics, text, color, box);
                    }
                }
            }

            base.OnPaint(e);
        }

        // Bottom-right corner, white with a black outline (like the in-game buff timers).
        // Kept entirely inside the icon so anti-aliased edges never blend with the transparency key.
        private void DrawCornerText(Graphics g, string text, Color color, Rectangle box)
        {
            float emSize = Math.Max(8f, _iconSize * 0.34f);
            float outline = Math.Max(2f, _iconSize / 12f);
            float pad = outline / 2f + Math.Max(1f, _iconSize / 20f);
            RectangleF layout = new RectangleF(box.X + pad, box.Y + pad, box.Width - 2 * pad, box.Height - 2 * pad);

            using (GraphicsPath path = new GraphicsPath())
            using (StringFormat format = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Far })
            using (Pen pen = new Pen(Color.Black, outline) { LineJoin = LineJoin.Round })
            using (SolidBrush brush = new SolidBrush(color))
            {
                path.AddString(text, _fontFamily, (int)FontStyle.Bold, emSize, layout, format);

                SmoothingMode previous = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawPath(pen, path);
                g.FillPath(brush, path);
                g.SmoothingMode = previous;
            }
        }

        // Icons are flattened onto black and scaled once per size. The source PNGs have a semi-transparent
        // 1px border that would otherwise blend with the (invisible) fuchsia key colour and show as a pink fringe.
        private Bitmap GetScaledIcon(Image source)
        {
            if (_scaledIcons.TryGetValue(source, out Bitmap? cached))
                return cached;

            Bitmap bitmap = new Bitmap(_iconSize, _iconSize, PixelFormat.Format24bppRgb);

            using (Graphics g = Graphics.FromImage(bitmap))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                g.Clear(Color.Black);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.CompositingQuality = CompositingQuality.HighQuality;
                attributes.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(source, new Rectangle(0, 0, _iconSize, _iconSize), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
            }

            _scaledIcons[source] = bitmap;
            return bitmap;
        }

        private void ClearScaledIcons()
        {
            foreach (Bitmap bitmap in _scaledIcons.Values)
                bitmap.Dispose();

            _scaledIcons.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (_draws)
                    ClearScaledIcons();
            }

            base.Dispose(disposing);
        }

        public new int Refresh { get; set; }
    }
}
