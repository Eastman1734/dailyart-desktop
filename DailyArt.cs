using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

class Art {
    public string key, source, query, title, artist, date, url, alt;
    public string Caption() { return title + (string.IsNullOrEmpty(artist) ? "" : " — " + artist) + (string.IsNullOrEmpty(date) ? "" : ", " + date); }
}
class State { public int cursor, pos; public List<Art> items = new List<Art>(); }
class Tile { public Geometry g; public double cx, cy, delay; public bool flipX; }

// картинка со сменой «переворотом плиток»
class Gallery : FrameworkElement
{
    public bool Cover; public double Radius;
    ImageSource cur, next; List<Tile> tiles; DateTime start; double ms; Action half;
    static readonly Random R = new Random();
    static readonly Brush Shade = new SolidColorBrush(Color.FromArgb(165, 8, 8, 10));
    public bool Busy { get { return next != null; } }
    public void Show(ImageSource s) { Stop(); cur = s; InvalidateVisual(); }
    public void Go(ImageSource to, double duration, Action atHalf)
    {
        if (Busy) return;
        if (cur == null || ActualWidth < 2) { Show(to); atHalf(); return; }
        tiles = Plan(ActualWidth, ActualHeight); next = to; ms = duration; half = atHalf; start = DateTime.Now;
        CompositionTarget.Rendering += Tick;
    }
    double T() { return Math.Min(1, (DateTime.Now - start).TotalMilliseconds / ms); }
    void Tick(object o, EventArgs e)
    {
        if (half != null && T() >= 0.5) { half(); half = null; }
        if (T() >= 1) { cur = next; Stop(); }
        InvalidateVisual();
    }
    void Stop() { CompositionTarget.Rendering -= Tick; next = null; tiles = null; }

    void Page(DrawingContext dc, ImageSource s)
    {
        double w = ActualWidth, h = ActualHeight;
        dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, w, h));
        if (s == null) return;
        double a = w / s.Width, b = h / s.Height, k = Cover ? Math.Max(a, b) : Math.Min(a, b);
        dc.DrawImage(s, new Rect((w - s.Width * k) / 2, (h - s.Height * k) / 2, s.Width * k, s.Height * k));
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight), Radius, Radius));
        Page(dc, cur);
        if (next != null) {
            double t = T(), span = 0.45;
            foreach (var x in tiles) {
                double p = Math.Max(0, Math.Min(1, (t - x.delay * (1 - span)) / span));
                if (p <= 0) continue;
                if (p >= 1) { dc.PushClip(x.g); Page(dc, next); dc.Pop(); continue; }
                dc.PushClip(x.g); dc.DrawRectangle(Shade, null, new Rect(0, 0, ActualWidth, ActualHeight)); dc.Pop();
                double s = Math.Abs(Math.Cos(Math.PI * p));
                if (s < 0.03) continue;
                dc.PushTransform(new ScaleTransform(x.flipX ? s : 1, x.flipX ? 1 : s, x.cx, x.cy));
                dc.PushClip(x.g); Page(dc, p < 0.5 ? cur : next); dc.Pop(); dc.Pop();
            }
        }
        dc.Pop();
    }

    static List<Tile> Plan(double w, double h)
    {
        var polys = new List<double[]>();
        int kind = R.Next(6); double m = Math.Min(w, h);
        if (kind < 2) {             // квадраты и треугольники
            double s = m / (kind == 0 ? 5 : 4);
            int cols = (int)Math.Ceiling(w / s), rows = (int)Math.Ceiling(h / s);
            double cw = w / cols, ch = h / rows;
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) {
                double x = c * cw, y = r * ch, X = x + cw, Y = y + ch;
                if (kind == 0) polys.Add(new[] { x, y, X, y, X, Y, x, Y });
                else if (R.Next(2) == 0) { polys.Add(new[] { x, y, X, y, X, Y }); polys.Add(new[] { x, y, X, Y, x, Y }); }
                else { polys.Add(new[] { x, y, X, y, x, Y }); polys.Add(new[] { X, y, X, Y, x, Y }); }
            }
        } else if (kind == 2) {     // ромбы
            double d = m / 4, rad = Math.Sqrt(w * w + h * h) / 2, k = 0.70710678;
            for (double u = -rad; u < rad + d; u += d) for (double v = -rad; v < rad + d; v += d) {
                var us = new[] { u, u + d, u + d, u }; var vs = new[] { v, v, v + d, v + d };
                var q = new double[8];
                for (int i = 0; i < 4; i++) { q[2 * i] = w / 2 + (us[i] - vs[i]) * k; q[2 * i + 1] = h / 2 + (us[i] + vs[i]) * k; }
                polys.Add(q);
            }
        } else if (kind < 5) {      // шестиугольники и кубики
            double s = m / 6, dx = Math.Sqrt(3) * s, dy = 1.5 * s;
            for (int r = -1; r < h / dy + 2; r++) for (int c = -1; c < w / dx + 2; c++) {
                double cx = c * dx + ((r & 1) != 0 ? dx / 2 : 0), cy = r * dy;
                var v = new double[12];
                for (int i = 0; i < 6; i++) { double a = (60 * i - 90) * Math.PI / 180; v[2 * i] = cx + s * Math.Cos(a); v[2 * i + 1] = cy + s * Math.Sin(a); }
                if (kind == 3) polys.Add(v);
                else for (int i = 0; i < 6; i += 2) { int b = (i + 1) % 6, e = (i + 2) % 6; polys.Add(new[] { cx, cy, v[2 * i], v[2 * i + 1], v[2 * b], v[2 * b + 1], v[2 * e], v[2 * e + 1] }); }
            }
        } else Penrose(polys, w, h);

        var list = new List<Tile>();
        bool mixed = R.Next(2) == 0, flip = R.Next(2) == 0;
        int mode = kind == 5 ? 3 : R.Next(5);
        double fx = kind == 5 ? w / 2 : R.NextDouble() * w, fy = kind == 5 ? h / 2 : R.NextDouble() * h;
        foreach (var q in polys) {
            var xs = q.Where((v, i) => i % 2 == 0).ToArray(); var ys = q.Where((v, i) => i % 2 == 1).ToArray();
            if (xs.Max() < 0 || xs.Min() > w || ys.Max() < 0 || ys.Min() > h) continue;
            var g = new StreamGeometry();
            using (var c = g.Open()) {
                c.BeginFigure(new Point(q[0], q[1]), true, true);
                for (int i = 2; i < q.Length; i += 2) c.LineTo(new Point(q[i], q[i + 1]), false, false);
            }
            g.Freeze();
            var t = new Tile { g = g, cx = xs.Average(), cy = ys.Average(), flipX = mixed ? R.Next(2) == 0 : flip };
            t.delay = mode == 0 ? R.NextDouble() : mode == 1 ? t.cx / w : mode == 2 ? t.cy / h
                : mode == 3 ? Math.Sqrt((t.cx - fx) * (t.cx - fx) + (t.cy - fy) * (t.cy - fy)) : t.cx / w + t.cy / h;
            list.Add(t);
        }
        double lo = list.Min(x => x.delay), range = Math.Max(1e-6, list.Max(x => x.delay) - lo);
        foreach (var x in list) x.delay = (x.delay - lo) / range;
        return list;
    }

    // мозаика Пенроуза делением треугольников Робинсона
    static void Penrose(List<double[]> polys, double w, double h)
    {
        double phi = (1 + Math.Sqrt(5)) / 2, rad = Math.Sqrt(w * w + h * h) / 2 / Math.Cos(Math.PI / 10) * 1.02;
        var tris = new List<double[]>();
        for (int i = 0; i < 10; i++) {
            double bx = Math.Cos((2 * i - 1) * Math.PI / 10), by = Math.Sin((2 * i - 1) * Math.PI / 10);
            double cx = Math.Cos((2 * i + 1) * Math.PI / 10), cy = Math.Sin((2 * i + 1) * Math.PI / 10);
            tris.Add(i % 2 == 0 ? new[] { 0, 0, 0, cx, cy, bx, by } : new[] { 0, 0, 0, bx, by, cx, cy });
        }
        int n = Math.Max(3, Math.Min(6, (int)Math.Round(Math.Log(rad / (Math.Min(w, h) / 6)) / Math.Log(phi))));
        while (n-- > 0) {
            var res = new List<double[]>();
            foreach (var t in tris) {
                double ax = t[1], ay = t[2], bx = t[3], by = t[4], cx = t[5], cy = t[6];
                if (t[0] == 0) {
                    double px = ax + (bx - ax) / phi, py = ay + (by - ay) / phi;
                    res.Add(new[] { 0, cx, cy, px, py, bx, by }); res.Add(new[] { 1, px, py, cx, cy, ax, ay });
                } else {
                    double qx = bx + (ax - bx) / phi, qy = by + (ay - by) / phi, rx = bx + (cx - bx) / phi, ry = by + (cy - by) / phi;
                    res.Add(new[] { 1, rx, ry, cx, cy, ax, ay }); res.Add(new[] { 1, qx, qy, rx, ry, bx, by }); res.Add(new[] { 0, rx, ry, qx, qy, ax, ay });
                }
            }
            tris = res;
        }
        double rot = R.NextDouble() * 2 * Math.PI, cr = Math.Cos(rot), sr = Math.Sin(rot);
        foreach (var t in tris) {
            var q = new double[6];
            for (int i = 0; i < 3; i++) {
                double x = t[1 + 2 * i] * rad, y = t[2 + 2 * i] * rad;
                q[2 * i] = w / 2 + x * cr - y * sr; q[2 * i + 1] = h / 2 + x * sr + y * cr;
            }
            polys.Add(q);
        }
    }
}

class DailyArt : Window
{
    const long Limit = 2048L * 1024 * 1024;   // весь кеш
    const long MaxFile = 150L * 1024 * 1024;  // больше этого берём уменьшенную копию
    const int WidgetPx = 1280, ScreenPx = 3840; // до какого размера уменьшать при показе
    readonly DispatcherTimer slide = new DispatcherTimer { Interval = TimeSpan.FromMinutes(15) };
    readonly HashSet<string> rejected = new HashSet<string>();
    long size;
    const string Met = "https://collectionapi.metmuseum.org/public/collection/";
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DailyArtDesk");
    static readonly string[] Artists = { "Wassily Kandinsky", "Paul Klee", "Piet Mondrian", "Robert Delaunay", "Sonia Delaunay",
        "František Kupka", "Kazimir Malevich", "Lyonel Feininger", "Franz Marc", "August Macke", "Alexej von Jawlensky",
        "Juan Gris", "Fernand Léger", "Arthur Dove", "Marsden Hartley", "Stuart Davis", "Joseph Mallord William Turner",
        "Claude Monet", "Vincent van Gogh", "Georges Seurat", "Paul Cézanne", "Paul Gauguin", "Henri Matisse",
        "Pablo Picasso", "Georges Braque", "Joan Miró", "Salvador Dalí", "Marc Chagall",
        "Amedeo Modigliani", "Egon Schiele", "Gustav Klimt", "Edvard Munch", "Ernst Ludwig Kirchner",
        "Emil Nolde", "Max Beckmann", "Oskar Kokoschka", "Otto Dix", "George Grosz",
        "El Lissitzky", "Lyubov Popova", "Natalia Goncharova", "Mikhail Larionov", "Theo van Doesburg",
        "Giorgio de Chirico", "Umberto Boccioni", "Giacomo Balla", "Raoul Dufy", "André Derain",
        "Maurice de Vlaminck", "Pierre Bonnard", "Édouard Vuillard", "Henri Rousseau", "Maurice Utrillo",
        "Chaïm Soutine", "Diego Rivera", "Frida Kahlo", "Georgia O'Keeffe", "Edward Hopper",
        "George Bellows", "Charles Demuth", "René Magritte", "Max Ernst", "Yves Tanguy",
        "Mark Rothko", "Jackson Pollock", "Willem de Kooning", "Francis Bacon", "Andy Warhol",
        "Roy Lichtenstein", "Gerhard Richter", "David Hockney", "Jasper Johns", "Yayoi Kusama",
        "Jean-Michel Basquiat" };

    readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    readonly Gallery view = new Gallery { Cover = true, Radius = 18, Cursor = Cursors.Hand };
    readonly TextBlock caption = new TextBlock { Foreground = Brushes.White, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Text = "Загружаю картины…" };
    State st = new State(); bool loading;

    [STAThread]
    static void Main() { new Application().Run(new DailyArt()); }

    DailyArt()
    {
        Directory.CreateDirectory(Dir);
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        Title = "DailyArt"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ResizeMode = ResizeMode.CanResizeWithGrip;
        Width = 480; Height = 300; MinWidth = 220; MinHeight = 160;
        try {
            var s = File.ReadAllText(Path.Combine(Dir, "pos.txt")).Split(';');
            Left = double.Parse(s[0]); Top = double.Parse(s[1]); Width = double.Parse(s[2]); Height = double.Parse(s[3]);
        } catch { WindowStartupLocation = WindowStartupLocation.CenterScreen; }
        File.Delete(Path.Combine(Dir, "gallery.json")); // старые уменьшенные копии скачаются заново
        File.Delete(Path.Combine(Dir, "pool5.json"));
        try { st = js.Deserialize<State>(File.ReadAllText(Path.Combine(Dir, "gallery2.json"))); } catch { }

        var bar = new Border { VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Color.FromArgb(153, 0, 0, 0)),
            CornerRadius = new CornerRadius(0, 0, 18, 18), Padding = new Thickness(12, 4, 20, 5), Cursor = Cursors.SizeAll, Child = caption };
        bar.MouseLeftButtonDown += (o, e) => { e.Handled = true; DragMove(); };
        var root = new Grid(); root.Children.Add(view); root.Children.Add(bar); Content = root;

        view.MouseLeftButtonUp += (o, e) => {
            double x = e.GetPosition(view).X / view.ActualWidth;
            if (x < 0.25) Step(-1); else if (x > 0.75) Step(1); else Open();
        };
        MouseWheel += (o, e) => Step(e.Delta < 0 ? 1 : -1);

        var menu = new ContextMenu();
        Item(menu, "Следующая картина", () => Step(1));
        Item(menu, "Сохранить в «Изображения»", () => Save(st.pos));
        Item(menu, "Автозапуск: вкл/выкл", Autostart);
        Item(menu, "Закрыть", Close);
        ContextMenu = menu;
        Closing += (o, e) => File.WriteAllText(Path.Combine(Dir, "pos.txt"), string.Join(";", new object[] { Left, Top, Width, Height }));

        slide.Tick += (o, e) => Step(1);
        slide.Start();
        var refill = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) };
        refill.Tick += async (o, e) => await Ensure();
        refill.Start();
        Loaded += async (o, e) => { Refresh(); await Ensure(); };
    }

    static void Item(ContextMenu m, string text, Action a) { var i = new MenuItem { Header = text }; i.Click += (o, e) => a(); m.Items.Add(i); }
    static string FileOf(Art a) { return Path.Combine(Dir, a.key + ".jpg"); }
    // файл хранится оригиналом, а в память декодируется не больше max по длинной стороне
    static BitmapImage Load(Art a, int max)
    {
        try {
            int w, h;
            using (var s = File.OpenRead(FileOf(a))) {
                var f = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
                w = f.PixelWidth; h = f.PixelHeight;
                s.Position = 0;
                var b = new BitmapImage();
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = s;
                if (Math.Max(w, h) > max) { if (w >= h) b.DecodePixelWidth = max; else b.DecodePixelHeight = max; }
                b.EndInit(); b.Freeze();
                return b;
            }
        } catch { return null; }
    }

    void Refresh()
    {
        if (st.items.Count == 0) return;
        st.pos = Math.Max(0, Math.Min(st.pos, st.items.Count - 1));
        view.Show(Load(st.items[st.pos], WidgetPx)); caption.Text = st.items[st.pos].Caption();
    }

    bool turning;
    async void Step(int d)
    {
        if (st.items.Count < 2 || view.Busy || turning) return;
        turning = true;
        slide.Stop(); slide.Start(); // после ручного листания отсчёт 15 минут начинается заново
        st.pos = (st.pos + d + st.items.Count) % st.items.Count;
        var a = st.items[st.pos];
        var img = await Task.Run(() => Load(a, WidgetPx));
        view.Go(img, 900, () => caption.Text = a.Caption());
        SaveState();
        turning = false;
    }

    // полный экран: слайд-шоу, смена каждые 2 минуты
    void Open()
    {
        if (st.items.Count == 0) return;
        var cur = st.items[st.pos]; double x0 = 0; bool busy = false, closed = false;
        var g = new Gallery();
        var text = new TextBlock { Foreground = Brushes.White, FontSize = 16, Margin = new Thickness(16), VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        var save = new Button { Content = "Сохранить в «Изображения»", Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(24),
            VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Focusable = false };
        var root = new Grid(); root.Children.Add(g); root.Children.Add(text); root.Children.Add(save);
        var w = new Window { WindowStyle = WindowStyle.None, WindowState = WindowState.Maximized, Background = Brushes.Black, Content = root };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(2) };
        Action<int> go = async d => {
            if (busy || g.Busy || st.items.Count < 2) return;
            busy = true;
            timer.Stop(); timer.Start(); // после ручного листания 2 минуты отсчитываются заново
            var a = st.items[(Math.Max(0, st.items.IndexOf(cur)) + d + st.items.Count) % st.items.Count];
            var img = await Task.Run(() => Load(a, ScreenPx));
            busy = false;
            if (closed) return;
            cur = a;
            if (img != null) g.Go(img, 900, () => text.Text = a.Caption());
        };
        timer.Tick += (o, e) => go(1);
        save.Click += (o, e) => Save(cur);
        g.MouseLeftButtonDown += (o, e) => x0 = e.GetPosition(w).X;
        g.MouseLeftButtonUp += (o, e) => {
            double dx = e.GetPosition(w).X - x0;
            if (Math.Abs(dx) > 50) go(dx < 0 ? 1 : -1);
            else text.Visibility = save.Visibility = text.Visibility == Visibility.Visible ? Visibility.Hidden : Visibility.Visible;
        };
        w.KeyDown += (o, e) => { if (e.Key == Key.Escape) w.Close(); else if (e.Key == Key.Right) go(1); else if (e.Key == Key.Left) go(-1); };
        w.Loaded += (o, e) => { g.Show(Load(cur, ScreenPx)); text.Text = cur.Caption(); timer.Start(); };
        w.Closed += (o, e) => { closed = true; timer.Stop(); g.Show(null); };
        w.Show();
    }

    void Save(int i) { if (st.items.Count > 0) Save(st.items[i]); }
    void Save(Art a)
    {
        try {
            var to = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "DailyArt");
            Directory.CreateDirectory(to);
            File.Copy(FileOf(a), Path.Combine(to, a.key + Ext(FileOf(a))), true);
        } catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    // оригинал может быть не только JPEG: расширение берём по первым байтам
    static string Ext(string file)
    {
        var h = new byte[2];
        using (var s = File.OpenRead(file)) s.Read(h, 0, 2);
        if (h[0] == 0x89 && h[1] == 0x50) return ".png";
        if (h[0] == h[1] && (h[0] == 0x49 || h[0] == 0x4D)) return ".tif";
        return ".jpg";
    }

    void Autostart()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) {
            bool on = k.GetValue("DailyArt") == null;
            if (on) k.SetValue("DailyArt", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
            else k.DeleteValue("DailyArt");
            MessageBox.Show(on ? "Автозапуск включён" : "Автозапуск выключен");
        }
    }

    static WebClient Web()
    {
        var w = new WebClient { Encoding = Encoding.UTF8 };
        w.Headers["User-Agent"] = "DailyArtWidget/1.0 (https://github.com/Eastman1734/dailyart; personal, non-commercial)";
        return w;
    }
    static void Log(string text)
    {
        try { File.AppendAllText(Path.Combine(Dir, "log.txt"), DateTime.Now + " " + text + "\r\n"); } catch { }
    }

    // если есть proxy.txt (адрес:порт SOCKS5), качаем через curl.exe из Windows
    static string Proxy()
    {
        var file = Path.Combine(Dir, "proxy.txt");
        return File.Exists(file) ? File.ReadAllText(file).Trim() : "";
    }
    static bool IsAicImage(string url) { return url.Contains("artic.edu/iiif/"); }
    static void Curl(string proxy, string url, string to, int seconds)
    {
        // на подпись программы картинки Чикагского музея отвечают 403, представляемся его заголовком
        var who = IsAicImage(url) ? "-H \"AIC-User-Agent: DailyArt (https://github.com/Eastman1734/dailyart)\""
            : "-A \"" + Web().Headers["User-Agent"] + "\"";
        var args = "-sS -g -L --fail --max-time " + seconds + " --max-filesize " + MaxFile
            + (proxy == "" ? "" : " --socks5-hostname " + proxy) + " " + who + " -o \"" + to + "\" \"" + url + "\"";
        var info = new ProcessStartInfo("curl.exe", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        using (var p = Process.Start(info)) {
            var error = p.StandardError.ReadToEnd();
            p.WaitForExit();
            if (p.ExitCode != 0) throw new WebException(error.Trim());
        }
    }

    static async Task<byte[]> Get(string url)
    {
        var proxy = Proxy();
        if (proxy == "") return await Web().DownloadDataTaskAsync(url);
        return await Task.Run(() => {
            var tmp = Path.GetTempFileName();
            try { Curl(proxy, url, tmp, 60); return File.ReadAllBytes(tmp); }
            finally { File.Delete(tmp); }
        });
    }

    // картинки пишем сразу на диск: оригиналы бывают большими
    static Task Download(string url, string to)
    {
        var proxy = Proxy();
        return Task.Run(() => {
            var tmp = to + ".part";
            try {
                if (proxy != "" || IsAicImage(url)) Curl(proxy, url, tmp, 600);
                else {
                    var q = (HttpWebRequest)WebRequest.Create(url);
                    q.UserAgent = Web().Headers["User-Agent"]; q.Timeout = 60000; q.ReadWriteTimeout = 60000;
                    using (var r = q.GetResponse()) {
                        if (r.ContentLength > MaxFile) throw new IOException("слишком большой файл");
                        using (var from = r.GetResponseStream()) using (var f = File.Create(tmp)) from.CopyTo(f);
                    }
                }
                File.Delete(to); File.Move(tmp, to);
            } finally { File.Delete(tmp); }
        });
    }

    // сначала оригинал, затем запасные варианты поменьше
    static string[] Urls(Art a)
    {
        if (a.source == "aic") { // полный размер музей не отдаёт
            var id = a.url.Substring(0, a.url.IndexOf("/full/"));
            return new[] { id + "/full/1686,/0/default.jpg", id + "/full/843,/0/default.jpg" };
        }
        if (a.source == "wiki") return new[] { a.url, a.url + "?width=3840" };
        return string.IsNullOrEmpty(a.alt) ? new[] { a.url } : new[] { a.url, a.alt };
    }

    // false: файл скачался, но это не читаемая картинка
    static async Task<bool> Fetch(Art a)
    {
        Exception error = null;
        foreach (var url in Urls(a)) {
            try {
                await Download(url, FileOf(a));
                if (await Task.Run(() => Load(a, WidgetPx) != null)) return true;
                error = null;
            } catch (Exception ex) { error = ex; Log(a.key + ": " + url + ": " + ex.Message); }
            File.Delete(FileOf(a));
            await Task.Delay(1000);
        }
        if (error != null) throw error;
        return false;
    }

    async Task<Dictionary<string, object>> Json(string url) { return js.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(await Get(url))); }
    static string Val(Dictionary<string, object> o, string k) { return o.ContainsKey(k) ? Str((Dictionary<string, object>)o[k], "value") : ""; }
    static string Str(Dictionary<string, object> o, string k) { object v; return o.TryGetValue(k, out v) && v != null ? v.ToString() : ""; }
    static bool Has(string text, string part) { return text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0; }
    void SaveState() { File.WriteAllText(Path.Combine(Dir, "gallery2.json"), js.Serialize(st)); }

    async Task<List<Art>> Pool()
    {
        var file = Path.Combine(Dir, "pool6.json");
        try { if ((DateTime.Now - File.GetLastWriteTime(file)).TotalDays < 30) return js.Deserialize<List<Art>>(File.ReadAllText(file)); } catch { }
        var pool = new Dictionary<string, Art>();
        foreach (var artist in Artists) {
            await Task.Delay(1100); // лимит запросов музея
            var q = Uri.EscapeDataString(artist); var surname = artist.Split(' ').Last();
            try {
                var j = await Json(Met + "v1.1/search?limit=40&hasImages=true&isPublicDomain=true&artistOrCulture=true&medium=Paintings&q=" + q);
                var ids = j["objectIDs"] as IEnumerable;
                if (ids != null) foreach (var id in ids.Cast<object>().Take(40))
                    pool["met-" + id] = new Art { key = "met-" + id, source = "met", query = surname };
            } catch (Exception ex) { Log("met " + artist + ": " + ex.Message); }
            try {
                var j = await Json("https://api.artic.edu/api/v1/artworks/search?q=" + q
                    + "&query%5Bterm%5D%5Bis_public_domain%5D=true&fields=id,title,artist_title,date_display,image_id,artwork_type_title&limit=40");
                foreach (Dictionary<string, object> o in (IEnumerable)j["data"]) {
                    var id = Str(o, "image_id");
                    if (id != "" && Str(o, "artwork_type_title") == "Painting" && Has(Str(o, "artist_title"), surname))
                        pool["aic-" + id] = new Art { key = "aic-" + id, source = "aic", title = Str(o, "title"), artist = Str(o, "artist_title"),
                            date = Str(o, "date_display"), url = "https://www.artic.edu/iiif/2/" + id + "/full/full/0/default.jpg" };
                }
            } catch (Exception ex) { Log("aic " + artist + ": " + ex.Message); }
        }
        // Wikimedia Commons: только картины (Q3305213) нужных художников, сначала самые известные
        foreach (var artist in Artists) {
            await Task.Delay(1100);
            try {
                var sparql = "SELECT ?item ?itemLabel ?img ?d WHERE { ?c rdfs:label|skos:altLabel \"" + artist + "\"@en; wdt:P31 wd:Q5. "
                    + "?item wdt:P170 ?c; wdt:P31 wd:Q3305213; wdt:P18 ?img; wikibase:sitelinks ?n. OPTIONAL { ?item wdt:P571 ?d } "
                    + "SERVICE wikibase:label { bd:serviceParam wikibase:language \"ru,en,mul\". } } ORDER BY DESC(?n) LIMIT 80";
                var j = await Json("https://query.wikidata.org/sparql?format=json&query=" + Uri.EscapeDataString(sparql));
                foreach (Dictionary<string, object> o in (IEnumerable)((Dictionary<string, object>)j["results"])["bindings"]) {
                    var key = "wd-" + Val(o, "item").Split('/').Last();
                    var d = Val(o, "d");
                    pool[key] = new Art { key = key, source = "wiki", title = Val(o, "itemLabel"), artist = artist,
                        date = d.Length > 4 && char.IsDigit(d[0]) ? d.Substring(0, 4) : "",
                        url = Val(o, "img").Replace("http://", "https://") };
                }
            } catch (Exception ex) { Log("wiki " + artist + ": " + ex.Message); }
        }
        var list = pool.Values.ToList();
        if (list.Any(x => x.source == "wiki")) File.WriteAllText(file, js.Serialize(list));
        return list;
    }

    // удаляет самые старые из уже показанных, пока кеш больше лимита
    void Trim()
    {
        while (size > Limit && st.pos > 0) {
            var f = FileOf(st.items[0]);
            size -= new FileInfo(f).Length; File.Delete(f);
            st.items.RemoveAt(0); st.pos--;
        }
    }

    // фоновое пополнение кеша
    async Task Ensure()
    {
        if (loading) return;
        loading = true;
        try {
            var current = st.pos >= 0 && st.pos < st.items.Count ? st.items[st.pos] : null;
            st.items.RemoveAll(a => !File.Exists(FileOf(a)));
            st.pos = Math.Max(0, st.items.IndexOf(current));
            var keep = new HashSet<string>(st.items.Select(a => a.key + ".jpg"), StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(Dir, "*.part")) File.Delete(f);
            foreach (var f in Directory.GetFiles(Dir, "*.jpg")) if (!keep.Contains(Path.GetFileName(f))) File.Delete(f);
            size = st.items.Sum(a => new FileInfo(FileOf(a)).Length);
            Trim();
            var order = (await Pool()).OrderBy(a => unchecked((uint)a.key.GetHashCode() * 0x9E3779B9u)).ToList();
            var fails = new Dictionary<string, int> { { "met", 0 }, { "aic", 0 }, { "wiki", 0 } };
            for (int n = 0; n < order.Count && (size < Limit || st.items.Count - 1 - st.pos < 10) && fails.Values.Any(f => f < 3); n++) {
                var a = order[st.cursor % order.Count]; st.cursor = (st.cursor + 1) % order.Count;
                if (fails[a.source] >= 3 || rejected.Contains(a.key) || st.items.Any(x => x.key == a.key)) continue;
                await Task.Delay(a.source == "met" ? 100 : 1000); // Чикаго просит не чаще раза в секунду
                try {
                    if (a.source == "met") {
                        var o = await Json(Met + "v1/objects/" + a.key.Substring(4));
                        a.title = Str(o, "title"); a.artist = Str(o, "artistDisplayName"); a.date = Str(o, "objectDate");
                        a.alt = Str(o, "primaryImageSmall");
                        a.url = Str(o, "primaryImage") != "" ? Str(o, "primaryImage") : a.alt;
                        if (a.url == "" || Str(o, "isPublicDomain") != "True" || !Has(a.artist, a.query)
                            || !Has(Str(o, "classification") + " " + Str(o, "objectName"), "paint")) { rejected.Add(a.key); continue; }
                    }
                    if (!await Fetch(a)) { rejected.Add(a.key); continue; }
                    fails[a.source] = 0; size += new FileInfo(FileOf(a)).Length;
                    st.items.Add(a); Trim(); SaveState();
                    if (st.items.Count == 1) Refresh();
                } catch (Exception ex) {
                    var web = ex as WebException;
                    var r = web == null ? null : web.Response as HttpWebResponse;
                    Log(a.key + ": " + ex.Message);
                    if (r == null ? !ex.Message.Contains("404") : r.StatusCode != HttpStatusCode.NotFound) fails[a.source]++;
                }
            }
            SaveState();
            if (st.items.Count == 0) caption.Text = "Музеи недоступны, повторю через 10 минут";
        } catch (Exception ex) { caption.Text = ex.Message; }
        finally { loading = false; }
    }
}
