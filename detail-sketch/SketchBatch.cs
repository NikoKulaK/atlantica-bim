using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using Atlantica.Bim;

class SketchBatch
{
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static readonly string Header="mark;shape;bar_diameter_mm;width_mm;height_mm;upper_mm;tail_mm;left_height_mm;right_height_mm;left_tail_mm;right_tail_mm;axis_radius_1_mm;axis_radius_2_mm;declared_length_mm;quantity";
    static double Num(string[] a,int i)
    {
        double v;
        if(!Double.TryParse(a[i],NumberStyles.Float,Inv,out v)||Double.IsNaN(v)||Double.IsInfinity(v)||v<=0)throw new FormatException("Invalid positive number in column "+(i+1));
        return v;
    }
    static string N(double x){return x.ToString("0.##",Inv);}
    static string E(string x){return WebUtility.HtmlEncode(x);}
    sealed class Row
    {
        public string Mark,Shape,Labels;public double Dia,Length;public int Qty;public Action<string> Draw;
    }
    static Row Parse(string line)
    {
        var a=line.Split(';');if(a.Length!=15||!Regex.IsMatch(a[0],@"^[A-Za-z0-9][A-Za-z0-9_-]{0,39}$"))throw new FormatException("Expected 15 fields and a simple mark.");
        var r=new Row{Mark=a[0],Shape=a[1],Dia=Num(a,2),Length=Num(a,13)};
        if(!Int32.TryParse(a[14],NumberStyles.None,Inv,out r.Qty)||r.Qty<=0)throw new FormatException("Quantity must be a positive integer.");
        double ar1=Num(a,11);string f1=DetailSketch.Former(ar1,r.Dia,true);
        switch(r.Shape){
            case "L":{double w=Num(a,3),h=Num(a,4);r.Labels=f1;r.Draw=p=>DetailSketch.DrawL(w,h,r.Dia,ar1,p);break;}
            case "U":{double w=Num(a,3),h=Num(a,4),u=Num(a,5),ar2=Num(a,12);r.Labels=f1+" / "+DetailSketch.Former(ar2,r.Dia,true);r.Draw=p=>DetailSketch.DrawU(h,w,u,r.Dia,ar1,ar2,p);break;}
            case "PIN180":{double w=Num(a,3),h1=Num(a,7),h2=Num(a,8),t1=Num(a,9),t2=Num(a,10);r.Labels=DetailSketch.Former(ar1,r.Dia,false);r.Draw=p=>DetailSketch.DrawPin180(h1,h2,w,t1,t2,r.Dia,ar1,p);break;}
            case "TIE135":{double w=Num(a,3),h=Num(a,4),t=Num(a,6),ar2=Num(a,12);r.Labels=f1+" / "+DetailSketch.Former(ar2,r.Dia,false);r.Draw=p=>DetailSketch.DrawTie135(w,h,t,r.Dia,ar1,ar2,p);break;}
            default:throw new FormatException("Unsupported shape: "+r.Shape);
        }
        return r;
    }
    static int Main(string[] args)
    {
        try{
            if(args.Length!=2)throw new ArgumentException("Usage: SketchBatch.exe input.csv NEW-output-directory");
            string dest=Path.GetFullPath(args[1]);
            if(Directory.Exists(dest)||File.Exists(dest))throw new IOException("Output directory must not already exist.");
            string[] lines=File.ReadAllLines(args[0],Encoding.UTF8);
            if(lines.Length<2||lines[0]!=Header)throw new FormatException("Input header must match example.csv.");
            Row[] rows=lines.Skip(1).Where(l=>!String.IsNullOrWhiteSpace(l)).Select(Parse).ToArray();
            if(rows.Length==0||rows.Length>500||rows.Select(r=>r.Mark).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=rows.Length)throw new FormatException("Expected 1–500 unique marks.");
            Directory.CreateDirectory(dest);
            var csv=new StringBuilder("mark;shape;diameter_mm;declared_length_mm;quantity;bend_labels;sketch\n");
            var html=new StringBuilder("<!doctype html><meta charset=utf-8><title>Atlantica BIM – Detail schedule preview</title><style>body{font-family:Arial,sans-serif;margin:32px;color:#152534}h1{font-size:30px}table{border-collapse:collapse;width:100%}td,th{border:1px solid #8796a2;padding:10px;text-align:center}th{background:#e8eff2}img{width:320px;height:auto}small{color:#485866}</style><h1>Atlantica BIM · Detail schedule preview</h1><p>Non-scale diagrams. Declared lengths and quantities from the input; not calculated or verified against a Revit model.</p><table><tr><th>Mark</th><th>Shape</th><th>Ø mm</th><th>Declared length mm</th><th>Qty</th><th>Bends</th><th>Sketch</th></tr>");
            foreach(var r in rows){
                string img=r.Mark+".png";r.Draw(Path.Combine(dest,img));
                csv.AppendLine(String.Join(";",new[]{r.Mark,r.Shape,N(r.Dia),N(r.Length),r.Qty.ToString(Inv),r.Labels,img}));
                html.Append("<tr><td>"+E(r.Mark)+"</td><td>"+E(r.Shape)+"</td><td>"+N(r.Dia)+"</td><td>"+N(r.Length)+"</td><td>"+r.Qty+"</td><td>"+E(r.Labels)+"</td><td><img alt=\""+E(r.Shape)+"\" src=\""+E(img)+"\"></td></tr>");
            }
            html.Append("</table><p><small>Synthetic or engineer-supplied data only. No structural design, fabrication approval, normative mass or native Revit schedule is produced.</small></p>");
            File.WriteAllText(Path.Combine(dest,"schedule.csv"),csv.ToString(),new UTF8Encoding(true));
            File.WriteAllText(Path.Combine(dest,"schedule.html"),html.ToString(),new UTF8Encoding(false));
            Console.WriteLine("Generated "+rows.Length+" detail sketches and a preview table.");return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}