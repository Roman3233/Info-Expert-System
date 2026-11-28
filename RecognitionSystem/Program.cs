using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace BinaryMatrix
{
    // ------------------------------------------------------------
    // One loaded image (one recognition class)
    // ------------------------------------------------------------
    class LoadedImage
    {
        public string Path;
        public string Name;
        public int Width;
        public int Height;
        public int[,] Brightness;   // [row, column], values 0..255
        public Bitmap Preview;      // scaled picture for the window
    }

    // ------------------------------------------------------------
    // Data structure of the recognition system
    // (translation of trecognition_obj from the lab description)
    // ------------------------------------------------------------
    class RecognitionObj
    {
        // ---- main block
        public int M;               // number of recognition classes
        public int N;               // number of features (image width)
        public int L;               // number of realizations (image height)
        public int[][][] Y;         // training matrix [class][realization][feature]
        public int[][][] X;         // binary training matrix (same indices)
        public int StepKD;          // step of the control-tolerance corridor (delta)
        public double[] Mid;        // etalon vector of the base class (mean of every feature)
        public double[] VD, ND;     // upper and lower tolerances
        public int[] D;             // optimal radii of classes
        public int Base;            // index of the base class
        public int[][] EV;          // binary etalon vectors (class centers)
        public int[] PARA;          // nearest neighbour class of every class

        // ---- interface block
        public string[] Name;       // class names
        public string[] Path;       // paths to images
        public bool IsTeached;      // true after training

        // ---- optimization block (for the next labs)
        public int[][] SK;
        public double[][] EM;
        public double[][] A;
        public double[][] B;
        public double[][] D1;
        public double[][] D2;
        public double[] FP;

        public RecognitionObj(int m)
        {
            M = m;
            Name = new string[m];
            Path = new string[m];
            IsTeached = false;
        }

        // Input mathematical description: the training matrix Y.
        // Every row of an image is a realization, every column is a feature.
        public void New(List<LoadedImage> imgs)
        {
            L = imgs[0].Height;
            N = imgs[0].Width;
            Y = new int[M][][];
            for (int m = 0; m < M; m++)
            {
                Name[m] = imgs[m].Name;
                Path[m] = imgs[m].Path;
                Y[m] = new int[L][];
                for (int j = 0; j < L; j++)
                {
                    Y[m][j] = new int[N];
                    for (int i = 0; i < N; i++)
                        Y[m][j][i] = imgs[m].Brightness[j, i];
                }
            }
        }

        // Steps 2-5 of the lab: etalon vector of the base class (mathematical
        // expectation of every feature) and the system of control tolerances
        //   lower = mid - delta,   upper = mid + delta
        public void BuildCorridor(int baseClass, int delta)
        {
            Base = baseClass;
            StepKD = delta;
            Mid = new double[N];
            VD = new double[N];
            ND = new double[N];
            for (int i = 0; i < N; i++)
            {
                double sum = 0;
                for (int j = 0; j < L; j++)
                    sum += Y[Base][j][i];
                Mid[i] = sum / L;
                ND[i] = Mid[i] - delta;
                VD[i] = Mid[i] + delta;
            }
        }

        // Step 6, rule {1}: X = 1 if lower < Y < upper, else 0
        public void BuildBinary()
        {
            X = new int[M][][];
            for (int m = 0; m < M; m++)
            {
                X[m] = new int[L][];
                for (int j = 0; j < L; j++)
                {
                    X[m][j] = new int[N];
                    for (int i = 0; i < N; i++)
                    {
                        double y = Y[m][j][i];
                        X[m][j][i] = (ND[i] < y && y < VD[i]) ? 1 : 0;
                    }
                }
            }
        }

        // Step 7, rule {2}: EV = 1 if the mean of the binary column > 0.5, else 0
        public void BuildEtalons()
        {
            EV = new int[M][];
            for (int m = 0; m < M; m++)
            {
                EV[m] = new int[N];
                for (int i = 0; i < N; i++)
                {
                    int sum = 0;
                    for (int j = 0; j < L; j++)
                        sum += X[m][j][i];
                    EV[m][i] = ((double)sum / L > 0.5) ? 1 : 0;
                }
            }
        }

        // training and exam algorithms are not required in this lab
        public void Teach() { IsTeached = true; }
        public void Exam() { }
    }

    // ------------------------------------------------------------
    // Image helpers
    // ------------------------------------------------------------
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

    // ------------------------------------------------------------
    // Graph of the control tolerance corridor
    // ------------------------------------------------------------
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
                // horizontal grid and y labels
                double ystep = NiceStep((ymax - ymin) / 6.0);
                double yv = Math.Ceiling(ymin / ystep) * ystep;
                while (yv <= ymax)
                {
                    float py = (float)(top + ph - (yv - ymin) / (ymax - ymin) * ph);
                    g.DrawLine(grid, left, py, left + pw, py);
                    g.DrawString(yv.ToString("0"), Font, Brushes.Black, 5, py - 7);
                    yv += ystep;
                }

                // vertical grid and x labels (feature numbers)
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

            // legend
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

    // ------------------------------------------------------------
    // Main window
    // ------------------------------------------------------------
    class MainForm : Form
    {
        NumericUpDown nudClasses, nudDelta;
        ComboBox cmbBase;
        Button btnLoad, btnMatrix, btnBinary, btnClear;
        TabControl tabs;
        TabPage tabInput, tabBinary, tabCorridor;
        FlowLayoutPanel panelImages, panelBinary;
        CorridorPanel corridor;
        TextBox txtInfo;

        List<LoadedImage> images = new List<LoadedImage>();
        List<Bitmap> resultBitmaps = new List<Bitmap>();
        RecognitionObj obj;
        bool updating = false;

        public MainForm()
        {
            Text = "Бінарна навчальна матриця та бінарні еталонні вектори";
            ClientSize = new Size(1000, 710);
            StartPosition = FormStartPosition.CenterScreen;

            // ---------- row 1: loading of images
            AddLabel("Кількість класів M:", 12, 17);
            nudClasses = new NumericUpDown();
            nudClasses.Location = new Point(150, 13);
            nudClasses.Width = 60;
            nudClasses.Minimum = 1;
            nudClasses.Maximum = 20;
            nudClasses.Value = 3;
            nudClasses.ValueChanged += NudClasses_ValueChanged;
            Controls.Add(nudClasses);

            btnLoad = AddButton("Завантажити зображення", 230, 10, 190, BtnLoad_Click);
            btnMatrix = AddButton("Сформувати матрицю Y", 430, 10, 170, BtnMatrix_Click);
            btnClear = AddButton("Очистити", 610, 10, 100, BtnClear_Click);

            // ---------- row 2: parameters of the binary matrix
            AddLabel("Базовий клас:", 12, 53);
            cmbBase = new ComboBox();
            cmbBase.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBase.Location = new Point(110, 49);
            cmbBase.Width = 60;
            Controls.Add(cmbBase);

            AddLabel("Крок δ (0…255):", 190, 53);
            nudDelta = new NumericUpDown();
            nudDelta.Location = new Point(300, 49);
            nudDelta.Width = 60;
            nudDelta.Minimum = 0;
            nudDelta.Maximum = 255;
            nudDelta.Value = 40;
            Controls.Add(nudDelta);

            btnBinary = AddButton("Побудувати бінарні матриці та еталонні вектори", 380, 46, 340, BtnBinary_Click);

            // ---------- tabs
            tabs = new TabControl();
            tabs.Location = new Point(12, 86);
            tabs.Size = new Size(976, 400);
            tabs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            tabInput = new TabPage("Вхідні зображення");
            tabBinary = new TabPage("Бінарні матриці та еталонні вектори");
            tabCorridor = new TabPage("Коридор контрольних допусків");
            tabs.TabPages.Add(tabInput);
            tabs.TabPages.Add(tabBinary);
            tabs.TabPages.Add(tabCorridor);
            Controls.Add(tabs);

            panelImages = new FlowLayoutPanel();
            panelImages.Dock = DockStyle.Fill;
            panelImages.AutoScroll = true;
            tabInput.Controls.Add(panelImages);

            panelBinary = new FlowLayoutPanel();
            panelBinary.Dock = DockStyle.Fill;
            panelBinary.AutoScroll = true;
            tabBinary.Controls.Add(panelBinary);

            corridor = new CorridorPanel();
            corridor.Dock = DockStyle.Fill;
            tabCorridor.Controls.Add(corridor);

            // ---------- information box
            txtInfo = new TextBox();
            txtInfo.Location = new Point(12, 494);
            txtInfo.Size = new Size(976, 206);
            txtInfo.Multiline = true;
            txtInfo.ReadOnly = true;
            txtInfo.ScrollBars = ScrollBars.Vertical;
            txtInfo.Font = new Font("Consolas", 9.5f);
            txtInfo.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(txtInfo);

            RefreshCards();
            RefreshBaseCombo();
            txtInfo.Text = "Вкажіть кількість класів і завантажте по одному зображенню для кожного класу.";
        }

        void AddLabel(string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.AutoSize = true;
            lbl.Location = new Point(x, y);
            Controls.Add(lbl);
        }

        Button AddButton(string text, int x, int y, int w, EventHandler handler)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 28);
            b.Click += handler;
            Controls.Add(b);
            return b;
        }

        // ---------------------------------------------------------
        // events: number of classes, loading, clearing
        // ---------------------------------------------------------
        void NudClasses_ValueChanged(object sender, EventArgs e)
        {
            if (updating) return;
            int m = (int)nudClasses.Value;
            if (m < images.Count)
            {
                MessageBox.Show(
                    "Уже завантажено зображень: " + images.Count + ". Зменшити кількість класів до " + m +
                    " неможливо. Спочатку натисніть «Очистити».",
                    "Некоректна дія", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                updating = true;
                nudClasses.Value = images.Count;
                updating = false;
            }
            ResetResults();
            RefreshCards();
            RefreshBaseCombo();
        }

        void BtnLoad_Click(object sender, EventArgs e)
        {
            int m = (int)nudClasses.Value;
            if (images.Count >= m)
            {
                MessageBox.Show(
                    "Усі " + m + " класів уже заповнені. Збільште кількість класів або натисніть «Очистити».",
                    "Некоректна дія", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Оберіть зображення класу " + (images.Count + 1);
                dlg.Filter = "Зображення (*.bmp;*.jpg;*.jpeg)|*.bmp;*.jpg;*.jpeg";
                if (dlg.ShowDialog() != DialogResult.OK) return;
                AddImage(dlg.FileName);
            }
        }

        void AddImage(string path)
        {
            foreach (LoadedImage li in images)
            {
                if (string.Equals(li.Path, path, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Цей файл уже завантажено для іншого класу:\n" + path,
                        "Некоректна дія", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            LoadedImage img = new LoadedImage();
            try
            {
                using (Bitmap tmp = new Bitmap(path))
                {
                    img.Width = tmp.Width;
                    img.Height = tmp.Height;

                    // validation of the image size
                    if (images.Count > 0 &&
                        (img.Width != images[0].Width || img.Height != images[0].Height))
                    {
                        MessageBox.Show(
                            "Розмірність зображень не збігається!\n\n" +
                            "Файл: " + System.IO.Path.GetFileName(path) + " — " + img.Width + " × " + img.Height + "\n" +
                            "Перше завантажене зображення: " + images[0].Name + " — " +
                            images[0].Width + " × " + images[0].Height + "\n\n" +
                            "Усі зображення повинні мати однакову ширину (кількість ознак N) " +
                            "і висоту (кількість реалізацій n). Зображення не додано.",
                            "Помилка розмірності", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    img.Path = path;
                    img.Name = System.IO.Path.GetFileNameWithoutExtension(path);
                    img.Brightness = ImageTools.ReadBrightness(tmp);
                    img.Preview = ImageTools.ScaleNN(tmp, 160, 160);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не вдалося прочитати файл:\n" + path + "\n\n" + ex.Message,
                    "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            images.Add(img);
            ResetResults();
            RefreshCards();
            txtInfo.Text = "Завантажено зображень: " + images.Count + " з " + (int)nudClasses.Value +
                           ". Розмір зображення: " + img.Width + " × " + img.Height + ".";
        }

        void BtnClear_Click(object sender, EventArgs e)
        {
            foreach (LoadedImage li in images)
            {
                if (li.Preview != null) li.Preview.Dispose();
            }
            images.Clear();
            ResetResults();
            RefreshCards();
            txtInfo.Text = "Дані очищено. Завантажте зображення заново.";
        }

        // ---------------------------------------------------------
        // lab 12: training matrix Y
        // ---------------------------------------------------------
        bool BuildMatrixY()
        {
            int m = (int)nudClasses.Value;
            if (images.Count < m)
            {
                MessageBox.Show(
                    "Вказано класів: " + m + ", а завантажено зображень: " + images.Count + ".\n" +
                    "Завантажте ще " + (m - images.Count) + " зображень або зменште кількість класів.",
                    "Недостатньо даних", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            for (int i = 1; i < images.Count; i++)
            {
                if (images[i].Width != images[0].Width || images[i].Height != images[0].Height)
                {
                    MessageBox.Show("Розмірність зображень не збігається. Натисніть «Очистити» і завантажте дані заново.",
                        "Помилка розмірності", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }

            obj = new RecognitionObj(m);
            obj.New(images);
            return true;
        }

        void BtnMatrix_Click(object sender, EventArgs e)
        {
            if (BuildMatrixY())
                txtInfo.Text = BuildStats();
        }

        string BuildStats()
        {
            int min = 255, max = 0;
            for (int m = 0; m < obj.M; m++)
                for (int j = 0; j < obj.L; j++)
                    for (int i = 0; i < obj.N; i++)
                    {
                        int v = obj.Y[m][j][i];
                        if (v < min) min = v;
                        if (v > max) max = v;
                    }

            StringBuilder sb = new StringBuilder();
            string nl = Environment.NewLine;
            sb.Append("Кількісні характеристики вхідного набору даних:" + nl);
            sb.Append("  Число класів розпізнавання M            = " + obj.M + nl);
            sb.Append("  Кількість ознак розпізнавання N         = " + obj.N + "  (ширина зображення)" + nl);
            sb.Append("  Кількість реалізацій одного класу n     = " + obj.L + "  (висота зображення)" + nl);
            sb.Append("  Загальна кількість реалізацій (M·n)     = " + (obj.M * obj.L) + nl);
            sb.Append("  Розмірність навчальної матриці Y        = " + obj.M + " × " + obj.L + " × " + obj.N + nl);
            sb.Append("  Діапазон яскравості пікселів            = " + min + " ... " + max + nl);
            return sb.ToString();
        }

        // ---------------------------------------------------------
        // lab 13: corridor, binary matrices, binary etalon vectors
        // ---------------------------------------------------------
        void BtnBinary_Click(object sender, EventArgs e)
        {
            if (obj == null && !BuildMatrixY())
                return;

            int baseIdx = cmbBase.SelectedIndex;
            int delta = (int)nudDelta.Value;

            obj.BuildCorridor(baseIdx, delta);   // steps 2-5
            obj.BuildBinary();                   // step 6, rule {1}
            obj.BuildEtalons();                  // step 7, rule {2}

            ShowBinaryResults();
        }

        void ShowBinaryResults()
        {
            foreach (Bitmap b in resultBitmaps) b.Dispose();
            resultBitmaps.Clear();
            panelBinary.Controls.Clear();

            for (int m = 0; m < obj.M; m++)
            {
                Panel card = new Panel();
                card.Size = new Size(350, 280);
                card.Margin = new Padding(6);

                Label title = new Label();
                title.Location = new Point(0, 0);
                title.Size = new Size(340, 20);
                title.Text = "Клас " + (m + 1) + ": " + obj.Name[m] + (m == obj.Base ? "  (базовий)" : "");

                Bitmap bin = ImageTools.BinaryImage(obj.X[m], obj.N, obj.L);
                Bitmap binScaled = ImageTools.ScaleNN(bin, 160, 160);
                bin.Dispose();
                Bitmap bar = ImageTools.Barcode(obj.EV[m], 330, 36);
                resultBitmaps.Add(binScaled);
                resultBitmaps.Add(bar);

                PictureBox pbImg = new PictureBox();
                pbImg.Location = new Point(0, 22);
                pbImg.Size = new Size(170, 170);
                pbImg.BorderStyle = BorderStyle.FixedSingle;
                pbImg.SizeMode = PictureBoxSizeMode.CenterImage;
                pbImg.Image = images[m].Preview;

                PictureBox pbBin = new PictureBox();
                pbBin.Location = new Point(175, 22);
                pbBin.Size = new Size(170, 170);
                pbBin.BorderStyle = BorderStyle.FixedSingle;
                pbBin.SizeMode = PictureBoxSizeMode.CenterImage;
                pbBin.Image = binScaled;

                Label c1 = new Label();
                c1.Location = new Point(0, 194);
                c1.Size = new Size(170, 18);
                c1.Text = "Вхідне зображення";

                Label c2 = new Label();
                c2.Location = new Point(175, 194);
                c2.Size = new Size(170, 18);
                c2.Text = "Бінарна матриця";

                PictureBox pbEv = new PictureBox();
                pbEv.Location = new Point(0, 216);
                pbEv.Size = new Size(345, 40);
                pbEv.BorderStyle = BorderStyle.FixedSingle;
                pbEv.SizeMode = PictureBoxSizeMode.CenterImage;
                pbEv.Image = bar;

                Label c3 = new Label();
                c3.Location = new Point(0, 258);
                c3.Size = new Size(345, 18);
                c3.Text = "Еталонний вектор (чорне = 1, біле = 0)";

                card.Controls.Add(title);
                card.Controls.Add(pbImg);
                card.Controls.Add(pbBin);
                card.Controls.Add(c1);
                card.Controls.Add(c2);
                card.Controls.Add(pbEv);
                card.Controls.Add(c3);
                panelBinary.Controls.Add(card);
            }

            corridor.Mid = obj.Mid;
            corridor.Up = obj.VD;
            corridor.Low = obj.ND;
            corridor.Invalidate();

            // text report
            StringBuilder sb = new StringBuilder();
            string nl = Environment.NewLine;
            sb.Append(BuildStats());
            sb.Append(nl + "Система контрольних допусків:" + nl);
            sb.Append("  Базовий клас: " + (obj.Base + 1) + " (" + obj.Name[obj.Base] + ")" + nl);
            sb.Append("  Крок δ = " + obj.StepKD + nl);
            int show = Math.Min(obj.N, 5);
            for (int i = 0; i < show; i++)
            {
                sb.Append("  ознака " + (i + 1) + ": нижній допуск = " + obj.ND[i].ToString("F1") +
                          ", мат. сподівання = " + obj.Mid[i].ToString("F1") +
                          ", верхній допуск = " + obj.VD[i].ToString("F1") + nl);
            }

            sb.Append(nl + "Бінарні матриці та еталонні вектори:" + nl);
            for (int m = 0; m < obj.M; m++)
            {
                long ones = 0;
                for (int j = 0; j < obj.L; j++)
                    for (int i = 0; i < obj.N; i++)
                        ones += obj.X[m][j][i];
                double pct = 100.0 * ones / ((double)obj.L * obj.N);

                int ev = 0;
                for (int i = 0; i < obj.N; i++)
                    ev += obj.EV[m][i];

                sb.Append("  Клас " + (m + 1) + ": одиниць у бінарній матриці = " + ones + " (" + pct.ToString("F1") +
                          " %), одиниць в еталонному векторі = " + ev + " з " + obj.N + nl);
            }

            int len = Math.Min(obj.N, 64);
            sb.Append(nl + "Еталонні вектори (перші " + len + " компонент):" + nl);
            for (int m = 0; m < obj.M; m++)
            {
                StringBuilder v = new StringBuilder();
                for (int i = 0; i < len; i++)
                    v.Append(obj.EV[m][i]);
                sb.Append("  Клас " + (m + 1) + ": " + v.ToString() + nl);
            }

            txtInfo.Text = sb.ToString();
            tabs.SelectedTab = tabBinary;
        }

        // ---------------------------------------------------------
        // helpers of the window
        // ---------------------------------------------------------
        void ResetResults()
        {
            obj = null;
            foreach (Bitmap b in resultBitmaps) b.Dispose();
            resultBitmaps.Clear();
            panelBinary.Controls.Clear();
            corridor.Mid = null;
            corridor.Up = null;
            corridor.Low = null;
            corridor.Invalidate();
        }

        void RefreshBaseCombo()
        {
            int m = (int)nudClasses.Value;
            int sel = cmbBase.SelectedIndex;
            cmbBase.Items.Clear();
            for (int i = 0; i < m; i++)
                cmbBase.Items.Add((i + 1).ToString());
            cmbBase.SelectedIndex = (sel >= 0 && sel < m) ? sel : 0;
        }

        void RefreshCards()
        {
            panelImages.Controls.Clear();
            int m = (int)nudClasses.Value;
            for (int i = 0; i < m; i++)
            {
                Panel card = new Panel();
                card.Size = new Size(172, 225);
                card.Margin = new Padding(6);

                PictureBox pb = new PictureBox();
                pb.Location = new Point(0, 0);
                pb.Size = new Size(170, 170);
                pb.SizeMode = PictureBoxSizeMode.CenterImage;
                pb.BorderStyle = BorderStyle.FixedSingle;

                Label cap = new Label();
                cap.Location = new Point(0, 175);
                cap.Size = new Size(170, 45);

                if (i < images.Count)
                {
                    pb.Image = images[i].Preview;
                    cap.Text = "Клас " + (i + 1) + ": " + images[i].Name + "\n" +
                               "Розмір: " + images[i].Width + " × " + images[i].Height;
                }
                else
                {
                    pb.BackColor = Color.WhiteSmoke;
                    cap.Text = "Клас " + (i + 1) + ": не завантажено";
                }

                card.Controls.Add(pb);
                card.Controls.Add(cap);
                panelImages.Controls.Add(card);
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}