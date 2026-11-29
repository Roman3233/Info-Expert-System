using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RecognitionSystem
{
    static class ImageTools
    {
        // brightness of every pixel, 0..255
        public static int[,] ReadBrightness(Bitmap bmp)
        {
            int h = bmp.Height;
            int w = bmp.Width;
            int[,] b = new int[h, w];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    b[y, x] = (int)Math.Round(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
                }
            }
            return b;
        }

        // fits the picture into the box with sharp pixels
        public static Bitmap ScaleNN(Bitmap src, int boxW, int boxH)
        {
            double s = Math.Min(boxW / (double)src.Width, boxH / (double)src.Height);
            if (s >= 1) s = Math.Floor(s);
            int w = Math.Max(1, (int)(src.Width * s));
            int h = Math.Max(1, (int)(src.Height * s));
            Bitmap dst = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(src, new Rectangle(0, 0, w, h));
            }
            return dst;
        }

        // binary matrix [rows][columns] -> picture (1 = black, 0 = white)
        public static Bitmap BinaryImage(int[][] rows, int width, int height)
        {
            Bitmap bmp = new Bitmap(width, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    bmp.SetPixel(x, y, rows[y][x] == 1 ? Color.Black : Color.White);
            return bmp;
        }

        // binary vector -> bar code (1 = black line, 0 = white line)
        public static Bitmap Barcode(int[] v, int maxW, int h)
        {
            int n = v.Length;
            int k = Math.Max(1, maxW / n);
            int w = (n * k > maxW) ? maxW : n * k;
            Bitmap bmp = new Bitmap(w, h);
            for (int x = 0; x < w; x++)
            {
                int idx = Math.Min(n - 1, x * n / w);
                Color c = v[idx] == 1 ? Color.Black : Color.White;
                for (int y = 0; y < h; y++)
                    bmp.SetPixel(x, y, c);
            }
            return bmp;
        }
    }
}