using System.Collections.Generic;

namespace RecognitionSystem
{
    // Data structure of the recognition system
    // (translation of trecognition_obj from the lab description)
    class RecognitionObj
    {
        // ---- main block
        public int M;               // number of recognition classes
        public int N;               // number of features (image width)
        public int L;               // number of realizations (image height)
        public int[][][] Y;         // training matrix [class][realization][feature]
        public int[][][] X;         // binary training matrix (same indices)
        public int StepKD;          // step of the control-tolerance corridor (delta)
        public double[] Mid;        // etalon vector of the base class
        public double[] VD, ND;     // upper and lower tolerances
        public int Base;            // index of the base class
        public int[][] EV;          // binary etalon vectors (centers of classes)
        public int[] PARA;          // nearest neighbour class of every class
        public int[] CenterDist;    // code distance between the center of a class and its neighbour

        // ---- lab 14: arrays of code distances (for every class m)
        // SK[m][0][j]     : center of class m   -> j-th realization of class m
        // SK[m][1][j]     : center of class m   -> j-th realization of the neighbour class PARA[m]
        public int[][][] SK;
        // SKPara[m][0][j] : center of PARA[m]   -> j-th realization of PARA[m]
        // SKPara[m][1][j] : center of PARA[m]   -> j-th realization of class m
        public int[][][] SKPara;

        // ---- interface block
        public string[] Name;       // class names
        public string[] Path;       // paths to images
        public bool IsTeached;      // true after training

        // ---- lab 15: optimization of the container radii
        public CriterionKind Criterion;  // criterion used for the optimization
        public int[] DO;            // optimal radius of the container of every class (0 - not found)
        public bool[] OptFound;     // true if the working area contains at least one radius
        public int[] K1, K2;        // numbers of own / neighbour realizations inside the optimal container
        public double[] EM;         // value of the criterion at the optimal radius
        public double[] A;          // alpha  (error of the first kind)
        public double[] B;          // beta   (error of the second kind)
        public double[] D1;         // first reliability
        public double[] D2;         // second reliability
        public double[][] Curve;    // criterion as a function of the radius: [class][radius - 1]
        public bool[][] CurveWork;  // true if the radius belongs to the working area
        public double[] FP;

        public RecognitionObj(int m)
        {
            M = m;
            Name = new string[m];
            Path = new string[m];
            IsTeached = false;
        }

        // ------------------------------------------------------------
        // Lab 12: training matrix Y.
        // Every row of an image is a realization, every column is a feature.
        // ------------------------------------------------------------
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

        // ------------------------------------------------------------
        // Lab 13: etalon vector of the base class and control tolerances
        //   lower = mid - delta,   upper = mid + delta
        // ------------------------------------------------------------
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
            SK = null;
            SKPara = null;
            DO = null;
            OptFound = null;
            Curve = null;
        }

        // Lab 13, rule {1}: X = 1 if lower < Y < upper, else 0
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

        // Lab 13, rule {2}: EV = 1 if the mean of the binary column > 0.5, else 0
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

        // ------------------------------------------------------------
        // Lab 14: code (Hamming) distance between two binary vectors =
        // the number of positions in which they differ
        // ------------------------------------------------------------
        public static int CodeDistance(int[] a, int[] b)
        {
            int d = 0;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) d++;
            return d;
        }

        // Lab 14, tasks 1 and 2: nearest neighbours and arrays SK, SK_PARA.
        // Needs the binary matrices X and the etalon vectors EV (lab 13), M >= 2.
        public void BuildSK()
        {
            DO = null;
            OptFound = null;
            Curve = null;
            PARA = new int[M];
            CenterDist = new int[M];
            SK = new int[M][][];
            SKPara = new int[M][][];

            // nearest neighbour = class with the closest center (first one if equal)
            for (int m = 0; m < M; m++)
            {
                int best = -1;
                int bestD = int.MaxValue;
                for (int k = 0; k < M; k++)
                {
                    if (k == m) continue;
                    int d = CodeDistance(EV[m], EV[k]);
                    if (d < bestD)
                    {
                        bestD = d;
                        best = k;
                    }
                }
                PARA[m] = best;
                CenterDist[m] = bestD;
            }

            for (int m = 0; m < M; m++)
            {
                int p = PARA[m];

                SK[m] = new int[2][];
                SK[m][0] = new int[L];
                SK[m][1] = new int[L];
                SKPara[m] = new int[2][];
                SKPara[m][0] = new int[L];
                SKPara[m][1] = new int[L];

                for (int j = 0; j < L; j++)
                {
                    // task 1: current class m
                    SK[m][0][j] = CodeDistance(EV[m], X[m][j]);
                    SK[m][1][j] = CodeDistance(EV[m], X[p][j]);
                    // task 2: the nearest neighbour p becomes the current class
                    SKPara[m][0][j] = CodeDistance(EV[p], X[p][j]);
                    SKPara[m][1][j] = CodeDistance(EV[p], X[m][j]);
                }
            }
        }


        // ------------------------------------------------------------
        // Lab 15: sequential optimization of the container radii.
        // For every class the radius d runs from 1 to N. For every d:
        //   K1 = number of own realizations with SK[1] <= d,
        //   K2 = number of neighbour realizations with SK[2] <= d,
        //   D1 = K1 / n,  alpha = 1 - D1,  beta = K2 / n,  D2 = 1 - beta.
        // The criterion is calculated for every d; the optimal radius is the
        // one with the maximal value inside the working area (D1 > beta).
        // ------------------------------------------------------------
        public void Optimize(CriterionKind kind)
        {
            Criterion = kind;
            DO = new int[M];
            OptFound = new bool[M];
            K1 = new int[M];
            K2 = new int[M];
            EM = new double[M];
            A = new double[M];
            B = new double[M];
            D1 = new double[M];
            D2 = new double[M];
            Curve = new double[M][];
            CurveWork = new bool[M][];

            int dmax = N;
            for (int m = 0; m < M; m++)
            {
                // histograms of the code distances: how many realizations have distance exactly d
                int[] h1 = new int[N + 1];
                int[] h2 = new int[N + 1];
                for (int j = 0; j < L; j++)
                {
                    h1[SK[m][0][j]]++;
                    h2[SK[m][1][j]]++;
                }

                Curve[m] = new double[dmax];
                CurveWork[m] = new bool[dmax];

                int k1 = h1[0];
                int k2 = h2[0];
                double bestE = double.NegativeInfinity;

                for (int d = 1; d <= dmax; d++)
                {
                    k1 += h1[d];
                    k2 += h2[d];

                    double d1 = (double)k1 / L;
                    double alpha = 1.0 - d1;
                    double beta = (double)k2 / L;
                    double d2 = 1.0 - beta;

                    double e = (kind == CriterionKind.Shannon)
                        ? Criteria.Shannon(d1, alpha, beta, d2)
                        : Criteria.Kullback(alpha, beta, L);
                    bool work = d1 > beta;     // working area (D1 + D2 > 1)

                    Curve[m][d - 1] = e;
                    CurveWork[m][d - 1] = work;

                    if (work && e > bestE + 1e-12)
                    {
                        bestE = e;
                        OptFound[m] = true;
                        DO[m] = d;
                        K1[m] = k1;
                        K2[m] = k2;
                        EM[m] = e;
                        A[m] = alpha;
                        B[m] = beta;
                        D1[m] = d1;
                        D2[m] = d2;
                    }
                }

                if (!OptFound[m])
                {
                    EM[m] = A[m] = B[m] = D1[m] = D2[m] = double.NaN;
                }
            }
            IsTeached = true;
        }

        // exam algorithm is not required yet
        public void Exam() { }
    }
}