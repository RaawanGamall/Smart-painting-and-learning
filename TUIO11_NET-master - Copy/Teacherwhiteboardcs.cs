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

    Image board;
    Image pen;
    Image eraser;

    int width = 640;
    int height = 480;

    public TeacherWhiteboard(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(width, height);
        this.Text = "Teacher Whiteboard";

        client.addTuioListener(this);

        this.SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.DoubleBuffer, true
        );

        board = SafeLoad("board.jpeg", 120, 120);
        pen = SafeLoad("pen.png", 60, 60);
        eraser = SafeLoad("eraser.png", 60, 60);
    }

    private Image SafeLoad(string path, int w, int h)
    {
        try { if (System.IO.File.Exists(path)) return Image.FromFile(path); } catch { }
        Bitmap bmp = new Bitmap(Math.Max(1, w), Math.Max(1, h));
        using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.White); }
        return bmp;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        g.DrawImage(board, 0, 0, width, height);

        bool drawingNow = false;

        lock (objectList)
        {
            foreach (TuioObject tobj in objectList.Values)
            {
                int x = tobj.getScreenX(width);
                int y = tobj.getScreenY(height);

                if (tobj.SymbolID == 99)
                {
                    drawingNow = true;
                    if (!wasDrawing)
                    {
                        points.Add(new Point(-1, -1));
                    }
                    points.Add(new Point(x, y));
                    g.DrawImage(pen, x - 10, y - 50, 60, 60);
                }

                if (tobj.SymbolID == 98)
                {
                    points.Clear();
                    g.DrawImage(eraser, x - 10, y - 50, 60, 60);
                }

                if (tobj.SymbolID == 95)
                {
                    this.Invoke((MethodInvoker)delegate {
                        client.removeTuioListener(this);
                        this.Hide();
                        new TeacherChoice(client).Show();
                        this.Close();
                    });
                }
            }
        }

        wasDrawing = drawingNow;

        for (int i = 1; i < points.Count; i++)
        {
            if (points[i - 1].X == -1 || points[i].X == -1)
                continue;

            g.DrawLine(new Pen(Color.Black, 3), points[i - 1], points[i]);
        }
    }

    public void addTuioObject(TuioObject o) { lock (objectList) { objectList[o.SessionID] = o; } }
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