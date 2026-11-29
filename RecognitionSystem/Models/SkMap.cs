using System;
using System.Collections.Generic;

namespace RecognitionSystem
{
    // One realization on the map
    class MapPoint
    {
        public double X;
        public double Y;
        public bool OfCurrent;   // true - realization of the current class, false - of the neighbour
        public int Index;        // number of the realization in its class (0-based)
    }

    class SkMapData
    {
        public int Current;      // index of the current class
        public int Neighbor;     // index of the nearest neighbour class
        public int Dc;           // code distance between the centers
        public int RadiusCur;    // optimal radius of the current class container (0 - not drawn)
        public int RadiusNb;     // optimal radius of the neighbour class container (0 - not drawn)
        public List<MapPoint> Points = new List<MapPoint>();
    }

    // Module SK_MAP: coordinates of the realizations relative to two centers.
    // The center of the current class is in the point (0; 0), the center of the
    // neighbour class is in the point (Dc; 0), both on the horizontal line.
    // Only the arrays SK and SK_PARA are used.
    static class SkMap
    {
        public static SkMapData Compute(RecognitionObj o, int cur)
        {
            SkMapData data = new SkMapData();
            data.Current = cur;
            data.Neighbor = o.PARA[cur];
            data.Dc = o.CenterDist[cur];

            // lab 15: optimal radii of the containers (if they have been calculated)
            if (o.DO != null)
            {
                if (o.OptFound[cur]) data.RadiusCur = o.DO[cur];
                if (o.OptFound[data.Neighbor]) data.RadiusNb = o.DO[data.Neighbor];
            }

            int[] own = o.SK[cur][0];          // current center -> current realizations
            int[] ownToPair = o.SKPara[cur][1];// neighbour center -> current realizations
            int[] pairToCur = o.SK[cur][1];    // current center -> neighbour realizations
            int[] pairOwn = o.SKPara[cur][0];  // neighbour center -> neighbour realizations

            for (int j = 0; j < o.L; j++)
            {
                // realization of the current class: above the line (sign +1)
                MapPoint a = new MapPoint();
                a.OfCurrent = true;
                a.Index = j;
                Place(own[j], ownToPair[j], data.Dc, +1, out a.X, out a.Y);
                data.Points.Add(a);

                // realization of the neighbour class: below the line (sign -1)
                MapPoint b = new MapPoint();
                b.OfCurrent = false;
                b.Index = j;
                Place(pairToCur[j], pairOwn[j], data.Dc, -1, out b.X, out b.Y);
                data.Points.Add(b);
            }
            return data;
        }

        // dl - distance to the left center, dr - distance to the right center,
        // dc - distance between the centers. Triangle with sides dl, dr, dc:
        //   x = (dl^2 - dr^2 + dc^2) / (2 * dc)
        //   y = sign * sqrt(dl^2 - x^2)
        // The sign solves the ambiguity of the vertical coordinate (the triangle
        // can be placed above or below the line).
        static void Place(int dl, int dr, int dc, int sign, out double x, out double y)
        {
            if (dc == 0)
            {
                // centers coincide, only the distance to them is known
                x = 0;
                y = sign * dl;
                return;
            }
            x = ((double)dl * dl - (double)dr * dr + (double)dc * dc) / (2.0 * dc);
            double h2 = (double)dl * dl - x * x;
            y = sign * Math.Sqrt(Math.Max(0, h2));
        }
    }
}