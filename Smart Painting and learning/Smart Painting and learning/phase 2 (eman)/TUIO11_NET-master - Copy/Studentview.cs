using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TUIO;

public class Studentview : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();

    private string[] names = { "Eman", "Reem", "Nadeen", "Mariam", "Rawan", "Ahmed", "Shahd" };
    private bool[] isChecked = new bool[7];

    private DateTime hoverStart = DateTime.MinValue;
    private int lastHoveredIndex = -1;

    // ── MediaPipe ──
    int fingerX = -1, fingerY = -1;
    int fingerRow = -1;
    DateTime fingerRowStart = DateTime.MinValue;
    float hoverProgress = 0f;
    const double HOVER_SECS = 2.0;
    bool transitioning = false;

    public Studentview(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "Students Progress";
        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
        this.FormClosing += (s, e) => client.removeTuioListener(this);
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
            if (p.Length != 2 || !int.TryParse(p[0], out int fx) || !int.TryParse(p[1], out int fy)) return;
            fingerX = fx * Width / 640;
            fingerY = fy * Height / 480;

            int nowRow = -1;
            for (int i = 0; i < names.Length; i++)
            { int yp = 100 + i * 45; if (fingerY > yp && fingerY < yp + 45) { nowRow = i; break; } }

            if (nowRow != fingerRow)
            { fingerRow = nowRow; fingerRowStart = nowRow >= 0 ? DateTime.Now : DateTime.MinValue; hoverProgress = 0f; }
            else if (fingerRow >= 0)
            {
                double s = (DateTime.Now - fingerRowStart).TotalSeconds;
                hoverProgress = (float)Math.Min(1.0, s / HOVER_SECS);
                if (s >= HOVER_SECS) { isChecked[fingerRow] = true; fingerRow = -1; hoverProgress = 0f; }
            }
            Invalidate();
            return;
        }

        if (msg == "FIST" && fingerRow >= 0)
        { isChecked[fingerRow] = true; fingerRow = -1; hoverProgress = 0f; Invalidate(); }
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
        g.Clear(Color.White);

        int currentHoveredIndex = -1;
        foreach (TuioObject o in objectList.Values)
        {
            if (o.SymbolID == 10)
            {
                int ty = o.getScreenY(Height);
                for (int i = 0; i < names.Length; i++)
                { int yp = 100 + i * 45; if (ty > yp && ty < yp + 45) { currentHoveredIndex = i; break; } }
            }
        }
        if (currentHoveredIndex != -1)
        {
            if (currentHoveredIndex != lastHoveredIndex) { hoverStart = DateTime.Now; lastHoveredIndex = currentHoveredIndex; }
            else if ((DateTime.Now - hoverStart).TotalSeconds > 2.0) isChecked[currentHoveredIndex] = true;
        }
        else lastHoveredIndex = -1;

        for (int i = 0; i < names.Length; i++)
        {
            int yp = 100 + i * 45;
            bool rowHov = (i == currentHoveredIndex || i == fingerRow);
            if (rowHov) g.FillRectangle(Brushes.LightSkyBlue, 50, yp, 540, 40);
            g.DrawString(names[i], new Font("Arial", 16), Brushes.Black, 100, yp);
            if (isChecked[i]) g.DrawString("✔", new Font("Arial", 16, FontStyle.Bold), Brushes.Green, 300, yp);
            // Finger progress arc
            if (i == fingerRow && hoverProgress > 0)
                using (Pen arc = new Pen(Color.Gold, 3))
                    g.DrawArc(arc, 55, yp + 8, 28, 28, -90, (int)(360 * hoverProgress));
        }

        // Finger dot
        if (fingerX >= 0) g.FillEllipse(Brushes.Gold, fingerX - 7, fingerY - 7, 14, 14);

        Font lf = new Font("Arial", 9);
        g.DrawString("☝ Point row  ✊ Fist=check  🤚 Palm=back", lf, Brushes.Gray, 160, Height - 22);
    }

    public void addTuioObject(TuioObject o)
    {
        lock (objectList) { objectList[o.SessionID] = o; }
        if (o.SymbolID == 95) { this.Invoke((MethodInvoker)delegate { GoBack(); }); }
    }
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