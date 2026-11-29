using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace RecognitionSystem
{
    class MainForm : Form
    {
        NumericUpDown nudClasses, nudDelta;
        ComboBox cmbBase, cmbCurrent, cmbCriterion;
        Button btnLoad, btnMatrix, btnBinary, btnSK, btnOpt, btnClear;
        TabControl tabs;
        TabPage tabInput, tabBinary, tabCorridor, tabMap, tabCrit;
        FlowLayoutPanel panelImages, panelBinary;
        CorridorPanel corridor;
        SkMapPanel skMap;
        CriterionPanel critPanel;
        TextBox txtInfo;

        List<LoadedImage> images = new List<LoadedImage>();
        List<Bitmap> resultBitmaps = new List<Bitmap>();
        RecognitionObj obj;
        bool updating = false;

        public MainForm()
        {
            Text = "Система розпізнавання: матриця, бінарні вектори, кодові відстані, оптимізація радіусів";
            ClientSize = new Size(1000, 730);
            StartPosition = FormStartPosition.CenterScreen;

            // ---------- row 1: loading of images (lab 12)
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

            // ---------- row 2: parameters of the binary matrix (lab 13)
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

            // ---------- row 3: code distances (lab 14)
            AddLabel("Поточний клас:", 12, 89);
            cmbCurrent = new ComboBox();
            cmbCurrent.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCurrent.Location = new Point(120, 85);
            cmbCurrent.Width = 60;
            cmbCurrent.SelectedIndexChanged += CmbCurrent_SelectedIndexChanged;
            Controls.Add(cmbCurrent);

            btnSK = AddButton("Сформувати SK, SK_PARA та SK_MAP", 200, 82, 280, BtnSK_Click);

            // ---------- row 3: optimization of the radii (lab 15)
            AddLabel("Критерій:", 500, 89);
            cmbCriterion = new ComboBox();
            cmbCriterion.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCriterion.Location = new Point(565, 85);
            cmbCriterion.Width = 110;
            cmbCriterion.Items.Add("Шеннона");
            cmbCriterion.Items.Add("Кульбака");
            cmbCriterion.SelectedIndex = 0;
            Controls.Add(cmbCriterion);

            btnOpt = AddButton("Оптимізувати радіуси контейнерів", 690, 82, 270, BtnOpt_Click);

            // ---------- tabs
            tabs = new TabControl();
            tabs.Location = new Point(12, 120);
            tabs.Size = new Size(976, 380);
            tabs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            tabInput = new TabPage("Вхідні зображення");
            tabBinary = new TabPage("Бінарні матриці та еталонні вектори");
            tabCorridor = new TabPage("Коридор контрольних допусків");
            tabMap = new TabPage("SK_MAP");
            tabCrit = new TabPage("КФЕ від радіуса");
            tabs.TabPages.Add(tabInput);
            tabs.TabPages.Add(tabBinary);
            tabs.TabPages.Add(tabCorridor);
            tabs.TabPages.Add(tabMap);
            tabs.TabPages.Add(tabCrit);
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

            skMap = new SkMapPanel();
            skMap.Dock = DockStyle.Fill;
            tabMap.Controls.Add(skMap);

            critPanel = new CriterionPanel();
            critPanel.Dock = DockStyle.Fill;
            tabCrit.Controls.Add(critPanel);

            // ---------- information box
            txtInfo = new TextBox();
            txtInfo.Location = new Point(12, 508);
            txtInfo.Size = new Size(976, 212);
            txtInfo.Multiline = true;
            txtInfo.ReadOnly = true;
            txtInfo.ScrollBars = ScrollBars.Vertical;
            txtInfo.Font = new Font("Consolas", 9.5f);
            txtInfo.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(txtInfo);

            RefreshCards();
            RefreshCombos();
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
        // number of classes, loading, clearing (lab 12)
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
            RefreshCombos();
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
                    "Завантажте ще " + (m - images.Count) + " зображень або зменшіть кількість класів.",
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

            obj.BuildCorridor(baseIdx, delta);
            obj.BuildBinary();
            obj.BuildEtalons();

            skMap.Data = null;      // old SK data are not valid any more
            skMap.Invalidate();
            critPanel.Values = null;
            critPanel.Invalidate();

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
        // lab 14: arrays SK, SK_PARA and the module SK_MAP
        // ---------------------------------------------------------
        void BtnSK_Click(object sender, EventArgs e)
        {
            if (obj == null || obj.EV == null)
            {
                MessageBox.Show(
                    "Кодові відстані обчислюються за бінарними матрицями та еталонними векторами.\n" +
                    "Спочатку натисніть «Побудувати бінарні матриці та еталонні вектори».",
                    "Недостатньо даних", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (obj.M < 2)
            {
                MessageBox.Show(
                    "Для пошуку найближчого сусіднього класу потрібно щонайменше два класи (M ≥ 2).",
                    "Недостатньо класів", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            obj.BuildSK();
            critPanel.Values = null;
            critPanel.Invalidate();
            ShowSK();
            tabs.SelectedTab = tabMap;
        }

        void CmbCurrent_SelectedIndexChanged(object sender, EventArgs e)
        {
            // the user changed the current class after SK has been built - refresh the view
            if (obj != null && obj.SK != null && cmbCurrent.SelectedIndex >= 0)
            {
                ShowSK();
                if (obj.DO != null)
                    ShowCriterion();
            }
        }

        void ShowSK()
        {
            int cur = cmbCurrent.SelectedIndex;
            if (cur < 0 || cur >= obj.M) cur = 0;

            SkMapData data = SkMap.Compute(obj, cur);
            skMap.Names = obj.Name;
            skMap.Data = data;
            skMap.Invalidate();

            int p = obj.PARA[cur];
            string nl = Environment.NewLine;
            StringBuilder sb = new StringBuilder();

            if (obj.DO != null)
                AppendOptimization(sb, nl);

            sb.Append("Найближчі сусідні класи (за кодовою відстанню між центрами):" + nl);
            for (int m = 0; m < obj.M; m++)
            {
                sb.Append("  Клас " + (m + 1) + " (" + obj.Name[m] + ") -> клас " + (obj.PARA[m] + 1) +
                          " (" + obj.Name[obj.PARA[m]] + "), d = " + obj.CenterDist[m] + nl);
            }

            sb.Append(nl + "Поточний клас: " + (cur + 1) + " (" + obj.Name[cur] + "), найближчий сусід: " +
                      (p + 1) + " (" + obj.Name[p] + "), d = " + obj.CenterDist[cur] + nl);
            sb.Append("Кожен масив має n = " + obj.L + " елементів (за кількістю реалізацій)." + nl + nl);

            sb.Append("SK[1]      центр класу " + (cur + 1) + " -> реалізації класу " + (cur + 1) + nl);
            sb.Append("  " + Stat(obj.SK[cur][0]) + nl);
            sb.Append("  " + Head(obj.SK[cur][0], 30) + nl);
            sb.Append("SK[2]      центр класу " + (cur + 1) + " -> реалізації класу " + (p + 1) + nl);
            sb.Append("  " + Stat(obj.SK[cur][1]) + nl);
            sb.Append("  " + Head(obj.SK[cur][1], 30) + nl);
            sb.Append("SK_PARA[1] центр класу " + (p + 1) + " -> реалізації класу " + (p + 1) + nl);
            sb.Append("  " + Stat(obj.SKPara[cur][0]) + nl);
            sb.Append("  " + Head(obj.SKPara[cur][0], 30) + nl);
            sb.Append("SK_PARA[2] центр класу " + (p + 1) + " -> реалізації класу " + (cur + 1) + nl);
            sb.Append("  " + Stat(obj.SKPara[cur][1]) + nl);
            sb.Append("  " + Head(obj.SKPara[cur][1], 30) + nl);

            txtInfo.Text = sb.ToString();
        }

        // ---------------------------------------------------------
        // lab 15: optimization of the container radii
        // ---------------------------------------------------------
        void BtnOpt_Click(object sender, EventArgs e)
        {
            if (obj == null || obj.SK == null)
            {
                MessageBox.Show(
                    "Радіуси оптимізуються за масивами кодових відстаней SK.\n" +
                    "Спочатку натисніть «Сформувати SK, SK_PARA та SK_MAP».",
                    "Недостатньо даних", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            CriterionKind kind = (cmbCriterion.SelectedIndex == 1) ? CriterionKind.Kullback : CriterionKind.Shannon;
            obj.Optimize(kind);
            ShowSK();               // text, SK_MAP with the containers
            ShowCriterion();        // graph of the criterion

            tabs.SelectedTab = tabCrit;

            int missing = 0;
            for (int m = 0; m < obj.M; m++)
                if (!obj.OptFound[m]) missing++;
            if (missing > 0)
            {
                MessageBox.Show(
                    "Для класів без оптимального радіуса (" + missing + " з " + obj.M + ") робоча область порожня: " +
                    "за жодного радіуса не виконується умова D1 > β.\n" +
                    "Класи занадто схожі за бінарними еталонами. Спробуйте змінити крок δ або базовий клас " +
                    "та побудувати бінарні матриці заново.",
                    "Оптимальний радіус не знайдено", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        void ShowCriterion()
        {
            int cur = cmbCurrent.SelectedIndex;
            if (cur < 0 || cur >= obj.M) cur = 0;

            critPanel.Values = obj.Curve[cur];
            critPanel.Work = obj.CurveWork[cur];
            critPanel.Optimal = obj.OptFound[cur] ? obj.DO[cur] : 0;
            string crit = (obj.Criterion == CriterionKind.Shannon) ? "за Шенноном" : "за Кульбаком";
            critPanel.Title = "Критерій функціональної ефективності " + crit + ", клас " + (cur + 1) +
                              " (" + obj.Name[cur] + "), найближчий сусід — клас " + (obj.PARA[cur] + 1);
            critPanel.YLabel = (obj.Criterion == CriterionKind.Shannon) ? "E (Шеннон)" : "J (Кульбак)";
            critPanel.Invalidate();
        }

        void AppendOptimization(StringBuilder sb, string nl)
        {
            string crit = (obj.Criterion == CriterionKind.Shannon) ? "Шеннона" : "Кульбака";
            sb.Append("Оптимальні радіуси контейнерів (критерій " + crit + ", робоча область D1 > β):" + nl);
            sb.Append(string.Format("{0,5} {1,6} {2,4} {3,4} {4,4} {5,7} {6,6} {7,6} {8,6} {9,6}",
                "Клас", "Сусід", "DO", "K1", "K2", "EM", "α", "β", "D1", "D2") + nl);
            for (int m = 0; m < obj.M; m++)
            {
                if (obj.OptFound[m])
                {
                    sb.Append(string.Format("{0,5} {1,6} {2,4} {3,4} {4,4} {5,7} {6,6} {7,6} {8,6} {9,6}",
                        m + 1, obj.PARA[m] + 1, obj.DO[m], obj.K1[m], obj.K2[m],
                        obj.EM[m].ToString("F3"), obj.A[m].ToString("F3"), obj.B[m].ToString("F3"),
                        obj.D1[m].ToString("F3"), obj.D2[m].ToString("F3")) + nl);
                }
                else
                {
                    sb.Append(string.Format("{0,5} {1,6}   робоча область порожня", m + 1, obj.PARA[m] + 1) + nl);
                }
            }
            sb.Append("(n = " + obj.L + " реалізацій; K1, K2 — кількість своїх і чужих реалізацій у контейнері)" + nl + nl);
        }

        static string Head(int[] a, int cnt)
        {
            int n = Math.Min(cnt, a.Length);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(a[i]);
            }
            if (a.Length > n) sb.Append(" ...");
            return sb.ToString();
        }

        static string Stat(int[] a)
        {
            int min = int.MaxValue, max = int.MinValue;
            double sum = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] < min) min = a[i];
                if (a[i] > max) max = a[i];
                sum += a[i];
            }
            return "min = " + min + ", середнє = " + (sum / a.Length).ToString("F1") + ", max = " + max;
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
            skMap.Data = null;
            skMap.Invalidate();
            critPanel.Values = null;
            critPanel.Invalidate();
        }

        void RefreshCombos()
        {
            int m = (int)nudClasses.Value;
            FillCombo(cmbBase, m);
            FillCombo(cmbCurrent, m);
        }

        static void FillCombo(ComboBox cmb, int m)
        {
            int sel = cmb.SelectedIndex;
            cmb.Items.Clear();
            for (int i = 0; i < m; i++)
                cmb.Items.Add((i + 1).ToString());
            cmb.SelectedIndex = (sel >= 0 && sel < m) ? sel : 0;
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
}