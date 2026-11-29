using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RecognitionSystem
{
    // Graph of the control tolerance corridor (lab 13)
    class CorridorPanel : Panel
    {
        public double[] Mid, Up, Low;

        public CorridorPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        static double NiceStep(double raw)
        {
            double p = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double f = raw / p;
            double nf = f < 1.5 ? 1 : (f < 3.5 ? 2 : (f < 7.5 ? 5 : 10));
            return nf * p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Mid == null || Mid.Length < 2)
            {
                g.DrawString("Дані ще не побудовано. Натисніть кнопку «Побудувати бінарні матриці та еталонні вектори».",
                             Font, Brushes.Gray, 10, 10);
                return;
            }

            int n = Mid.Length;
            int left = 60, right = 20, top = 45, bottom = 40;
            int pw = Width - left - right;
            int ph = Height - top - bottom;
            if (pw < 20 || ph < 20) return;

            double ymin = double.MaxValue, ymax = double.MinValue;
            for (int i = 0; i < n; i++)
            {
                if (Low[i] < ymin) ymin = Low[i];
                if (Up[i] > ymax) ymax = Up[i];
            }
            double pad = (ymax - ymin) * 0.05;
            if (pad < 1) pad = 1;
            ymin -= pad;
            ymax += pad;

            using (Pen grid = new Pen(Color.Gainsboro))
            using (Pen axis = new Pen(Color.Black))
            {
                double ystep = NiceStep((ymax - ymin) / 6.0);
                double yv = Math.Ceiling(ymin / ystep) * ystep;
                while (yv <= ymax)
                {
                    float py = (float)(top + ph - (yv - ymin) / (ymax - ymin) * ph);
                    g.DrawLine(grid, left, py, left + pw, py);
                    g.DrawString(yv.ToString("0"), Font, Brushes.Black, 5, py - 7);
                    yv += ystep;
                }

                double xstep = NiceStep(n / 8.0);
                for (double xv = 0; xv <= n; xv += xstep)
                {
                    double f = Math.Max(1, xv);
                    float px = (float)(left + (f - 1) / (n - 1) * pw);
                    g.DrawLine(grid, px, top, px, top + ph);
                    g.DrawString(f.ToString("0"), Font, Brushes.Black, px - 8, top + ph + 4);
                }
                g.DrawRectangle(axis, left, top, pw, ph);
            }

            DrawSeries(g, Up, Color.Red, n, left, top, pw, ph, ymin, ymax);
            DrawSeries(g, Mid, Color.Black, n, left, top, pw, ph, ymin, ymax);
            DrawSeries(g, Low, Color.Blue, n, left, top, pw, ph, ymin, ymax);

            DrawLegend(g, 70, 12, Color.Red, "лінія верхнього допуску");
            DrawLegend(g, 270, 12, Color.Black, "математичне сподівання ознак");
            DrawLegend(g, 520, 12, Color.Blue, "лінія нижнього допуску");

            g.DrawString("номер ознаки", Font, Brushes.Black, left + pw / 2 - 35, Height - 20);
            g.DrawString("яскравість", Font, Brushes.Black, 5, 25);
        }

        void DrawSeries(Graphics g, double[] v, Color c, int n, int left, int top,
                        int pw, int ph, double ymin, double ymax)
        {
            PointF[] pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                pts[i] = new PointF(
                    (float)(left + (double)i / (n - 1) * pw),
                    (float)(top + ph - (v[i] - ymin) / (ymax - ymin) * ph));
            }
            using (Pen p = new Pen(c, 2f))
                g.DrawLines(p, pts);
        }

        void DrawLegend(Graphics g, int x, int y, Color c, string text)
        {
            using (Pen p = new Pen(c, 3f))
                g.DrawLine(p, x, y + 7, x + 30, y + 7);
            g.DrawString(text, Font, Brushes.Black, x + 35, y);
        }
    }
}