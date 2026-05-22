using System;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;
using System.Collections.Generic;
using TUIO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

// ══════════════════════════════════════════════════════════════
//  GLOBAL YOLO DISPATCHER — ONE port 5555 listener for the whole app
//  Place this in the same file as TuioDemo (or any .cs file in project)
// ══════════════════════════════════════════════════════════════
public static class YoloDispatcher
{
    public static event Action<string> OnMessage;

    private static bool _started = false;

    public static void Start()
    {
        if (_started) return;
        _started = true;

        var t = new Thread(() =>
        {
            var server = new TcpListener(IPAddress.Loopback, 5555);
            server.Start();
            Console.WriteLine("[YoloDispatcher] Listening on port 5555...");
            while (true)
            {
                try
                {
                    var conn = server.AcceptTcpClient();
                    byte[] buf = new byte[256];
                    int n = conn.GetStream().Read(buf, 0, buf.Length);
                    string msg = Encoding.ASCII.GetString(buf, 0, n).Trim();
                    conn.Close();
                    Console.WriteLine("[YoloDispatcher] Received: " + msg);
                    OnMessage?.Invoke(msg);
                }
                catch { }
            }
        });
        t.IsBackground = true;
        t.Start();
    }
}

public static class PaintDispatcher
{
    public static event Action<string> OnMessage;
    private static bool _started = false;
    public static void Start()
    {
        if (_started) return;
        _started = true;
        var t = new Thread(() => {
            var server = new TcpListener(IPAddress.Any, 4444);
            server.Start();
            while (true)
            {
                try
                {
                    var conn = server.AcceptTcpClient();
                    byte[] buf = new byte[1024];
                    int n = conn.GetStream().Read(buf, 0, buf.Length);
                    string msg = Encoding.ASCII.GetString(buf, 0, n).Trim();
                    conn.Close();
                    OnMessage?.Invoke(msg);
                }
                catch { }
            }
        });
        t.IsBackground = true;
        t.Start();
    }
}
// ══════════════════════════════════════════════════════════════
//  TUIODEMO — Main entry form
// ══════════════════════════════════════════════════════════════
public class TuioDemo : Form, TuioListener
{
    private TuioClient client;

    private Dictionary<long, TuioObject> objectList;
    private Dictionary<long, TuioCursor> cursorList;
    private Dictionary<long, TuioBlob> blobList;

    public static int width, height;

    private int window_width = 640;
    private int window_height = 480;

    bool pageOpened = false;

    Image apple;
    Image banana;
    Image background;
    Image back2;

    Rectangle loginButton;
    Rectangle signupButton;

    Font titleFont = new Font("Comic Sans MS", 36, FontStyle.Bold);
    Font buttonFont = new Font("Arial", 14, FontStyle.Bold);

    TcpListener server;
    Thread socketThread;

    public TuioDemo(int port)
    {
        width = window_width;
        height = window_height;

        this.ClientSize = new Size(width, height);
        this.Text = "Learning Kids";

        this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                      ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer, true);

        objectList = new Dictionary<long, TuioObject>();
        cursorList = new Dictionary<long, TuioCursor>();
        blobList = new Dictionary<long, TuioBlob>();

        client = new TuioClient(port);
        client.addTuioListener(this);
        client.connect();

        loginButton = new Rectangle(width / 2 - 150, height / 2, 120, 50);
        signupButton = new Rectangle(width / 2 + 30, height / 2, 120, 50);

        apple = SafeLoad("apple.png");
        banana = SafeLoad("banana.png");
        background = SafeLoad("Learning.png");
        back2 = SafeLoad("page1.png");

        this.KeyDown += new KeyEventHandler(Form_KeyDown);
        this.Closing += new CancelEventHandler(Form_Closing);

        // Port 3333 — for face/gesture Python messages
        server = new TcpListener(IPAddress.Any, 3333);
        server.Start();
        socketThread = new Thread(ListenForClient);
        socketThread.IsBackground = true;
        socketThread.Start();

        // Port 5555 — ONE global listener for YOLO tracking (shared across all pages)
        YoloDispatcher.Start();
        PaintDispatcher.Start();
    }

    private Image SafeLoad(string path)
    {
        try { if (System.IO.File.Exists(path)) return Image.FromFile(path); } catch { }
        var bmp = new Bitmap(1, 1);
        return bmp;
    }

    void ListenForClient()
    {
        while (true)
        {
            try
            {
                TcpClient clientSocket = server.AcceptTcpClient();
                NetworkStream stream = clientSocket.GetStream();

                byte[] buffer = new byte[1024];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);

                string message = Encoding.ASCII.GetString(buffer, 0, bytesRead).Trim();
                clientSocket.Close();

                if (!pageOpened)
                {
                    if (message == "young:F")
                    {
                        pageOpened = true;
                        this.Invoke((MethodInvoker)delegate {
                            page2youngF p = new page2youngF(client); p.Show(); this.Hide();
                        });
                    }
                    else if (message == "young:M")
                    {
                        pageOpened = true;
                        this.Invoke((MethodInvoker)delegate {
                            page2youngM p = new page2youngM(client); p.Show(); this.Hide();
                        });
                    }
                    else if (message == "old:F")
                    {
                        pageOpened = true;
                        this.Invoke((MethodInvoker)delegate {
                            page2OldF p = new page2OldF(client); p.Show(); this.Hide();
                        });
                    }
                    else if (message == "old:M")
                    {
                        pageOpened = true;
                        this.Invoke((MethodInvoker)delegate {
                            page2OldM p = new page2OldM(client); p.Show(); this.Hide();
                        });
                    }
                    else if (message.StartsWith("student:"))
                    {
                        pageOpened = true;
                        this.Invoke((MethodInvoker)delegate { Openpage1(); });
                    }
                    else if (message.Contains("OPEN_PAGE1"))
                    {
                        pageOpened = true;
                        this.Invoke((MethodInvoker)delegate { Openpage1(); });
                    }
                }
            }
            catch { }
        }
    }

    private void Form_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyData == Keys.Escape) this.Close();
    }

    private void Form_Closing(object sender, CancelEventArgs e)
    {
        client.removeTuioListener(this);
        client.disconnect();
        if (server != null) server.Stop();
        Environment.Exit(0);
    }

    public void addTuioObject(TuioObject o) { lock (objectList) objectList[o.SessionID] = o; }
    public void updateTuioObject(TuioObject o) { }
    public void removeTuioObject(TuioObject o) { lock (objectList) objectList.Remove(o.SessionID); }

    public void addTuioCursor(TuioCursor c) { lock (cursorList) cursorList[c.SessionID] = c; }
    public void updateTuioCursor(TuioCursor c) { }
    public void removeTuioCursor(TuioCursor c) { lock (cursorList) cursorList.Remove(c.SessionID); }

    public void addTuioBlob(TuioBlob b) { lock (blobList) blobList[b.SessionID] = b; }
    public void updateTuioBlob(TuioBlob b) { }
    public void removeTuioBlob(TuioBlob b) { lock (blobList) blobList.Remove(b.SessionID); }

    public void refresh(TuioTime frameTime)
    {
        if (pageOpened) return;

        lock (objectList)
        {
            foreach (TuioObject obj in objectList.Values)
            {
                if (obj.SymbolID == 3)
                {
                    pageOpened = true;
                    this.Invoke((MethodInvoker)delegate { Openpage1(); });
                    break;
                }
                if (obj.SymbolID == 2)
                {
                    pageOpened = true;
                    this.Invoke((MethodInvoker)delegate { OpenTeacherSelection(); });
                    break;
                }
            }
        }
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        Graphics g = pevent.Graphics;
        g.Clear(Color.FromArgb(230, 195, 156));
        g.DrawImage(background, 0, 0, this.ClientSize.Width, this.ClientSize.Height);
        DrawButtons(g);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        int w = this.ClientSize.Width;
        int h = this.ClientSize.Height;
        loginButton = new Rectangle(w / 2 - 150, h / 2, 120, 50);
        signupButton = new Rectangle(w / 2 + 30, h / 2, 120, 50);
        Invalidate();
    }

    void DrawButtons(Graphics g)
    {
        g.FillRectangle(new SolidBrush(Color.FromArgb(80, 170, 120)), loginButton);
        g.FillRectangle(new SolidBrush(Color.FromArgb(245, 190, 60)), signupButton);
        g.DrawString("Student", buttonFont, Brushes.White, loginButton.X + 20, loginButton.Y + 12);
        g.DrawString("Teacher", buttonFont, Brushes.White, signupButton.X + 20, signupButton.Y + 12);
    }

    void Openpage1() { page1 p = new page1(client); p.Show(); this.Hide(); }
    void OpenTeacherSelection() { client.removeTuioListener(this); TeacherChoice c = new TeacherChoice(client); c.Show(); this.Hide(); }

    private void InitializeComponent()
    {
        this.SuspendLayout();
        this.ClientSize = new System.Drawing.Size(282, 253);
        this.Name = "TuioDemo";
        this.Load += new System.EventHandler(this.TuioDemo_Load);
        this.ResumeLayout(false);
    }

    private void TuioDemo_Load(object sender, EventArgs e) { }

    public static void Main(string[] argv)
    {
        int port = 3333;
        if (argv.Length == 1) port = int.Parse(argv[0]);
        TuioDemo app = new TuioDemo(port);
        Application.Run(app);
    }
}