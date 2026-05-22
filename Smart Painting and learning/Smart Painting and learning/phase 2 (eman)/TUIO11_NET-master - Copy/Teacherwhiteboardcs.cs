using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TUIO;

public class TeacherWhiteboard : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();

    List<Point> points = new List<Point>();
    bool wasDrawing = false;
    bool transitioning = false;

    Image board, pen, eraser;
    int W = 640, H = 480;

    // ── MediaPipe drawing state ──
    bool mpDrawing = false;
    string currentGesture = "";
    int fingerX = -1, fingerY = -1;

    public TeacherWhiteboard(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(W, H);
        this.Text = "Teacher Whiteboard";
        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);
        board = SafeLoad("board.jpeg", W, H);
        pen = SafeLoad("pen.png", 60, 60);
        eraser = SafeLoad("eraser.png", 60, 60);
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

        // ✌️ PEACE = erase canvas
        if (msg == "PEACE")
        {
            points.Clear();
            mpDrawing = false;
            currentGesture = "PEACE";
            Invalidate();
            return;
        }

        // ✊ FIST = finish current stroke
        if (msg == "FIST")
        {
            if (mpDrawing) points.Add(new Point(-1, -1));  // lift pen
            mpDrawing = false;
            currentGesture = "FIST";
            Invalidate();
            return;
        }

        // ☝️ INDEX position = draw
        if (msg.Contains(",") && !msg.Contains("|"))
        {
            string[] parts = msg.Split(',');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int fx) &&
                int.TryParse(parts[1], out int fy))
            {
                fingerX = fx * W / 640;
                fingerY = fy * H / 480;
                currentGesture = "INDEX";

                if (!mpDrawing) points.Add(new Point(-1, -1));  // pen down
                mpDrawing = true;
                points.Add(new Point(fingerX, fingerY));
                Invalidate();
            }
        }
    }

    void GoBack()
    {
        transitioning = true;
        this.Invoke((MethodInvoker)delegate {
            client.removeTuioListener(this);
            this.Hide();
            new TeacherChoice(client).Show();
            this.Close();
        });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.DrawImage(board, 0, 0, W, H);

        bool drawingNow = false;
        lock (objectList)
        {
            foreach (TuioObject o in objectList.Values)
            {
                int x = o.getScreenX(W), y = o.getScreenY(H);
                if (o.SymbolID == 99)
                {
                    drawingNow = true;
                    if (!wasDrawing) points.Add(new Point(-1, -1));
                    points.Add(new Point(x, y));
                    g.DrawImage(pen, x - 10, y - 50, 60, 60);
                }
                if (o.SymbolID == 98) { points.Clear(); g.DrawImage(eraser, x - 10, y - 50, 60, 60); }
                if (o.SymbolID == 95) { GoBack(); return; }
            }
        }
        wasDrawing = drawingNow;

        // Draw all strokes
        for (int i = 1; i < points.Count; i++)
        {
            if (points[i - 1].X == -1 || points[i].X == -1) continue;
            g.DrawLine(new Pen(Color.Black, 3), points[i - 1], points[i]);
        }

        // MediaPipe finger cursor
        if (fingerX >= 0)
        {
            Color cursorColor = currentGesture == "PEACE" ? Color.OrangeRed : Color.DeepSkyBlue;
            g.FillEllipse(new SolidBrush(cursorColor), fingerX - 8, fingerY - 8, 16, 16);
        }

        // Gesture legend
        Font lf = new Font("Arial", 10);
        g.DrawString("☝ Index=draw  ✌ Peace=erase  ✊ Fist=lift pen  🤚 Palm=back",
                     lf, Brushes.White, 10, H - 22);
    }

    private Image SafeLoad(string path, int w, int h)
    {
        try { if (System.IO.File.Exists(path)) return Image.FromFile(path); } catch { }
        Bitmap bmp = new Bitmap(w, h);
        using (Graphics g = Graphics.FromImage(bmp)) g.Clear(Color.White);
        return bmp;
    }

    public void addTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void updateTuioObject(TuioObject o) { }
    public void refresh(TuioTime ft) { Invalidate(); }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
}