using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TUIO;



public class AnimalPage : Form, TuioListener
{


    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;

    Image bear;
    Image dog1;

    Image Deer;

    Image elephant;
    Image quala;

    Image pinguin;

    Image Panda;
    Image rabbite;

    Image Monkey;

    Image lion;
    Image Goat;
    Image Garden;

    Image cancel;





    bool showbear = false;
    bool showdog1 = false;
    bool showDeer = false;

    bool showelephant = false;
    bool showrabbite = false;


    bool showquala = false;
    bool showpinguin = false;
    bool showPanda = false;

    bool showMonkey = false;
    bool showlion = false;
    bool showGoat = false;


    Font font = new Font("Arial", 30, FontStyle.Bold);

    int width = 640;
    int height = 480;


    public AnimalPage(TuioClient tclient)
    {
        client = tclient;

        this.ClientSize = new Size(width, height);
        this.Text = "Page 1";

        objectList = new Dictionary<long, TuioObject>();

        // bear = Image.FromFile("bear.png");
        // Deer = Image.FromFile("Deer.png");
        // elephant = Image.FromFile("elephant.png");
        // quala = Image.FromFile("quala.png");
        // pinguin = Image.FromFile("pinguin.png");
        // Panda = Image.FromFile("Panda.png");
        // rabbite = Image.FromFile("rabbite.png");
        // Monkey = Image.FromFile("Monkey.png");
        // lion = Image.FromFile("lion.png");
        // Goat = Image.FromFile("Goat.png");
        // Garden = Image.FromFile("Garden.jpeg");




        bear = SafeLoad("bear.png", 120, 120);
        Deer = SafeLoad("Deer.png", 120, 120);
        elephant = SafeLoad("elephant.png", 120, 120);
        quala = SafeLoad("quala.png", 120, 120);
        pinguin = SafeLoad("pinguin.png", 120, 120);
        Panda = SafeLoad("Panda.png", 120, 120);
        rabbite = SafeLoad("rabbite.png", 120, 120);
        Monkey = SafeLoad("Monkey.png", 120, 120);
        lion = SafeLoad("lion.png", 120, 120);
        Goat = SafeLoad("Goat.png", 120, 120);
        Garden = SafeLoad("Garden.jpeg", 120, 120);
        cancel = SafeLoad("cancel.png", 120, 120);

        client.addTuioListener(this);

        this.SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.DoubleBuffer, true
        );
    }

    public void addTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList[o.SessionID] = o;

            if (o.SymbolID == 12)
            {
                showbear = true;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = false;
                showquala = false;
                showpinguin = false;
                showPanda = false;
                showMonkey = false;
                showlion = false;
                showGoat = false;



            }


            else if (o.SymbolID == 13)
            {
                showbear = false;
                showdog1 = false;
                showDeer = true;
                showelephant = false;
                showrabbite = false;
                showquala = false;
                showpinguin = false;
                showPanda = false;
                showMonkey = false;
                showlion = false;
                showGoat = false;

            }
            else if (o.SymbolID == 14)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = true;
                showrabbite = false;
                showquala = false;
                showpinguin = false;
                showPanda = false;
                showMonkey = false;
                showlion = false;
                showGoat = false;

            }
            else if (o.SymbolID == 15)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = true;
                showquala = false;
                showpinguin = false;
                showPanda = false;
                showMonkey = false;
                showlion = false;
                showGoat = false;

            }
            else if (o.SymbolID == 16)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = false;
                showquala = true;
                showpinguin = false;
                showPanda = false;
                showMonkey = false;
                showlion = false;
                showGoat = false;

            }
            else if (o.SymbolID == 17)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = false;
                showquala = false;
                showpinguin = true;
                showPanda = false;
                showMonkey = false;
                showlion = false;
                showGoat = false;

            }
            else if (o.SymbolID == 18)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = false;
                showquala = false;
                showpinguin = false;
                showPanda = true;
                showMonkey = false;
                showlion = false;
                showGoat = false;

            }
            else if (o.SymbolID == 19)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = false;
                showquala = false;
                showpinguin = false;
                showPanda = false;
                showMonkey = true;
                showlion = false;
                showGoat = false;

            }
            else if (o.SymbolID == 20)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = false;
                showquala = false;
                showpinguin = false;
                showPanda = false;
                showMonkey = false;
                showlion = true;
                showGoat = false;

            }
            else if (o.SymbolID == 21)
            {
                showbear = false;
                showdog1 = false;
                showDeer = false;
                showelephant = false;
                showrabbite = false;
                showquala = false;
                showpinguin = false;
                showPanda = false;
                showMonkey = false;
                showlion = false;
                showGoat = true;

            }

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


    public void removeTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList.Remove(o.SessionID);
            showbear = false;

            showDeer = false;
            showelephant = false;
            showrabbite = false;
            showquala = false;
            showpinguin = false;
            showPanda = false;
            showMonkey = false;
            showlion = false;
            showGoat = false;

        }
    }

    public void refresh(TuioTime frameTime)
    {
        Invalidate();
    }



    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;


        g.Clear(Color.Beige);
        g.DrawImage(Garden, new Rectangle(0, 0, width, height));
        g.DrawImage(cancel, 20, height - 480, 50, 50);

        foreach (TuioObject tobj in objectList.Values)

        {

            int ox = tobj.getScreenX(width);
            int oy = tobj.getScreenY(height);
            int size = height / 10;

            if (showbear)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);
                g.DrawImage(bear, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();
                g.DrawString(tobj.Angle < Math.PI ? "bear" : "bear is big", font, Brushes.Red, width / 2 - 100, 320);
                // g.DrawImage(Garden, new Rectangle(ox - size / 2, oy - size / 2, 150, 150));
            }




            if (showDeer)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(Deer, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Deer" : "Deer is cute",
                             font, Brushes.Red, width / 2 - 100, 320);
            }

            if (showelephant)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(elephant, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "elephant" : "Elephant is big",
                             font, Brushes.Red, width / 2 - 100, 320);
            }


            if (showrabbite)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(rabbite, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Rabbite" : "Rabbite eats carrot",
                             font, Brushes.Red, width / 2 - 100, 320);
            }




            if (showquala)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(quala, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Quala" : "Quala is lazy",
                             font, Brushes.Red, width / 2 - 100, 320);
            }


            if (showpinguin)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(pinguin, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Pinguin" : "Pinguin lives in the snow",
                             font, Brushes.Red, width / 2 - 200, 320);
            }
            if (showPanda)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(Panda, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Panda" : "Panda is wild animal",
                             font, Brushes.Red, width / 2 - 100, 320);
            }

            if (showMonkey)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(Monkey, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Moneky" : "Monkey eats banana",
                             font, Brushes.Red, width / 2 - 100, 320);
            }

            if (showlion)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(lion, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Lion" : "Lion eats meat",
                             font, Brushes.Red, width / 2 - 100, 320);
            }
            if (showGoat)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(Goat, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Goat" : "Goat drink milk",
                             font, Brushes.Red, width / 2 - 100, 320);
            }
            if (tobj.SymbolID == 95)
            {
                Openpage1();
                break; // exit loop to prevent opening multiple pages
            }
        }
    }
    void Openpage1()
    {

        page1 page = new page1(client);
        page.Show();
        this.Hide();



    }
    public void updateTuioObject(TuioObject o) { }

    public void addTuioCursor(TuioCursor c) { }

    public void updateTuioCursor(TuioCursor c) { }

    public void removeTuioCursor(TuioCursor c) { }

    public void addTuioBlob(TuioBlob b) { }

    public void updateTuioBlob(TuioBlob b) { }

    public void removeTuioBlob(TuioBlob b) { }
}

