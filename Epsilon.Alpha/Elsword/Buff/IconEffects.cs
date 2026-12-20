using System.Drawing.Imaging;

namespace Epsilon.Alpha.Elsword.Buff
{
    /// <summary>Derives "idle" looks from a normal icon when a timer has no dedicated icon for a state.</summary>
    internal static class IconEffects
    {
        /// <summary>Darkened copy, used for idle / not-yet-started timers.</summary>
        public static Bitmap Dim(Image source, float factor = 0.4f)
        {
            return Apply(source, new ColorMatrix(new float[][]
            {
                new float[] { factor, 0, 0, 0, 0 },
                new float[] { 0, factor, 0, 0, 0 },
                new float[] { 0, 0, factor, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 0, 0, 0, 0, 1 }
            }));
        }

        /// <summary>Grayscale copy, used for manually disabled timers.</summary>
        public static Bitmap Gray(Image source)
        {
            return Apply(source, new ColorMatrix(new float[][]
            {
                new float[] { 0.30f, 0.30f, 0.30f, 0, 0 },
                new float[] { 0.59f, 0.59f, 0.59f, 0, 0 },
                new float[] { 0.11f, 0.11f, 0.11f, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 0, 0, 0, 0, 1 }
            }));
        }

        private static Bitmap Apply(Image source, ColorMatrix matrix)
        {
            Bitmap result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(result))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(matrix);
                g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
            }

            return result;
        }
    }
}
