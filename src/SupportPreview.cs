using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Forms = System.Windows.Forms;

[assembly: System.Reflection.AssemblyCompany("Бессмельцев Николай Николаевич")]
[assembly: System.Reflection.AssemblyProduct("Atlantica BIM")]
[assembly: System.Reflection.AssemblyVersion("0.2.0.0")]

namespace Atlantica.Bim
{
    // A read-only adapter for the original geometric grid planner. It does not insert
    // families or determine reinforcement requirements.
    [Transaction(TransactionMode.ReadOnly)]
    public sealed class SupportPreview : IExternalCommand
    {
        private const double MmPerFoot = 304.8;
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var ui = commandData.Application.ActiveUIDocument;
                if (ui == null) throw new InvalidOperationException("Open a project.");
                var selected = ui.Selection.GetElementIds();
                if (selected.Count != 1) throw new InvalidOperationException("Select one floor first.");
                Floor floor = ui.Document.GetElement(selected.First()) as Floor;
                if (floor == null) throw new InvalidOperationException("Select a floor.");
                var faces = Faces(floor);
                var up = faces.Where(f => f.FaceNormal.Z > .99999999).ToList();
                var down = faces.Where(f => f.FaceNormal.Z < -.99999999).ToList();
                if (up.Count != 1 || down.Count != 1 || Math.Abs(up[0].Area - down[0].Area) > 1e-5)
                    throw new InvalidOperationException("Only a horizontal, constant-thickness slab is supported.");
                var lower = down[0];
                var loops = lower.GetEdgesAsCurveLoops();
                var curves = loops.SelectMany(l => l).ToList();
                var upper = up[0].GetEdgesAsCurveLoops().SelectMany(l => l).ToList();
                var thickness = up[0].Origin.Z - lower.Origin.Z;
                if (thickness <= 0 || curves.Count == 0 || curves.Any(c => !(c is Line)) ||
                    upper.Count != curves.Count || upper.Any(c => !(c is Line) ||
                        !curves.Any(l => Math.Abs(c.Length-l.Length) < 1e-6 &&
                            c.Evaluate(.5,true).DistanceTo(l.Evaluate(.5,true)+thickness*XYZ.BasisZ) < 1e-6 &&
                            Math.Abs(((Line)c).Direction.DotProduct(((Line)l).Direction)) > .99999999)) ||
                    faces.Any(f => Math.Abs(f.FaceNormal.Z) > 1e-7 && Math.Abs(f.FaceNormal.Z) < .99999999))
                    throw new InvalidOperationException("Only vertical, straight-edged matching top/bottom boundaries are supported.");
                var axis = ((Line)curves.OrderByDescending(c => c.Length).First()).Direction;
                if (axis.X < -.00001 || (Math.Abs(axis.X) < .00001 && axis.Y < 0)) axis = axis.Negate();
                var yAxis = XYZ.BasisZ.CrossProduct(axis);
                var origin = loops[0].First().GetEndPoint(0);
                var polygon = loops.Select(loop => loop.Select(c => {
                    var v = c.GetEndPoint(0)-origin;
                    return new[]{v.DotProduct(axis)*MmPerFoot,v.DotProduct(yAxis)*MmPerFoot};
                }).ToList()).ToList();

                double[] inputs;
                if (!Input(out inputs)) return Result.Cancelled;
                var points = GridPlan.Points(polygon, inputs[0], inputs[1], inputs[2],
                    inputs[3], inputs[4], 100000);
                var dialog = new TaskDialog("Atlantica BIM");
                dialog.MainInstruction = points.Count + " candidate footprint centres";
                dialog.MainContent = "Slab thickness: " + (thickness*MmPerFoot).ToString("0.##",CultureInfo.InvariantCulture)
                    + " mm. Geometry only; not a structural design, actual supports, mesh contact or construction approval. Export CSV?";
                dialog.CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No;
                dialog.DefaultButton = TaskDialogResult.No;
                if (dialog.Show() != TaskDialogResult.Yes) return Result.Succeeded;
                using(var save = new Forms.SaveFileDialog())
                {
                    save.Filter = "CSV file (*.csv)|*.csv";
                    save.FileName = "support-preview.csv";
                    if(save.ShowDialog()!=Forms.DialogResult.OK) return Result.Succeeded;
                    using(var writer=new StreamWriter(save.FileName,false,new UTF8Encoding(true)))
                    {
                        writer.WriteLine("local_x_mm;local_y_mm;project_x_mm;project_y_mm;slab_bottom_z_mm");
                        foreach(var p in points) {
                            var xyz=origin+(p[0]/MmPerFoot)*axis+(p[1]/MmPerFoot)*yAxis;
                            writer.WriteLine(string.Join(";",new[]{p[0],p[1],xyz.X*MmPerFoot,xyz.Y*MmPerFoot,origin.Z*MmPerFoot}
                                .Select(n=>n.ToString("0.###",CultureInfo.InvariantCulture))));
                        }
                    }
                }
                return Result.Succeeded;
            }
            catch(Exception ex)
            {
                message=ex.Message;
                return Result.Failed;
            }
        }
        private static List<PlanarFace> Faces(Element element)
        {
            var result=new List<PlanarFace>();
            Action<GeometryElement> walk=null;
            walk=g=>{
                if(g==null)return;
                foreach(var o in g) {
                    var inst=o as GeometryInstance;
                    if(inst!=null)walk(inst.GetInstanceGeometry());
                    var solid=o as Solid;
                    if(solid!=null && solid.Volume>1e-7)result.AddRange(solid.Faces.OfType<PlanarFace>());
                }
            };
            walk(element.get_Geometry(new Options{DetailLevel=ViewDetailLevel.Fine}));
            return result;
        }
        private static bool Input(out double[] values)
        {
            values=null;
            using(var form=new Forms.Form())
            {
                form.Text="Atlantica BIM — support planning inputs (mm)";
                form.Width=475;form.Height=300;form.FormBorderStyle=Forms.FormBorderStyle.FixedDialog;
                form.StartPosition=Forms.FormStartPosition.CenterScreen;
                var labels=new[]{"Row/column pitch","Row stagger","Edge clearance","Footprint X","Footprint Y"};
                var defaults=new[]{"800","400","50","560","280"};
                var fields=new Forms.TextBox[5];
                for(int i=0;i<5;i++){
                    var label=new Forms.Label{Text=labels[i],Left=15,Top=15+35*i,Width=210};
                    fields[i]=new Forms.TextBox{Text=defaults[i],Left=235,Top=12+35*i,Width=180};
                    form.Controls.Add(label);form.Controls.Add(fields[i]);
                }
                var ok=new Forms.Button{Text="Preview",Left=230,Top=200,DialogResult=Forms.DialogResult.OK};
                var cancel=new Forms.Button{Text="Cancel",Left=340,Top=200,DialogResult=Forms.DialogResult.Cancel};
                form.Controls.Add(ok);form.Controls.Add(cancel);
                form.AcceptButton=ok;form.CancelButton=cancel;
                if(form.ShowDialog()!=Forms.DialogResult.OK)return false;
                values=fields.Select(f=>double.Parse(f.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture)).ToArray();
                return true;
            }
        }
    }
}
