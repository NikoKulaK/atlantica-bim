using System;
using System.Collections.Generic;
using System.Linq;
using Atlantica.Bim;

class GridTest
{
    static List<double[]> Rect(double x1,double y1,double x2,double y2)
    { return new List<double[]>{new[]{x1,y1},new[]{x2,y1},new[]{x2,y2},new[]{x1,y2}}; }
    static void Check(bool good,string name)
    {if(!good)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
    static List<double[]> Points(params List<double[]>[] loops)
    {return GridPlan.Points(loops.ToList(),800,400,50,400,200,100000);}
    static void Main()
    {
        var slab=Rect(0,0,4000,3000);
        var points=Points(slab);
        Check(points.Count>0,"rectangular slab");
        Check(points.All(p=>p[0]>=250-1e-6 && p[0]<=3750+1e-6 && p[1]>=150-1e-6 && p[1]<=2850+1e-6),"footprint and edge margin");
        var hole=Rect(1500,1000,2500,2000);
        var withHole=Points(slab,hole);
        Check(withHole.Count<points.Count,"hole exclusion");
        Check(withHole.All(p=>p[0]+250<=1500+1e-6||p[0]-250>=2500-1e-6||p[1]+150<=1000+1e-6||p[1]-150>=2000-1e-6),"hole margin");
        hole.Reverse();slab.Reverse();
        Check(withHole.Count==Points(hole,slab).Count,"winding and loop order");
        Check(Points(Rect(0,0,100,100)).Count==0,"too small");
        bool reject=false;
        try{GridPlan.Points(new List<List<double[]>>{slab},0,0,50,400,200,100000);}catch(ArgumentOutOfRangeException){reject=true;}
        Check(reject,"invalid pitch");
        reject=false;
        try{GridPlan.Points(new List<List<double[]>>{slab},100,0,50,400,200,100000);}catch(InvalidOperationException){reject=true;}
        Check(reject,"overlapping footprint");
        Console.WriteLine("All 8 geometry checks passed.");
    }
}
