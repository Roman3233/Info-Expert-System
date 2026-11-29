using System;

namespace RecognitionSystem
{
    enum CriterionKind
    {
        Shannon,    // entropy criterion of Shannon
        Kullback    // information measure of Kullback
    }

    // Criteria of functional efficiency (KFE) as functions of the accuracy
    // characteristics: D1 - first reliability, alpha - error of the first kind,
    // beta - error of the second kind, D2 - second reliability.
    static class Criteria
    {
        // p * log2(p), with 0 * log2(0) = 0
        static double PLog2P(double p)
        {
            if (p <= 0) return 0;
            return p * Math.Log(p, 2);
        }

        // Shannon (entropy) criterion for a two-alternative decision and equiprobable hypotheses:
        // E = 1 + 1/2 * ( a/(a+D2)*log2(a/(a+D2)) + D2/(a+D2)*log2(D2/(a+D2))
        //               + D1/(D1+b)*log2(D1/(D1+b)) + b/(D1+b)*log2(b/(D1+b)) )
        public static double Shannon(double d1, double alpha, double beta, double d2)
        {
            double s1 = alpha + d2;
            double s2 = d1 + beta;
            double t = 0;
            if (s1 > 0)
                t += PLog2P(alpha / s1) + PLog2P(d2 / s1);
            if (s2 > 0)
                t += PLog2P(d1 / s2) + PLog2P(beta / s2);
            return 1.0 + 0.5 * t;
        }

        // Kullback criterion (full form):
        // J = 0.5 * log2((D1+D2)/(a+b)) * ((D1+D2) - (a+b))
        //   = log2((2-(a+b))/(a+b)) * (1-(a+b))
        // To avoid division by zero (and log of zero) the sums are limited from below by eps = 0.5 / n,
        // that is half of the smallest nonzero value of a+b.
        public static double Kullback(double alpha, double beta, int n)
        {
            double eps = 0.5 / n;
            double s = alpha + beta;
            double num = Math.Max(2.0 - s, eps);
            double den = Math.Max(s, eps);
            return Math.Log(num / den, 2) * (1.0 - s);
        }
    }
}