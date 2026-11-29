using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RecognitionSystem
{
    // Picture of the SK_MAP module: distribution of realizations between the
    // current class and its nearest neighbour (lab 14)
    class SkMapPanel : Panel
    {
        public SkMapData Data;
        public string[] Names;

        public SkMapPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Data == null)
            {
                g.DrawString("Дані ще не побудовано. Натисніть кнопку «Сформувати SK, SK_PARA та SK_MAP».",
                             Font, Brushes.Gray, 10, 10);
                return;
            }

            int left = 30, right = 30, top = 50, bottom = 40;
            int pw = Width - left - right;
            int ph = Height - top - bottom;
            if (pw < 20 || ph < 20) return;

            // extents of the picture
            double xmin = 0, xmax = Data.Dc, ymin = 0, ymax = 0;
            foreach (MapPoint p in Data.Points)
            {
                if (p.X < xmin) xmin = p.X;
                if (p.X > xmax) xmax = p.X;
                if (p.Y < ymin) ymin = p.Y;
                if (p.Y > ymax) ymax = p.Y;
            }
            double padX = Math.Max(1, (xmax - xmin) * 0.08);
            double padY = Math.Max(1, (ymax - ymin) * 0.08);
            xmin -= padX; xmax += padX;
            ymin -= padY; ymax += padY;

            // the same scale on both axes: the picture keeps real proportions
            double scale = Math.Min(pw / (xmax - xmin), ph / (ymax - ymin));
            double ox = left + (pw - scale * (xmax - xmin)) / 2.0;
            double oy = top + (ph - scale * (ymax - ymin)) / 2.0;

            Func<double, float> px = x => (float)(ox + (x - xmin) * scale);
            Func<double, float> py = y => (float)(oy + (ymax - y) * scale);

            // line of the centers
            using (Pen line = new Pen(Color.Gray, 1f))
            {
                line.DashStyle = DashStyle.Dash;
                g.DrawLine(line, px(xmin), py(0), px(xmax), py(0));
            }

            // realizations (transparent: overlapping points look darker)
            using (Brush bc = new SolidBrush(Color.FromArgb(110, Color.RoyalBlue)))
            using (Brush bn = new SolidBrush(Color.FromArgb(110, Color.OrangeRed)))
            {
                foreach (MapPoint p in Data.Points)
                {
                    float cx = px(p.X);
                    float cy = py(p.Y);
                    g.FillEllipse(p.OfCurrent ? bc : bn, cx - 4, cy - 4, 8, 8);
                }
            }

            // centers of the classes
            string nameC = (Names != null) ? Names[Data.Current] : "поточний";
            string nameN = (Names != null) ? Names[Data.Neighbor] : "сусід";
            DrawCenter(g, px(0), py(0), Color.Navy, "центр класу " + (Data.Current + 1) + " (" + nameC + ")", true);
            DrawCenter(g, px(Data.Dc), py(0), Color.DarkRed, "центр класу " + (Data.Neighbor + 1) + " (" + nameN + ")", false);

            // legend
            DrawLegend(g, 10, 10, Color.RoyalBlue, "реалізації поточного класу " + (Data.Current + 1));
            DrawLegend(g, 300, 10, Color.OrangeRed, "реалізації найближчого сусіда " + (Data.Neighbor + 1));
            g.DrawString("кодова відстань між центрами d = " + Data.Dc, Font, Brushes.Black, 10, Height - 25);
        }

        void DrawCenter(Graphics g, float x, float y, Color c, string text, bool labelLeft)
        {
            using (Brush b = new SolidBrush(c))
            {
                g.FillEllipse(b, x - 7, y - 7, 14, 14);
                g.DrawEllipse(Pens.White, x - 7, y - 7, 14, 14);
            }
            SizeF sz = g.MeasureString(text, Font);
            float tx = labelLeft ? x - 7 : x + 7 - sz.Width;
            if (tx < 2) tx = 2;
            if (tx + sz.Width > Width - 2) tx = Width - 2 - sz.Width;
            g.DrawString(text, Font, Brushes.Black, tx, y - 9 - sz.Height);
        }

        void DrawLegend(Graphics g, int x, int y, Color c, string text)
        {
            using (Brush b = new SolidBrush(c))
                g.FillEllipse(b, x, y + 2, 10, 10);
            g.DrawString(text, Font, Brushes.Black, x + 15, y);
        }
    }
}