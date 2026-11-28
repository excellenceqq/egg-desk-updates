using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

class Transition : IDisposable {
    readonly Timer timer=new Timer{Interval=16};
    readonly Stopwatch clock=new Stopwatch();
    Action<float> paint;
    int duration;
    public Transition(){timer.Tick+=(o,e)=>Step();}
    public void Start(int preset,Action<float> frame){
        timer.Stop();paint=frame;duration=new[]{105,170,135,0}[preset];
        if(duration==0){frame(1);return;}
        clock.Restart();frame(0);timer.Start();
    }
    void Step(){
        float t=Math.Min(1,(float)clock.Elapsed.TotalMilliseconds/duration);
        if(t>=1)timer.Stop();
        paint(1-(1-t)*(1-t)*(1-t));
    }
    public void Dispose(){timer.Dispose();}
}
class SoftButton : Button {
    public int Motion;
    readonly Transition transition=new Transition();
    float shade,depth;
    bool hovered,pressed;
    public SoftButton(){DoubleBuffered=true;UseVisualStyleBackColor=false;}
    void UpdateState(){
        float from=shade,old=depth,to=hovered?0.13f:0,down=pressed?(Motion==2?3:1):0;
        transition.Start(Motion,t=>{shade=from+(to-from)*t;depth=old+(down-old)*t;Invalidate();});
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hovered=true;UpdateState();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=pressed=false;UpdateState();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;UpdateState();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;UpdateState();}
    protected override void Dispose(bool disposing){if(disposing)transition.Dispose();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
        int y=(int)Math.Round(depth),d=Height-2-y;
        using(var path=new GraphicsPath()){
            path.AddArc(1,1+y,d,d,90,180);
            path.AddArc(Width-d-1,1+y,d,d,270,180);path.CloseFigure();
            var fill=Enabled?(shade>0?ControlPaint.Light(BackColor,shade):BackColor):Parent.BackColor;
            using(var brush=new SolidBrush(fill))g.FillPath(brush,path);
            if(Focused && ShowFocusCues)using(var pen=new Pen(ForeColor))g.DrawPath(pen,path);
        }
        TextRenderer.DrawText(g,Text,Font,new Rectangle(0,y,Width,Height-y),Enabled?ForeColor:SystemColors.GrayText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
}
class SlideSwitch : CheckBox {
    public int Motion;
    readonly Transition transition=new Transition();
    float position;
    public SlideSwitch(){DoubleBuffered=true;AccessibleRole=AccessibleRole.CheckButton;AutoSize=false;}
    protected override void OnCheckedChanged(EventArgs e){
        base.OnCheckedChanged(e);float start=position,end=Checked?1:0;
        if(!IsHandleCreated){position=end;return;}
        transition.Start(Motion,t=>{position=start+(end-start)*t;Invalidate();});
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var pen=new Pen(Checked?Color.SeaGreen:Color.Gray,18)){
            pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLine(pen,11,14,31,14);
        }
        g.FillEllipse(Brushes.White,4+position*20,7,14,14);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(0,1,44,26));
    }
    protected override void Dispose(bool disposing){if(disposing)transition.Dispose();base.Dispose(disposing);}
}
