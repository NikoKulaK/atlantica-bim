using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using G = System.Drawing;
using C = System.Globalization.CultureInfo;

namespace Atlantica.Bim
{
    // Extracted from the author's earlier non-scale dimensioned sketch renderer.
    // Geometry parameters are explicitly supplied in mm. No Revit family/parameter names are required.
    public static class DetailSketch
    {
        static string Mm(double value)
        {
            if(double.IsNaN(value)||double.IsInfinity(value)||value<=0) throw new ArgumentOutOfRangeException("value","A finite positive dimension in mm is required.");
            return value.ToString("0.##",C.InvariantCulture);
        }
        public static string Former(double axisRadius,double barDiameter,bool asRadius)
        {
            Mm(axisRadius);Mm(barDiameter);
            double diameter=2*axisRadius-barDiameter;
            return (asRadius?"R":"Ø")+Mm(asRadius?diameter/2:diameter);
        }
        static void Save(string file,Action<Diagram> render)
        {
            if(String.IsNullOrWhiteSpace(file)||!String.Equals(Path.GetExtension(file),".png",StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Output must be a .png file.");
            using(var bitmap=new G.Bitmap(1400,950))
            {
                using(var sketch=new Diagram(bitmap))render(sketch);
                // CreateNew avoids overwriting a source image or another result.
                using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write))bitmap.Save(stream,G.Imaging.ImageFormat.Png);
            }
        }
        public static void DrawL(double width,double height,double barDiameter,double axisRadius,string file)
        { string w=Mm(width),h=Mm(height),r=Former(axisRadius,barDiameter,true);Save(file,d=>d.L(w,h,r)); }
        public static void DrawU(double height,double lower,double upper,double barDiameter,double upperAxisRadius,double lowerAxisRadius,string file)
        { string h=Mm(height),l=Mm(lower),u=Mm(upper),r1=Former(upperAxisRadius,barDiameter,true),r2=Former(lowerAxisRadius,barDiameter,true);Save(file,d=>d.U(h,l,u,r1,r2)); }
        public static void DrawPin180(double leftHeight,double rightHeight,double width,double leftTail,double rightTail,double barDiameter,double axisRadius,string file)
        { string h1=Mm(leftHeight),h2=Mm(rightHeight),w=Mm(width),l=Mm(leftTail),r=Mm(rightTail),dia=Former(axisRadius,barDiameter,false);Save(file,d=>d.Pin180(h1,h2,w,l,r,dia)); }
        public static void DrawTie135(double width,double height,double tail,double barDiameter,double cornerAxisRadius,double hookAxisRadius,string file)
        { string w=Mm(width),h=Mm(height),t=Mm(tail),cr=Former(cornerAxisRadius,barDiameter,true),hd=Former(hookAxisRadius,barDiameter,false);Save(file,d=>d.Tie135(w,h,cr,hd,t)); }
        sealed class Diagram : IDisposable
        {
            readonly G.Graphics g;
            readonly G.Pen thin = new G.Pen(G.Color.Black, 2.7f);
            readonly G.Pen bar = new G.Pen(G.Color.Black, 18);
            readonly G.Pen tick = new G.Pen(G.Color.Black, 5);
            readonly G.Font font = new G.Font("Arial", 64,G.FontStyle.Regular,G.GraphicsUnit.Pixel);
            readonly G.Font small = new G.Font("Arial", 54,G.FontStyle.Regular,G.GraphicsUnit.Pixel);
            readonly G.StringFormat fmt = new G.StringFormat{Alignment=G.StringAlignment.Center,LineAlignment=G.StringAlignment.Center};
            public Diagram(G.Bitmap b)
            {
                g=G.Graphics.FromImage(b);
                g.Clear(G.Color.White);
                g.SmoothingMode=G.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint=G.Text.TextRenderingHint.AntiAliasGridFit;
            }
            public void Dispose()
            {
                g.Dispose(); thin.Dispose(); bar.Dispose(); tick.Dispose(); font.Dispose(); small.Dispose(); fmt.Dispose();
            }
            void Text(string s,float x,float y,float a=0,bool note=false)
            {
                var state=g.Save();
                g.TranslateTransform(x,y); g.RotateTransform(a);
                var face=note?small:font;
                g.DrawString(s,face,G.Brushes.Black,0,0,fmt);
                g.Restore(state);
            }
            void Dim(float x,float y,float u,float v,float off,string label,float shift=0)
            {
                float dx=u-x,dy=v-y,len=(float)Math.Sqrt(dx*dx+dy*dy);
                var state=g.Save();
                g.TranslateTransform(x,y);g.RotateTransform((float)(180*Math.Atan2(dy,dx)/Math.PI));
                int sign=Math.Sign(off);
                g.DrawLine(thin,-22,off,len+22,off);
                foreach(float t in new[]{0f,len})
                {
                    g.DrawLine(thin,t,sign*23,t,off+sign*33);
                    g.DrawLine(tick,t-15,off+15,t+15,off-15);
                }
                Text(label,len/2+shift,off-43);
                g.Restore(state);
            }
            void H(float x,float u,float y,float line,string label){Dim(x,y,u,y,line-y,label);}
            void V(float x,float top,float bottom,float line,string label){Dim(x,bottom,x,top,line-x,label);}
            readonly Dictionary<G.PointF,G.PointF> inner=new Dictionary<G.PointF,G.PointF>();
            void Call(float x,float y,float u,float v,string label,bool left=false)
            {
                var state=g.Save();
                var vertex=inner.Keys.OrderBy(p=>(p.X-x)*(p.X-x)+(p.Y-y)*(p.Y-y)).FirstOrDefault();
                if(inner.ContainsKey(vertex) && Math.Abs(vertex.X-x)<25 && Math.Abs(vertex.Y-y)<25){
                    var tip=inner[vertex];x=tip.X;y=tip.Y;
                }
                g.TranslateTransform(x,y);
                g.RotateTransform((float)(180*Math.Atan2(v-y,u-x)/Math.PI));
                using(var gap=new G.Pen(G.Color.White,8))g.DrawLine(gap,2,0,Math.Min(65f,(float)Math.Sqrt((v-y)*(v-y)+(u-x)*(u-x))),0);
                g.FillPolygon(G.Brushes.White,new[]{new G.PointF(49,-16),new G.PointF(0,0),new G.PointF(49,16)});
                g.FillPolygon(G.Brushes.Black,new[]{new G.PointF(44,-10),new G.PointF(0,0),new G.PointF(44,10)});
                g.Restore(state);
                g.DrawLine(thin,x,y,u,v);
                float width=g.MeasureString(label,small).Width+15;
                g.DrawLine(thin,u,v,u+(left?-width:width),v);
                Text(label,u+(left?-width:width)/2,v-39,0,true);
            }
            void Stroke(params float[] coords)
            {
                using(var p=new G.Drawing2D.GraphicsPath())
                {
                    var prev=new G.PointF(coords[0],coords[1]);
                    for(int i=2;i<coords.Length-2;i+=2)
                    {
                        float x=coords[i],y=coords[i+1];
                        double a=Math.Atan2(coords[i-1]-y,coords[i-2]-x),b=Math.Atan2(coords[i+3]-y,coords[i+2]-x);
                        float r=Math.Abs(Math.Cos(a-b))<0.01 ? 44 : (Math.Cos(a-b)>0.5?75:24);
                        var s=new G.PointF(x+r*(float)Math.Cos(a),y+r*(float)Math.Sin(a));
                        var t=new G.PointF(x+r*(float)Math.Cos(b),y+r*(float)Math.Sin(b));
                        // Cubic midpoint at t=1/2, offset along the inward normal by half the pen width.
                        float dx=s.X+t.X-2*x,dy=s.Y+t.Y-2*y;
                        float factor=.29f+bar.Width/(2*(float)Math.Sqrt(dx*dx+dy*dy));
                        inner[new G.PointF(x,y)]=new G.PointF(x+dx*factor,y+dy*factor);
                        p.AddLine(prev,s);
                        p.AddBezier(s,new G.PointF(x+(s.X-x)*.44f,y+(s.Y-y)*.44f),new G.PointF(x+(t.X-x)*.44f,y+(t.Y-y)*.44f),t);
                        prev=t;
                    }
                    p.AddLine(prev,new G.PointF(coords[coords.Length-2],coords[coords.Length-1]));
                    g.DrawPath(bar,p);
                }
            }
            public void L(string width,string height,string radius)
            {
                Stroke(299,706,966,706,966,115);
                H(299,975,715,849,width);
                V(975,115,715,1128,height);
                Call(953,693,776,516,radius,true);
            }
            public void U(string height,string lower,string upper,string upperRadius,string lowerRadius)
            {
                float topX=lower==upper?165:458;
                Stroke(topX,269,1100,269,1100,673,165,673);
                H(topX,1109,260,121,upper);
                H(165,1109,682,822,lower);
                V(1109,260,682,1250,height);
                Call(1087,282,955,409,upperRadius,true);
                Call(1087,660,955,533,lowerRadius,true);
            }
            public void Pin180(string leftHeight,string rightHeight,string overallWidth,string leftTail,string rightTail,string diameter)
            {
                Stroke(527,586,337,586);
                g.DrawArc(bar,219,350,236,236,90,180);
                Stroke(337,350,1063,350);
                g.DrawArc(bar,945,350,236,236,-90,180);
                Stroke(1063,586,873,586);
                H(210,1190,350,186,overallWidth);
                V(219,341,595,88,leftHeight);V(1181,341,595,1312,rightHeight);
                H(210,527,586,757,leftTail);H(873,1190,586,757,rightTail);
                using(var grey=new G.Pen(G.Color.FromArgb(146,146,146),3f)){
                    g.DrawEllipse(grey,234,365,206,206);
                    g.DrawEllipse(grey,960,365,206,206);
                }
                Call(439,482,533,525,diameter);
                Call(961,482,867,525,diameter,true);
            }
            public void Tie135(string width,string height,string radius,string hookDiameter,string tail)
            { Hook135(width,height,radius,hookDiameter,tail); }
            void BarDiameter(float cx,float cy,float r,string diameter)
            {
                using(var grey=new G.Pen(G.Color.FromArgb(146,146,146),3f))
                    g.DrawEllipse(grey,cx-r,cy-r,r*2,r*2);
                float t=r/1.414214f;
                using(var gap=new G.Pen(G.Color.White,8))
                    g.DrawLine(gap,cx+t,cy+t,cx+53,cy+53);
                g.FillPolygon(G.Brushes.White,new[]{new G.PointF(cx+t,cy+t),new G.PointF(cx+t+22,cy+t+43),new G.PointF(cx+t+43,cy+t+22)});
                Call(cx+t,cy+t,cx+154,cy+154,diameter);
            }
            void Hook135(string width,string height,string radius,string hookRadius,string length,int edge=-9)
            {
                H(295-edge,1095+edge,202-edge,85,width);V(1095+edge,202-edge,747+edge,1240,height);
                Stroke(609,491,361,739);
                g.DrawArc(bar,295,673,77.32f,77.32f,45,135);
                Stroke(295,712,295,202,1095,202,1095,747,330,747);
                g.DrawArc(bar,292,671,76,76,90,135);
                Stroke(303,682,551,434);
                Dim(303,682,551,434,-78,length,34);
                Call(1082,215,956,341,radius,true);
                Call(308,215,434,341,radius);
                Call(1082,734,959,611,radius,true);
                BarDiameter(332,710,26,hookRadius);
            }
        }
    }
}
