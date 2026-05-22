using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TUIO;

public class TeacherChoice : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();
    private DateTime hoverStart = DateTime.MinValue;
    private string lastHovered = "";

    // ── MediaPipe state ──
    int fingerX = -1, fingerY = -1;
    string fingerHover = null;
    DateTime fingerHoverStart = DateTime.MinValue;
    float hoverProgress = 0f;
    const double HOVER_SECS = 2.0;
    bool transitioning = false;

    // card rects — set in OnPaint
    Rectangle youngRect = Rectangle.Empty;
    Rectangle oldRect = Rectangle.Empty;

    public TeacherChoice(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "Teacher Selection";
        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);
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

        // 🤚 OPEN_PALM = back
        if (msg == "OPEN_PALM") { GoBack(); return; }

        // ☝️ INDEX position
        if (msg.Contains(",") && !msg.Contains("|"))
        {
            if (!TryParseXY(msg, out int fx, out int fy)) return;
            fingerX = fx * Width / 640;
            fingerY = fy * Height / 480;

            string nowHover = null;
            if (!youngRect.IsEmpty && youngRect.Contains(fingerX, fingerY)) nowHover = "Young";
            else if (!oldRect.IsEmpty && oldRect.Contains(fingerX, fingerY)) nowHover = "Old";

            if (nowHover != fingerHover)
            { fingerHover = nowHover; fingerHoverStart = nowHover != null ? DateTime.Now : DateTime.MinValue; hoverProgress = 0f; }
            else if (fingerHover != null)
            {
                double s = (DateTime.Now - fingerHoverStart).TotalSeconds;
                hoverProgress = (float)Math.Min(1.0, s / HOVER_SECS);
                if (s >= HOVER_SECS) { transitioning = true; Navigate(fingerHover, -1); }
            }
            Invalidate();
            return;
        }

        // ✊ FIST = confirm hovered card
        if (msg == "FIST" && fingerHover != null)
        { transitioning = true; Navigate(fingerHover, -1); return; }
    }

    private void Navigate(string side, int symbolId)
    {
        // Default symbol IDs when using gesture (no physical marker)
        if (symbolId < 0) symbolId = (side == "Young") ? 10 : 12;
        client.removeTuioListener(this);
        this.Hide();
        if (side == "Young")
        {
            if (symbolId == 11) new page2youngM(client).Show();
            else new page2youngF(client).Show();
        }
        else
        {
            if (symbolId == 13) new page2OldM(client).Show();
            else new page2OldF(client).Show();
        }
        this.Close();
    }

    void GoBack()
    {
        transitioning = true;
        client.removeTuioListener(this);
        this.Hide();
        foreach (Form f in Application.OpenForms) if (f is TuioDemo) { f.Show(); break; }
        this.Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        string currentHover = "";

        // TUIO logic (unchanged)
        foreach (TuioObject o in objectList.Values)
        {
            if (o.SymbolID == 10 || o.SymbolID == 11 || o.SymbolID == 12 || o.SymbolID == 13)
            {
                int tx = o.getScreenX(this.Width);
                currentHover = (tx < 320) ? "Young" : "Old";
                HandleTuioHover(currentHover, o.SymbolID);
            }
            if (o.SymbolID == 95) { GoBack(); return; }
        }

        youngRect = new Rectangle(50, 150, 240, 200);
        oldRect = new Rectangle(350, 150, 240, 200);

        DrawSelectionUI(g, currentHover != "" ? currentHover : fingerHover);

        // Finger dot + progress ring
        if (fingerX >= 0)
        {
            g.FillEllipse(Brushes.Gold, fingerX - 8, fingerY - 8, 16, 16);
            if (fingerHover != null && hoverProgress > 0)
            {
                Rectangle hr = fingerHover == "Young" ? youngRect : oldRect;
                int cx2 = hr.X + hr.Width / 2, cy2 = hr.Y + hr.Height / 2;
                using (Pen arc = new Pen(Color.Gold, 5))
                    g.DrawArc(arc, cx2 - 30, cy2 - 30, 60, 60, -90, (int)(360 * hoverProgress));
            }
        }

        // Gesture legend
        Font lf = new Font("Arial", 10);
        g.DrawString("☝ Point = aim   ✊ Fist = select   🤚 Palm = back",
                     lf, Brushes.Gray, 120, Height - 28);
    }

    private void DrawSelectionUI(Graphics g, string hover)
    {
        g.Clear(Color.FromArgb(247, 243, 232));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color darkNavy = Color.FromArgb(43, 38, 87);
        Color hoverTeal = Color.FromArgb(64, 184, 184);

        using (Brush b = new SolidBrush(hover == "Young" ? hoverTeal : darkNavy))
            FillRoundedRect(g, b, youngRect, 30);
        g.DrawString("Young Teacher", new Font("Segoe UI", 16, FontStyle.Bold), Brushes.White, 80, 230);

        using (Brush b = new SolidBrush(hover == "Old" ? hoverTeal : darkNavy))
            FillRoundedRect(g, b, oldRect, 30);
        g.DrawString("Old Teacher", new Font("Segoe UI", 16, FontStyle.Bold), Brushes.White, 390, 230);
    }

    private void HandleTuioHover(string sel, int symbolId)
    {
        bool isYoung = (symbolId == 10 || symbolId == 11);
        bool isOld = (symbolId == 12 || symbolId == 13);
        if (sel == "Young" && !isYoung) return;
        if (sel == "Old" && !isOld) return;
        if (sel != lastHovered) { hoverStart = DateTime.Now; lastHovered = sel; }
        if ((DateTime.Now - hoverStart).TotalSeconds > 2.0)
        { this.Invoke((MethodInvoker)delegate { Navigate(sel, symbolId); }); hoverStart = DateTime.MaxValue; }
    }

    private void FillRoundedRect(Graphics g, Brush b, Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad, rad, 180, 90);
        p.AddArc(r.Right - rad, r.Y, rad, rad, 270, 90);
        p.AddArc(r.Right - rad, r.Bottom - rad, rad, rad, 0, 90);
        p.AddArc(r.X, r.Bottom - rad, rad, rad, 90, 90);
        p.CloseFigure();
        g.FillPath(b, p);
    }

    private bool TryParseXY(string msg, out int x, out int y)
    {
        x = y = 0;
        string[] p = msg.Split(',');
        return p.Length == 2 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y);
    }

    public void addTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void updateTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void refresh(TuioTime ft)
    {
        if (!this.IsDisposed && this.Visible)
            this.Invoke((MethodInvoker)delegate { Invalidate(); });
    }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
}