using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TUIO;

public class NumberPage : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;

    Image one, two, three, four, five, six, seven, eight, nine, ten, cat, num, cancel;

    bool showone = false, showtwo = false, showthree = false, showfour = false, showfive = false;
    bool showsix = false, showseven = false, showeight = false, shownine = false, showten = false;

    string currentName = "";
    int currentCount = 0;
    int yoloX = -1, yoloY = -1;

    // ── Star trail ──
    struct TrailPoint { public int X, Y; public DateTime Time; }
    List<TrailPoint> trail = new List<TrailPoint>();
    const int TRAIL_MS = 1500;

    // ── Laser click ──
    int laserClickX = -1, laserClickY = -1;
    DateTime laserClickTime = DateTime.MinValue;
    const int LASER_SHOW_MS = 3000;

    Font font = new Font("Comic Sans MS", 28, FontStyle.Bold);
    int width = 640;
    int height = 480;

    System.Windows.Forms.Timer trailTimer;

    public NumberPage(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(width, height);
        this.Text = "Numbers";
        objectList = new Dictionary<long, TuioObject>();

        one = SafeLoad("1.png", 120, 120); two = SafeLoad("2.png", 120, 120);
        three = SafeLoad("3.png", 120, 120); four = SafeLoad("4.png", 120, 120);
        five = SafeLoad("5.png", 120, 120); six = SafeLoad("6.png", 120, 120);
        seven = SafeLoad("7.png", 120, 120); eight = SafeLoad("8.png", 120, 120);
        nine = SafeLoad("9.png", 120, 120); ten = SafeLoad("10.png", 120, 120);
        num = SafeLoad("num1.jpg", width, height);
        cat = SafeLoad("cat.png", 60, 60);
        cancel = SafeLoad("cancel.png", 50, 50);

        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);

        YoloDispatcher.OnMessage += OnYoloMessage;
        PaintDispatcher.OnMessage += OnPaintMessage;

        trailTimer = new System.Windows.Forms.Timer();
        trailTimer.Interval = 30;
        trailTimer.Tick += (s, e) => { PruneTrail(); Invalidate(); };
        trailTimer.Start();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (this.Visible)
        {
            YoloDispatcher.OnMessage += OnYoloMessage;
            PaintDispatcher.OnMessage += OnPaintMessage;
            trailTimer.Start();
        }
        else
        {
            YoloDispatcher.OnMessage -= OnYoloMessage;
            PaintDispatcher.OnMessage -= OnPaintMessage;
            trailTimer.Stop();
        }
    }

    private void OnYoloMessage(string raw)
    {
        try
        {
            string upper = raw.Trim().ToUpper();
            string[] parts = upper.Split('|');
            string lbl = parts[0];
            int cx = parts.Length > 1 ? int.Parse(parts[1]) : width / 2;
            int cy = parts.Length > 2 ? int.Parse(parts[2]) : height / 2;
            int fx = cx * width / 640;
            int fy = cy * height / 480;
            this.Invoke((Action)(() =>
            {
                ResetAll(); yoloX = fx; yoloY = fy;
                if (lbl == "NUMBER_1") { showone = true; currentName = "One"; currentCount = 1; }
                else if (lbl == "NUMBER_2") { showtwo = true; currentName = "Two"; currentCount = 2; }
                else if (lbl == "NUMBER_3") { showthree = true; currentName = "Three"; currentCount = 3; }
                else if (lbl == "NUMBER_4") { showfour = true; currentName = "Four"; currentCount = 4; }
                else if (lbl == "NUMBER_5") { showfive = true; currentName = "Five"; currentCount = 5; }
                else if (lbl == "NUMBER_6") { showsix = true; currentName = "Six"; currentCount = 6; }
                else if (lbl == "NUMBER_7") { showseven = true; currentName = "Seven"; currentCount = 7; }
                else if (lbl == "NUMBER_8") { showeight = true; currentName = "Eight"; currentCount = 8; }
                else if (lbl == "NUMBER_9") { shownine = true; currentName = "Nine"; currentCount = 9; }
                Invalidate();
            }));
        }
        catch { }
    }

    private void OnPaintMessage(string msg)
    {
        try
        {
            this.Invoke((Action)(() =>
            {
                msg = msg.Trim();
                if (msg == "CLEAR") { trail.Clear(); laserClickX = -1; Invalidate(); return; }
                if (msg.StartsWith("LASER_CLICK|"))
                {
                    string[] p = msg.Split('|');
                    laserClickX = int.Parse(p[1]) * width / 640;
                    laserClickY = int.Parse(p[2]) * height / 480;
                    laserClickTime = DateTime.Now;
                    Invalidate(); return;
                }
                if (msg == "BREAK") return;
                if (msg.Contains(","))
                {
                    string[] p = msg.Split(',');
                    int px = int.Parse(p[0]) * width / 640;
                    int py = int.Parse(p[1]) * height / 480;
                    trail.Add(new TrailPoint { X = px, Y = py, Time = DateTime.Now });
                }
            }));
        }
        catch { }
    }

    void PruneTrail()
    {
        DateTime cutoff = DateTime.Now.AddMilliseconds(-TRAIL_MS);
        trail.RemoveAll(tp => tp.Time < cutoff);
    }

    public void addTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList[o.SessionID] = o;
            yoloX = -1; yoloY = -1; ResetAll();
            if (o.SymbolID == 25) { showone = true; currentName = "One"; currentCount = 1; }
            else if (o.SymbolID == 26) { showtwo = true; currentName = "Two"; currentCount = 2; }
            else if (o.SymbolID == 27) { showthree = true; currentName = "Three"; currentCount = 3; }
            else if (o.SymbolID == 28) { showfour = true; currentName = "Four"; currentCount = 4; }
            else if (o.SymbolID == 29) { showfive = true; currentName = "Five"; currentCount = 5; }
            else if (o.SymbolID == 30) { showsix = true; currentName = "Six"; currentCount = 6; }
            else if (o.SymbolID == 31) { showseven = true; currentName = "Seven"; currentCount = 7; }
            else if (o.SymbolID == 32) { showeight = true; currentName = "Eight"; currentCount = 8; }
            else if (o.SymbolID == 33) { shownine = true; currentName = "Nine"; currentCount = 9; }
            else if (o.SymbolID == 34) { showten = true; currentName = "Ten"; currentCount = 10; }
        }
    }

    void ResetAll()
    {
        showone = showtwo = showthree = showfour = showfive = showsix = showseven = showeight = shownine = showten = false;
        currentName = ""; currentCount = 0;
    }

    public void removeTuioObject(TuioObject o)
    { lock (objectList) { objectList.Remove(o.SessionID); ResetAll(); } }

    public void refresh(TuioTime ft) { Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        g.DrawImage(num, 0, 0, width, height);
        g.DrawImage(cancel, 10, 5, 45, 45);
        g.DrawString("Back", new Font("Arial", 10, FontStyle.Bold), Brushes.White, 12, 50);

        int ox = -1, oy = -1; float angle = 0;
        lock (objectList)
        {
            foreach (TuioObject tobj in objectList.Values)
                if (tobj.SymbolID == 95) { GoBack(); return; }

            if (yoloX >= 0) { ox = yoloX; oy = yoloY; }
            else if (objectList.Count > 0)
                foreach (TuioObject tobj in objectList.Values)
                {
                    ox = tobj.getScreenX(width); oy = tobj.getScreenY(height);
                    angle = (float)(tobj.Angle / Math.PI * 180.0f); break;
                }
        }

        Image numImg = GetActiveImage();
        if (ox >= 0 && numImg != null) DrawNumberItem(g, numImg, ox, oy, angle);

        // Laser click
        if (laserClickX >= 0 &&
            (DateTime.Now - laserClickTime).TotalMilliseconds < LASER_SHOW_MS)
        {
            if (numImg != null) DrawNumberItem(g, numImg, laserClickX, laserClickY, 0);
        }
        else if (laserClickX >= 0) laserClickX = laserClickY = -1;

        DrawStarTrail(g);
    }

    private void DrawNumberItem(Graphics g, Image img, int ox, int oy, float angle)
    {
        int imgW = 200, imgH = 200;
        int dx = Math.Max(0, Math.Min(width - imgW, ox - imgW / 2));
        int dy = Math.Max(0, Math.Min(height - imgH - 90, oy - imgH / 2));

        var state = g.Save();
        g.TranslateTransform(ox, oy); g.RotateTransform(angle); g.TranslateTransform(-ox, -oy);
        g.DrawImage(img, dx, dy, imgW, imgH);
        g.Restore(state);

        if (currentName != "")
        {
            SizeF sz = g.MeasureString(currentName, font);
            g.FillRectangle(new SolidBrush(Color.FromArgb(150, 0, 0, 0)),
                            dx, dy + imgH + 2, sz.Width + 8, sz.Height + 4);
            g.DrawString(currentName, font, Brushes.Yellow, dx + 4, dy + imgH + 4);
        }

        // Cat row
        if (currentCount > 0)
        {
            int catSize = currentCount <= 6 ? 55 : 40;
            int spacing = catSize + 3;
            int startX = Math.Max(0, width / 2 - (currentCount * spacing) / 2);
            int catY = Math.Min(dy + imgH + 46, height - catSize - 5);
            for (int i = 0; i < currentCount; i++)
            {
                int cx2 = startX + i * spacing;
                if (cx2 + catSize < width)
                    g.DrawImage(cat, new Rectangle(cx2, catY, catSize, catSize));
            }
        }
    }

    private void DrawStarTrail(Graphics g)
    {
        DateTime now = DateTime.Now;
        foreach (var tp in trail)
        {
            double age = (now - tp.Time).TotalMilliseconds;
            if (age > TRAIL_MS) continue;
            float alpha = (float)(1.0 - age / TRAIL_MS);
            int size = (int)(18 * alpha) + 3;
            using (var brush = new SolidBrush(Color.FromArgb((int)(70 * alpha), 255, 215, 0)))
                g.FillEllipse(brush, tp.X - size, tp.Y - size, size * 2, size * 2);
            DrawStar(g, tp.X, tp.Y, size / 2 + 2, size + 2, 5,
                     Color.FromArgb((int)(255 * alpha), 255, 220, 0));
            int core = Math.Max(2, size / 4);
            g.FillEllipse(Brushes.White, tp.X - core, tp.Y - core, core * 2, core * 2);
        }
    }

    private void DrawStar(Graphics g, int cx, int cy, int innerR, int outerR, int pts, Color color)
    {
        if (outerR < 2) return;
        PointF[] p = new PointF[pts * 2];
        for (int i = 0; i < pts * 2; i++)
        {
            double ang = i * Math.PI / pts - Math.PI / 2;
            int r = (i % 2 == 0) ? outerR : innerR;
            p[i] = new PointF(cx + (float)(r * Math.Cos(ang)), cy + (float)(r * Math.Sin(ang)));
        }
        using (var b = new SolidBrush(color)) g.FillPolygon(b, p);
    }

    Image GetActiveImage()
    {
        if (showone) return one; if (showtwo) return two;
        if (showthree) return three; if (showfour) return four;
        if (showfive) return five; if (showsix) return six;
        if (showseven) return seven; if (showeight) return eight;
        if (shownine) return nine; if (showten) return ten;
        return null;
    }

    void GoBack() { page1 p = new page1(client); p.Show(); this.Hide(); }

    public void updateTuioObject(TuioObject o) { }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }

    private Image SafeLoad(string path, int w, int h)
    {
        try { if (System.IO.File.Exists(path)) return Image.FromFile(path); } catch { }
        Bitmap bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h));
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.LightGray);
            using (Pen p = new Pen(Color.DarkGray, 3))
            {
                g.DrawRectangle(p, 0, 0, bmp.Width - 1, bmp.Height - 1);
                g.DrawLine(p, 0, 0, bmp.Width - 1, bmp.Height - 1);
                g.DrawLine(p, bmp.Width - 1, 0, 0, bmp.Height - 1);
            }
        }
        return bmp;
    }
}