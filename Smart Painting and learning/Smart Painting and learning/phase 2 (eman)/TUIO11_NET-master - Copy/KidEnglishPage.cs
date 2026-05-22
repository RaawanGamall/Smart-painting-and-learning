using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Text.RegularExpressions;
using TUIO;

public class KidEnglishPage : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;

    Image bgImage;
    Font fontSm = new Font("Arial", 16, FontStyle.Bold);
    Font fontTitle = new Font("Arial", 20, FontStyle.Bold);
    Font hintFont = new Font("Arial", 13);

    Rectangle[] choiceBoxes = new Rectangle[4];
    Image[] vocabImages = new Image[4];

    string[][] allChoices = {
        new string[] { "Restrant","Rstaurant","Restaurant","Restaurnt" },
        new string[] { "Schol","School","Schoole","Skhool" },
        new string[] { "Hospital","Hospitl","Hosptal","Hspital" },
        new string[] { "Park","Parke","Purk","Paerk" }
    };
    string[] correctAnswers = { "Restaurant", "School", "Hospital", "Park" };

    int currentQuestionIndex = 0;
    string feedback = "";
    int currentHover = -1;
    DateTime hoverStart = DateTime.MinValue;
    bool isTransitioning = false;
    DateTime transitionStart = DateTime.MinValue;

    // ── Emotion ──
    string currentEmotion = "neutral";
    bool showHint = false;
    const string EmotionJsonPath =
        @"D:\year 4\HCI\hci final project\facial emtion\emotion.json";
    Timer emotionTimer;

    // ── MediaPipe finger hover ──
    int fingerX = -1, fingerY = -1;
    int fingerHoverBox = -1;
    DateTime fingerBoxStart = DateTime.MinValue;
    const double HOVER_SECS = 3.0;
    float[] fingerProgress = new float[4];

    public KidEnglishPage(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "English Quiz";
        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);
        objectList = new Dictionary<long, TuioObject>();
        client.addTuioListener(this);

        bgImage = SafeLoad("english.jpg", 640, 480);
        vocabImages[0] = SafeLoad("rest.jpg", 200, 150);
        vocabImages[1] = SafeLoad("school.jpg", 200, 150);
        vocabImages[2] = SafeLoad("hospital.jpg", 200, 150);
        vocabImages[3] = SafeLoad("park.jpg", 200, 150);

        for (int i = 0; i < 4; i++)
            choiceBoxes[i] = new Rectangle(20 + i * 150, 320, 140, 60);

        emotionTimer = new Timer { Interval = 300 };
        emotionTimer.Tick += (s, e) => Invalidate();
        emotionTimer.Start();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (this.Visible) PaintDispatcher.OnMessage += OnPaintMessage;
        else PaintDispatcher.OnMessage -= OnPaintMessage;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    { emotionTimer?.Stop(); emotionTimer?.Dispose(); base.OnFormClosed(e); }

    // ── MediaPipe ──
    private void OnPaintMessage(string msg)
    {
        try
        {
            this.Invoke((Action)(() =>
            {
                msg = msg.Trim();
                if (msg == "SWIPE_LEFT") { GoBack(); return; }

                if (msg.Contains(",") && !msg.Contains("|"))
                {
                    string[] p = msg.Split(',');
                    if (p.Length == 2 &&
                        int.TryParse(p[0], out int fx) &&
                        int.TryParse(p[1], out int fy))
                    {
                        fingerX = fx * Width / 640;
                        fingerY = fy * Height / 480;

                        if (isTransitioning || currentQuestionIndex >= 4) return;

                        int nowBox = -1;
                        for (int i = 0; i < 4; i++)
                            if (choiceBoxes[i].Contains(fingerX, fingerY))
                            { nowBox = i; break; }

                        if (nowBox != fingerHoverBox)
                        {
                            fingerHoverBox = nowBox;
                            fingerBoxStart = nowBox >= 0 ? DateTime.Now : DateTime.MinValue;
                            fingerProgress = new float[4];
                            if (nowBox >= 0 && !showHint)
                                feedback = allChoices[currentQuestionIndex][nowBox]
                                           != correctAnswers[currentQuestionIndex]
                                           ? "Try Again!" : "";
                            else if (!showHint) feedback = "";
                        }
                        else if (fingerHoverBox >= 0)
                        {
                            double secs = (DateTime.Now - fingerBoxStart).TotalSeconds;
                            fingerProgress[fingerHoverBox] = (float)Math.Min(1.0, secs / HOVER_SECS);

                            if (secs >= HOVER_SECS &&
                                allChoices[currentQuestionIndex][fingerHoverBox]
                                == correctAnswers[currentQuestionIndex])
                            {
                                isTransitioning = true;
                                transitionStart = DateTime.Now;
                                feedback = "Correct! ✅";
                                fingerProgress = new float[4];
                                fingerHoverBox = -1;
                            }
                        }
                        Invalidate();
                    }
                }
            }));
        }
        catch { }
    }

    // ── Emotion / hint ──
    private void CheckEmotion()
    {
        showHint = false; currentEmotion = "neutral";
        try
        {
            if (!File.Exists(EmotionJsonPath)) return;
            string json;
            using (FileStream fs = new FileStream(EmotionJsonPath,
                FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs))
                json = sr.ReadToEnd();
            var m = Regex.Match(json, "\"emotion\"\\s*:\\s*\"([^\"]+)\"",
                                RegexOptions.IgnoreCase);
            if (m.Success) currentEmotion = m.Groups[1].Value.Trim().ToLowerInvariant();
            showHint = currentEmotion == "sad";
        }
        catch { }
    }

    private void ApplyEmotionHint()
    {
        CheckEmotion();
        if (showHint && currentQuestionIndex < 4)
            feedback = "Hint: Correct answer is " + correctAnswers[currentQuestionIndex];
        else if (feedback.StartsWith("Hint:"))
            feedback = "";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Transition timer
        if (isTransitioning &&
            (DateTime.Now - transitionStart).TotalSeconds >= 2)
        {
            isTransitioning = false;
            currentQuestionIndex++;
            currentHover = -1; feedback = "";
        }

        // TUIO hover
        int foundIndex = -1;
        lock (objectList)
        {
            foreach (TuioObject o in objectList.Values)
            {
                if (o.SymbolID == 100 && currentQuestionIndex < 4 && !isTransitioning)
                {
                    int x = o.getScreenX(Width), y = o.getScreenY(Height);
                    for (int i = 0; i < 4; i++)
                        if (choiceBoxes[i].Contains(x, y)) { foundIndex = i; break; }
                }
                if (o.SymbolID == 95) { GoBack(); return; }
            }
        }

        if (!isTransitioning && currentQuestionIndex < 4)
        {
            if (foundIndex != currentHover)
            {
                currentHover = foundIndex;
                if (currentHover >= 0 && !showHint)
                {
                    hoverStart = DateTime.Now;
                    feedback = allChoices[currentQuestionIndex][currentHover]
                               != correctAnswers[currentQuestionIndex] ? "Try Again!" : "";
                }
                else if (!showHint) feedback = "";
            }
            else if (currentHover >= 0 &&
                     allChoices[currentQuestionIndex][currentHover]
                     == correctAnswers[currentQuestionIndex])
            {
                if ((DateTime.Now - hoverStart).TotalSeconds >= 3 && !showHint)
                {
                    isTransitioning = true;
                    transitionStart = DateTime.Now;
                    feedback = "Correct! ✅";
                }
            }
        }

        ApplyEmotionHint();

        Graphics g = e.Graphics;
        g.DrawImage(bgImage, 0, 0, Width, Height);
        StringFormat sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        if (currentQuestionIndex < 4)
        {
            g.DrawString($"Question {currentQuestionIndex + 1}",
                         fontTitle, Brushes.Black, 20, 20);
            g.DrawImage(vocabImages[currentQuestionIndex],
                        Width / 2 - 100, 80, 200, 150);

            if (showHint)
                g.DrawString(feedback, fontSm, Brushes.Red,
                             new Rectangle(0, 250, Width, 50), sf);
            else if (!string.IsNullOrEmpty(feedback))
                g.DrawString(feedback, fontSm,
                             feedback == "Correct! ✅" ? Brushes.DarkGreen : Brushes.Red,
                             new Rectangle(0, 250, Width, 50), sf);

            // Gesture hint
            g.DrawString("☝ Hover answer 3s to select  |  ✊ Swipe Left = back",
                         hintFont, Brushes.White,
                         new Rectangle(0, Height - 25, Width, 22), sf);

            for (int i = 0; i < 4; i++)
            {
                Brush boxColor = Brushes.White;
                if (i == currentHover || i == fingerHoverBox) boxColor = Brushes.Yellow;
                if (showHint &&
                    allChoices[currentQuestionIndex][i] == correctAnswers[currentQuestionIndex])
                    boxColor = Brushes.LightGreen;

                g.FillRectangle(boxColor, choiceBoxes[i]);
                g.DrawRectangle(Pens.Black, choiceBoxes[i]);
                g.DrawString(allChoices[currentQuestionIndex][i],
                             fontSm, Brushes.DarkGreen, choiceBoxes[i], sf);

                // Finger progress arc
                if (fingerProgress[i] > 0)
                {
                    int cx2 = choiceBoxes[i].X + choiceBoxes[i].Width / 2;
                    int cy2 = choiceBoxes[i].Y + choiceBoxes[i].Height / 2;
                    using (Pen arc = new Pen(Color.Gold, 4))
                        g.DrawArc(arc, cx2 - 25, cy2 - 25, 50, 50,
                                  -90, (int)(360 * fingerProgress[i]));
                }
            }

            // Finger dot
            if (fingerX >= 0)
                g.FillEllipse(Brushes.DeepSkyBlue, fingerX - 8, fingerY - 8, 16, 16);
        }
        else
        {
            g.DrawString("You finished all English questions!", fontSm,
                         Brushes.DarkGreen, new Rectangle(0, 150, Width, 100), sf);
            g.DrawString("Swipe Left or use BACK marker to return.", fontSm,
                         Brushes.Red, new Rectangle(0, 250, Width, 100), sf);
        }
    }

    void GoBack() { new KidMainPage(client).Show(); this.Hide(); }

    private Image SafeLoad(string path, int w, int h)
    {
        try { if (File.Exists(path)) return Image.FromFile(path); } catch { }
        return new Bitmap(w, h);
    }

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