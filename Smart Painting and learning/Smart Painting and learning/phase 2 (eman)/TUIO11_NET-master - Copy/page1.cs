using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using TUIO;

public class page1 : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;
    DateTime lastChange = DateTime.Now;
    List<Point> drawPoints = new List<Point>();
    List<Point> points = new List<Point>();
    List<string> savedImages = new List<string>();

    Image catImage;
    Image cat2;
    bool showCat2 = false;
    DateTime cat2ShowTime;
    Timer cat2HideTimer;
    Timer cat2RepaintTimer;
    Timer gazeUiTimer;
    int pendingGazeX;
    int pendingGazeY;
    volatile bool gazePending;

    Random rnd = new Random();

    string[] learnMessages =
    {
        "Choose To Learn!",
        "Let's Learn Together!",
        "Ready For Fun Learning?",
        "Pick A!",

    };


    string currentLearnMessage = "";
    bool wasDrawing = false;
    bool isDrawing = false;
    bool isErasing = false;
    bool saveUsed = false;

    bool anagwa = false;
    bool anagwaedu = false;
    Image animal;
    Image owl;
    Image dog;
    Image fruitsbask;
    Image vegetablesbask;
    Image numbers;
    Image pen;
    Image eraser;
    Image cancel;
    Image paintsora;
    Image educsora;
    Image toddlerbtn;
    Image kidbtn;
    Image bgh;
    Image bg1;
    Image bg2;
    Image boy;
    Image baby;
    Image history;

    int selectedIndex = -1;
    string currentMac = "";
    List<string> historyImages = new List<string>();


    bool isHistoryOpen = false;
    Bitmap openedImage = null;
    List<Point> updatePoints = new List<Point>();

    bool deleteRequested = false;
    bool saveMarkerFound = false;

    bool showSavedMsg = false;
    Timer saveTimer = new Timer();
    string currentChild = "Nadine";

    string selected = "";
    string lastSelected = "";
    DateTime hoverStart = DateTime.Now;
    bool opened = false;
    bool markerDetected = false;
    bool enterEducation = false;
    bool enterPainting = false;
    bool enterhistory = false;
    bool eduHover = false;
    bool paintHover = false;
    bool entertoodler = false;
    bool enterkid = false;
    bool toddlerHover = false;
    bool kidHover = false;
    bool toodler = false;
    bool amin = false;
    bool anagwahistor = false;
    bool ageSelected = false;
    bool showCat = false;
    DateTime catStart;
    Timer catHideTimer;
    DateTime lastGazeInvalidate = DateTime.MinValue;

    // gaze heatmap overlay (from Python gaze.py)
    float[,] gazeHeatAccum;
    Bitmap gazeHeatOverlay;
    bool gazeHeatDirty = true;
    bool showGazeHeatmap = true;
    readonly object gazeHeatLock = new object();
    const int gazeHeatRadius = 28;

    // these two are for the background socket thread
    System.Net.Sockets.TcpListener paintServer;
    System.Threading.Thread paintThread;
    Image board;

    Font font = new Font("Arial", 30, FontStyle.Bold);
    Font f1 = new Font("Arial", 8, FontStyle.Bold);

    int width = 640;
    int height = 480;


    void GoNext()
    {
        if (!enterEducation && !enterPainting)
        {
            enterEducation = true;
            enterPainting = false;
            Invalidate();
        }
    }

    void GoPrev()
    {
        if (!enterEducation && !enterPainting)
        {
            enterPainting = true;
            enterEducation = false;
            Invalidate();
        }
    }
    public page1(TuioClient tclient)
    {
        client = tclient;


        LoadHistory();
        saveTimer.Interval = 1000000; //  seconds
        saveTimer.Tick += (s, e) =>
        {
            showSavedMsg = false;
            saveTimer.Stop();
            Invalidate(); // redraw screen
        };
        //////////////////////////////////////////////////////
        this.ClientSize = new Size(width, height);
        this.Text = "Page 1";

        objectList = new Dictionary<long, TuioObject>();

        client.addTuioListener(this);

        this.SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.DoubleBuffer, true
        );

        board = SafeLoad("board.jpeg", 120, 120);
        animal = SafeLoad("animal.png", 120, 120);
        dog = SafeLoad("dog.png", 120, 120);
        owl = SafeLoad("owl.png", 120, 120);
        vegetablesbask = SafeLoad("vegetablesbask1.png", 120, 120);
        fruitsbask = SafeLoad("fruitsbask1.png", 120, 120);
        numbers = SafeLoad("numbers1.png", 120, 120);
        pen = SafeLoad("pen.png", 120, 120);
        eraser = SafeLoad("eraser.png", 120, 120);
        cancel = SafeLoad("cancel.png", 120, 120);
        paintsora = SafeLoad("paintsora.png", 120, 120);
        educsora = SafeLoad("educsora.png", 120, 120);
        toddlerbtn = SafeLoad("toddlerbtn.png", 120, 120);
        kidbtn = SafeLoad("kidbtn.png", 120, 120);
        bgh = SafeLoad("bgf.png", 120, 120);
        bg1 = SafeLoad("bg1.png", 120, 120);
        bg2 = SafeLoad("bg2.png", 120, 120);
        boy = SafeLoad("boy.png", 120, 120);
        baby = SafeLoad("baby.png", 120, 120);
        history = SafeLoad("history btn.png", 120, 120);
        catImage = SafeLoad("cat2.png", 200, 200);
        cat2 = SafeLoad("cat2.png", 180, 180);
        InitGazeHeatmap();


        catHideTimer = new Timer();
        catHideTimer.Interval = 3000;
        catHideTimer.Tick += (s, e) =>
        {
            showCat = false;
            catHideTimer.Stop();
            Invalidate();
        };

        cat2HideTimer = new Timer();
        cat2HideTimer.Interval = 5000;
        cat2HideTimer.Tick += (s, e) =>
        {
            showCat2 = false;
            cat2HideTimer.Stop();
            cat2RepaintTimer.Stop();
            Invalidate();
        };

        cat2RepaintTimer = new Timer();
        cat2RepaintTimer.Interval = 80;
        cat2RepaintTimer.Tick += (s, e) =>
        {
            if (showCat2)
                Invalidate();
            else
                cat2RepaintTimer.Stop();
        };

        gazeUiTimer = new Timer();
        gazeUiTimer.Interval = 100;
        gazeUiTimer.Tick += (s, e) =>
        {
            if (!gazePending)
                return;

            gazePending = false;
            AddGazeHeatmapPoint(pendingGazeX, pendingGazeY);

            if (!showCat2)
                Invalidate();
        };
        gazeUiTimer.Start();

        // start listening for Python drawing commands on port 4444
        StartPaintListener();
    }


    public void addTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList[o.SessionID] = o;
        }
    }

    public void updateTuioObject(TuioObject o) { }

    public void removeTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList.Remove(o.SessionID);
        }
    }
    private Image SafeLoad(string path, int w, int h)
    {
        string[] searchPaths =
        {
            path,
            Path.Combine(Application.StartupPath, path),
            Path.Combine(Directory.GetCurrentDirectory(), path),
        };

        foreach (string fullPath in searchPaths)
        {
            try
            {
                if (File.Exists(fullPath))
                    return Image.FromFile(fullPath);
            }
            catch { }
        }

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

    void DrawGazeTrackingCat(Graphics g, int centerX, int centerY)
    {
        if (!ageSelected && showCat)
        {
            using (Brush overlay = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                g.FillRectangle(overlay, 0, 0, Width, Height);
            }

            int catSize = 100;
            int catX = centerX - catSize / 2;
            int catY = centerY + 20;

            string msg = "Choose To Have Fun!";
            using (Font f = new Font("Arial", 18, FontStyle.Bold))
            {
                SizeF size = g.MeasureString(msg, f);
                float textX = centerX - size.Width / 2;
                float textY = catY - size.Height - 10;

                g.DrawString(msg, f, Brushes.Black, textX + 1, textY + 1);
                g.DrawString(msg, f, Brushes.White, textX, textY);
            }

            g.DrawImage(catImage, catX, catY, catSize, catSize);
        }
    }

    // cat2 popup after 5 seconds center gaze (from gaze.py CENTER,True)
    void DrawCat2Popup(Graphics g)
    {
        if (ageSelected || !showCat2)
            return;

        int centerX = Width / 2;
        int centerY = Height / 2;

        using (Brush overlay = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
        {
            g.FillRectangle(overlay, 0, 0, Width, Height);
        }

        int catSize = 95;
        int catX = centerX - catSize / 2;
        int catY = centerY + 25;

        string msg = "Choose To Have Fun!";
        using (Font f = new Font("Arial", 16, FontStyle.Bold))
        {
            SizeF size = g.MeasureString(msg, f);
            float textX = centerX - size.Width / 2;
            float textY = catY - size.Height - 14;

            g.DrawString(msg, f, Brushes.Black, textX + 1, textY + 1);
            g.DrawString(msg, f, Brushes.White, textX, textY);
        }

        Image catImg = cat2 ?? catImage;
        if (catImg != null)
            g.DrawImage(catImg, catX, catY, catSize, catSize);
    }

    void TriggerCat2Popup()
    {
        if (ageSelected)
            return;

        showCat2 = true;
        cat2ShowTime = DateTime.Now;
        cat2HideTimer.Stop();
        cat2HideTimer.Start();
        cat2RepaintTimer.Start();
        Invalidate();
    }

    // =========================================

    void InitGazeHeatmap()
    {
        gazeHeatAccum = new float[width, height];
    }

    void AddGazeHeatmapPoint(int x, int y)
    {
        lock (gazeHeatLock)
        {
            if (gazeHeatAccum == null)
                InitGazeHeatmap();

            int r = gazeHeatRadius;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int px = x + dx;
                    int py = y + dy;
                    if (px < 0 || px >= width || py < 0 || py >= height)
                        continue;

                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist > r)
                        continue;

                    gazeHeatAccum[px, py] += 1f - dist / r;
                }
            }
            gazeHeatDirty = true;
        }
    }

    void ResetGazeHeatmap()
    {
        lock (gazeHeatLock)
        {
            InitGazeHeatmap();
            gazeHeatDirty = true;
            if (gazeHeatOverlay != null)
            {
                gazeHeatOverlay.Dispose();
                gazeHeatOverlay = null;
            }
        }
    }

    static Color JetColor(float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        float r = Math.Max(0f, Math.Min(1f, 1.5f - Math.Abs(4f * t - 3f)));
        float g = Math.Max(0f, Math.Min(1f, 1.5f - Math.Abs(4f * t - 2f)));
        float b = Math.Max(0f, Math.Min(1f, 1.5f - Math.Abs(4f * t - 1f)));
        int alpha = (int)(70 + t * 150);
        return Color.FromArgb(alpha, (int)(r * 255), (int)(g * 255), (int)(b * 255));
    }

    float[,] BlurHeatmap(float[,] src, int blurRadius)
    {
        float[,] tmp = new float[width, height];
        float[,] dst = new float[width, height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float sum = 0;
                int count = 0;
                for (int k = -blurRadius; k <= blurRadius; k++)
                {
                    int nx = x + k;
                    if (nx < 0 || nx >= width)
                        continue;
                    sum += src[nx, y];
                    count++;
                }
                tmp[x, y] = sum / count;
            }
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                float sum = 0;
                int count = 0;
                for (int k = -blurRadius; k <= blurRadius; k++)
                {
                    int ny = y + k;
                    if (ny < 0 || ny >= height)
                        continue;
                    sum += tmp[x, ny];
                    count++;
                }
                dst[x, y] = sum / count;
            }
        }

        return dst;
    }

    void RebuildGazeHeatOverlay()
    {
        float maxVal = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (gazeHeatAccum[x, y] > maxVal)
                    maxVal = gazeHeatAccum[x, y];
            }
        }

        if (maxVal <= 0)
            return;

        float[,] blurred = BlurHeatmap(gazeHeatAccum, 14);
        float bMax = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (blurred[x, y] > bMax)
                    bMax = blurred[x, y];
            }
        }

        if (gazeHeatOverlay != null)
            gazeHeatOverlay.Dispose();

        gazeHeatOverlay = new Bitmap(width, height);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float t = blurred[x, y] / bMax;
                if (t < 0.06f)
                    gazeHeatOverlay.SetPixel(x, y, Color.Transparent);
                else
                    gazeHeatOverlay.SetPixel(x, y, JetColor(t));
            }
        }
    }

    void DrawGazeHeatmapOverlay(Graphics g)
    {
        if (!showGazeHeatmap)
            return;

        lock (gazeHeatLock)
        {
            if (gazeHeatAccum == null)
                return;

            if (gazeHeatDirty)
            {
                RebuildGazeHeatOverlay();
                gazeHeatDirty = false;
            }

            if (gazeHeatOverlay == null)
                return;

            g.DrawImage(gazeHeatOverlay, 0, 0, Width, Height);
        }
    }

    void SaveGazeHeatmap()
    {
        lock (gazeHeatLock)
        {
            if (gazeHeatDirty)
                RebuildGazeHeatOverlay();

            if (gazeHeatOverlay == null)
                return;

            string folder = "heatmaps";
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string path = folder + "\\gaze_heatmap_" + DateTime.Now.Ticks + ".png";
            gazeHeatOverlay.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    // =========================================

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;

        try
        {

            g.DrawImage(bg1, 0, 0, Width, Height);

            int centerX = Width / 2;
            int centerY = Height / 2;

            markerDetected = false;
            if (deleteRequested)
            {
                DeleteSelected();
                deleteRequested = false;
            }


            //==================================================age selection==========================================================================

            if (!entertoodler && !enterkid)
            {


                g.DrawImage(bgh, 0, 0, Width, Height);
                List<TuioObject> tempList;

                lock (objectList)
                {
                    tempList = new List<TuioObject>(objectList.Values);
                }

                foreach (TuioObject tobj in tempList)
                {
                    if (tobj.SymbolID == 50)
                    {
                        int x = tobj.getScreenX(Width);

                        if (x < 200)
                        {
                            toodler = true;

                            toddlerHover = true;

                            entertoodler = true;  //hayeftah toodler page bardo
                            ageSelected = true;   //3l4an el gaze tracking 
                            showCat = false;
                            showCat2 = false;
                        }
                        else if (x > Width - 200)
                        {
                            kidHover = true;
                            enterkid = true;//hayeftah el kidg page awel ma el tio yeb2a f el margin btaha
                            KidMainPage kidPage = new KidMainPage(client);
                            kidPage.Show();
                            ageSelected = true; //3l4an el gaze tracking
                            showCat = false;
                            showCat2 = false;
                            this.Hide();
                            return;
                        }
                    }



                }

                g.DrawImage(boy, width / 2 + 120, height / 2 - 35, 100, 100);

                // painting button
                g.DrawImage(baby, 50 + 25, height / 2 - 50, 150, 150);

                g.DrawImage(kidbtn, width / 2 + 55, height / 2 + 55, 220, 100);

                // painting button
                g.DrawImage(toddlerbtn, 50, height / 2 + 50, 220, 100);

                // toodler=false;
                amin = true;


                return;

            }


            // ============================================================================================Home=========================================================================================================
            if (toodler)
            {
                if (!enterEducation && !enterPainting && !enterhistory)
                {
                    // g.DrawImage(dog, 50, height - 150, 120, 120);
                    // g.DrawImage(owl, width / 2 + 200, height - 450, 120, 120);

                    //string choice = "";
                    // g.DrawString("Welcome to Learning Kids", font, Brushes.Black, Width / 2 - 250, Height / 2 - 250);

                    // education button
                    g.DrawImage(educsora, width / 2 + 55, height / 2, 220, 100);

                    // painting button
                    g.DrawImage(paintsora, 50, height / 2 + 5, 220, 105);
                    g.DrawImage(history, width / 2 - 60, height / 2 + 105, 150, 75);

                    List<TuioObject> tempList;

                    lock (objectList)
                    {
                        tempList = new List<TuioObject>(objectList.Values);
                    }
                    foreach (TuioObject tobj in tempList)
                    //foreach (TuioObject tobj in objectList.Values)
                    {
                        if (tobj.SymbolID == 100)
                        {
                            int x = tobj.getScreenX(Width);

                            int y = tobj.getScreenY(height);

                            if (x > width / 2 + 200)
                            {
                                //choice = "Education";
                                eduHover = true;

                                enterEducation = true;  //hayeftah education page bardo


                            }
                            else if (x < 200)
                            {
                                paintHover = true;
                                enterPainting = true;//hayeftah el painting page awel ma el tio yeb2a f el margin btaha
                            }
                            if (x > width / 2 - 60 && x < width / 2 + 100)
                            {
                                enterhistory = true;
                                g.DrawString("If you want to go back use TUIO no.95", f1, Brushes.Black, Width / 2 - 250, Height / 2 - 250);
                                //  x > width / 2 - 60 && x < width / 2 + 100 &&y>height/2+200
                            }
                        }
                        if (tobj.SymbolID == 96)
                        {
                            Application.OpenForms[0].Show();
                            this.Hide();
                        }

                        if (tobj.SymbolID == 1)
                        {
                            //  this.Text = "X = " + tobj.getScreenX(this.Width) + " Y = " + tobj.getScreenY(this.Height);
                        }
                    }





                    anagwa = true; // da bool 3ady 3alashan a3raf arga3 m el pages 
                    anagwaedu = true;// nafs el kesa


                    return;
                }
            }


            //====================================================================================painting page=========================================================================================================
            if (enterPainting)
            {
                g.Clear(Color.White);
                g.DrawImage(board, 0, 0, width, height);

                g.DrawImage(cancel, width / 2 + 200, height - 450, 50, 50);




                bool drawingNow = false;
                List<TuioObject> tempList; ///copy mn el list 3alashan by8ayarsh f list el aslya w ye3mel crash

                lock (objectList)
                {
                    tempList = new List<TuioObject>(objectList.Values);
                }
                foreach (TuioObject tobj in objectList.Values)
                {
                    int x = tobj.getScreenX(Width);
                    int y = tobj.getScreenY(Height);



                    if (tobj.SymbolID == 99)
                    {
                        drawingNow = true;

                        if (!wasDrawing)
                        {

                            points.Add(new Point(-1, -1));


                        }

                        points.Add(new Point(x, y));
                        g.DrawImage(pen, x - 10, y - 95, 120, 120);///el alam pen 
                    }

                    if (tobj.SymbolID == 98)
                    {
                        points.Clear();
                        g.DrawImage(eraser, x - 10, y - 95, 120, 120);///el eraser
                    }
                    if (tobj.SymbolID == 95)
                    {
                        anagwa = true;
                        enterPainting = false;

                    }
                    if (tobj.SymbolID == 60)
                    {
                        saveMarkerFound = true;
                        if (!saveUsed)
                        {
                            g.DrawString("Saved Successfully ", font, Brushes.Black, Width / 2 - 220, Height / 2 - 220);
                            SaveDrawingImage();
                            ShowSaved();
                            saveUsed = true;
                        }
                    }

                }
                wasDrawing = drawingNow;
                for (int i = 1; i < points.Count; i++)
                {
                    if (points[i - 1].X == -1 || points[i].X == -1)
                        continue;

                    g.DrawLine(Pens.Black, points[i - 1], points[i]);
                }
                DrawGazeTrackingCat(g, centerX, centerY);
                return;

            }
            anagwa = false;

            //====================================================================================EDU page=========================================================================================================
            if (enterEducation)//hena el page bta3et el edu elly feha el circular menu
            {
                g.DrawImage(bg2, 0, 0, Width, Height);

                foreach (TuioObject tobj in objectList.Values)
                {
                    if (tobj.SymbolID == 95)//back
                    {
                        anagwaedu = true;
                        enterEducation = false;

                    }
                }

                int radius = 150;
                Rectangle rect = new Rectangle(centerX - radius, centerY - radius, radius * 2, radius * 2);
                g.DrawString("If you want to go back use TUIO no.95", f1, Brushes.Black, Width / 2 - 250, Height / 2 - 250);
                foreach (TuioObject tobj in objectList.Values)
                {



                    if (tobj.SymbolID == 10)//tuio  lma netla3 fo2 w taht w keda y highlight
                    {
                        markerDetected = true;

                        // int ox = tobj.getScreenX(Width);

                        // the following with angel
                        double d = tobj.getAngle() * 180 / Math.PI;// angel of tuio
                        if (d < 0)
                        { d += 360; }// 3alashan law rakam - yetzawed f teb2a +


                        d = d + 90;// balef el angel rob3 lafa 3alashan el angel teb2a mazbota
                        if (d >= 360)
                        { d -= 360; }//at2aked en el angel mat3adesh 360

                        if (d < 90)
                            selected = "Numbers";
                        else if (d < 180 && d > 90)
                            selected = "Animals";
                        else if (d < 270 && d > 180)
                            selected = "Fruits";
                        else if (d > 270 && d < 360)
                            selected = "Vegetables";

                        // g.DrawString("Angle: " + d, new Font("Arial", 20), Brushes.Red, 50, 50);
                    }




                }

                //barsem el circle 
                g.FillEllipse(Brushes.White, rect);

                DrawPart(g, rect, 0, "Fruits");
                DrawPart(g, rect, 90, "Vegetables");
                DrawPart(g, rect, 180, "Numbers");
                DrawPart(g, rect, 270, "Animals");

                g.DrawEllipse(new Pen(Color.Gray, 3), rect);

                g.DrawLine(Pens.Black, centerX, centerY - radius, centerX, centerY + radius);
                g.DrawLine(Pens.Black, centerX - radius, centerY, centerX + radius, centerY);

                g.DrawImage(animal, width / 2 + 20, height / 2 - 120, 60, 60);
                g.DrawImage(numbers, width / 2 - 60, height / 2 - 120, 50, 50);
                g.DrawImage(fruitsbask, width / 2 + 20, height - 150, 50, 50);
                g.DrawImage(vegetablesbask, width / 2 - 60, height - 150, 60, 60);


                g.DrawImage(cancel, 20, height - 480, 50, 50);


                // 
                if (markerDetected)
                {
                    if (selected != lastSelected)
                    {
                        lastSelected = selected;
                        hoverStart = DateTime.Now;
                        opened = false;
                    }
                    else
                    {
                        if (!opened && (DateTime.Now - hoverStart).TotalSeconds > 5)
                        {
                            opened = true;
                            OpenPage(selected);
                        }
                    }
                }

                DrawGazeTrackingCat(g, centerX, centerY);
            }
            //=================================================================================================================================paintig history page /============================================================================================================================

            if (enterhistory)
            {
                List<TuioObject> tempList;

                lock (objectList)
                {
                    tempList = new List<TuioObject>(objectList.Values);
                }
                anagwahistor = true;
                g.Clear(Color.White);

                if (isHistoryOpen)
                {
                    g.Clear(Color.White);

                    g.DrawImage(openedImage, 0, 0, Width, Height);

                    for (int i = 1; i < updatePoints.Count; i++)
                    {
                        if (updatePoints[i - 1].X == -1 || updatePoints[i].X == -1)
                            continue;

                        g.DrawLine(Pens.Red, updatePoints[i - 1], updatePoints[i]);
                    }

                    foreach (TuioObject tobj in tempList)
                    {
                        int x = tobj.getScreenX(Width);
                        int y = tobj.getScreenY(Height);

                        if (tobj.SymbolID == 99)
                        {
                            if (!wasDrawing)
                            {
                                updatePoints.Add(new Point(-1, -1));
                            }

                            updatePoints.Add(new Point(x, y));

                            g.DrawImage(pen, x - 10, y - 95, 120, 120);

                            wasDrawing = true;
                        }

                        if (tobj.SymbolID == 95)
                        {
                            isHistoryOpen = false;
                            // enterhistory = true;

                            // entertoodler = false;
                            updatePoints.Clear();
                        }
                        if (tobj.SymbolID == 54)
                        {
                            UpdateOpenedImage();
                        }
                    }

                    if (!tempList.Any(t => t.SymbolID == 99))
                    {
                        wasDrawing = false;
                    }


                    return;
                }
                // List<TuioObject> tempList;

                lock (objectList)
                {
                    tempList = new List<TuioObject>(objectList.Values);
                }

                foreach (TuioObject tobj in tempList)
                {

                    if (isHistoryOpen && tobj.SymbolID == 99)
                    {
                        int x = tobj.getScreenX(Width);
                        int y = tobj.getScreenY(Height);

                        if (!wasDrawing)
                        {
                            updatePoints.Add(new Point(-1, -1));
                        }

                        updatePoints.Add(new Point(x, y));

                        g.DrawImage(pen, x - 10, y - 95, 120, 120);

                        wasDrawing = true;
                    }

                    if (tobj.SymbolID == 51)
                    {
                        int my = tobj.getScreenY(Height);

                        for (int i = 0; i < historyImages.Count; i++)
                        {
                            int y = 80 + (i * 110);

                            if (my >= y && my <= y + 80)
                            {
                                selectedIndex = i;

                            }
                        }


                    }
                    if (tobj.SymbolID == 52)
                    {
                        deleteRequested = true;
                    }
                    if (tobj.SymbolID == 53)
                    {
                        if (selectedIndex >= 0 && selectedIndex < historyImages.Count)
                        {
                            string path = historyImages[selectedIndex];

                            if (File.Exists(path))
                            {
                                openedImage = new Bitmap(path);
                                isHistoryOpen = true;
                                updatePoints.Clear();
                            }
                        }
                    }

                }

                g.DrawString(
                    "History Paints",
                    new Font("Arial", 20, FontStyle.Bold),
                    Brushes.Black,
                    180,
                    20
                );

                for (int i = historyImages.Count - 1; i >= 0; i--)
                {

                    int y = 80 + (i * 110);

                    if (System.IO.File.Exists(historyImages[i]))
                    {
                        Image img =
                        Image.FromFile(historyImages[i]);
                        if (i == selectedIndex)
                        {

                            g.FillRectangle(Brushes.LightBlue, 10, y - 5, 300, 90);

                        }
                        // image
                        g.DrawImage(img, 20, y, 80, 80);
                        img.Dispose();

                        // date
                        g.DrawString(
                           // DateTime.Now.ToShortDateString()
                           File.GetCreationTime(historyImages[i]).ToString("yyyy-MM-dd HH:mm"),
                            new Font("Arial", 10),
                            Brushes.Black,
                            120,
                            y + 10
                        );

                        // open button
                        g.FillRectangle(
                            Brushes.LightGreen,
                            120,
                            y + 40,
                            70,
                            30
                        );

                        g.DrawString(
                            "Open",
                            new Font("Arial", 10),
                            Brushes.Black,
                            135,
                            y + 47
                        );

                        // delete button
                        g.FillRectangle(
                            Brushes.Red,
                            210,
                            y + 40,
                            70,
                            30
                        );

                        g.DrawString(
                            "Delete",
                            new Font("Arial", 10),
                            Brushes.White,
                            220,
                            y + 47
                        );
                    }


                }
                foreach (TuioObject tobj in tempList)
                {
                    int x = tobj.getScreenX(Width);
                    int y = tobj.getScreenY(Height);


                    if (tobj.SymbolID == 95)
                    {
                        // isHistoryOpen = false;
                        enterhistory = false;
                        entertoodler = true;


                    }
                }

                return;



            }

        }
        finally
        {
            // Heatmap always on except during cat popup (so text + cat stay clear)
            if (!showCat2)
                DrawGazeHeatmapOverlay(g);

            DrawCat2Popup(g);
        }
    }
    //====================================================================================================Deeeeeeeeeeeeeeeeeeellllleeeeeeeeetttteee print ⋺⋺⋺⋺⋺⋺⋺⋺⋺⋰⋰⋰⋰⋰⋰⋰⋰⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱⋱①①①①①①①①①①①①①①

    void DeleteSelected()
    {
        if (selectedIndex >= 0 && selectedIndex < historyImages.Count)
        {
            string path = historyImages[selectedIndex];

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            historyImages.RemoveAt(selectedIndex);

            selectedIndex = -1;
        }
    }
    // //====================================================================================circle rasm kol rob2 ========================================================================================================

    void DrawPart(Graphics g, Rectangle rect, int angle, string name)
    {
        Brush b = (selected == name) ? Brushes.Orange : Brushes.Yellow;
        g.FillPie(b, rect, angle, 90);

        float mid = angle + 45;
        double rad = mid * Math.PI / 180;

        int r = rect.Width / 4;

        int x = rect.X + rect.Width / 2 + (int)(r * Math.Cos(rad));
        int y = rect.Y + rect.Height / 2 + (int)(r * Math.Sin(rad));

        Font f = new Font("Arial", 14, FontStyle.Bold);



        SizeF s = g.MeasureString(name, f);

        g.DrawString(name, f, Brushes.Black,
            x - s.Width / 2,
            y - s.Height / 2);
    }


    //=============================================================================================saving image to database============================="   BAAACK END  " ====================================================================

    void SaveDrawingImage()
    {
        Bitmap bmp = new Bitmap(width, height);

        Graphics g = Graphics.FromImage(bmp);

        g.Clear(Color.White);

        for (int i = 1; i < points.Count; i++)
        {
            if (points[i - 1].X == -1 ||
                points[i].X == -1)
                continue;

            g.DrawLine(
                Pens.Black,
                points[i - 1],
                points[i]
            );
        }


        string folder = "paintsdb";

        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string fileName = folder + "\\" +
            currentChild +
            "Drawing_" +
            DateTime.Now.Ticks +
            ".png";
        bmp.Save(fileName);

        savedImages.Add(fileName);

        LoadHistory();
        ShowSaved();
    }

    void UpdateOpenedImage()
    {
        if (selectedIndex >= 0 && selectedIndex < historyImages.Count)
        {
            string path = historyImages[selectedIndex];

            Bitmap bmp = new Bitmap(openedImage);

            Graphics g = Graphics.FromImage(bmp);

            for (int i = 1; i < updatePoints.Count; i++)
            {
                if (updatePoints[i - 1].X == -1 || updatePoints[i].X == -1)
                    continue;

                g.DrawLine(Pens.Red,
                    updatePoints[i - 1],
                    updatePoints[i]);
            }

            g.Dispose();

            openedImage.Dispose(); // مهم جدًا

            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);

            using (Bitmap temp = new Bitmap(path))
            {
                openedImage = new Bitmap(temp);
            }

            updatePoints.Clear();
        }
    }
    void ShowSaved()
    {
        showSavedMsg = true;
        saveTimer.Start();
        Invalidate();
    }

    void LoadHistory()
    {
        historyImages.Clear();

        string folder = "paintsdb";

        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string[] files = Directory.GetFiles(folder, "*.png");

        historyImages.AddRange(files);
    }


    void OpenPage(string choice)
    {
        if (choice == "Fruits")
        {
            FruitsPage f = new FruitsPage(client);
            f.Show();
        }
        else if (choice == "Animals")
        {
            AnimalPage f = new AnimalPage(client);
            f.Show();
        }
        else if (choice == "Numbers")
        {
            NumberPage f = new NumberPage(client);
            f.Show();
        }
        else if (choice == "Vegetables")
        {
            VegetablesPage f = new VegetablesPage(client);
            f.Show();
        }

        this.Hide();
    }

    // This starts the background thread - called once in constructor
    void StartPaintListener()
    {
        // Port 4444 is now owned by PaintDispatcher — do NOT create a new TcpListener here
        PaintDispatcher.OnMessage += OnPaintMessage;
    }

    private void OnPaintMessage(string msg)
    {
        try
        {
            msg = msg.Trim();
            this.Invoke((MethodInvoker)delegate
            {
                if (msg == "CLEAR") points.Clear();
                else if (msg == "BREAK") points.Add(new Point(-1, -1));
                else if (msg.StartsWith("CENTER"))
                    TriggerCat2Popup();
                else if (msg.StartsWith("GAZE,"))
                {
                    string[] parts = msg.Split(',');
                    if (parts.Length >= 3)
                    {
                        pendingGazeX = int.Parse(parts[1]);
                        pendingGazeY = int.Parse(parts[2]);
                        gazePending = true;
                    }
                }
                else if (msg == "HEATMAP_RESET")
                {
                    ResetGazeHeatmap();
                    Invalidate();
                }
                else if (msg == "HEATMAP_TOGGLE")
                {
                    showGazeHeatmap = !showGazeHeatmap;
                    Invalidate();
                }
                else if (msg == "HEATMAP_SAVE")
                    SaveGazeHeatmap();
                else if (msg == "SWIPE_RIGHT" || msg == "SWIPERIGHT") GoNext();
                else if (msg == "SWIPE_LEFT" || msg == "SWIPELEFT") GoPrev();
                else if (msg.Contains(","))
                {
                    string[] parts = msg.Split(',');
                    int px = int.Parse(parts[0]);
                    int py = int.Parse(parts[1]);
                    points.Add(new Point(px, py));
                    Invalidate();
                }
            });
        }
        catch { }
    }

    // This runs forever in the background, waiting for Python messages


    void ListenForDrawing()
    {
        while (true)
        {
            try
            {
                System.Net.Sockets.TcpClient c = paintServer.AcceptTcpClient();
                System.Net.Sockets.NetworkStream stream = c.GetStream();
                byte[] buffer = new byte[1024];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                string msg = System.Text.Encoding.ASCII.GetString(buffer, 0, bytesRead);

                if (msg == "CLEAR")
                    points.Clear();
                else if (msg == "CENTER,True")
                {
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate
                    {
                        showCat = true;
                        catStart = DateTime.Now;
                        Invalidate();
                    });
                }

                // ── ADD THESE 3 LINES ──
                else if (msg == "SWIPE_RIGHT")
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate { GoNext(); });
                else if (msg == "SWIPE_LEFT")
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate { GoPrev(); });
                // ────────────────────────

                else if (msg == "CENTER,True")
                {
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate {
                        showCat2 = true;
                        cat2ShowTime = DateTime.Now;
                        Invalidate();
                    });
                }
                else if (msg == "BREAK")
                    points.Add(new Point(-1, -1));
                else if (msg == "BREAK")
                {
                    points.Add(new Point(-1, -1));
                }
                else if (msg.Contains(","))
                {
                    string[] parts = msg.Split(',');
                    int px = int.Parse(parts[0]);
                    int py = int.Parse(parts[1]);
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate
                    {
                        points.Add(new Point(px, py));
                        Invalidate();
                    });
                }
                c.Close();
            }
            catch { }
        }
    }

    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }

    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }

    public void refresh(TuioTime frameTime)
    {
        Invalidate();
    }

}