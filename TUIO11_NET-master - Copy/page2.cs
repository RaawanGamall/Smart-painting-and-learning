using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TUIO;

public class page2 : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();
    private Image welcomeBg;

    private string activeCategory = "";
    private DateTime hoverStart = DateTime.MinValue;
    private string lastHovered = "";

    private int innerRadius = 120;
    private int outerRadius = 180;
    private int cx = 320;
    private int cy = 240;

    public page2(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "Teacher Menu";
        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
        welcomeBg = SafeLoad("Teacherpage.png", 640, 480);
    }

    private Image SafeLoad(string path, int w, int h)
    {
        try { if (System.IO.File.Exists(path)) return Image.FromFile(path); } catch { }
        return new Bitmap(1, 1);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (welcomeBg != null) g.DrawImage(welcomeBg, 0, 0, 640, 480);

        string currentHover = "";

        foreach (TuioObject o in objectList.Values)
        {
            if (o.SymbolID == 10)
            {
                int tx = o.getScreenX(this.Width);
                int ty = o.getScreenY(this.Height);

                double dist = Math.Sqrt(Math.Pow(tx - cx, 2) + Math.Pow(ty - cy, 2));

                float angle = (float)(Math.Atan2(ty - cy, tx - cx) * (180 / Math.PI));
                while (angle < 0) angle += 360;

                if (dist < innerRadius)
                {
                    // Now these angles will match the visual slices correctly
                    if (angle >= 0 && angle < 120) currentHover = "Students";
                    else if (angle >= 120 && angle < 240) currentHover = "Lessons";
                    else if (angle >= 240 && angle < 360) currentHover = "System";
                }
                else if (dist >= innerRadius && dist < outerRadius && activeCategory != "")
                {
                    currentHover = GetOuterAction(activeCategory, angle);
                }

                ProcessHover(currentHover);
            }
        }

        DrawInterface(g, currentHover);
    }

    private string GetOuterAction(string category, float angle)
    {
        if (category == "Students")
        {
            return "Checklist";
        }
        if (category == "System")
        {
            return (angle < 300) ? "Log Out" : "Close";
        }
        if (category == "Lessons")
        {
            if (angle >= 120 && angle < 160) return "Animals";
            if (angle >= 160 && angle < 200) return "Numbers";
            if (angle >= 200 && angle < 240) return "Fruits";
        }
        return "";
    }

    private void ProcessHover(string sel)
    {
        if (string.IsNullOrEmpty(sel)) { lastHovered = ""; return; }

        if (sel != lastHovered)
        {
            hoverStart = DateTime.Now;
            lastHovered = sel;
        }

        if ((DateTime.Now - hoverStart).TotalSeconds > 2.0)
        {
            if (sel == "Students" || sel == "Lessons" || sel == "System")
            {
                activeCategory = sel;
            }
            else
            {
                ExecuteAction(sel);
            }
            hoverStart = DateTime.MaxValue;
        }
    }

    private void ExecuteAction(string action)
    {
        this.Invoke((MethodInvoker)delegate {
            client.removeTuioListener(this);
            this.Hide();

            if (action == "Checklist") new Studentview(client).Show();
            else if (action == "Log Out") { foreach (Form f in Application.OpenForms) if (f is TuioDemo) f.Show(); }
            else if (action == "Close") Application.Exit();
            else if (action == "Animals") new AnimalPage(client).Show();
            else if (action == "Numbers") new NumberPage(client).Show();
            else if (action == "Fruits") new FruitsPage(client).Show();
            else if (action == "Vegetables") new VegetablesPage(client).Show();

            this.Close();
        });
    }

    private void DrawInterface(Graphics g, string hover)
    {
        string[] cats = { "Students", "Lessons", "System" };
        for (int i = 0; i < 3; i++)
        {
            Brush b = (cats[i] == activeCategory || cats[i] == hover) ? Brushes.SkyBlue : Brushes.WhiteSmoke;

            g.FillPie(b, cx - innerRadius, cy - innerRadius, innerRadius * 2, innerRadius * 2, i * 120, 120);
            g.DrawPie(Pens.Black, cx - innerRadius, cy - innerRadius, innerRadius * 2, innerRadius * 2, i * 120, 120);

            float labelAngle = (i * 120 + 60) * (float)Math.PI / 180;
            g.DrawString(cats[i], new Font("Arial", 11, FontStyle.Bold), Brushes.Black,
                cx - 30 + (int)(70 * Math.Cos(labelAngle)),
                cy - 10 + (int)(70 * Math.Sin(labelAngle)));
        }

        if (activeCategory == "Students") DrawOuterSlice(g, 0, 120, "Checklist", hover == "Checklist");
        else if (activeCategory == "Lessons")
        {
            DrawOuterSlice(g, 120, 40, "Animals", hover == "Animals");
            DrawOuterSlice(g, 160, 40, "Numbers", hover == "Numbers");
            DrawOuterSlice(g, 200, 40, "Fruits", hover == "Fruits");
        }
        else if (activeCategory == "System")
        {
            DrawOuterSlice(g, 240, 60, "Log Out", hover == "Log Out");
            DrawOuterSlice(g, 300, 60, "Close", hover == "Close");
        }
    }

    private void DrawOuterSlice(Graphics g, int start, int sweep, string text, bool isHovered)
    {
        Brush b = isHovered ? Brushes.LightGreen : Brushes.LightGray;
        Rectangle rect = new Rectangle(cx - outerRadius, cy - outerRadius, outerRadius * 2, outerRadius * 2);

        g.FillPie(b, rect, start, sweep);
        g.DrawPie(Pens.Black, rect, start, sweep);

        float labelAngle = (start + (sweep / 2)) * (float)Math.PI / 180;
        int textRadius = innerRadius + ((outerRadius - innerRadius) / 2);

        g.DrawString(text, new Font("Arial", 8, FontStyle.Bold), Brushes.Black,
            cx - 25 + (int)(textRadius * Math.Cos(labelAngle)),
            cy - 10 + (int)(textRadius * Math.Sin(labelAngle)));
    }
    public void addTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void updateTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void refresh(TuioTime frameTime) { Invalidate(); }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
}