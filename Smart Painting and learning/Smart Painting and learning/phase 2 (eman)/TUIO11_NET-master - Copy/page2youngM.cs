using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TUIO;

public class page2youngM : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();
    private DateTime hoverStart = DateTime.MinValue;
    private string lastHovered = "";
    private Color btnColor = ColorTranslator.FromHtml("#2B2657");
    private Color colorHover = Color.FromArgb(64, 184, 184);


    // ── MediaPipe state ──
    int fingerX = -1, fingerY = -1;
    string fingerHover = null;
    DateTime fingerHoverStart = DateTime.MinValue;
    float hoverProgress = 0f;
    const double HOVER_SECS = 2.0;
    bool transitioning = false;

    protected override void OnVisibleChanged(EventArgs e)
    {
        {
            base.OnVisibleChanged(e);
            if (this.Visible) PaintDispatcher.OnMessage += OnGesture;
            else PaintDispatcher.OnMessage -= OnGesture;
        }
    }

    private void OnGesture(string msg)
    {
        {
            if (transitioning) return;
            try { { this.Invoke((Action)(() => HandleGesture(msg))); } } catch { { } }
        }
    }

    private void HandleGesture(string msg)
    {
        {
            msg = msg.Trim();
            if (msg == "OPEN_PALM") { { GoBack(); return; } }

            if (msg.Contains(",") && !msg.Contains("|"))
            {
                {
                    string[] parts = msg.Split(',');
                    if (parts.Length != 2) return;
                    if (!int.TryParse(parts[0], out int fx) || !int.TryParse(parts[1], out int fy)) return;
                    fingerX = fx * Width / 640;
                    fingerY = fy * Height / 480;

                    string nowHover = null;
                    Rectangle wbRect = new Rectangle(70, 240, 180, 50);
                    Rectangle mnuRect = new Rectangle(70, 310, 180, 50);
                    if (wbRect.Contains(fingerX, fingerY)) nowHover = "Whiteboard";
                    else if (mnuRect.Contains(fingerX, fingerY)) nowHover = "Menu";

                    if (nowHover != fingerHover)
                    { { fingerHover = nowHover; fingerHoverStart = nowHover != null ? DateTime.Now : DateTime.MinValue; hoverProgress = 0f; } }
                    else if (fingerHover != null)
                    {
                        {
                            double s = (DateTime.Now - fingerHoverStart).TotalSeconds;
                            hoverProgress = (float)Math.Min(1.0, s / HOVER_SECS);
                            if (s >= HOVER_SECS) { { transitioning = true; GotoPage(fingerHover); } }
                        }
                    }
                    Invalidate();
                    return;
                }
            }

            if (msg == "FIST" && fingerHover != null)
            { { transitioning = true; GotoPage(fingerHover); } }
        }
    }

    private void GotoPage(string sel)
    {
        {
            this.Invoke((MethodInvoker)delegate {
                {
                    client.removeTuioListener(this);
                    this.Hide();
                    if (sel == "Whiteboard") new TeacherWhiteboard(client).Show();
                    else new TeacherMenu(client).Show();
                    this.Close();
                }
            });
        }
    }

    private void GoBack()
    {
        {
            transitioning = true;
            this.Invoke((MethodInvoker)delegate {
                {
                    client.removeTuioListener(this);
                    this.Hide();
                    new TeacherChoice(client).Show();
                    this.Close();
                }
            });
        }
    }

    private void DrawFingerOverlay(Graphics g)
    {
        {
            if (fingerX < 0) return;
            g.FillEllipse(Brushes.Gold, fingerX - 8, fingerY - 8, 16, 16);
            if (fingerHover != null && hoverProgress > 0)
            {
                {
                    Rectangle hr = fingerHover == "Whiteboard"
                        ? new Rectangle(70, 240, 180, 50) : new Rectangle(70, 310, 180, 50);
                    int cx2 = hr.X + hr.Width / 2, cy2 = hr.Y + hr.Height / 2;
                    using (Pen arc = new Pen(Color.Gold, 4))
                        g.DrawArc(arc, cx2 - 22, cy2 - 22, 44, 44, -90, (int)(360 * hoverProgress));
                }
            }
            Font lf = new Font("Arial", 9);
            g.DrawString("☝ Point  ✊ Fist=select  🤚 Palm=back",
                         lf, Brushes.White, 10, Height - 20);
        }
    }


    public page2youngM(TuioClient tclient)
    {
        this.client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "page2youngM";
        try { this.BackgroundImage = Image.FromFile("page2youngmal.png"); this.BackgroundImageLayout = ImageLayout.Stretch; } catch { }
        this.DoubleBuffered = true;
        this.StartPosition = FormStartPosition.CenterScreen;
        client.removeTuioListener(this);
        client.addTuioListener(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        DrawModernButton(g, "Whiteboard", 70, 240, lastHovered == "Whiteboard" || fingerHover == "Whiteboard");
        DrawModernButton(g, "Menu", 70, 310, lastHovered == "Menu" || fingerHover == "Menu");
        DrawFingerOverlay(g);
        HandleTuioSelection();
    }

    private void DrawModernButton(Graphics g, string text, int x, int y, bool hovered)
    {
        using (Brush bg = new SolidBrush(hovered ? colorHover : btnColor))
        {
            Rectangle rect = new Rectangle(x, y, 180, 50);
            GraphicsPath path = new GraphicsPath();
            int d = 25;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            g.FillPath(bg, path);
            g.DrawString(text, new Font("Segoe UI", 12, FontStyle.Bold), Brushes.White, x + 40, y + 13);
        }
    }

    private void HandleTuioSelection()
    {
        string currentFound = "";
        lock (objectList)
        {
            foreach (TuioObject o in objectList.Values)
            {
                if (o.SymbolID == 95) { GoBack(); return; }
                if (o.SymbolID == 11)
                {
                    int lx = (int)(o.X * this.Width);
                    int ly = (int)(o.Y * this.Height);
                    if (lx >= 70 && lx <= 250)
                    {
                        if (ly >= 240 && ly <= 290) currentFound = "Whiteboard";
                        else if (ly >= 310 && ly <= 365) currentFound = "Menu";
                    }
                }
            }
        }
        if (currentFound == "") { lastHovered = ""; hoverStart = DateTime.MinValue; return; }
        if (currentFound != lastHovered) { hoverStart = DateTime.Now; lastHovered = currentFound; }
        if (hoverStart != DateTime.MinValue && (DateTime.Now - hoverStart).TotalSeconds > 2.0)
        {
            transitioning = true;
            GotoPage(currentFound);
            hoverStart = DateTime.MaxValue;
        }
    }

    public void refresh(TuioTime ft)
    {
        if (!this.IsDisposed && this.Visible)
            this.Invoke((MethodInvoker)delegate { Invalidate(); });
    }
    public void addTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void updateTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
}