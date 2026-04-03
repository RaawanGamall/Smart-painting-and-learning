using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using TUIO;



public class VegetablesPage : Form, TuioListener
{


    private TuioClient client;
    private Dictionary<long, TuioObject> objectList;

    Image carrot;
    Image broccoli;
    Image tomato;
    Image tree;
    Image cancel;


    bool showcarrot;
    bool showbroccoli;
    bool showtomato;

    Font font = new Font("Arial", 30, FontStyle.Bold);

    int width = 640;
    int height = 480;


    public VegetablesPage(TuioClient tclient)
    {
        client = tclient;

        this.ClientSize = new Size(width, height);
        this.Text = "Page 1";

        objectList = new Dictionary<long, TuioObject>();

        carrot = Image.FromFile("carrot.png");
        broccoli = Image.FromFile("broccoli.png");
        tomato = Image.FromFile("tomato.png");
        tree = Image.FromFile("tree.png");

        carrot = SafeLoad("carrot.png", 120, 120);
        broccoli = SafeLoad("broccoli.png", 120, 120);
        tomato = SafeLoad("tomato.png", 120, 120);
        tree = SafeLoad("tree.png", 120, 120);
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

            if (o.SymbolID == 35)
            {
                showcarrot = true;
                showbroccoli = false;
                showtomato = false;


            }
            else if (o.SymbolID == 36)
            {
                showcarrot = false;
                showbroccoli = true;
                showtomato = false;
            }
            else if (o.SymbolID == 37)
            {
                showcarrot = false;
                showbroccoli = false;
                showtomato = true;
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
            showcarrot = false;
            showbroccoli = false;
            showtomato = false;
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
        g.DrawImage(tree, new Rectangle(0, 0, width, height));
        g.DrawImage(cancel, 20, height - 480, 50, 50);

        foreach (TuioObject tobj in objectList.Values)

        {

            int ox = tobj.getScreenX(width);
            int oy = tobj.getScreenY(height);
            int size = height / 10;

            if (showcarrot)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);
                g.DrawImage(carrot, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();
                g.DrawString(tobj.Angle < Math.PI ? "Carrot" : "Donkey eats carrot", font, Brushes.Red, width / 2 - 100, 320);
            }


            if (showtomato)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(tomato, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt reset ll position
                g.DrawString(tobj.Angle < Math.PI ? "Tomato" : "Tomato in salad",
                             font, Brushes.Red, width / 2 - 100, 320);
            }


            if (showbroccoli)
            {
                g.TranslateTransform(ox, oy);
                g.RotateTransform((float)(tobj.Angle / Math.PI * 180.0f));
                g.TranslateTransform(-ox, -oy);

                g.DrawImage(broccoli, width / 2 - 100, 100, 200, 200);
                g.ResetTransform();//by5aly elly ba3daha sabet la2eny 3amalt rest ll position
                g.DrawString(tobj.Angle < Math.PI ? "Broccoli" : "Broccoli is healthy",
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

