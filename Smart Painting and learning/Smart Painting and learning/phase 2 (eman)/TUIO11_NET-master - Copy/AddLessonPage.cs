using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Text.Json;
using TUIO;
using TUIO_DEMO;

public class AddLessonPage : Form, TuioListener
{
    private TuioClient client;
    private Lessons currentLesson;
    private Color colorNavy = Color.FromArgb(43, 38, 87);
    private Color colorTeal = Color.FromArgb(64, 184, 184);
    private Color colorBeige = Color.FromArgb(247, 243, 232);

    private TextBox txtCategoryDisplay = new TextBox();
    private Label btnAddImage = new Label();
    private PictureBox picPreview = new PictureBox();
    private TextBox[] txtOptions = new TextBox[3];
    private TextBox txtCorrect = new TextBox();
    private Label btnSave = new Label();

    private Panel pnlGridOverlay = new Panel();
    private bool isPickerOpen = false;
    private string activeField = "";
    private DateTime hoverStart = DateTime.MaxValue;
    private Control hoveredGridItem = null;

    // ── MediaPipe state ──
    int fingerX = -1, fingerY = -1;
    bool transitioning = false;

    private Dictionary<string, string[]> imageLibrary = new Dictionary<string, string[]>
    {
        { "Fruits",     new string[] { "apple.png", "banana.png", "watermelon.png" } },
        { "Animals",    new string[] { "Panda.png","penguin.png","pinguin.png","quala.png","rabbite.png","bear.png","cat.png","dog.png","dog1.png","elephant.png","Goat.png","lion.png","Monkey.png" } },
        { "Numbers",    new string[] { "1.png","2.png","3.png","4.png","5.png","6.png","7.png","8.png","9.png","10.png" } },
        { "Vegetables", new string[] { "tomato.png","broccoli.png","carrot.png","corn.png" } }
    };

    private Dictionary<string, string[]> wordLibrary = new Dictionary<string, string[]>
    {
        { "Fruits",     new string[] { "Apple","Banana","Watermelon","Orange","Grapes" } },
        { "Animals",    new string[] { "Panda","Penguin","Koala","Rabbit","Bear","Cat","Dog","Elephant","Goat","Lion","Monkey" } },
        { "Numbers",    new string[] { "One","Two","Three","Four","Five","Six","Seven","Eight","Nine","Ten" } },
        { "Vegetables", new string[] { "Tomato","Broccoli","Carrot","Corn","Potato" } }
    };

    // ══════════════════════════════════════════
    //  CONSTRUCTOR
    // ══════════════════════════════════════════
    public AddLessonPage(TuioClient tclient, Lessons existingLesson = null)
    {
        this.client = tclient;
        this.currentLesson = existingLesson ?? new Lessons { LessonID = DateTime.Now.Ticks.ToString() };
        this.ClientSize = new Size(800, 550);
        this.BackColor = colorBeige;
        this.DoubleBuffered = true;
        this.StartPosition = FormStartPosition.CenterScreen;

        SetupMainUI();
        SetupGridOverlay();

        if (existingLesson != null) FillExistingData();

        client.addTuioListener(this);
    }

    // ══════════════════════════════════════════
    //  MEDIAPIPE — subscribe / unsubscribe
    // ══════════════════════════════════════════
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

        // 🤚 OPEN_PALM — close picker OR go back
        if (msg == "OPEN_PALM")
        {
            if (isPickerOpen) ClosePicker();
            else GoBackToManager();
            return;
        }

        // ☝️ INDEX finger position
        if (msg.Contains(",") && !msg.Contains("|"))
        {
            string[] p = msg.Split(',');
            if (p.Length == 2 &&
                int.TryParse(p[0], out int fx) &&
                int.TryParse(p[1], out int fy))
            {
                fingerX = fx * this.Width / 640;
                fingerY = fy * this.Height / 480;
                HandlePointerMovement(fingerX, fingerY);
            }
            return;
        }

        // ✊ FIST — confirm / save if a field is active
        if (msg == "FIST")
        {
            if (activeField == "Save") SaveLesson();
            else if (activeField != "") OpenPicker(activeField);
        }
    }

    // Called by both TUIO cursor AND MediaPipe finger
    public void HandlePointerMovement(float x, float y)
    {
        if (this.IsDisposed) return;
        this.Invoke((MethodInvoker)delegate
        {
            Point screenPt = new Point((int)x, (int)y);
            Point pt = this.PointToClient(screenPt);

            if (isPickerOpen)
            {
                Point localPt = pnlGridOverlay.PointToClient(screenPt);

                // Dismiss if finger leaves overlay area
                if (localPt.X < -50 || localPt.X > pnlGridOverlay.Width + 50 ||
                    localPt.Y < -50 || localPt.Y > pnlGridOverlay.Height + 50)
                { ClosePicker(); return; }

                Control hit = null;
                foreach (Control c in pnlGridOverlay.Controls)
                    if (c.Bounds.Contains(localPt)) { hit = c; break; }

                if (hit != hoveredGridItem)
                {
                    if (hoveredGridItem != null)
                        hoveredGridItem.BackColor = (hoveredGridItem is Label) ? Color.WhiteSmoke : Color.White;
                    hoveredGridItem = hit;
                    hoverStart = DateTime.Now;
                    if (hit != null) hit.BackColor = Color.LightSkyBlue;
                }
                else if (hit != null && (DateTime.Now - hoverStart).TotalSeconds >= 1.2)
                    ApplySelection(hit);
            }
            else
            {
                string target = GetMainTarget(pt);

                if (target != activeField)
                {
                    activeField = target;
                    hoverStart = (target == "") ? DateTime.MaxValue : DateTime.Now;
                    ResetHighlights();
                    HighlightTarget(target);
                }
                else if (target != "" && (DateTime.Now - hoverStart).TotalSeconds >= 1.2)
                {
                    if (target == "Save") SaveLesson();
                    else if (target == "Correct") CycleCorrectAnswer();
                    else OpenPicker(target);
                    hoverStart = DateTime.MaxValue;
                }
            }
        });
    }

    // ══════════════════════════════════════════
    //  NAVIGATION
    // ══════════════════════════════════════════
    private void GoBackToManager()
    {
        transitioning = true;
        this.Invoke((MethodInvoker)delegate {
            client.removeTuioListener(this);
            new LessonManagerPage(client).Show();
            this.Close();
        });
    }

    // ══════════════════════════════════════════
    //  SAVE
    // ══════════════════════════════════════════
    private void SaveLesson()
    {
        string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lessons.json");
        List<Lessons> allLessons = new List<Lessons>();

        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            allLessons = JsonSerializer.Deserialize<List<Lessons>>(json) ?? new List<Lessons>();
        }

        currentLesson.Category = txtCategoryDisplay.Text;
        currentLesson.Title = txtCategoryDisplay.Text;
        currentLesson.Option1 = txtOptions[0].Text;
        currentLesson.Option2 = txtOptions[1].Text;
        currentLesson.Option3 = txtOptions[2].Text;
        currentLesson.CorrectAnswer = txtCorrect.Text;

        var existing = allLessons.FirstOrDefault(l => l.LessonID == currentLesson.LessonID);
        if (existing != null) allLessons.Remove(existing);
        allLessons.Add(currentLesson);

        File.WriteAllText(filePath, JsonSerializer.Serialize(allLessons));
        btnSave.Text = "SAVED!";
        btnSave.BackColor = Color.Green;

        Timer t = new Timer { Interval = 1000 };
        t.Tick += (s, e) => {
            t.Stop();
            this.Invoke((MethodInvoker)delegate {
                client.removeTuioListener(this);
                new LessonManagerPage(client).Show();
                this.Close();
            });
        };
        t.Start();
    }

    // ══════════════════════════════════════════
    //  UI SETUP
    // ══════════════════════════════════════════
    private void FillExistingData()
    {
        txtCategoryDisplay.Text = currentLesson.Category;
        if (!string.IsNullOrEmpty(currentLesson.ImagePath))
            try { picPreview.Image = Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, currentLesson.ImagePath)); } catch { }
        txtOptions[0].Text = currentLesson.Option1;
        txtOptions[1].Text = currentLesson.Option2;
        txtOptions[2].Text = currentLesson.Option3;
        txtCorrect.Text = currentLesson.CorrectAnswer;
    }

    private void SetupMainUI()
    {
        Label lblHeader = new Label
        {
            Text = "Add Lesson",
            Font = new Font("Segoe UI", 24, FontStyle.Bold),
            ForeColor = colorNavy,
            Location = new Point(40, 30),
            AutoSize = true
        };
        this.Controls.Add(lblHeader);

        txtCategoryDisplay.Location = new Point(40, 110);
        txtCategoryDisplay.Size = new Size(250, 40);
        txtCategoryDisplay.ReadOnly = true;
        txtCategoryDisplay.Text = "Select Category...";
        txtCategoryDisplay.Font = new Font("Segoe UI", 12);
        this.Controls.Add(txtCategoryDisplay);

        btnAddImage.Text = "Add Image";
        btnAddImage.TextAlign = ContentAlignment.MiddleCenter;
        btnAddImage.BackColor = colorTeal;
        btnAddImage.ForeColor = Color.White;
        btnAddImage.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        btnAddImage.Location = new Point(40, 170);
        btnAddImage.Size = new Size(120, 40);
        this.Controls.Add(btnAddImage);

        picPreview.Location = new Point(170, 170);
        picPreview.Size = new Size(120, 120);
        picPreview.BackColor = Color.White;
        picPreview.BorderStyle = BorderStyle.FixedSingle;
        picPreview.SizeMode = PictureBoxSizeMode.Zoom;
        this.Controls.Add(picPreview);

        btnSave.Text = "SAVE";
        btnSave.TextAlign = ContentAlignment.MiddleCenter;
        btnSave.BackColor = colorTeal;
        btnSave.ForeColor = Color.White;
        btnSave.Font = new Font("Segoe UI", 12, FontStyle.Bold);
        btnSave.Location = new Point(40, 300);
        btnSave.Size = new Size(150, 50);
        this.Controls.Add(btnSave);

        for (int i = 0; i < 3; i++)
        {
            txtOptions[i] = new TextBox
            {
                Location = new Point(420, 110 + i * 80),
                Size = new Size(320, 35),
                ReadOnly = true,
                Text = "Hover to choose...",
                Font = new Font("Segoe UI", 11)
            };
            this.Controls.Add(txtOptions[i]);
        }

        txtCorrect.Location = new Point(420, 350);
        txtCorrect.Size = new Size(320, 35);
        txtCorrect.ReadOnly = true;
        txtCorrect.Text = "No Correct Answer";
        txtCorrect.Font = new Font("Segoe UI", 11);
        this.Controls.Add(txtCorrect);

        // Gesture legend label
        Label legend = new Label
        {
            Text = "☝ Point  ✊ Fist=confirm  🤚 Palm=back/close picker",
            Font = new Font("Arial", 9),
            ForeColor = Color.Gray,
            Location = new Point(40, Height - 30),
            AutoSize = true
        };
        this.Controls.Add(legend);
    }

    private void SetupGridOverlay()
    {
        pnlGridOverlay.Size = new Size(500, 400);
        pnlGridOverlay.Location = new Point(150, 75);
        pnlGridOverlay.BackColor = Color.White;
        pnlGridOverlay.BorderStyle = BorderStyle.FixedSingle;
        pnlGridOverlay.Visible = false;
        this.Controls.Add(pnlGridOverlay);
    }

    // ══════════════════════════════════════════
    //  PICKER LOGIC
    // ══════════════════════════════════════════
    private void OpenPicker(string fieldType)
    {
        if (fieldType != "Category" && txtCategoryDisplay.Text == "Select Category...") return;

        isPickerOpen = true;
        activeField = fieldType;
        pnlGridOverlay.Controls.Clear();
        pnlGridOverlay.Visible = true;
        pnlGridOverlay.BringToFront();

        string cat = txtCategoryDisplay.Text;

        if (fieldType == "Category")
        {
            int y = 20;
            foreach (string c in imageLibrary.Keys)
            {
                Label lbl = new Label
                {
                    Text = c,
                    Size = new Size(440, 40),
                    Location = new Point(30, y),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.WhiteSmoke,
                    Font = new Font("Segoe UI", 12)
                };
                pnlGridOverlay.Controls.Add(lbl);
                y += 50;
            }
        }
        else if (fieldType == "Image")
        {
            int x = 20, y = 20;
            foreach (string img in imageLibrary[cat])
            {
                try
                {
                    PictureBox pb = new PictureBox
                    {
                        Size = new Size(90, 90),
                        Location = new Point(x, y),
                        Image = Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, img)),
                        SizeMode = PictureBoxSizeMode.Zoom,
                        BorderStyle = BorderStyle.FixedSingle,
                        Tag = img
                    };
                    pnlGridOverlay.Controls.Add(pb);
                    x += 100; if (x > 400) { x = 20; y += 100; }
                }
                catch { }
            }
        }
        else if (fieldType.StartsWith("Opt"))
        {
            int x = 20, y = 20;
            foreach (string word in wordLibrary[cat])
            {
                Label lbl = new Label
                {
                    Text = word,
                    Size = new Size(140, 40),
                    Location = new Point(x, y),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.WhiteSmoke,
                    Font = new Font("Segoe UI", 10)
                };
                pnlGridOverlay.Controls.Add(lbl);
                x += 150; if (x > 400) { x = 20; y += 50; }
            }
        }
    }

    private string GetMainTarget(Point pt)
    {
        if (new Rectangle(btnSave.Location, btnSave.Size).Contains(pt)) return "Save";
        if (txtCategoryDisplay.Bounds.Contains(pt)) return "Category";
        if (btnAddImage.Bounds.Contains(pt)) return "Image";
        for (int i = 0; i < 3; i++)
            if (txtOptions[i].Bounds.Contains(pt)) return "Opt" + (i + 1);
        if (txtCorrect.Bounds.Contains(pt)) return "Correct";
        return "";
    }

    private void ApplySelection(Control hit)
    {
        if (activeField == "Category")
        {
            txtCategoryDisplay.Text = hit.Text;
            foreach (var opt in txtOptions) opt.Text = "Hover to choose...";
        }
        else if (activeField == "Image" && hit is PictureBox pb)
        {
            picPreview.Image = pb.Image;
            currentLesson.ImagePath = pb.Tag.ToString();
        }
        else if (activeField.StartsWith("Opt"))
        {
            int idx = int.Parse(activeField.Replace("Opt", "")) - 1;
            txtOptions[idx].Text = hit.Text;
            if (txtCorrect.Text == "No Correct Answer") txtCorrect.Text = hit.Text;
        }
        ClosePicker();
    }

    private void CycleCorrectAnswer()
    {
        if (txtCorrect.Text == txtOptions[0].Text) txtCorrect.Text = txtOptions[1].Text;
        else if (txtCorrect.Text == txtOptions[1].Text) txtCorrect.Text = txtOptions[2].Text;
        else txtCorrect.Text = txtOptions[0].Text;
    }

    private void ClosePicker()
    { isPickerOpen = false; pnlGridOverlay.Visible = false; activeField = ""; hoveredGridItem = null; ResetHighlights(); }

    private void HighlightTarget(string t)
    {
        if (t == "Save") { btnSave.BackColor = Color.Gold; btnSave.ForeColor = Color.Black; }
        else if (t == "Category") txtCategoryDisplay.BackColor = Color.LightSkyBlue;
        else if (t == "Image") btnAddImage.BackColor = Color.LightSkyBlue;
        else if (t.StartsWith("Opt")) { int i = int.Parse(t.Substring(3)) - 1; txtOptions[i].BackColor = Color.LightSkyBlue; }
        else if (t == "Correct") txtCorrect.BackColor = Color.LightSkyBlue;
    }

    private void ResetHighlights()
    {
        btnSave.BackColor = colorTeal; btnSave.ForeColor = Color.White;
        txtCategoryDisplay.BackColor = Color.White;
        btnAddImage.BackColor = colorTeal; btnAddImage.ForeColor = Color.White;
        foreach (var t in txtOptions) t.BackColor = Color.White;
        txtCorrect.BackColor = Color.White;
    }

    // ══════════════════════════════════════════
    //  TUIO  (unchanged from original)
    // ══════════════════════════════════════════
    public void addTuioCursor(TuioCursor c) => HandlePointerMovement(c.getScreenX(this.Width), c.getScreenY(this.Height));
    public void updateTuioCursor(TuioCursor c) => HandlePointerMovement(c.getScreenX(this.Width), c.getScreenY(this.Height));
    public void removeTuioCursor(TuioCursor c) { }

    public void addTuioObject(TuioObject o)
    {
        if (o.SymbolID == 95) { GoBackToManager(); return; }
        if (o.SymbolID == 11) HandlePointerMovement(o.getScreenX(this.Width), o.getScreenY(this.Height));
    }
    public void updateTuioObject(TuioObject o)
    {
        if (o.SymbolID == 95) { GoBackToManager(); return; }
        if (o.SymbolID == 11) HandlePointerMovement(o.getScreenX(this.Width), o.getScreenY(this.Height));
    }
    public void removeTuioObject(TuioObject o) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
    public void refresh(TuioTime frameTime) { }
}   