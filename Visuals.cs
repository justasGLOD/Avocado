using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Avocado {
sealed class Masthead : Panel {
    readonly Bitmap logo;
    public Masthead(){
        using(var stream=typeof(Masthead).Assembly.GetManifestResourceStream("Avocado.Logo"))
        using(var source=new Bitmap(stream))logo=new Bitmap(source);

        Height=78;Dock=DockStyle.Top;DoubleBuffered=true;ResizeRedraw=true;
        Disposed+=(s,e)=>logo.Dispose();
        var name=UI.Text("AVOCADO",20,true);name.Location=new Point(75,9);Controls.Add(name);
        var sub=UI.Text("Sales dashboard",10);sub.Location=new Point(78,45);Controls.Add(sub);
    }
    protected override void OnPaintBackground(PaintEventArgs e){
        if(Width<1||Height<1)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var fill=new LinearGradientBrush(ClientRectangle,Color.FromArgb(8,15,28),Color.FromArgb(12,36,73),0f))g.FillRectangle(fill,ClientRectangle);
        using(var grid=new Pen(Color.FromArgb(35,97,163,231))){
            for(int i=0;i<17;i++){float y=4+i*5;g.DrawBezier(grid,Width-510,Height+14,Width-260,y-95,Width-200,y+100,Width+15,y-20);}
        }
        var state=g.Save();
        using(var circle=new GraphicsPath()){
            circle.AddEllipse(13,10,58,58);g.FillPath(Brushes.White,circle);g.SetClip(circle,CombineMode.Intersect);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(logo,new Rectangle(13,10,58,58),new Rectangle(112,74,210,210),GraphicsUnit.Pixel);
        }
        g.Restore(state);
        using(var edge=new Pen(UI.Line))g.DrawLine(edge,0,Height-1,Width,Height-1);
    }
}
sealed class Reading : Panel {
    readonly Label caption,value;
    readonly Color accent;
    decimal[] series=new decimal[0];
    public Reading(string title,Color color){
        accent=color;Height=112;Width=220;DoubleBuffered=true;ResizeRedraw=true;Margin=new Padding(0,0,9,0);
        caption=UI.Text(title,9,true);caption.ForeColor=UI.Muted;caption.Location=new Point(13,11);Controls.Add(caption);
        value=UI.Text("—",22,true);value.Location=new Point(11,31);Controls.Add(value);
    }
    public void ShowReading(string text,decimal[] trend){value.Text=text;series=trend;Invalidate();}
    protected override void OnPaintBackground(PaintEventArgs e){
        if(Width<2||Height<2)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new LinearGradientBrush(ClientRectangle,UI.Surface,Color.FromArgb(10,21,40),30f))g.FillRectangle(b,ClientRectangle);
        using(var pen=new Pen(UI.Line))g.DrawRectangle(pen,0,0,Width-1,Height-1);
        using(var pen=new Pen(accent,2))g.DrawLine(pen,1,1,40,1);
        if(series.Length<2)return;
        decimal min=series.Min(),span=series.Max()-min;
        int count=Math.Min(series.Length,Math.Max(2,Width-24));var pts=new PointF[count];
        for(int i=0;i<count;i++){
            int index=(int)((long)i*(series.Length-1)/(count-1));
            pts[i]=new PointF(12+i*(Width-24f)/(count-1),Height-9-(span==0?7:(float)((series[index]-min)/span)*21));
        }
        using(var pen=new Pen(accent,1.6f))g.DrawLines(pen,pts);
    }
}
}
