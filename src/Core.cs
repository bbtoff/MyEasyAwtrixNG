// MonHorloge - acces a l'horloge, recherche reseau et GIF. Compatible C# 5 (.NET Framework 4.x fourni avec Windows)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using D = System.Drawing;

namespace MonHorloge
{
    public class ClockException : Exception
    {
        public int Status;
        public ClockException(string m, int s) : base(m) { Status = s; }
    }

    public static class J
    {
        public static object Parse(string s) { return new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(s); }
        public static string Str(object o) { return new JavaScriptSerializer { MaxJsonLength = 8000000 }.Serialize(o); }
        public static object Get(object o, string k)
        {
            var d = o as Dictionary<string, object>; object v;
            return d != null && d.TryGetValue(k, out v) ? v : null;
        }
        public static string S(object o, string k) { var v = Get(o, k); return v == null ? "" : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture); }
        public static bool B(object o, string k) { var v = Get(o, k); return v is bool && (bool)v; }
        public static double N(object o, string k, double def)
        {
            var v = Get(o, k);
            if (v == null || v is string || v is bool) return def;
            try { return Convert.ToDouble(v); } catch { return def; }
        }
        public static object[] A(object o) { return o as object[] ?? new object[0]; }
    }

    public class Clock
    {
        public string Host, Name, Version = "", Uid = "";
        // Sauvegarde automatique : appelee avant la premiere modification de chaque geste (voir Sauvegarde.cs)
        public Func<string, Task> Before; public static readonly AsyncLocal<Geste> Action = new AsyncLocal<Geste>(); DateTime lastSetting; string lastKey; public void EndGroup() { lastKey = null; }
        public readonly Dictionary<string, byte[]> Known = new Dictionary<string, byte[]>(); public readonly SemaphoreSlim Reading = new SemaphoreSlim(1);
        public int W = 32, H = 8;
        public bool Locked;
        string auth;
        static readonly HttpClient http = MakeClient();
        readonly SemaphoreSlim gate = new SemaphoreSlim(1);   // l'horloge ne traite qu'une demande a la fois

        static HttpClient MakeClient()
        {
            var c = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false });
            c.Timeout = Timeout.InfiniteTimeSpan; c.DefaultRequestHeaders.ExpectContinue = false;
            return c;
        }
        public Clock(string host) { Host = host; Name = host; }
        public void Login(string u, string p) { auth = Convert.ToBase64String(Encoding.UTF8.GetBytes(u + ":" + p)); }

        // Garde-fou : seules ces demandes peuvent partir. Wi-Fi, systeme, mise a jour, remise a zero et
        // redemarrage n'y figurent pas, donc l'appli ne peut pas y toucher.
        static readonly string[] Allowed = {
            "GET /api/v1/device$", "GET /api/v1/settings$", "GET /api/v1/display/screen$", "GET /api/v1/display$", "GET /api/v1/apps$",
            "GET /api/v1/files\\?dir=/ICONS$", "GET /ICONS/[^/?]+$", "GET /api/v1/apps/script/(MesAnimations|MaProgrammation|MesResultats|MaPendule[1-3]|MonEcran[1-6])$", "GET /api/v1/apps/[\\w-]+/config$", "GET /api/v1/apps/MaProgrammation/data$",
            "PATCH /api/v1/settings$", "PATCH /api/v1/display$", "PUT /api/v1/apps/(active|order)$", "PUT /api/v1/apps/[\\w-]+/enabled$",
            "POST /api/v1/apps/(next|previous)$", "PATCH /api/v1/apps/[\\w-]+/config$", "PUT /api/v1/apps/script/(MesAnimations|MaProgrammation|MesResultats|MaPendule[1-3]|MonEcran[1-6])$",
            "DELETE /api/v1/apps/(MesAnimations|MaProgrammation|MesResultats|MaPendule[1-3]|MonEcran[1-6])$", "POST /api/v1/notifications$", "DELETE /api/v1/notifications/active$",
            "POST /api/v1/files\\?dir=/ICONS$", "DELETE /api/v1/files\\?path=/ICONS/[^/&]+$" };
        public static readonly HashSet<string> SettingKeys = new HashSet<string> {
            "brightness", "autoBrightness", "appDurationMs", "autoTransition", "transitionEffect", "textColor", "timeColor", "dateColor",
            "temperatureColor", "humidityColor", "batteryColor", "timeMode", "timeShowSeconds", "time24h", "dateShowWeekday" };
        public static bool IsAllowed(string method, string path) { return Allowed.Any(a => Regex.IsMatch(method + " " + path, "^" + a)); }

        // Installer un programme demande de la memoire vive, prise par une grosse animation : passer a l'ecran suivant et reessayer
        public async Task<byte[]> Send(string method, string path, byte[] body, string type, int timeoutMs)
        {
            bool script = method == "PUT" && path.StartsWith("/api/v1/apps/script/");
            for (int k = 0; ; k++)
            {
                try { return await Send1(method, path, body, type, timeoutMs); }
                catch (ClockException e) { if (!script || e.Status != 507) throw; if (k == 5) throw new ClockException("L'horloge manque de mémoire en ce moment. Réessaie, ou désactive une animation.", 507); }
                await Send1("POST", "/api/v1/apps/next", null, "application/json", 8000); await Task.Delay(1500);
            }
        }
        async Task<byte[]> Send1(string method, string path, byte[] body, string type, int timeoutMs)
        {
            if (!IsAllowed(method, path)) throw new ClockException("Action non autorisée dans cette appli.", 0);
            var what = Before == null ? null : Copie.Describe(method, path, body);
            if (what != null && (Action.Value == null || !Action.Value.Fait))
            {
                // un curseur qu'on fait glisser compte pour un seul changement
                var key = method == "PATCH" && path == "/api/v1/settings" ? Regex.Match(Encoding.UTF8.GetString(body), "\"(\\w+)\"").Groups[1].Value : ""; bool again = key != "" && key == lastKey && DateTime.Now - lastSetting < TimeSpan.FromSeconds(8);
                if (!again) await Before(what); lastKey = key; lastSetting = DateTime.Now; if (Action.Value != null) Action.Value.Fait = true;
            }
            await gate.WaitAsync();
            try
            {
                using (var rq = new HttpRequestMessage(new HttpMethod(method), "http://" + Host + path))
                using (var cts = new CancellationTokenSource(timeoutMs))
                {
                    if (auth != null) rq.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
                    if (body != null)
                    {
                        rq.Content = new ByteArrayContent(body);
                        rq.Content.Headers.TryAddWithoutValidation("Content-Type", type);
                    }
                    try
                    {
                        using (var r = await http.SendAsync(rq, cts.Token))
                        {
                            var b = await r.Content.ReadAsByteArrayAsync();
                            if (r.IsSuccessStatusCode) return b;
                            throw new ClockException(Explain((int)r.StatusCode, b), (int)r.StatusCode);
                        }
                    }
                    catch (OperationCanceledException) { throw new ClockException("L'horloge ne répond pas. Vérifie qu'elle est allumée.", -1); }
                    catch (HttpRequestException) { throw new ClockException("L'horloge ne répond pas. Vérifie qu'elle est allumée.", -1); }
                }
            }
            finally { gate.Release(); }
        }
        static string Explain(int s, byte[] b)
        {
            if (s == 401) return "Cette horloge est protégée par un mot de passe.";
            if (s == 507) return "Plus assez de place dans l'horloge. Supprime une animation puis réessaie.";
            string m = "";
            try { m = J.S(J.Get(J.Parse(Encoding.UTF8.GetString(b)), "error"), "message"); } catch { }
            return "L'horloge a refusé (" + s + (m == "" ? "" : " : " + m) + ").";
        }
        public async Task<object> Get(string path) { return J.Parse(Encoding.UTF8.GetString(await Send("GET", path, null, null, 8000))); }
        public async Task<object> Json(string method, string path, object body)
        {
            var b = await Send(method, path, body == null ? null : Encoding.UTF8.GetBytes(J.Str(body)), "application/json", 10000);
            try { return J.Parse(Encoding.UTF8.GetString(b)); } catch { return null; }
        }
        public Task<object> Setting(string key, object value)
        {
            if (!SettingKeys.Contains(key)) throw new ClockException("Réglage non autorisé.", 0);
            return Json("PATCH", "/api/v1/settings", new Dictionary<string, object> { { key, value } });
        }
        public async Task<bool> Identify(int timeoutMs)
        {
            try
            {
                var o = J.Parse(Encoding.UTF8.GetString(await Send("GET", "/api/v1/device", null, null, timeoutMs)));
                if (J.S(o, "uid") == "" || J.S(o, "boardType") == "") return false;
                if (J.S(o, "hostname") != "") Name = J.S(o, "hostname");
                Version = J.S(o, "version"); Uid = J.S(o, "uid"); Locked = false; return true;
            }
            catch (ClockException e) { if (e.Status == 401) { Locked = true; return true; } return false; }
            catch { return false; }
        }
        public async Task<int[]> Screen()
        {
            var o = await Get("/api/v1/display/screen");
            W = (int)J.N(o, "width", 32); H = (int)J.N(o, "height", 8);
            return J.A(J.Get(o, "pixels")).Select(p => Convert.ToInt32(p)).ToArray();
        }

        // ----- applis -----
        public async Task Move(string name, int delta)
        {
            // on repart de la liste fraiche pour ne rien perdre de ce qu'on n'affiche pas
            var all = J.A(await Get("/api/v1/apps")).Where(a => J.S(a, "origin") != "module").ToList();
            var order = all.Where(a => J.B(a, "enabled")).Select(a => J.S(a, "name")).ToList();
            var shown = all.Where(a => J.B(a, "enabled") && IsVisible(a) && !J.B(a, "ondemand")).Select(a => J.S(a, "name")).ToList();
            int i = shown.IndexOf(name), k = i + delta;
            if (i < 0 || k < 0 || k >= shown.Count) return;
            int x = order.IndexOf(name), y = order.IndexOf(shown[k]);
            order[x] = shown[k]; order[y] = name;
            await Json("PUT", "/api/v1/apps/order", new Dictionary<string, object> {
                { "order", order }, { "disabled", all.Where(a => !J.B(a, "enabled")).Select(a => J.S(a, "name")).Distinct().ToList() } });
        }
        public static bool IsVisible(object a) { return J.S(a, "origin") != "module" && J.B(a, "present") && !J.B(a, "headless"); }

        // ----- animations -----
        public async Task<byte[]> Icon(string file) { return await Send("GET", "/ICONS/" + Uri.EscapeDataString(file), null, null, 15000); }
        public async Task Upload(string file, byte[] data)
        {
            Known.Remove(file); const string bd = "----MonHorloge7d93b1";
            var head = Encoding.ASCII.GetBytes("--" + bd + "\r\nContent-Disposition: form-data; name=\"file\"; filename=\"" + file + "\"\r\nContent-Type: image/" + (file.ToLower().EndsWith(".gif") ? "gif" : "jpeg") + "\r\n\r\n");
            var tail = Encoding.ASCII.GetBytes("\r\n--" + bd + "--\r\n");
            await Send("POST", "/api/v1/files?dir=/ICONS", head.Concat(data).Concat(tail).ToArray(), "multipart/form-data; boundary=" + bd, 60000);
        }
        public async Task DeleteIcon(string file) { Known.Remove(file); await Send("DELETE", "/api/v1/files?path=/ICONS/" + Uri.EscapeDataString(file), null, null, 10000); }
        public async Task<List<string>> Selected()
        {
            try
            {
                var t = Encoding.UTF8.GetString(await Send("GET", "/api/v1/apps/script/MesAnimations", null, null, 8000));
                var m = Regex.Match(t, @"# anims:([^\r\n]*)");
                return m.Success ? m.Groups[1].Value.Split(',').Select(s => s.Trim()).Where(s => s != "").ToList() : new List<string>();
            }
            catch (ClockException e) { if (e.Status == 404) return new List<string>(); throw; }
        }
        public static string Script(IList<string> names, IList<int> ms, IList<int[]> xy)
        {
            Func<string, string> q = s => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            return ("# @name     Mes animations\n# @desc     Cree par MonHorloge\n# anims: " + string.Join(",", names) + @"
class MesAnimations
  var names, times, xs, ys, n
  def init()
    self.names = [" + string.Join(", ", names.Select(q)) + @"]
    self.times = [" + string.Join(", ", ms) + @"]
    self.xs = [" + string.Join(", ", xy.Select(p => p[0])) + @"]
    self.ys = [" + string.Join(", ", xy.Select(p => p[1])) + @"]
    self.n = -1
  end
  def next()
    self.n = (self.n + 1) % size(self.names)
  end
  def on_show()
    self.next()
  end
  def duration()
    if self.n < 0
      return self.times[0]
    end
    return self.times[self.n]
  end
  def on_button(btn)
    if btn == ""select""
      self.next()
      return true
    end
    return false
  end
  def draw()
    clear()
    if self.n < 0
      self.n = 0
    end
    icon(self.names[self.n], self.xs[self.n], self.ys[self.n])
  end
end
return MesAnimations()
").Replace("\r\n", "\n");
        }
        public async Task SetSelected(IList<string> names, IList<int> ms, IList<int[]> xy)
        {
            if (names.Count == 0) { await Send("DELETE", "/api/v1/apps/MesAnimations", null, null, 10000); return; }
            var r = J.Parse(Encoding.UTF8.GetString(await Send("PUT", "/api/v1/apps/script/MesAnimations", Encoding.UTF8.GetBytes(Script(names, ms, xy)), "text/plain", 20000)));
            var err = J.Get(r, "error");
            if (err != null) throw new ClockException("Le diaporama a une erreur : " + J.Str(err), 0);
        }
    }

    public static class Finder
    {
        static List<IPAddress> Locals()
        {
            var all = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToList();
            Func<NetworkInterface, IEnumerable<IPAddress>> v4 = n => n.GetIPProperties().UnicastAddresses.Select(a => a.Address)
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !a.ToString().StartsWith("169.254"));
            var gw = all.Where(n => n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any))).SelectMany(v4).ToList();
            return gw.Count > 0 ? gw : all.SelectMany(v4).ToList();
        }
        static async Task<bool> Open(string ip, int port, int ms)
        {
            using (var c = new TcpClient())
            {
                var t = c.ConnectAsync(ip, port);
                var ignore = t.ContinueWith(x => x.Exception, TaskContinuationOptions.OnlyOnFaulted);
                return await Task.WhenAny(t, Task.Delay(ms)) == t && t.Status == TaskStatus.RanToCompletion;
            }
        }
        // Demande a chaque adresse du reseau local si c'est une horloge : aucun reglage de pare-feu necessaire.
        public static async Task Scan(Action<double> progress, Action<Clock> found, CancellationToken ct)
        {
            var hosts = new List<string>();
            foreach (var a in Locals()) { var b = a.GetAddressBytes(); for (int i = 1; i < 255; i++) hosts.Add(b[0] + "." + b[1] + "." + b[2] + "." + i); }
            hosts = hosts.Distinct().ToList();
            int done = 0, hits = 0; var sem = new SemaphoreSlim(48);
            var tasks = hosts.Select(async ip =>
            {
                await sem.WaitAsync();
                try
                {
                    if (ct.IsCancellationRequested || !(await Open(ip, 80, 900))) return;
                    var c = new Clock(ip);
                    if (await c.Identify(5000) && !(c.Locked && !await IsAwtrix(ip)) && !ct.IsCancellationRequested) { hits++; found(c); }
                }
                finally { sem.Release(); done++; progress((double)done / hosts.Count); }
            }).ToList();
            await Task.WhenAll(tasks);
            if (hits == 0 && !ct.IsCancellationRequested) await Broadcast(found);   // port web modifie ou autre plage
        }
        static async Task<bool> IsAwtrix(string ip)   // une autre machine peut aussi repondre 401
        {
            try
            {
                using (var h = new HttpClient(new HttpClientHandler { UseProxy = false })) using (var cts = new CancellationTokenSource(4000))
                using (var r = await h.GetAsync("http://" + ip + "/api/v1/device", cts.Token))
                    return r.Headers.WwwAuthenticate.ToString().Contains("AWTRIX");
            }
            catch { return false; }
        }
        static async Task Broadcast(Action<Clock> found)
        {
            try
            {
                using (var u = new UdpClient(new IPEndPoint(IPAddress.Any, 4211)))
                {
                    u.EnableBroadcast = true; var m = Encoding.ASCII.GetBytes("FIND_AWTRIXNG");
                    await u.SendAsync(m, m.Length, new IPEndPoint(IPAddress.Broadcast, 4210));
                    var end = Task.Delay(2500); var seen = new HashSet<string>();
                    while (true)
                    {
                        var r = u.ReceiveAsync(); var ig = r.ContinueWith(x => x.Exception, TaskContinuationOptions.OnlyOnFaulted);
                        if (await Task.WhenAny(r, end) == end) return;
                        var p = Encoding.UTF8.GetString(r.Result.Buffer).Split(':');
                        var host = r.Result.RemoteEndPoint.Address + (p.Length > 1 ? ":" + p[1].Trim() : "");
                        if (!seen.Add(host)) continue;
                        var c = new Clock(host); if (await c.Identify(5000)) found(c);
                    }
                }
            }
            catch (SocketException) { }
        }
    }

    // Une animation decodee : images completes en 0xRRGGBB
    public class Anim
    {
        public int W, H, OffX, OffY; public List<int[]> Frames = new List<int[]>(); public List<int> Delays = new List<int>();
        public int TotalMs { get { return Delays.Sum(); } }

        // w,h = taille de l'ecran. Image plus grande : reduite et centree.
        public static Anim Load(byte[] data, int w, int h)
        {
            using (var ms = new MemoryStream(data)) using (var img = D.Image.FromStream(ms))
            {
                var dim = new D.Imaging.FrameDimension(img.FrameDimensionsList[0]);
                int n = 1; try { n = img.GetFrameCount(dim); } catch { }
                byte[] del = null; try { if (n > 1) del = img.GetPropertyItem(0x5100).Value; } catch { }
                bool fits = img.Width <= w && img.Height <= h;
                var a = new Anim { W = fits ? img.Width : w, H = fits ? img.Height : h };
                for (int i = 0; i < Math.Min(n, 1500); i++)
                {
                    if (n > 1) img.SelectActiveFrame(dim, i);
                    using (var b = new D.Bitmap(a.W, a.H, D.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (var g = D.Graphics.FromImage(b))
                        {
                            g.Clear(D.Color.Black); g.PixelOffsetMode = D.Drawing2D.PixelOffsetMode.Half;
                            g.InterpolationMode = fits ? D.Drawing2D.InterpolationMode.NearestNeighbor : D.Drawing2D.InterpolationMode.HighQualityBicubic;
                            double k = fits ? 1 : Math.Min((double)w / img.Width, (double)h / img.Height);
                            float dw = (float)(img.Width * k), dh = (float)(img.Height * k);
                            g.DrawImage(img, new D.RectangleF((a.W - dw) / 2, (a.H - dh) / 2, dw, dh));
                        }
                        var px = new int[a.W * a.H];
                        for (int y = 0; y < a.H; y++) for (int x = 0; x < a.W; x++) px[y * a.W + x] = b.GetPixel(x, y).ToArgb() & 0xFFFFFF;
                        a.Frames.Add(px);
                    }
                    int d = del != null && del.Length >= i * 4 + 4 ? BitConverter.ToInt32(del, i * 4) * 10 : 100;
                    a.Delays.Add(d <= 0 ? 100 : d);
                }
                return a;
            }
        }
        // Pose une petite image au milieu d'un ecran noir
        public Anim Pad(int w, int h)
        {
            if (W >= w && H >= h) return this; var a = new Anim { W = w, H = h, OffX = (w - W) / 2, OffY = (h - H) / 2, Delays = Delays };
            foreach (var f in Frames) { var o = new int[w * h]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) o[(y + a.OffY) * w + x + a.OffX] = f[y * W + x]; a.Frames.Add(o); } return a;
        }
        // Encodeur GIF : une palette commune, seulement la zone qui change
        public byte[] Encode()
        {
            var count = new Dictionary<int, int>();
            foreach (var f in Frames) foreach (var p in f) { int c; count.TryGetValue(p, out c); count[p] = c + 1; }
            var pal = (count.Count <= 256 ? count.Keys : count.GroupBy(k => k.Key & 0xF0F0F0).OrderByDescending(g => g.Sum(k => k.Value)).Take(256).Select(g => g.OrderByDescending(k => k.Value).First().Key)).ToList();
            var map = new Dictionary<int, byte>();
            foreach (var c in count.Keys) { int best = 0, bd = int.MaxValue; for (int i = 0; i < pal.Count; i++) { int d = Dist(c, pal[i]); if (d < bd) { bd = d; best = i; } } map[c] = (byte)best; }
            int bits = 2; while ((1 << bits) < pal.Count) bits++;
            var o = new List<byte>(Encoding.ASCII.GetBytes("GIF89a"));
            Action<int> u16 = v => { o.Add((byte)v); o.Add((byte)(v >> 8)); };
            u16(W); u16(H); o.Add((byte)(0xF0 | (bits - 1))); o.Add(0); o.Add(0);
            for (int i = 0; i < 1 << bits; i++) { int c = i < pal.Count ? pal[i] : 0; o.Add((byte)(c >> 16)); o.Add((byte)(c >> 8)); o.Add((byte)c); }
            o.AddRange(new byte[] { 0x21, 0xFF, 11 }); o.AddRange(Encoding.ASCII.GetBytes("NETSCAPE2.0")); o.AddRange(new byte[] { 3, 1, 0, 0, 0 });
            byte[] prev = null;
            for (int n = 0; n < Frames.Count; n++)
            {
                var ix = Frames[n].Select(p => map[p]).ToArray(); int d = Delays[n];
                while (n + 1 < Frames.Count && Frames[n + 1].Select(p => map[p]).SequenceEqual(ix)) { n++; d += Delays[n]; }
                int x0 = 0, y0 = 0, x1 = W - 1, y1 = H - 1;
                if (prev != null)
                {
                    var ch = Enumerable.Range(0, ix.Length).Where(i => ix[i] != prev[i]).ToList();
                    x0 = ch.Min(i => i % W); x1 = ch.Max(i => i % W); y0 = ch.Min(i => i / W); y1 = ch.Max(i => i / W);
                }
                o.AddRange(new byte[] { 0x21, 0xF9, 4, 4 }); u16(Math.Min(65535, d / 10)); o.Add(0); o.Add(0);
                o.Add(0x2C); u16(x0); u16(y0); u16(x1 - x0 + 1); u16(y1 - y0 + 1); o.Add(0); o.Add((byte)bits);
                var part = new List<byte>(); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) part.Add(ix[y * W + x]);
                var z = Lzw(part, bits);
                for (int i = 0; i < z.Count; i += 255) { int l = Math.Min(255, z.Count - i); o.Add((byte)l); o.AddRange(z.GetRange(i, l)); }
                o.Add(0); prev = ix;
            }
            o.Add(0x3B); return o.ToArray();
        }
        static int Dist(int a, int b) { int r = (a >> 16 & 255) - (b >> 16 & 255), g = (a >> 8 & 255) - (b >> 8 & 255), l = (a & 255) - (b & 255); return r * r + g * g + l * l; }
        static List<byte> Lzw(List<byte> data, int m)
        {
            int clr = 1 << m, end = clr + 1, nx = end + 1, s = m + 1, acc = 0, nb = 0; var o = new List<byte>(); var t = new Dictionary<int, int>();
            Action<int> put = c => { acc |= c << nb; nb += s; while (nb >= 8) { o.Add((byte)acc); acc >>= 8; nb -= 8; } };
            put(clr); int cur = data[0];
            for (int i = 1; i < data.Count; i++)
            {
                int k = cur << 8 | data[i], v;
                if (t.TryGetValue(k, out v)) { cur = v; continue; }
                put(cur); t[k] = nx; if (nx == 1 << s) s++; nx++; cur = data[i];
            }
            put(cur); if (nx == 1 << s) s++;
            put(end); if (nb > 0) o.Add((byte)acc);
            return o;
        }
    }
}
