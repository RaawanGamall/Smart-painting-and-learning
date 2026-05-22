using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TUIO;

public class AnimalPage : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;

    // ── Content images ──
    Image cow;
    Image Tiger;
    Image Giraffe;
    Image horse;
    Image lion;
    Image rabbite;
    Image bgImage, cancel;

    // ── State ──
    bool showhorse = false; bool showlion = false; bool showGiraffe = false; bool showcow = false; bool showTiger = false; bool showrabbite = false;
    string currentName = "";
    string currentFact = "";
    int yoloX = -1, yoloY = -1;

    // ── Star trail (laser + mediapipe drawing) ──
    struct TrailPoint { public int X, Y; public DateTime Time; public bool IsLaser; }
    List<TrailPoint> trail = new List<TrailPoint>();
    const int TRAIL_MS = 1500;  // trail fades after 1.5 seconds

    // ── Laser click overlay ──
    int laserClickX = -1, laserClickY = -1;
    DateTime laserClickTime = DateTime.MinValue;
    const int LASER_SHOW_MS = 3000;  // show image 3 seconds after laser click

    Font font = new Font("Comic Sans MS", 22, FontStyle.Bold);
    Font factFont = new Font("Arial", 14, FontStyle.Italic);
    int width = 640;
    int height = 480;

    System.Windows.Forms.Timer trailTimer;

    public AnimalPage(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(width, height);
        this.Text = "Animals";
        objectList = new Dictionary<long, TuioObject>();

        cow = SafeLoad("cow.png", 200, 200);
        Tiger = SafeLoad("tiger.png", 200, 200);
        Giraffe = SafeLoad("giraffe.png", 200, 200);
        horse = SafeLoad("horse.png", 200, 200);
        lion = SafeLoad("lion.png", 200, 200);
        rabbite = SafeLoad("rabbite.png", 200, 200);
        bgImage = SafeLoad("Garden.jpeg", width, height);
        cancel = SafeLoad("cancel.png", 50, 50);

        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);

        // Subscribe to shared dispatchers
        YoloDispatcher.OnMessage += OnYoloMessage;
        PaintDispatcher.OnMessage += OnPaintMessage;

        // Timer to fade trail smoothly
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

    // ── YOLO object tracking ──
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
                if (lbl == "COW") { showcow = true; currentName = "Cow"; currentFact = "Cows give us milk!"; }
                else if (lbl == "TIGER") { showTiger = true; currentName = "Tiger"; currentFact = "Tigers can swim!"; }
                else if (lbl == "GIRAFFE") { showGiraffe = true; currentName = "Giraffe"; currentFact = "Giraffes are the tallest!"; }
                else if (lbl == "HORSE") { showhorse = true; currentName = "Horse"; currentFact = "Horses can sleep standing!"; }
                else if (lbl == "LION") { showlion = true; currentName = "Lion"; currentFact = "Lions roar loudly!"; }
                else if (lbl == "RABBIT") { showrabbite = true; currentName = "Rabbit"; currentFact = "Rabbits love carrots!"; }
                Invalidate();
            }));
        }
        catch { }
    }

    // ── MediaPipe / Laser drawing ──
    private void OnPaintMessage(string msg)
    {
        try
        {
            this.Invoke((Action)(() =>
            {
                msg = msg.Trim();

                if (msg == "CLEAR")
                {
                    trail.Clear();
                    laserClickX = laserClickY = -1;
                    Invalidate();
                    return;
                }

                // Laser hover-click: show image at laser position for 3 seconds
                if (msg.StartsWith("LASER_CLICK|"))
                {
                    string[] p = msg.Split('|');
                    laserClickX = int.Parse(p[1]) * width / 640;
                    laserClickY = int.Parse(p[2]) * height / 480;
                    laserClickTime = DateTime.Now;
                    Invalidate();
                    return;
                }

                if (msg == "BREAK") return;  // stroke separator — trail handles naturally

                if (msg.Contains(","))
                {
                    string[] p = msg.Split(',');
                    int px = int.Parse(p[0]) * width / 640;
                    int py = int.Parse(p[1]) * height / 480;
                    trail.Add(new TrailPoint
                    {
                        X = px,
                        Y = py,
                        Time = DateTime.Now,
                        IsLaser = true
                    });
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

    // ── TUIO ──
    public void addTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList[o.SessionID] = o;
            yoloX = -1; yoloY = -1;
            ResetAll();
            if (o.SymbolID == 12) { showcow = true; currentName = "Cow"; currentFact = "Cows give us milk!"; }
            else if (o.SymbolID == 13) { showTiger = true; currentName = "Tiger"; currentFact = "Tigers can swim!"; }
            else if (o.SymbolID == 14) { showGiraffe = true; currentName = "Giraffe"; currentFact = "Giraffes are the tallest!"; }
            else if (o.SymbolID == 15) { showrabbite = true; currentName = "Rabbite"; currentFact = ""; }
            else if (o.SymbolID == 16) { showhorse = true; currentName = "Horse"; currentFact = "Horses can sleep standing!"; }
            else if (o.SymbolID == 17) { showlion = true; currentName = "Lion"; currentFact = "Lions roar loudly!"; }
        }
    }

    private void ResetAll()
    { showcow = showTiger = showGiraffe = showhorse = showlion = showrabbite = false; currentName = ""; currentFact = ""; }

    public void removeTuioObject(TuioObject o)
    { lock (objectList) { objectList.Remove(o.SessionID); ResetAll(); } }

    public void refresh(TuioTime ft) { Invalidate(); }

    // ── PAINTING ──
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Background
        g.DrawImage(bgImage, 0, 0, width, height);
        g.DrawImage(cancel, 10, 5, 45, 45);

        // Back button label
        g.DrawString("Back", new Font("Arial", 10, FontStyle.Bold),
                     Brushes.White, 12, 50);

        // TUIO / YOLO object image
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
        if (ox >= 0) DrawItem(g, GetActiveImage(), ox, oy, angle);

        // Laser click popup (shown for LASER_SHOW_MS after hover-click)
        if (laserClickX >= 0 &&
            (DateTime.Now - laserClickTime).TotalMilliseconds < LASER_SHOW_MS)
        {
            DrawItem(g, GetActiveImage(), laserClickX, laserClickY, 0);
            double elapsed = (DateTime.Now - laserClickTime).TotalMilliseconds;
            double progress = elapsed / LASER_SHOW_MS;
            int barW = (int)((1.0 - progress) * 100);
            g.FillRectangle(Brushes.Gold, laserClickX - 50, laserClickY + 110,
                            barW, 8);
        }
        else if (laserClickX >= 0 &&
                 (DateTime.Now - laserClickTime).TotalMilliseconds >= LASER_SHOW_MS)
        { laserClickX = laserClickY = -1; }

        // ── STAR TRAIL ──
        DrawStarTrail(g);
    }

    private void DrawStarTrail(Graphics g)
    {
        DateTime now = DateTime.Now;
        for (int i = 0; i < trail.Count; i++)
        {
            var tp = trail[i];
            double age = (now - tp.Time).TotalMilliseconds;
            if (age > TRAIL_MS) continue;

            float alpha = (float)(1.0 - age / TRAIL_MS);
            int size = (int)(20 * alpha) + 4;

            // Glow halo
            using (var brush = new SolidBrush(
                Color.FromArgb((int)(80 * alpha), 255, 215, 0)))
                g.FillEllipse(brush,
                              tp.X - size, tp.Y - size,
                              size * 2, size * 2);

            // Star shape
            DrawStar(g, tp.X, tp.Y, size / 2 + 2, size + 3,
                     5, Color.FromArgb((int)(255 * alpha), 255, 220, 0));

            // White sparkle core
            int core = Math.Max(2, size / 4);
            g.FillEllipse(Brushes.White,
                          tp.X - core, tp.Y - core, core * 2, core * 2);
        }
    }

    private void DrawStar(Graphics g, int cx, int cy,
                          int innerR, int outerR, int points, Color color)
    {
        if (outerR < 2) return;
        PointF[] pts = new PointF[points * 2];
        for (int i = 0; i < points * 2; i++)
        {
            double angle = i * Math.PI / points - Math.PI / 2;
            int r = (i % 2 == 0) ? outerR : innerR;
            pts[i] = new PointF(cx + (float)(r * Math.Cos(angle)),
                                cy + (float)(r * Math.Sin(angle)));
        }
        using (var brush = new SolidBrush(color))
            g.FillPolygon(brush, pts);
    }

    private Image GetActiveImage()
    {
        if (showcow) return cow;
        if (showTiger) return Tiger;
        if (showGiraffe) return Giraffe;
        if (showhorse) return horse;
        if (showlion) return lion;
        if (showrabbite) return rabbite;
        return bgImage;
    }

    private void DrawItem(Graphics g, Image img, int ox, int oy, float angle = 0)
    {
        if (img == null) return;
        int imgW = 200, imgH = 200;
        int dx = Math.Max(0, Math.Min(width - imgW, ox - imgW / 2));
        int dy = Math.Max(0, Math.Min(height - imgH - 60, oy - imgH / 2));

        var state = g.Save();
        g.TranslateTransform(ox, oy);
        g.RotateTransform(angle);
        g.TranslateTransform(-ox, -oy);
        g.DrawImage(img, dx, dy, imgW, imgH);
        g.Restore(state);

        if (currentName != "")
        {
            // Name label with background
            SizeF sz = g.MeasureString(currentName, font);
            g.FillRectangle(new SolidBrush(Color.FromArgb(150, 0, 0, 0)),
                            dx, dy + imgH + 2, sz.Width + 8, sz.Height + 4);
            g.DrawString(currentName, font, Brushes.White,
                         dx + 4, dy + imgH + 4);
        }
        if (currentFact != "" && angle > 90 && angle < 270)
        {
            SizeF sz2 = g.MeasureString(currentFact, factFont);
            g.FillRectangle(new SolidBrush(Color.FromArgb(150, 0, 0, 0)),
                            dx, dy + imgH + 34, sz2.Width + 8, sz2.Height + 4);
            g.DrawString(currentFact, factFont, Brushes.White,
                         dx + 4, dy + imgH + 36);
        }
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