using System;
using System.Drawing;
using System.IO;
using Atlantica.Bim;
class SketchTest
{
 static void Check(bool good,string name){if(!good)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 static void Main(string[] args)
 {
  Check(DetailSketch.Former(36,12,true)=="R30","inside radius derived from axis");
  Check(DetailSketch.Former(48,12,true)=="R42","second independent radius");
  Check(DetailSketch.Former(36,12,false)=="Ø60","mandrel diameter");
  bool reject=false;try{DetailSketch.Former(5,12,false);}catch(ArgumentOutOfRangeException){reject=true;}Check(reject,"reject nonpositive inside diameter");
  reject=false;try{DetailSketch.Former(Double.NaN,12,true);}catch(ArgumentOutOfRangeException){reject=true;}Check(reject,"reject NaN");
  string d=args[0];Directory.CreateDirectory(d);string a=Path.Combine(d,"u1.png"),b=Path.Combine(d,"u2.png");
  DetailSketch.DrawU(300,800,550,12,36,48,a);DetailSketch.DrawU(300,800,550,12,40,48,b);
  using(var im1=new Bitmap(a))using(var im2=new Bitmap(b)){
    Check(im1.Width==1400&&im1.Height==950,"native PNG dimensions");
    int changed=0,unrelated=0;for(int y=0;y<im1.Height;y++)for(int x=0;x<im1.Width;x++)if(im1.GetPixel(x,y)!=im2.GetPixel(x,y)){changed++;if(y>500)unrelated++;}
    Check(changed>0&&unrelated==0,"upper label changes independently of lower radius");
  }
  reject=false;try{DetailSketch.DrawU(300,800,550,12,36,48,a);}catch(IOException){reject=true;}Check(reject,"no output overwrite");
 }
}