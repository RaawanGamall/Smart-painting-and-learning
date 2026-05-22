using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TUIO;

public class KidMathPage : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;
    Image bgImage;
    Font fontLg = new Font("Arial", 48, FontStyle.Bold);
    Font fontSm = new Font("Arial", 24, FontStyle.Bold);
    Font hintFont = new Font("Arial", 13);

    Rectangle[] choiceBoxes = new Rectangle[4];

    string[] questions = { "2 + 4 = ?", "5 + 3 = ?", "10 - 4 = ?", "3 - 3 = ?" };
    string[][] allChoices = {
        new string[] { "4","5","6","7" },
        new string[] { "6","7","8","9" },
        new string[] { "5","6","7","8" },
        new string[] { "6","7","8","0" }
    };
    string[] correctAnswers = { "6", "8", "6", "0" };

    int currentQuestionIndex = 0;
    string feedback = "";
    int currentHover = -1;
    DateTime hoverStart = DateTime.MinValue;
    bool isTransitioning = false;
    DateTime transitionStart = DateTime.MinValue;

    // ── MediaPipe finger hover ──
    int fingerX = -1, fingerY = -1;
    int fingerHoverBox = -1;
    DateTime fingerBoxStart = DateTime.MinValue;
    const double HOVER_SECS = 3.0;
    float[] fingerProgress = new float[4];

    public KidMathPage(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "Math Quiz";
        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);
        objectList = new Dictionary<long, TuioObject>();
        client.addTuioListener(this);
        bgImage = SafeLoad("math.jpg", 640, 480);
        for (int i = 0; i < 4; i++)
            choiceBoxes[i] = new Rectangle(40 + i * 140, 300, 100, 80);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (this.Visible) PaintDispatcher.OnMessage += OnPaintMessage;
        else PaintDispatcher.OnMessage -= OnPaintMessage;
    }

    private void OnPaintMessage(string msg)
    {
        try
        {
            this.Invoke((Action)(() =>
            {
                msg = msg.Trim();

                // SWIPE_LEFT = go back
                if (msg == "SWIPE_LEFT")
                { GoBack(); return; }

                // x,y = finger position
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
                            if (nowBox >= 0)
                                feedback = allChoices[currentQuestionIndex][nowBox]
                                           != correctAnswers[currentQuestionIndex]
                                           ? "Try Again!" : "";
                            else feedback = "";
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

    protected override void OnPaint(PaintEventArgs e)
    {
        // Transition timer
        if (isTransitioning &&
            (DateTime.Now - transitionStart).TotalSeconds >= 2)
        {
            isTransitioning = false;
            currentQuestionIndex++;
            currentHover = -1;
            feedback = "";
        }

        // TUIO hover logic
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
                if (currentHover >= 0)
                {
                    hoverStart = DateTime.Now;
                    feedback = allChoices[currentQuestionIndex][currentHover]
                                 != correctAnswers[currentQuestionIndex]
                                 ? "Try Again!" : "";
                }
                else feedback = "";
            }
            else if (currentHover >= 0 &&
                     allChoices[currentQuestionIndex][currentHover]
                     == correctAnswers[currentQuestionIndex])
            {
                if ((DateTime.Now - hoverStart).TotalSeconds >= 3)
                {
                    isTransitioning = true;
                    transitionStart = DateTime.Now;
                    feedback = "Correct! ✅";
                }
            }
        }

        Graphics g = e.Graphics;
        g.DrawImage(bgImage, 0, 0, Width, Height);
        StringFormat sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        if (currentQuestionIndex < 4)
        {
            g.DrawString($"Question {currentQuestionIndex + 1}", fontSm, Brushes.Black, 20, 20);
            g.DrawString(questions[currentQuestionIndex], fontLg, Brushes.Black, 180, 100);

            Brush fb = feedback == "Correct! ✅" ? Brushes.DarkGreen : Brushes.Red;
            if (!string.IsNullOrEmpty(feedback))
                g.DrawString(feedback, fontSm, fb, 250, 200);

            // Gesture hint label
            g.DrawString("☝ Hover answer 3s to select  |  ✊ Swipe Left = back",
                         hintFont, Brushes.White,
                         new Rectangle(0, Height - 25, Width, 22), sf);

            for (int i = 0; i < 4; i++)
            {
                // Determine box color
                Brush boxColor = Brushes.White;
                if (i == currentHover || i == fingerHoverBox)
                    boxColor = Brushes.Yellow;

                g.FillRectangle(boxColor, choiceBoxes[i]);
                g.DrawRectangle(Pens.Black, choiceBoxes[i]);
                g.DrawString(allChoices[currentQuestionIndex][i],
                             fontSm, Brushes.Blue, choiceBoxes[i], sf);

                // MediaPipe hover progress arc over the box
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
            g.DrawString("You finished all math questions!", fontSm,
                         Brushes.DarkBlue, new Rectangle(0, 150, Width, 100), sf);
            g.DrawString("Swipe Left or use BACK marker to return.", fontSm,
                         Brushes.Red, new Rectangle(0, 250, Width, 100), sf);
        }
    }

    void GoBack()
    {
        KidMainPage mp = new KidMainPage(client);
        mp.Show(); this.Hide();
    }

    private Image SafeLoad(string path, int w, int h)
    {
        try { if (System.IO.File.Exists(path)) return Image.FromFile(path); } catch { }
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