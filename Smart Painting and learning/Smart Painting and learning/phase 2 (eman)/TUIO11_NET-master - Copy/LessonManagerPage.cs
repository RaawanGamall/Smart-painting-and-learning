using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using TUIO;
using TUIO_DEMO;

public class LessonManagerPage : Form, TuioListener
{
    private TuioClient client;
    private FlowLayoutPanel container = new FlowLayoutPanel();
    private List<Lessons> allLessons = new List<Lessons>();
    private string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lessons.json");
    private Dictionary<long, TuioObject> objectList = new Dictionary<long, TuioObject>();

    private Control hoveredControl = null;
    private DateTime hoverStart = DateTime.MinValue;

    private Panel whiteBox;
    private Button btnEdit, btnDelete;
    private bool isConfirmingAction = false;
    private Lessons selectedLessonForAction = null;
    bool transitioning = false;

    private Color colorTeal = Color.FromArgb(64, 184, 184);
    private Color colorHover = Color.LightSkyBlue;

    // ── MediaPipe ──
    int fingerX = -1, fingerY = -1;
    string fingerHoverName = null;
    DateTime fingerHoverStart = DateTime.MinValue;
    float hoverProgress = 0f;
    const double HOVER_SECS = 2.0;

    public LessonManagerPage(TuioClient tclient)
    {
        this.client = tclient;
        this.Text = "Lesson Manager";
        this.Size = new Size(900, 600);
        this.BackColor = Color.FromArgb(247, 243, 232);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.DoubleBuffered = true;
        SetupUI(); CreateModalPopup(); LoadLessonsFromFile(); PopulateGrid();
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

        // 🤚 OPEN_PALM = close popup or go back
        if (msg == "OPEN_PALM")
        { if (isConfirmingAction) ClosePopup(); else GoBack(); return; }

        // ☝️ INDEX position
        if (msg.Contains(",") && !msg.Contains("|"))
        {
            string[] p = msg.Split(',');
            if (p.Length != 2) return;
            if (!int.TryParse(p[0], out int fx) || !int.TryParse(p[1], out int fy)) return;
            fingerX = fx * Width / 640;
            fingerY = fy * Height / 480;

            string nowHover = GetFingerTarget(fingerX, fingerY);
            if (nowHover != fingerHoverName)
            { fingerHoverName = nowHover; fingerHoverStart = nowHover != null ? DateTime.Now : DateTime.MinValue; hoverProgress = 0f; }
            else if (fingerHoverName != null)
            {
                double s = (DateTime.Now - fingerHoverStart).TotalSeconds;
                hoverProgress = (float)Math.Min(1.0, s / HOVER_SECS);
                if (s >= HOVER_SECS) { ActivateFingerTarget(fingerHoverName); }
            }
            Invalidate();
            return;
        }

        // ✊ FIST = confirm hover
        if (msg == "FIST" && fingerHoverName != null)
            ActivateFingerTarget(fingerHoverName);
    }

    private string GetFingerTarget(int x, int y)
    {
        if (isConfirmingAction)
        {
            Point fp = this.PointToScreen(new Point(x, y));
            Point relP = whiteBox.PointToClient(fp);
            if (btnEdit.Bounds.Contains(relP)) return "EDIT";
            if (btnDelete.Bounds.Contains(relP)) return "DELETE";
            return null;
        }
        // Check container cards
        Point cp = new Point(x - container.Left, y - container.Top);
        Control hit = container.GetChildAtPoint(cp);
        if (hit != null) return hit.Name != "" ? hit.Name : (hit.Tag?.ToString() ?? "card");
        return null;
    }

    private void ActivateFingerTarget(string target)
    {
        hoverProgress = 0f; fingerHoverName = null;
        if (isConfirmingAction)
        {
            if (target == "EDIT") OpenAddPage(selectedLessonForAction);
            else if (target == "DELETE")
            {
                allLessons.Remove(selectedLessonForAction);
                File.WriteAllText(filePath, JsonSerializer.Serialize(allLessons));
                PopulateGrid(); ClosePopup();
            }
            return;
        }
        // Find control under finger
        Point cp = new Point(fingerX - container.Left, fingerY - container.Top);
        Control hit = container.GetChildAtPoint(cp);
        if (hit == null) return;
        if (hit.Name == "btnAddNew" || (hit.Text != null && hit.Text.Contains("Create")))
        { OpenAddPage(null); return; }
        object data = hit.Tag ?? hit.Parent?.Tag;
        if (data is Lessons lesson)
        { selectedLessonForAction = lesson; isConfirmingAction = true; whiteBox.Visible = true; whiteBox.BringToFront(); }
    }

    private void SetupUI()
    {
        Label lbl = new Label
        {
            Name = "lblTitle",
            Text = "Your Lessons",
            Font = new Font("Segoe UI", 24, FontStyle.Bold),
            ForeColor = Color.FromArgb(43, 38, 87),
            Location = new Point(30, 20),
            AutoSize = true
        };
        this.Controls.Add(lbl);
        container.Location = new Point(30, 80); container.Size = new Size(820, 450); container.AutoScroll = true;
        this.Controls.Add(container);
    }

    private void CreateModalPopup()
    {
        whiteBox = new Panel
        {
            Size = new Size(350, 200),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Location = new Point((ClientSize.Width - 350) / 2, (ClientSize.Height - 200) / 2),
            Visible = false
        };
        Label lbl = new Label
        {
            Text = "Choose Action (Gesture or Marker 12)",
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 60
        };
        btnEdit = new Button
        {
            Name = "btnEdit",
            Text = "EDIT",
            Size = new Size(120, 60),
            Location = new Point(40, 90),
            BackColor = Color.LightGray,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        btnDelete = new Button
        {
            Name = "btnDelete",
            Text = "DELETE",
            Size = new Size(120, 60),
            Location = new Point(190, 90),
            BackColor = Color.LightGray,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        whiteBox.Controls.Add(lbl); whiteBox.Controls.Add(btnEdit); whiteBox.Controls.Add(btnDelete);
        this.Controls.Add(whiteBox);
    }

    private void LoadLessonsFromFile()
    {
        try { if (File.Exists(filePath)) { string j = File.ReadAllText(filePath); allLessons = JsonSerializer.Deserialize<List<Lessons>>(j) ?? new List<Lessons>(); } }
        catch { allLessons = new List<Lessons>(); }
    }

    private void PopulateGrid()
    {
        container.Controls.Clear();
        Button add = new Button
        {
            Name = "btnAddNew",
            Text = "+ Create New",
            Size = new Size(180, 180),
            BackColor = colorTeal,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat
        };
        container.Controls.Add(add);
        foreach (var l in allLessons)
        {
            Panel card = new Panel { Size = new Size(180, 180), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, Tag = l };
            Label title = new Label { Text = l.Category, Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleCenter, Height = 30, Font = new Font("Segoe UI", 10, FontStyle.Bold), Tag = l };
            PictureBox pic = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill, Tag = l };
            try { if (!string.IsNullOrEmpty(l.ImagePath) && File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, l.ImagePath))) pic.Image = Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, l.ImagePath)); } catch { }
            card.Controls.Add(pic); card.Controls.Add(title); container.Controls.Add(card);
        }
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

    void ClosePopup()
    {
        whiteBox.Visible = false; isConfirmingAction = false; selectedLessonForAction = null;
        hoveredControl = null; fingerHoverName = null; hoverProgress = 0f;
        btnEdit.BackColor = Color.LightGray; btnDelete.BackColor = Color.LightGray;
    }

    void OpenAddPage(Lessons data)
    {
        transitioning = true;
        this.Invoke((MethodInvoker)delegate { client.removeTuioListener(this); new AddLessonPage(client, data).Show(); this.Close(); });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (fingerX < 0) return;
        Graphics g = e.Graphics;
        g.FillEllipse(Brushes.Gold, fingerX - 8, fingerY - 8, 16, 16);
        if (fingerHoverName != null && hoverProgress > 0)
            using (Pen arc = new Pen(Color.Gold, 4))
                g.DrawArc(arc, fingerX - 20, fingerY - 20, 40, 40, -90, (int)(360 * hoverProgress));
        Font lf = new Font("Arial", 9);
        g.DrawString("☝ Point  ✊ Fist=select  🤚 Palm=back/close", lf, Brushes.Gray, 30, Height - 26);
    }

    public void refresh(TuioTime ft)
    {
        if (this.IsDisposed || !this.Visible) return;
        this.Invoke((MethodInvoker)delegate
        {
            TuioObject m11 = null, m12 = null;
            lock (objectList) { m11 = objectList.Values.FirstOrDefault(o => o.SymbolID == 11); m12 = objectList.Values.FirstOrDefault(o => o.SymbolID == 12); }

            if (isConfirmingAction)
            {
                if (m12 != null)
                {
                    Point fp = this.PointToClient(new Point(m12.getScreenX(Width), m12.getScreenY(Height)));
                    Point rp = whiteBox.PointToClient(this.PointToScreen(fp));
                    Control hit = whiteBox.GetChildAtPoint(rp);
                    if (hit == btnEdit || hit == btnDelete)
                    {
                        if (hoveredControl != hit) { btnEdit.BackColor = btnDelete.BackColor = Color.LightGray; hoveredControl = hit; hoverStart = DateTime.Now; hit.BackColor = (hit == btnEdit) ? colorHover : Color.Red; }
                        else if ((DateTime.Now - hoverStart).TotalSeconds >= 2.0) { if (hit == btnEdit) OpenAddPage(selectedLessonForAction); else { allLessons.Remove(selectedLessonForAction); File.WriteAllText(filePath, JsonSerializer.Serialize(allLessons)); PopulateGrid(); ClosePopup(); } }
                    }
                    else { btnEdit.BackColor = btnDelete.BackColor = Color.LightGray; }
                }
                return;
            }

            if (m11 != null)
            {
                Point pt = this.PointToClient(new Point(m11.getScreenX(Width), m11.getScreenY(Height)));
                Control hit = this.GetChildAtPoint(pt);
                if (hit == container) { Point cp = new Point(pt.X - container.Left, pt.Y - container.Top); hit = container.GetChildAtPoint(cp); }
                if (hit != null && hit.Name != "lblTitle")
                {
                    if (hit != hoveredControl) { if (hoveredControl != null) hoveredControl.BackColor = hoveredControl is Button ? colorTeal : Color.White; hoveredControl = hit; hoverStart = DateTime.Now; hit.BackColor = colorHover; }
                    else if ((DateTime.Now - hoverStart).TotalSeconds >= 2.0) HandleTuioSelection(hit);
                }
                else { if (hoveredControl != null) hoveredControl.BackColor = hoveredControl is Button ? colorTeal : Color.White; hoveredControl = null; }
            }
            else { if (hoveredControl != null) hoveredControl.BackColor = hoveredControl is Button ? colorTeal : Color.White; hoveredControl = null; }
            Invalidate();
        });
    }

    private void HandleTuioSelection(Control hit)
    {
        if (hit.Name == "btnAddNew" || hit.Text.Contains("Create")) { OpenAddPage(null); return; }
        object d = hit.Tag ?? hit.Parent?.Tag;
        if (d is Lessons l) { selectedLessonForAction = l; isConfirmingAction = true; whiteBox.Visible = true; whiteBox.BringToFront(); hoveredControl = null; }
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