using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TUIO;

public class TeacherChoice : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();
    private Image welcomeBg;

    private DateTime hoverStart = DateTime.MinValue;
    private string lastHovered = "";

    public TeacherChoice(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "Teacher Selection";
        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);

        welcomeBg = SafeLoad("Teacherpage.png", 640, 480);
    }

    private Image SafeLoad(string path, int w, int h)
    {
        try { if (System.IO.File.Exists(path)) return Image.FromFile(path); } catch { }
        return new Bitmap(Math.Max(1, w), Math.Max(1, h));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        
        if (welcomeBg != null)
        {
            g.DrawImage(welcomeBg, 0, 0, 640, 480);
        }
        else g.Clear(Color.WhiteSmoke);

        string currentHover = "";

        foreach (TuioObject o in objectList.Values)
        {
            if (o.SymbolID == 10)
            {
                int tx = o.getScreenX(this.Width);
                currentHover = (tx < 320) ? "Whiteboard" : "Menu";
                HandleHover(currentHover);
            }
        }

        DrawButtons(g, currentHover);
    }

    private void DrawButtons(Graphics g, string hover)
    {
        Brush b1 = (hover == "Whiteboard") ? Brushes.SkyBlue : Brushes.LightGray;
        g.FillRectangle(b1, 50, 150, 240, 200);
        g.DrawString("Whiteboard", new Font("Arial", 16, FontStyle.Bold), Brushes.Black, 100, 230);

        Brush b2 = (hover == "Menu") ? Brushes.SkyBlue : Brushes.LightGray;
        g.FillRectangle(b2, 350, 150, 240, 200);
        g.DrawString("Menu", new Font("Arial", 16, FontStyle.Bold), Brushes.Black, 430, 230);
    }

    private void HandleHover(string sel)
    {
        if (sel != lastHovered) { hoverStart = DateTime.Now; lastHovered = sel; }

        if ((DateTime.Now - hoverStart).TotalSeconds > 2.0)
        {
            this.Invoke((MethodInvoker)delegate {
                client.removeTuioListener(this);
                this.Hide();
                if (sel == "Whiteboard") new TeacherWhiteboard(client).Show();
                else new page2(client).Show();
                this.Close();
            });
            hoverStart = DateTime.MaxValue;
        }
    }

    public void addTuioObject(TuioObject o)
    {
        lock (objectList) { objectList[o.SessionID] = o; }

        if (o.SymbolID == 95)
        {
            this.Invoke((MethodInvoker)delegate {
                client.removeTuioListener(this);
                this.Hide();
                foreach (Form f in Application.OpenForms) if (f is TuioDemo) f.Show();
                this.Close();
            });
        }
    }

    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void updateTuioObject(TuioObject o) { }
    public void refresh(TuioTime frameTime) { Invalidate(); }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
}