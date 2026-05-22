using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TUIO;

public class KidMainPage : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;

    private Timer animationTimer;
    private float floatingOffset1 = 0;
    private float floatingOffset2 = 0;
    private float rotationAngle = 0;

    private string hoveredSubject = null;
    private Rectangle mathBox;
    private Rectangle englishBox;

    Font titleFont = new Font("Arial", 36, FontStyle.Bold);
    Font subtitleFont = new Font("Arial", 14);
    Font buttonFont = new Font("Arial", 28, FontStyle.Bold);
    Font smallFont = new Font("Arial", 11);
    Font profileFont = new Font("Arial", 10, FontStyle.Bold);

    bool isTransitioning = false;

    int mathStars = 3;
    int englishStars = 5;

    // ── MediaPipe finger hover ──
    int fingerX = -1, fingerY = -1;
    string fingerHover = null;
    DateTime fingerHoverStart = DateTime.MinValue;
    const double HOVER_SECS = 2.0;
    float hoverProgress = 0f;

    public KidMainPage(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(1024, 768);
        this.Text = "Kids 4-8 Main Page";
        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);

        objectList = new Dictionary<long, TuioObject>();
        client.addTuioListener(this);
        this.MouseMove += OnMouseMove;

        animationTimer = new Timer();
        animationTimer.Interval = 30;
        animationTimer.Tick += (s, e) =>
        {
            floatingOffset1 += 0.05f;
            floatingOffset2 += 0.04f;
            rotationAngle += 0.5f;
            if (rotationAngle >= 360) rotationAngle = 0;
            Invalidate();
        };
        animationTimer.Start();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (this.Visible)
            PaintDispatcher.OnMessage += OnPaintMessage;
        else
            PaintDispatcher.OnMessage -= OnPaintMessage;
    }

    // ── MediaPipe / Laser messages ──
    private void OnPaintMessage(string msg)
    {
        try
        {
            this.Invoke((Action)(() =>
            {
                msg = msg.Trim();

                // SWIPE_LEFT = go back to page1
                if (msg == "SWIPE_LEFT")
                {
                    if (!isTransitioning) GoBack();
                    return;
                }

                // x,y = finger position — check which card it hovers
                if (msg.Contains(",") && !msg.Contains("|"))
                {
                    string[] p = msg.Split(',');
                    if (p.Length == 2 && int.TryParse(p[0], out int fx)
                                      && int.TryParse(p[1], out int fy))
                    {
                        // Scale to our window
                        fingerX = fx * Width / 640;
                        fingerY = fy * Height / 480;

                        string nowHover = null;
                        if (mathBox.Contains(fingerX, fingerY)) nowHover = "math";
                        else if (englishBox.Contains(fingerX, fingerY)) nowHover = "english";

                        if (nowHover != fingerHover)
                        {
                            fingerHover = nowHover;
                            fingerHoverStart = nowHover != null ? DateTime.Now : DateTime.MinValue;
                            hoverProgress = 0f;
                        }
                        else if (fingerHover != null)
                        {
                            double secs = (DateTime.Now - fingerHoverStart).TotalSeconds;
                            hoverProgress = (float)Math.Min(1.0, secs / HOVER_SECS);
                            if (secs >= HOVER_SECS && !isTransitioning)
                            {
                                isTransitioning = true;
                                animationTimer.Stop();
                                if (fingerHover == "math")
                                { KidMathPage mp = new KidMathPage(client); mp.Show(); this.Hide(); }
                                else
                                { KidEnglishPage ep = new KidEnglishPage(client); ep.Show(); this.Hide(); }
                            }
                        }
                    }
                }
            }));
        }
        catch { }
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        string prev = hoveredSubject;
        if (mathBox.Contains(e.Location)) hoveredSubject = "math";
        else if (englishBox.Contains(e.Location)) hoveredSubject = "english";
        else hoveredSubject = null;
        if (prev != hoveredSubject) Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        using (LinearGradientBrush bg = new LinearGradientBrush(
            this.ClientRectangle,
            ColorTranslator.FromHtml("#DBEAFE"),
            ColorTranslator.FromHtml("#FCE7F3"), 45f))
            g.FillRectangle(bg, this.ClientRectangle);

        DrawDecorativeElements(g);
        DrawHeader(g);
        DrawTitle(g);

        int cardW = 300, cardH = 240, gap = 60;
        int startX = (Width - (cardW * 2 + gap)) / 2;
        int cardY = Height / 2 - cardH / 2 + 20;

        mathBox = new Rectangle(startX, cardY, cardW, cardH);
        englishBox = new Rectangle(startX + cardW + gap, cardY, cardW, cardH);

        bool mathHov = hoveredSubject == "math" || fingerHover == "math";
        bool englishHov = hoveredSubject == "english" || fingerHover == "english";

        DrawSubjectCard(g, mathBox, "Math", "📐",
            ColorTranslator.FromHtml("#F87171"),
            ColorTranslator.FromHtml("#FB923C"), mathStars, mathHov);
        DrawSubjectCard(g, englishBox, "English", "📚",
            ColorTranslator.FromHtml("#4ADE80"),
            ColorTranslator.FromHtml("#10B981"), englishStars, englishHov);

        // Finger hover progress ring
        if (fingerHover != null && hoverProgress > 0)
        {
            Rectangle hoverCard = fingerHover == "math" ? mathBox : englishBox;
            int cx2 = hoverCard.X + hoverCard.Width / 2;
            int cy2 = hoverCard.Y + hoverCard.Height / 2;
            using (Pen ring = new Pen(Color.FromArgb(220, 255, 215, 0), 5))
                g.DrawArc(ring, cx2 - 30, cy2 - 30, 60, 60,
                          -90, (int)(360 * hoverProgress));
            // Finger dot
            if (fingerX >= 0)
                g.FillEllipse(Brushes.Gold, fingerX - 8, fingerY - 8, 16, 16);
        }

        DrawProgressSummary(g);

        // TUIO fallback
        if (!isTransitioning) CheckTuioInteractions();
    }

    void GoBack()
    {
        isTransitioning = true;
        animationTimer.Stop();
        page1 p = new page1(client);
        p.Show();
        this.Hide();
    }

    private void DrawDecorativeElements(Graphics g)
    {
        float c1y = 80 + (float)Math.Sin(floatingOffset1) * 20;
        using (Pen p = new Pen(Color.FromArgb(50, 251, 191, 36), 8))
            g.DrawEllipse(p, 80, c1y, 60, 60);
        float s1y = 120 + (float)Math.Sin(floatingOffset2) * 15;
        using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 96, 165, 250)))
        {
            g.TranslateTransform(Width - 150, s1y); g.RotateTransform(12);
            g.FillRectangle(b, -30, -30, 60, 60); g.ResetTransform();
        }
        float c2y = Height - 160 + (float)Math.Sin(floatingOffset1 + Math.PI) * 20;
        using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 244, 114, 182)))
            g.FillEllipse(b, 120, c2y, 50, 50);
    }

    private void DrawHeader(Graphics g)
    {
        int hY = 30, ps = 48;
        Rectangle pr = new Rectangle(30, hY, ps, ps);
        using (LinearGradientBrush b = new LinearGradientBrush(pr,
            ColorTranslator.FromHtml("#3B82F6"),
            ColorTranslator.FromHtml("#A855F7"),
            LinearGradientMode.ForwardDiagonal))
            g.FillEllipse(b, pr);
        using (Pen p = new Pen(Color.White, 3))
        { g.DrawEllipse(p, 42, 40, 14, 14); g.DrawArc(p, 36, 54, 26, 20, 200, 140); }
        g.DrawString("Welcome back!", smallFont, Brushes.Gray, 88, hY + 2);
        g.DrawString("Little Learner", profileFont, Brushes.Black, 88, hY + 18);

        // Gesture hint
        g.DrawString("☝ Hover card 2s = select  |  ✊ Swipe Left = back",
                     smallFont, Brushes.Gray, Width / 2 - 180, hY + 10);

        Rectangle sr = new Rectangle(Width - 70, hY, 48, 48);
        g.FillEllipse(Brushes.White, sr);
        using (Pen p = new Pen(Color.Gray, 2))
        {
            int gcx = sr.X + 24, gcy = sr.Y + 24;
            g.DrawEllipse(p, gcx - 8, gcy - 8, 16, 16);
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3;
                g.DrawLine(p, gcx + (int)(12 * Math.Cos(a)), gcy + (int)(12 * Math.Sin(a)),
                             gcx + (int)(16 * Math.Cos(a)), gcy + (int)(16 * Math.Sin(a)));
            }
        }
    }

    private void DrawTitle(Graphics g)
    {
        string title = "Choose Your Adventure!";
        string subtitle = "What would you like to learn today?";
        SizeF ts = g.MeasureString(title, titleFont);
        SizeF ss = g.MeasureString(subtitle, subtitleFont);
        int tx = (Width - (int)ts.Width) / 2, ty = 140;
        using (LinearGradientBrush b = new LinearGradientBrush(
            new Rectangle(tx, ty, (int)ts.Width, (int)ts.Height),
            ColorTranslator.FromHtml("#9333EA"),
            ColorTranslator.FromHtml("#DB2777"),
            LinearGradientMode.Horizontal))
            g.DrawString(title, titleFont, b, tx, ty);
        g.DrawString(subtitle, subtitleFont, Brushes.Gray,
                     (Width - (int)ss.Width) / 2, ty + 45);
    }

    private void DrawSubjectCard(Graphics g, Rectangle rect, string name,
        string icon, Color c1, Color c2, int stars, bool hovered)
    {
        Rectangle cr = rect;
        if (hovered) cr.Y -= 8;
        GraphicsPath path = GetRoundedRect(cr, 25);
        using (GraphicsPath sh = GetRoundedRect(
            new Rectangle(cr.X + 4, cr.Y + 4, cr.Width, cr.Height), 25))
        using (SolidBrush sb = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
            g.FillPath(sb, sh);
        using (LinearGradientBrush b = new LinearGradientBrush(cr,
            hovered ? ControlPaint.Dark(c1, -0.1f) : c1,
            hovered ? ControlPaint.Dark(c2, -0.1f) : c2,
            LinearGradientMode.ForwardDiagonal))
            g.FillPath(b, path);
        int sy2 = cr.Y + 15, sx2 = cr.Right - 15;
        for (int i = 4; i >= 0; i--) DrawStar(g, sx2 - (i * 20), sy2, 16, i < stars);
        int ibs = 90;
        Rectangle ibr = new Rectangle(cr.X + (cr.Width - ibs) / 2, cr.Y + 40, ibs, ibs);
        using (SolidBrush ib = new SolidBrush(Color.FromArgb(50, 255, 255, 255)))
            g.FillEllipse(ib, ibr);
        Font iFont = new Font("Segoe UI Emoji", 40);
        SizeF isz = g.MeasureString(icon, iFont);
        g.DrawString(icon, iFont, Brushes.White,
            ibr.X + (ibs - isz.Width) / 2, ibr.Y + (ibs - isz.Height) / 2);
        SizeF ns = g.MeasureString(name, buttonFont);
        g.DrawString(name, buttonFont, Brushes.White,
            cr.X + (cr.Width - ns.Width) / 2, cr.Y + 145);
        if (hovered)
        {
            Font hf = new Font("Arial", 11);
            string ht = "Hover to start!";
            SizeF hs = g.MeasureString(ht, hf);
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                g.DrawString(ht, hf, hb, cr.X + (cr.Width - hs.Width) / 2, cr.Bottom - 30);
            using (Pen pp = new Pen(Color.FromArgb(100, 255, 255, 255), 4))
                g.DrawPath(pp, path);
        }
        path.Dispose();
    }

    private void DrawStar(Graphics g, int x, int y, int size, bool filled)
    {
        PointF[] pts = new PointF[10];
        double a = -Math.PI / 2;
        for (int i = 0; i < 10; i++)
        {
            double r = (i % 2 == 0) ? size : size / 2.5;
            pts[i] = new PointF(x + (float)(r * Math.Cos(a)), y + (float)(r * Math.Sin(a)));
            a += Math.PI / 5;
        }
        if (filled)
        {
            using (SolidBrush b = new SolidBrush(ColorTranslator.FromHtml("#FCD34D")))
                g.FillPolygon(b, pts);
            using (Pen p = new Pen(ColorTranslator.FromHtml("#FBBF24"), 1.5f))
                g.DrawPolygon(p, pts);
        }
        else
        {
            using (Pen p = new Pen(Color.FromArgb(80, 255, 255, 255), 1.5f))
                g.DrawPolygon(p, pts);
        }
    }

    private void DrawProgressSummary(Graphics g)
    {
        int total = mathStars + englishStars;
        Rectangle sr = new Rectangle(Width / 2 - 250, Height - 110, 500, 60);
        using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
        { GraphicsPath p = GetRoundedRect(sr, 20); g.FillPath(b, p); p.Dispose(); }
        DrawStar(g, sr.X + 30, sr.Y + 30, 14, true);
        Font sf2 = new Font("Arial", 13, FontStyle.Bold);
        g.DrawString($"{total} Stars Earned", sf2, Brushes.Black, sr.X + 55, sr.Y + 18);
        using (Pen p = new Pen(Color.LightGray, 2))
            g.DrawLine(p, sr.X + 220, sr.Y + 15, sr.X + 220, sr.Bottom - 15);
        Font ef = new Font("Arial", 11);
        g.DrawString("Keep learning to unlock more achievements! 🎉",
                     ef, Brushes.Gray, sr.X + 240, sr.Y + 22);
    }

    private GraphicsPath GetRoundedRect(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, rad, rad, 180, 90);
        p.AddArc(r.Right - rad, r.Y, rad, rad, 270, 90);
        p.AddArc(r.Right - rad, r.Bottom - rad, rad, rad, 0, 90);
        p.AddArc(r.X, r.Bottom - rad, rad, rad, 90, 90);
        p.CloseFigure();
        return p;
    }

    private void CheckTuioInteractions()
    {
        lock (objectList)
        {
            foreach (TuioObject o in objectList.Values)
            {
                if (o.SymbolID == 100)
                {
                    int x = o.getScreenX(Width), y = o.getScreenY(Height);
                    if (mathBox.Contains(x, y))
                    {
                        isTransitioning = true; animationTimer.Stop();
                        new KidMathPage(client).Show(); this.Hide(); return;
                    }
                    else if (englishBox.Contains(x, y))
                    {
                        isTransitioning = true; animationTimer.Stop();
                        new KidEnglishPage(client).Show(); this.Hide(); return;
                    }
                }
                if (o.SymbolID == 95) { GoBack(); return; }
            }
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    { animationTimer?.Stop(); base.OnFormClosing(e); }

    public void addTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void updateTuioObject(TuioObject o) { }
    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
    public void refresh(TuioTime ft) { Invalidate(); }
}