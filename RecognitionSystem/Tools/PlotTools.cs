using System;

namespace RecognitionSystem
{
    static class PlotTools
    {
        // "round" step of the grid: 1, 2, 5, 10, ... times a power of ten
        public static double NiceStep(double raw)
        {
            if (raw <= 0) return 1;
            double p = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double f = raw / p;
            double nf = f < 1.5 ? 1 : (f < 3.5 ? 2 : (f < 7.5 ? 5 : 10));
            return nf * p;
        }
    }
}