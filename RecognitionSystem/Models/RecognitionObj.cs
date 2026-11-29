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
        public int[] D;             // optimal radii of classes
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

        // ---- optimization block (for the next labs)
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

        // training and exam algorithms are not required yet
        public void Teach() { IsTeached = true; }
        public void Exam() { }
    }
}