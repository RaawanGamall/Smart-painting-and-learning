using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using TUIO;

public class page1 : Form, TuioListener
{
    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;
    List<Point> drawPoints = new List<Point>();
    List<Point> points = new List<Point>();
    bool wasDrawing = false;
    bool isDrawing = false;
    bool isErasing = false;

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
   
    string selected = "";
    string lastSelected = "";
    DateTime hoverStart = DateTime.Now;
    bool opened = false;
    bool markerDetected = false;
    bool enterEducation = false;
    bool enterPainting = false;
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
        try
        {
            if (System.IO.File.Exists(path))
            {
                return Image.FromFile(path);
            }
        }
        catch { }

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

    // =========================================

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Color.LightPink);

        int centerX = Width / 2;
        int centerY = Height / 2;
        
        markerDetected = false;

        // ============================================================================================Home=========================================================================================================
        if (!enterEducation && !enterPainting)
        {
            g.DrawImage(dog, 20, height - 150, 120, 120);
            g.DrawImage(owl, width / 2 + 200, height - 450, 120, 120);

            string choice = "";
            g.DrawString("Welcome to Learning Kids", font, Brushes.Black, Width / 2 - 250, Height / 2 - 250);
            foreach (TuioObject tobj in objectList.Values)
            {
                if (tobj.SymbolID != 100) continue;

                int x = tobj.getScreenX(Width);

                if (x > Width - 200)
                {
                    choice = "Education";
                    
                    enterEducation = true;  //hayeftah education page bardo
                }
                else if (x < 200)
                {
                    choice = "Painting";
                    enterPainting = true;//hayeftah el painting page awel ma el tio yeb2a f el margin btaha
                }
            }

            
            g.DrawImage(dog, width / 2 + 200, height - 450, 120, 120);
            g.DrawImage(owl, 20, height - 150, 120, 120);
           
            // box margins
            int boxWidth = 220;
            int boxHeight = 80;

            // amaken el box
            Rectangle eduBox = new Rectangle(width / 2 + 95, height / 2, boxWidth, boxHeight);
            Rectangle paintBox = new Rectangle(40, height / 2, boxWidth, boxHeight);

            // lon kl box w el text bardo elly 3ala el shemal | da 
            Brush eduColor = (choice == "Education") ? Brushes.Green : Brushes.LightGreen;
            Brush paintColor = (choice == "Painting") ? Brushes.Goldenrod : Brushes.Khaki;

            //  hena ana rasamt el boxes
            g.FillRectangle(eduColor, eduBox);
            g.FillRectangle(paintColor, paintBox);

            // ketabet el kalam f nos el box blzbt
            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;

            //el final text ba2a 
            g.DrawString("Education", font, Brushes.White, eduBox, sf);
            g.DrawString("Painting", font, Brushes.White, paintBox, sf);

            anagwa = true; // da bool 3ady 3alashan a3raf arga3 m el pages 
            anagwaedu = true;// nafs el kesa

            return;
        }


        //====================================================================================painting page=========================================================================================================
        if (enterPainting)
        {
            g.Clear(Color.White);
            g.DrawImage(board, 0, 0, width, height);

            g.DrawImage(cancel, width / 2 + 200, height - 450, 50, 50);
            // isDrawing = false;
            // isErasing = false;
            //
            // foreach (TuioObject tobj in objectList.Values)
            // {
            //     int x = tobj.getScreenX(Width);
            //     int y = tobj.getScreenY(Height);
            //
            //     //////////////////////////////////
            //   if (tobj.SymbolID == 99)
            //   {
            //       isDrawing = true;
            //       drawPoints.Add(new Point(x, y));
            //   }
            //   
            //   /////////////////////////
            //   if (tobj.SymbolID == 98)
            //   {
            //       isErasing = true;
            //   
            //       // 
            //       drawPoints.RemoveAll(p =>
            //           Math.Abs(p.X - x) < 20 &&
            //           Math.Abs(p.Y - y) < 20);
            //   }
            // 
            //
            //
            // }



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
                    g.DrawImage(pen, x-10, y-95, 120, 120);///el alam pen 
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
        }
        
        wasDrawing = drawingNow;
        for (int i = 1; i < points.Count; i++)
        {
            if (points[i - 1].X == -1 || points[i].X == -1)
                continue; 
        
            g.DrawLine(Pens.Black, points[i - 1], points[i]);
        }
            return;

        }
        anagwa = false;
       //====================================================================================EDU page=========================================================================================================
        if (enterEducation)//hena el page bta3et el edu elly feha el circular menu
        {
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
                    // int oy = tobj.getScreenY(Height);
                    //
                    // int dx = ox - centerX;
                    // int dy = oy - centerY;
                    //
                    // if (Math.Abs(dx) > Math.Abs(dy))
                    // {
                    //     if (dx > 0)
                    //         selected = "Fruits";
                    //     else
                    //         selected = "Numbers";
                    // }
                    // else
                    // {
                    //     if (dy < 0)
                    //         selected = "Animals";
                    //     else
                    //         selected = "Vegetables";
                    // }///commment ////da b el position prework 
                    // the following with angel
                    double d = tobj.getAngle() * 180 / Math.PI;
                    if (d < 0)
                    { d += 360; }

                  
                    d = d + 90;
                    if (d >= 360)
                    { d -= 360; }

                    if (d < 90)
                        selected = "Numbers";
                    else if (d < 180&& d >90)
                        selected = "Animals";
                    else if (d < 270&& d >180)
                        selected = "Fruits";
                    else if (d > 270 && d < 360)
                        selected = "Vegetables";
                    
                    g.DrawString("Angle: " + d, new Font("Arial", 20), Brushes.Red, 50, 50);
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
                   if (!opened && (DateTime.Now - hoverStart).TotalSeconds >2)
                   {
                       opened = true;
                       OpenPage(selected);
                   }
                }
            }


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

    // =========================================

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
        paintServer = new System.Net.Sockets.TcpListener(
            System.Net.IPAddress.Any, 4444);
        paintServer.Start();

        paintThread = new System.Threading.Thread(ListenForDrawing);
        paintThread.IsBackground = true; // dies automatically when app closes
        paintThread.Start();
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

                // ── ADD THESE 3 LINES ──
                else if (msg == "SWIPE_RIGHT")
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate { GoNext(); });
                else if (msg == "SWIPE_LEFT")
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate { GoPrev(); });
                // ────────────────────────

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
                    this.Invoke((System.Windows.Forms.MethodInvoker)delegate {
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