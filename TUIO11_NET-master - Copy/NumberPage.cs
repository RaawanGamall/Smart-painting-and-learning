
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TUIO;




public class NumberPage : Form, TuioListener
{


    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;

    Image one;
    Image two;

    Image three;

    Image four;
    Image five;

    Image six;

    Image seven;
    Image eight;

    Image nine;

    Image ten;
    Image cat;
    Image board;
    Image cancel;















    bool showone = false;
    bool showtwo = false;
    bool showthree = false;

    bool showfour = false;
    bool showfive = false;


    bool showsix = false;
    bool showseven = false;
    bool showeight = false;

    bool shownine = false;
    bool showten = false;



    Font font = new Font("Arial", 30, FontStyle.Bold);

    int width = 640;
    int height = 480;


    public NumberPage(TuioClient tclient)
    {
        client = tclient;

        this.ClientSize = new Size(width, height);
        this.Text = "Page 1";

        objectList = new Dictionary<long, TuioObject>();

        //one = Image.FromFile("1.png");
        //two = Image.FromFile("2.png");
        //three = Image.FromFile("3.png");
        //four = Image.FromFile("4.png");
        //five = Image.FromFile("5.png");
        //six = Image.FromFile("6.png");
        //seven = Image.FromFile("7.png");
        //eight = Image.FromFile("8.png");
        //nine = Image.FromFile("9.png");
        //ten = Image.FromFile("10.png");
        //board = Image.FromFile("board.jpeg");
        //cat = Image.FromFile("cat.png");

        one = SafeLoad("1.png", 120, 120);
        two = SafeLoad("2.png", 120, 120);
        three = SafeLoad("3.png", 120, 120);
        four = SafeLoad("4.png", 120, 120);
        five = SafeLoad("5.png", 120, 120);
        six = SafeLoad("6.png", 120, 120);
        seven = SafeLoad("7.png", 120, 120);
        eight = SafeLoad("8.png", 120, 120);
        nine = SafeLoad("9.png", 120, 120);
        ten = SafeLoad("10.png", 120, 120);
        board = SafeLoad("board.jpeg", 120, 120);
        cat = SafeLoad("cat.png", 75, 75);
        cancel = SafeLoad("cancel.png", 120, 120);


        client.addTuioListener(this);

        this.SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.DoubleBuffer, true
        );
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

    public void addTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList[o.SessionID] = o;

            if (o.SymbolID == 25)
            {
                showone = true;
                showtwo = false;
                showthree = false;
                showfour = false;
                showfive = false;
                showsix = false;
                showseven = false;
                showeight = false;
                shownine = false;
                showten = false;




            }


            else if (o.SymbolID == 26)
            {
                showone = false;
                showtwo = true;
                showthree = false;
                showfour = false;
                showfive = false;
                showsix = false;
                showseven = false;
                showeight = false;
                shownine = false;
                showten = false;

            }
            else if (o.SymbolID == 27)
            {
                showone = false;
                showtwo = false;
                showthree = true;
                showfour = false;
                showfive = false;
                showsix = false;
                showseven = false;
                showeight = false;
                shownine = false;
                showten = false;
            }
            else if (o.SymbolID == 28)
            {

                showone = false;
                showtwo = false;
                showthree = false;
                showfour = true;
                showfive = false;
                showsix = false;
                showseven = false;
                showeight = false;
                shownine = false;
                showten = false;
            }
            else if (o.SymbolID == 29)
            {
                showone = false;
                showtwo = false;
                showthree = false;
                showfour = false;
                showfive = true;
                showsix = false;
                showseven = false;
                showeight = false;
                shownine = false;
                showten = false;
            }
            else if (o.SymbolID == 30)
            {
                showone = false;
                showtwo = false;
                showthree = false;
                showfour = false;
                showfive = false;
                showsix = true;
                showseven = false;
                showeight = false;
                shownine = false;
                showten = false;

            }
            else if (o.SymbolID == 31)
            {
                showone = false;
                showtwo = false;
                showthree = false;
                showfour = false;
                showfive = false;
                showsix = false;
                showseven = true;
                showeight = false;
                shownine = false;
                showten = false;
            }
            else if (o.SymbolID == 32)
            {
                showone = false;
                showtwo = false;
                showthree = false;
                showfour = false;
                showfive = false;
                showsix = false;
                showseven = false;
                showeight = true;
                shownine = false;
                showten = false;

            }
            else if (o.SymbolID == 33)
            {

                showone = false;
                showtwo = false;
                showthree = false;
                showfour = false;
                showfive = false;
                showsix = false;
                showseven = false;
                showeight = false;
                shownine = true;
                showten = false;
            }
            else if (o.SymbolID == 34)
            {
                showone = false;
                showtwo = false;
                showthree = false;
                showfour = false;
                showfive = false;
                showsix = false;
                showseven = false;
                showeight = false;
                shownine = false;
                showten = true;

            }

        }
    }
    /// tio used feom 25->34 in this page//////////////////
    /// 





    public void removeTuioObject(TuioObject o)
    {
        lock (objectList)
        {
            objectList.Remove(o.SessionID);
            showone = false;
            showtwo = false;
            showthree = false;
            showfour = false;
            showfive = false;
            showsix = false;
            showseven = false;
            showeight = false;
            shownine = false;
            showten = false;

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
        g.DrawImage(board, new Rectangle(0, 0, width, height));
        g.DrawImage(cancel, 20, height - 480, 50, 50);

        foreach (TuioObject tobj in objectList.Values)

        {

            int ox = tobj.getScreenX(width);
            int oy = tobj.getScreenY(height);
            int size = height / 10;

            if (showone)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);
                g.DrawImage(one, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();
                g.DrawString(tobj.Angle < Math.PI ? "one" : "one cat", font, Brushes.Red, width / 2 - 100, 320);
                //g.ResetTransform();
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 75, 75));
            }




            if (showtwo)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(two, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Two" : "Two cats",
                             font, Brushes.Red, width / 2 - 100, 320);
                g.ResetTransform();
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 75, 75));

            }

            if (showthree)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(three, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "three" : "Three cats",
                             font, Brushes.Red, width / 2 - 100, 320);
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 75, 75));
            }


            if (showfour)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(four, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Four" : "Four cats",
                             font, Brushes.Red, width / 2 - 100, 320);
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 200, height / 2 + 120, 75, 75));
                // g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 75, 75));
                // g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 75, 75));
            }




            if (showfive)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(five, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Five" : "Five cats",
                             font, Brushes.Red, width / 2 - 100, 320);
                g.DrawImage(cat, new Rectangle(width / 2 - 80, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 80, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 160, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 240, height / 2 + 120, 75, 75));
                //g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 75, 75));
            }


            if (showsix)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(six, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "six" : "six cats",
                             font, Brushes.Red, width / 2 - 200, 320);

                g.DrawImage(cat, new Rectangle(width / 2 - 200, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 - 125, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 - 50, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 25, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 75, 75));
                g.DrawImage(cat, new Rectangle(width / 2 + 175, height / 2 + 120, 75, 75));


            }
            if (showseven)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(seven, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "seven" : "seven cats",
                             font, Brushes.Red, width / 2 - 100, 320);

                g.DrawImage(cat, new Rectangle(width / 2 - 200, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 150, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 50, 50));

            }

            if (showeight)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(eight, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Eight" : " Eight cats",
                             font, Brushes.Red, width / 2 - 100, 320);

                g.DrawImage(cat, new Rectangle(width / 2 - 200, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 150, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 150, height / 2 + 120, 50, 50));
            }

            if (shownine)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(nine, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Nine" : "Nine cats",
                             font, Brushes.Red, width / 2 - 100, 320);
                g.DrawImage(cat, new Rectangle(width / 2 - 300, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 250, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 200, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 150, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 50, 50));

            }
            if (showten)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(ten, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Ten" : "Ten cats",
                             font, Brushes.Red, width / 2 - 100, 320);

                g.DrawImage(cat, new Rectangle(width / 2 - 300, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 250, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 200, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 150, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 100, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 - 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 50, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 100, height / 2 + 120, 50, 50));
                g.DrawImage(cat, new Rectangle(width / 2 + 150, height / 2 + 120, 50, 50));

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



