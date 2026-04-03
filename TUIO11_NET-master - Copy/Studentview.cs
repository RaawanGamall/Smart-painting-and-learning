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

    public Studentview(TuioClient tclient)
    {
        client = tclient;
        this.ClientSize = new Size(640, 480);
        this.Text = "Students Progress";
        client.addTuioListener(this);
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);

        this.FormClosing += (s, e) => client.removeTuioListener(this);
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
                int ty = o.getScreenY(this.Height);
                for (int i = 0; i < names.Length; i++)
                {
                    int yPos = 100 + (i * 45);
                    if (ty > yPos && ty < yPos + 45)
                    {
                        currentHoveredIndex = i;
                        break;
                    }
                }
            }
        }

        if (currentHoveredIndex != -1)
        {
            if (currentHoveredIndex != lastHoveredIndex)
            {
                hoverStart = DateTime.Now;
                lastHoveredIndex = currentHoveredIndex;
            }
            else if ((DateTime.Now - hoverStart).TotalSeconds > 2.0)
            {
                isChecked[currentHoveredIndex] = true;
            }
        }
        else
        {
            lastHoveredIndex = -1;
        }

        for (int i = 0; i < names.Length; i++)
        {
            int yPos = 100 + (i * 45);

            if (i == currentHoveredIndex)
            {
                g.FillRectangle(Brushes.LightSkyBlue, 50, yPos, 540, 40);
            }
            g.DrawString(names[i], new Font("Arial", 16), Brushes.Black, 100, yPos);

            if (isChecked[i])
            {
                g.DrawString("✔", new Font("Arial", 16, FontStyle.Bold), Brushes.Green, 300, yPos);
            }
        }
    }

    public void addTuioObject(TuioObject o)
    {
        lock (objectList) { objectList[o.SessionID] = o; }
        if (o.SymbolID == 95)
        {
            this.Invoke((MethodInvoker)delegate
            {
                client.removeTuioListener(this);
                this.Hide();

                page2 menu = new page2(client);
                menu.Show();

                this.Close();
            });
        }
    }

    public void removeTuioObject(TuioObject o) { lock (objectList) { objectList.Remove(o.SessionID); } }
    public void updateTuioObject(TuioObject o) { }
    public void refresh(TuioTime frameTime) { Invalidate(); }
    public void addTuioCursor(TuioCursor c) { }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { }
    public void addTuioBlob(TuioBlob b) { }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { }
}