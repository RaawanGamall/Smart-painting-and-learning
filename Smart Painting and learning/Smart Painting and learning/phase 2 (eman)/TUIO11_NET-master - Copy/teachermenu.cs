using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TUIO;

public class TeacherMenu : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();

    private int cx = 320, cy = 240;
    private int innerRadius = 120, outerRadius = 185;
    private string activeCategory = "";
    private string lastHovered = "";
    private DateTime hoverStart = DateTime.MinValue;
    bool transitioning = false;

    private SolidBrush brushNavy = new SolidBrush(Color.FromArgb(43, 38, 87));
    private SolidBrush brushTeal = new SolidBrush(Color.FromArgb(64, 184, 184));
    private SolidBrush brushOffWhite = new SolidBrush(Color.FromArgb(247, 243, 232));
    private SolidBrush brushCharcoal = new SolidBrush(Color.FromArgb(45, 45, 60));

    // ── MediaPipe ──
    int fingerX = -1, fingerY = -1;
    string fingerSlice = null;
    DateTime fingerSliceStart = DateTime.MinValue;
    float hoverProgress = 0f;
    const double HOVER_SECS = 1.5;

    public TeacherMenu(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "Lesson Management Menu";
        this.BackColor = Color.FromArgb(247, 243, 232);
        this.DoubleBuffered = true;
        client.addTuioListener(this);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (this.Visible) PaintDispatcher.OnMessage += OnGesture;
        else PaintDispatcher.OnMessage -= OnGesture;
    }

    private void OnGesture(string msg)
    {
        if (transitioning) return;
        try { this.Invoke((Action)(() => HandleGesture(msg))); } catch { }
    }

    private void HandleGesture(string msg)
    {
        msg = msg.Trim();
        if (msg == "OPEN_PALM") { GoBack(); return; }

        if (msg.Contains(",") && !msg.Contains("|"))
        {
            string[] p = msg.Split(',');
            if (p.Length != 2) return;
            if (!int.TryParse(p[0], out int fx) || !int.TryParse(p[1], out int fy)) return;
            fingerX = fx * Width / 640;
            fingerY = fy * Height / 480;

            string slice = GetSliceAt(fingerX, fingerY);
            if (slice != fingerSlice)
            { fingerSlice = slice; fingerSliceStart = slice != null ? DateTime.Now : DateTime.MinValue; hoverProgress = 0f; }
            else if (fingerSlice != null)
            {
                double s = (DateTime.Now - fingerSliceStart).TotalSeconds;
                hoverProgress = (float)Math.Min(1.0, s / HOVER_SECS);
                if (s >= HOVER_SECS) { transitioning = true; ProcessSliceSelection(fingerSlice); }
            }
            Invalidate();
            return;
        }

        if (msg == "FIST" && fingerSlice != null)
        { transitioning = true; ProcessSliceSelection(fingerSlice); }
    }

    private string GetSliceAt(int x, int y)
    {
        double dist = Math.Sqrt(Math.Pow(x - cx, 2) + Math.Pow(y - cy, 2));
        float angle = (float)(Math.Atan2(y - cy, x - cx) * (180 / Math.PI));
        while (angle < 0) angle += 360;

        if (dist < innerRadius)
        {
            if (angle >= 0 && angle < 120) return "Students";
            else if (angle >= 120 && angle < 240) return "Lessons";
            else return "System";
        }
        if (dist >= innerRadius && dist < outerRadius && activeCategory == "System")
            return angle < 300 ? "Log Out" : "Close";
        return null;
    }

    private void ProcessSliceSelection(string slice)
    {
        this.Invoke((MethodInvoker)delegate {
            if (slice == "Lessons")
            { client.removeTuioListener(this); this.Hide(); new LessonManagerPage(client).Show(); this.Close(); }
            else if (slice == "Students" || slice == "System")
            { activeCategory = slice; transitioning = false; hoverProgress = 0f; fingerSlice = null; }
            else if (slice == "Close") Application.Exit();
        });
    }

    void GoBack()
    {
        transitioning = true;
        this.Invoke((MethodInvoker)delegate {
            client.removeTuioListener(this);
            this.Hide();
            foreach (Form f in Application.OpenForms) if (f is TuioDemo) { f.Show(); break; }
            this.Close();
        });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        string currentHover = fingerSlice ?? "";

        // TUIO
        lock (objectList)
        {
            foreach (TuioObject o in objectList.Values)
            {
                if (o.SymbolID == 95) { GoBack(); return; }
                if (o.SymbolID == 11)
                {
                    int tx = o.getScreenX(Width), ty = o.getScreenY(Height);
                    double dist = Math.Sqrt(Math.Pow(tx - cx, 2) + Math.Pow(ty - cy, 2));
                    float angle = (float)(Math.Atan2(ty - cy, tx - cx) * (180 / Math.PI));
                    while (angle < 0) angle += 360;
                    if (dist < innerRadius)
                    {
                        if (angle >= 0 && angle < 120) currentHover = "Students";
                        else if (angle >= 120 && angle < 240) currentHover = "Lessons";
                        else currentHover = "System";
                    }
                    else if (dist >= innerRadius && dist < outerRadius && activeCategory == "System")
                        currentHover = GetOuterAction(activeCategory, angle);
                    TuioProcessHover(currentHover);
                }
            }
        }

        DrawInterface(g, currentHover);

        // Finger dot + arc
        if (fingerX >= 0)
        {
            g.FillEllipse(Brushes.Gold, fingerX - 8, fingerY - 8, 16, 16);
            if (fingerSlice != null && hoverProgress > 0)
            {
                using (Pen arc = new Pen(Color.Gold, 4))
                    g.DrawArc(arc, fingerX - 20, fingerY - 20, 40, 40, -90, (int)(360 * hoverProgress));
            }
        }
        Font lf = new Font("Arial", 9);
        g.DrawString("☝ Point slice  ✊ Fist=select  🤚 Palm=back", lf, Brushes.Gray, 160, Height - 20);
    }

    private string GetOuterAction(string cat, float angle) =>
        cat == "System" ? (angle < 300 ? "Log Out" : "Close") : "";

    private void TuioProcessHover(string sel)
    {
        if (string.IsNullOrEmpty(sel)) { lastHovered = ""; return; }
        if (sel != lastHovered) { hoverStart = DateTime.Now; lastHovered = sel; }
        if ((DateTime.Now - hoverStart).TotalSeconds > 1.5)
        { transitioning = true; ProcessSliceSelection(sel); }
    }

    private void DrawInterface(Graphics g, string hover)
    {
        string[] cats = { "Students", "Lessons", "System" };
        for (int i = 0; i < 3; i++)
        {
            Brush b = (cats[i] == activeCategory || cats[i] == hover) ? Brushes.White : brushTeal;
            g.FillPie(b, cx - innerRadius, cy - innerRadius, innerRadius * 2, innerRadius * 2, i * 120, 120);
            float la = (i * 120 + 60) * (float)Math.PI / 180;
            g.DrawString(cats[i], new Font("Segoe UI", 11, FontStyle.Bold), brushCharcoal,
                cx - 30 + (int)(70 * Math.Cos(la)), cy - 10 + (int)(70 * Math.Sin(la)));
        }
        if (activeCategory == "System")
        { DrawOuterSlice(g, 240, 60, "Log Out", hover == "Log Out"); DrawOuterSlice(g, 300, 60, "Close", hover == "Close"); }
    }

    private void DrawOuterSlice(Graphics g, int start, int sweep, string text, bool hov)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            Rectangle or2 = new Rectangle(cx - outerRadius, cy - outerRadius, outerRadius * 2, outerRadius * 2);
            Rectangle ir2 = new Rectangle(cx - (innerRadius + 5), cy - (innerRadius + 5), (innerRadius + 5) * 2, (innerRadius + 5) * 2);
            p.AddArc(or2, start, sweep); p.AddArc(ir2, start + sweep, -sweep); p.CloseFigure();
            g.FillPath(brushCharcoal, p);
            if (hov)
            {
                using (GraphicsPath hp = new GraphicsPath())
                {
                    Rectangle bo = new Rectangle(cx - (outerRadius - 4), cy - (outerRadius - 4), (outerRadius - 4) * 2, (outerRadius - 4) * 2);
                    Rectangle bi = new Rectangle(cx - (innerRadius + 9), cy - (innerRadius + 9), (innerRadius + 9) * 2, (innerRadius + 9) * 2);
                    hp.AddArc(bo, start + 1, sweep - 2); hp.AddArc(bi, start + sweep - 1, -(sweep - 2)); hp.CloseFigure();
                    g.FillPath(brushTeal, hp);
                }
            }
        }
        float la = (start + sweep / 2) * (float)Math.PI / 180;
        int tr = innerRadius + (outerRadius - innerRadius) / 2;
        g.DrawString(text, new Font("Segoe UI", 9, FontStyle.Bold), brushOffWhite,
                     cx - 20 + (int)(tr * Math.Cos(la)), cy - 8 + (int)(tr * Math.Sin(la)));
    }

    public void addTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void updateTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void refresh(TuioTime ft) { if (!this.IsDisposed) this.Invalidate(); }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
}