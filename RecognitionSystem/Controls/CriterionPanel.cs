using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RecognitionSystem
{
    // Graph of the criterion of functional efficiency (KFE) as a function of
    // the container radius, with the working area (lab 15)
    class CriterionPanel : Panel
    {
        public double[] Values;     // criterion for radius = 1..n
        public bool[] Work;         // true if the radius belongs to the working area
        public int Optimal;         // optimal radius (0 - not found)
        public string Title;
        public string YLabel;

        public CriterionPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Values == null || Values.Length < 2)
            {
                g.DrawString("Дані ще не побудовано. Натисніть кнопку «Оптимізувати радіуси контейнерів».",
                             Font, Brushes.Gray, 10, 10);
                return;
            }

            int n = Values.Length;
            int left = 60, right = 20, top = 55, bottom = 40;
            int pw = Width - left - right;
            int ph = Height - top - bottom;
            if (pw < 20 || ph < 20) return;

            double ymin = 0, ymax = 0;
            for (int i = 0; i < n; i++)
            {
                if (Values[i] < ymin) ymin = Values[i];
                if (Values[i] > ymax) ymax = Values[i];
            }
            double pad = (ymax - ymin) * 0.08;
            if (pad < 0.01) pad = 0.01;
            ymax += pad;
            if (ymin < 0) ymin -= pad;

            Func<double, float> px = d => (float)(left + (d - 1) / (n - 1) * pw);
            Func<double, float> py = v => (float)(top + ph - (v - ymin) / (ymax - ymin) * ph);

            // working area: green bands
            float half = (float)(pw / (double)(n - 1) / 2.0);
            using (Brush band = new SolidBrush(Color.FromArgb(70, Color.LightGreen)))
            {
                for (int d = 1; d <= n; d++)
                {
                    if (Work != null && Work[d - 1])
                    {
                        float x0 = Math.Max(left, px(d) - half);
                        float x1 = Math.Min(left + pw, px(d) + half);
                        g.FillRectangle(band, x0, top, x1 - x0 + 1, ph);
                    }
                }
            }

            using (Pen grid = new Pen(Color.Gainsboro))
            using (Pen axis = new Pen(Color.Black))
            {
                double ystep = PlotTools.NiceStep((ymax - ymin) / 6.0);
                double yv = Math.Ceiling(ymin / ystep) * ystep;
                while (yv <= ymax)
                {
                    float y = py(yv);
                    g.DrawLine(grid, left, y, left + pw, y);
                    g.DrawString(yv.ToString("0.##"), Font, Brushes.Black, 5, y - 7);
                    yv += ystep;
                }

                double xstep = PlotTools.NiceStep(n / 8.0);
                for (double xv = 0; xv <= n; xv += xstep)
                {
                    double d = Math.Max(1, xv);
                    float x = px(d);
                    g.DrawLine(grid, x, top, x, top + ph);
                    g.DrawString(d.ToString("0"), Font, Brushes.Black, x - 8, top + ph + 4);
                }
                g.DrawRectangle(axis, left, top, pw, ph);
            }

            // criterion
            PointF[] pts = new PointF[n];
            for (int i = 0; i < n; i++)
                pts[i] = new PointF(px(i + 1), py(Values[i]));
            using (Pen p = new Pen(Color.RoyalBlue, 2f))
                g.DrawLines(p, pts);

            // optimal radius
            if (Optimal >= 1 && Optimal <= n)
            {
                float x = px(Optimal);
                float y = py(Values[Optimal - 1]);
                using (Pen dash = new Pen(Color.Red, 1.5f))
                {
                    dash.DashStyle = DashStyle.Dash;
                    g.DrawLine(dash, x, top, x, top + ph);
                }
                g.FillEllipse(Brushes.Red, x - 5, y - 5, 10, 10);
                string t = "d* = " + Optimal + ",  KFE = " + Values[Optimal - 1].ToString("F3");
                SizeF sz = g.MeasureString(t, Font);
                float tx = x + 8;
                if (tx + sz.Width > left + pw) tx = x - 8 - sz.Width;
                g.DrawString(t, Font, Brushes.Red, tx, Math.Max(top + 2, y - 20));
            }

            // title and legend
            if (!string.IsNullOrEmpty(Title))
                g.DrawString(Title, new Font(Font, FontStyle.Bold), Brushes.Black, left, 8);

            using (Pen p = new Pen(Color.RoyalBlue, 3f))
                g.DrawLine(p, left, 38, left + 30, 38);
            g.DrawString(string.IsNullOrEmpty(YLabel) ? "КФЕ" : YLabel, Font, Brushes.Black, left + 35, 31);

            using (Brush band = new SolidBrush(Color.FromArgb(120, Color.LightGreen)))
                g.FillRectangle(band, left + 260, 31, 30, 14);
            g.DrawString("робоча область (D1 > β)", Font, Brushes.Black, left + 295, 31);

            g.FillEllipse(Brushes.Red, left + 500, 33, 10, 10);
            g.DrawString("оптимальний радіус", Font, Brushes.Black, left + 515, 31);

            g.DrawString("радіус контейнера d", Font, Brushes.Black, left + pw / 2 - 55, Height - 20);
        }
    }
}