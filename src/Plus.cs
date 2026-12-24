// Explorateur de GIF (AWTRIX Hub) et convertisseur video
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MonHorloge
{
    public class HubIcon { public string Slug, Name; public int W, H, Frames, Bytes; public bool Free; }

    // Catalogue public de l'AWTRIX Hub. Le telechargement demande la cle personnelle de l'utilisateur (regle du Hub).
    public static class Hub
    {
        const string Base = "https://awtrix.de/icons/";
        public static string DownloadBase = Base;
        internal static readonly HttpClient http = Make(); static readonly SemaphoreSlim gate = new SemaphoreSlim(4); static List<HubIcon> all;
        static readonly Dictionary<string, BitmapSource> previews = new Dictionary<string, BitmapSource>();
        static HttpClient Make()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var c = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) }; c.DefaultRequestHeaders.UserAgent.ParseAdd("MonHorloge/1.6"); return c;
        }
        public static async Task<List<HubIcon>> Load()
        {
            if (all != null) return all; string t;
            try { t = await http.GetStringAsync(Base + "index.json"); } catch (Exception) { throw new ClockException("La bibliothèque de GIF ne répond pas. Vérifie la connexion internet.", 0); }
            all = J.A(J.Get(J.Parse(t), "icons")).Select(J.A).Where(r => r.Length >= 6).Select(r => new HubIcon { Slug = Convert.ToString(r[0]), Name = Convert.ToString(r[1]), W = Convert.ToInt32(r[2]), H = Convert.ToInt32(r[3]), Frames = Convert.ToInt32(r[4]), Bytes = Convert.ToInt32(r[5]) }).ToList();
            foreach (var i in all) if (i.Name == "") i.Name = i.Slug; return all;
        }
        public static async Task<BitmapSource> Preview(string slug)
        {
            BitmapSource b; if (previews.TryGetValue(slug, out b)) return b; await gate.WaitAsync();
            try
            {
                var d = await http.GetByteArrayAsync(Base + Uri.EscapeDataString(slug) + "/preview.webp");
                b = await Task.Run(() => { var dec = BitmapDecoder.Create(new MemoryStream(d), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); var f = (BitmapSource)dec.Frames[dec.Frames.Count / 2]; f = new CachedBitmap(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); f.Freeze(); return f; });
            }
            catch { b = null; }
            finally { gate.Release(); }
            previews[slug] = b; return b;
        }
        // Galerie publique de LaMetric (icones 8 x 8), sans compte
        public static readonly string[][] Categories = { new[] { "popular", "Populaires" }, new[] { "sport", "Sport" }, new[] { "games", "Jeux vidéo" }, new[] { "animals", "Animaux" }, new[] { "cartoons_movies", "Dessins animés et films" }, new[] { "emoji", "Émojis" }, new[] { "food", "Nourriture" }, new[] { "environment", "Nature et météo" }, new[] { "holidays", "Fêtes" }, new[] { "flags", "Drapeaux" }, new[] { "logos", "Logos" } };
        const string Lm = "https://developer.lametric.com/"; static readonly Dictionary<string, List<HubIcon>> gal = new Dictionary<string, List<HubIcon>>();
        public static async Task<List<HubIcon>> Gallery(string cat)
        {
            List<HubIcon> l; if (gal.TryGetValue(cat, out l)) return l; l = new List<HubIcon>(); var seen = new HashSet<string>();
            for (int p = 1; p <= 2; p++)
            {
                string t; try { t = await Page(cat, p); } catch (Exception) { if (l.Count > 0) break; throw new ClockException("La galerie d'icônes ne répond pas. Vérifie la connexion internet.", 0); }
                var a = J.A(J.Get(J.Parse(t), "icons")); foreach (var i in a) { var id = Convert.ToString(J.Get(i, "id")); if (!Regex.IsMatch(id, @"^\d+$") || !seen.Add(id)) continue; var n = J.S(i, "name"); l.Add(new HubIcon { Slug = id, Name = n == "" ? id : n, W = 8, H = 8, Frames = Convert.ToString(J.Get(i, "type")) == "1" ? 2 : 1, Free = true }); }
                if (a.Length < 900) break;
            }
            return gal[cat] = l;
        }
        // Listes gardees une semaine sur l'ordinateur, pour ne pas les redemander a chaque recherche
        static readonly SemaphoreSlim lists = new SemaphoreSlim(3);
        static async Task<string> Page(string cat, int p)
        {
            var f = Path.Combine(Path.GetTempPath(), "MonHorloge-galerie", cat + "-" + p + ".json"); try { if (File.GetLastWriteTimeUtc(f) > DateTime.UtcNow.AddDays(-7)) return File.ReadAllText(f); } catch { }
            await lists.WaitAsync(); string t; try { t = await http.GetStringAsync(Lm + "api/v1/dev/preloadicons?page=" + p + "&category=" + cat + "&search=&count=1000&guest_icons="); } finally { lists.Release(); }
            if (t.StartsWith("{")) try { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, t); } catch { } return t;
        }
        static readonly Dictionary<string, byte[]> pics = new Dictionary<string, byte[]>();
        public static async Task<byte[]> Picture(string id)
        {
            byte[] b; if (pics.TryGetValue(id, out b)) return b; await gate.WaitAsync(); try { return pics[id] = await http.GetByteArrayAsync(Lm + "content/apps/icon_thumbs/" + id); } catch (Exception) { throw new ClockException("Cette image n'est pas disponible.", 0); } finally { gate.Release(); }
        }
        static string KeyFile { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonHorloge", "hub.key"); } }
        static string mem;
        public static string Token
        {
            get { if (mem != null) return mem; try { mem = Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(KeyFile), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); } catch { mem = ""; } return mem; }
            set { mem = value; try { if (value == "") { File.Delete(KeyFile); return; } Directory.CreateDirectory(Path.GetDirectoryName(KeyFile)); File.WriteAllBytes(KeyFile, System.Security.Cryptography.ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); } catch { } }
        }
#if TEST
        public static void TestToken(string t) { mem = t; }
#endif
        public static async Task<byte[]> Download(string slug)
        {
            foreach (var ext in new[] { ".gif", ".jpg" })
                using (var rq = new HttpRequestMessage(HttpMethod.Get, DownloadBase + Uri.EscapeDataString(slug) + ext))
                {
                    rq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token); HttpResponseMessage r;
                    try { r = await http.SendAsync(rq); } catch (Exception) { throw new ClockException("La bibliothèque de GIF ne répond pas.", 0); }
                    using (r)
                    {
                        if (r.StatusCode == HttpStatusCode.NotFound) continue;
                        if (r.StatusCode == HttpStatusCode.Unauthorized || r.StatusCode == HttpStatusCode.Forbidden) throw new ClockException("Le Hub refuse la clé. Vérifie-la ou crées-en une nouvelle.", 401);
                        if (!r.IsSuccessStatusCode) throw new ClockException("Téléchargement impossible (" + (int)r.StatusCode + ").", 0);
                        return await r.Content.ReadAsByteArrayAsync();
                    }
                }
            throw new ClockException("Cette image n'est plus disponible.", 404);
        }
    }

    public class Frames { public int W, H; public double Seconds; public List<int[]> Px = new List<int[]>(); }

    // Lit une video avec les composants de Windows (memes formats que l'application Photos), ou un GIF / une image
    public static class VideoReader
    {
        public static bool IsVideo(string p) { return Regex.IsMatch(p, @"\.(mp4|m4v|mov|avi|wmv|mkv|webm|3gp|mpg|mpeg)$", RegexOptions.IgnoreCase); }
        public static Task<double> Duration(string path) { return Task.Run(() => IsVideo(path) ? Mf.Seconds(path) : Gif(path, null, 0).Seconds); }
        public static Task<Frames> Read(string path, double start, double len, int fps, Func<bool> stop)
        {
            return Task.Run(() =>
            {
                var times = Enumerable.Range(0, Math.Max(1, (int)Math.Round(len * fps))).Select(i => start + (double)i / fps).ToList(); if (!IsVideo(path)) return Gif(path, times, len);
                var r = Mf.Read(path, times, stop); if (r.Px.Count == 0 && !stop()) throw new InvalidDataException(); r.Seconds = len; return r;
            });
        }
        static int[] Pixels(System.Drawing.Bitmap b)
        {
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb); var p = new int[b.Width * b.Height];
            for (int y = 0; y < b.Height; y++) System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), p, y * b.Width, b.Width); b.UnlockBits(d); return p;
        }
        static Frames Gif(string path, List<double> times, double len)
        {
            using (var img = System.Drawing.Image.FromFile(path))
            {
                var dim = new System.Drawing.Imaging.FrameDimension(img.FrameDimensionsList[0]); int n = 1; try { n = img.GetFrameCount(dim); } catch { } var del = new List<double>(); byte[] raw = null; try { if (n > 1) raw = img.GetPropertyItem(0x5100).Value; } catch { }
                for (int i = 0; i < n; i++) { int d = raw != null && raw.Length >= i * 4 + 4 ? BitConverter.ToInt32(raw, i * 4) : 10; del.Add(d <= 0 ? .1 : d / 100.0); }
                double k = Math.Min(1, 216.0 / img.Height); var r = new Frames { Seconds = n > 1 ? del.Sum() : 1, W = Math.Max(1, (int)(img.Width * k)), H = Math.Max(1, (int)(img.Height * k)) }; if (times == null) return r;
                int last = -1; int[] px = null;
                foreach (var t in times)
                {
                    int i = 0; double a = t; while (i < n - 1 && a >= del[i] - 1e-6) a -= del[i++];
                    if (i != last) { if (n > 1) img.SelectActiveFrame(dim, i); using (var b = new System.Drawing.Bitmap(r.W, r.H, System.Drawing.Imaging.PixelFormat.Format32bppRgb)) { using (var g = System.Drawing.Graphics.FromImage(b)) { g.Clear(System.Drawing.Color.Black); g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half; g.DrawImage(img, 0, 0, r.W, r.H); } px = Pixels(b); } last = i; }
                    r.Px.Add(px);
                }
                r.Seconds = len; return r;
            }
        }
        // Recadre (x, y, largeur en proportion de l'image), reduit a la taille de l'horloge et limite les couleurs
        public static Anim Convert_(Frames f, double cx, double cy, double cw, int w, int h, int fps, int colors, int hold)
        {
            var a = new Anim { W = w, H = h }; int[] prev = null; double sw = cw * f.W, sh = sw * h / w, ox = cx * f.W, oy = cy * f.H;
            for (int n = 0; n < f.Px.Count; n++)
            {
                var src = f.Px[n]; var o = new int[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int x0 = Clamp((int)(ox + sw * x / w), f.W - 1), x1 = Clamp((int)Math.Ceiling(ox + sw * (x + 1) / w) - 1, f.W - 1), y0 = Clamp((int)(oy + sh * y / h), f.H - 1), y1 = Clamp((int)Math.Ceiling(oy + sh * (y + 1) / h) - 1, f.H - 1);
                    long r = 0, g = 0, b = 0; int c = 0; for (int j = y0; j <= Math.Max(y0, y1); j++) for (int i = x0; i <= Math.Max(x0, x1); i++) { int p = src[j * f.W + i]; r += p >> 16 & 255; g += p >> 8 & 255; b += p & 255; c++; }
                    double R = (double)r / c, G = (double)g / c, B = (double)b / c, m = (R + G + B) / 3;   // couleurs un peu renforcees pour les LED
                    int q = Lift(m, R) << 16 | Lift(m, G) << 8 | Lift(m, B);
                    if (prev != null) { int z = prev[y * w + x]; if (Math.Abs((z >> 16 & 255) - (q >> 16 & 255)) <= hold && Math.Abs((z >> 8 & 255) - (q >> 8 & 255)) <= hold && Math.Abs((z & 255) - (q & 255)) <= hold) q = z; }
                    o[y * w + x] = q;
                }
                a.Frames.Add(o); prev = o; int t = (int)Math.Round((n + 1) * 100.0 / fps) - (int)Math.Round(n * 100.0 / fps); a.Delays.Add(t * 10);
            }
            Reduce(a, colors); return a;
        }
        static int Clamp(int v, int m) { return v < 0 ? 0 : v > m ? m : v; }
        static int Lift(double m, double v) { v = m + (v - m) * 1.3; v = (v - 10) * 1.06; return v < 0 ? 0 : v > 255 ? 255 : (int)v; }
        // Palette par coupe mediane
        static void Reduce(Anim a, int max)
        {
            var cnt = new Dictionary<int, int>(); foreach (var f in a.Frames) foreach (var p in f) { int k = p & 0xF8F8F8, c; cnt.TryGetValue(k, out c); cnt[k] = c + 1; }
            var boxes = new List<List<KeyValuePair<int, int>>> { cnt.ToList() };
            while (boxes.Count < max)
            {
                int bi = -1, ch = 0; double best = 0;
                for (int i = 0; i < boxes.Count; i++) { if (boxes[i].Count < 2) continue; long pop = boxes[i].Sum(k => (long)k.Value); for (int s = 16; s >= 0; s -= 8) { int lo = boxes[i].Min(k => k.Key >> s & 255), hi = boxes[i].Max(k => k.Key >> s & 255); double v = (hi - lo) * Math.Sqrt(pop); if (v > best) { best = v; bi = i; ch = s; } } }
                if (bi < 0) break; var l = boxes[bi].OrderBy(k => k.Key >> ch & 255).ToList(); long half = l.Sum(k => (long)k.Value) / 2, acc = 0; int cut = 0; while (cut < l.Count - 1 && (acc += l[cut].Value) < half) cut++; cut = Math.Max(1, cut); boxes[bi] = l.Take(cut).ToList(); boxes.Add(l.Skip(cut).ToList());
            }
            var map = new Dictionary<int, int>();
            foreach (var b in boxes) { long n = b.Sum(k => (long)k.Value); if (n == 0) continue; int r = (int)(b.Sum(k => (long)(k.Key >> 16 & 255) * k.Value) / n), g = (int)(b.Sum(k => (long)(k.Key >> 8 & 255) * k.Value) / n), v = (int)(b.Sum(k => (long)(k.Key & 255) * k.Value) / n); int c = Math.Max(r, Math.Max(g, v)) < 14 ? 0 : r << 16 | g << 8 | v; foreach (var k in b) map[k.Key] = c; }
            foreach (var f in a.Frames) for (int i = 0; i < f.Length; i++) f[i] = map[f[i] & 0xF8F8F8];
        }
    }

    public partial class Main
    {
        Action extraTick; string hubQuery = "", gallery = "popular"; bool hubFull = true, hubAnim = true, useHub;

        async Task<long> FreeSpace() { var o = await clock.Get("/api/v1/files?dir=/ICONS"); return (long)Math.Max(0, J.N(o, "totalBytes", 0) - J.N(o, "usedBytes", 0) - 8192); }
        Button Back() { return Btn("◀  Retour aux animations", false, LoadTab); }

        // ---------- explorateur ----------
        async Task Explore()
        {
            here = Explore; int my = ++nav; Top(); playing.Clear(); page.Content = M(T("Chargement de la bibliothèque…", 14, false, "#5A6275"), 4, 8, 0, 0); var icons = useHub ? await Hub.Load() : await Hub.Gallery(gallery); if (my != nav) return;
            var have = new HashSet<string>((await IconFiles()).Select(f => Clean(f.Item1).ToLower())); long free = await FreeSpace(); int w = clock.W, h = clock.H, shown = 0; var grid = new WrapPanel(); List<HubIcon> found = null; var count = T("", 13, false, "#5A6275"); Button more = null;
            Func<Task> next = () => { foreach (var i in found.Skip(shown).Take(24)) grid.Children.Add(HubTile(i, have, my)); shown += 24; more.Visibility = shown < found.Count ? Visibility.Visible : Visibility.Collapsed; return Task.FromResult(0); };
            more = Btn("Voir plus", false, next);
            Action filter = () =>
            {
                var words = hubQuery.ToLower().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                found = icons.Where(i => i.W <= w && i.H <= h && (!useHub || !hubFull || i.W == w && i.H == h) && (!hubAnim || i.Frames > 1) && words.All(x => (i.Name + " " + i.Slug).ToLower().Contains(x))).OrderByDescending(i => i.W * i.H).ToList();
                grid.Children.Clear(); playing.Clear(); shown = 0; next(); count.Text = found.Count == 0 ? "Rien trouvé. Essaie un mot anglais (« car », « snow »…) ou désactive un filtre." : found.Count + (found.Count > 1 ? " images compatibles" : " image compatible") + " avec ton écran de " + w + " × " + h + ". Place libre : " + Size(free) + ".";
            };
            var q = new TextBox { Text = hubQuery, Width = 260 }; var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; tm.Tick += (o, e) => { tm.Stop(); hubQuery = q.Text; filter(); }; q.TextChanged += (o, e) => { tm.Stop(); tm.Start(); };
            var full = Switch("Plein écran seulement", hubFull, v => { hubFull = v; filter(); return Task.FromResult(0); }); var anim = Switch("Animés seulement", hubAnim, v => { hubAnim = v; filter(); return Task.FromResult(0); });
            var tabs = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var x in new[] { false, true }) { var hub = x; var b = new RadioButton { Content = hub ? "Animations plein écran (clé gratuite)" : "Icônes (sans compte)", GroupName = "source", IsChecked = hub == useHub, Style = (Style)Resources["Tab"], FontSize = 14 }; b.Checked += async (o, e) => { useHub = hub; hubQuery = ""; await Try(Explore); }; tabs.Children.Add(b); }
            var cat = new ComboBox { Width = 220, Margin = new Thickness(0, 0, 14, 0) }; foreach (var x in Hub.Categories) cat.Items.Add(new ComboBoxItem { Content = x[1], Tag = x[0], IsSelected = x[0] == gallery }); cat.SelectionChanged += async (o, e) => { var it = cat.SelectedItem as ComboBoxItem; if (it == null || (string)it.Tag == gallery) return; gallery = (string)it.Tag; await Try(Explore); };
            full.Visibility = useHub ? Visibility.Visible : Visibility.Collapsed; cat.Visibility = useHub ? Visibility.Collapsed : Visibility.Visible; if (!useHub) q.Width = 180;
            var p = Col(Row(Back()), M(new Border { Background = B("#DDE2EC"), CornerRadius = new CornerRadius(10), Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Child = tabs }, 0, 12, 0, 0), M(Row(cat, M(T("Chercher", 14, true, null), 0, 0, 10, 0), q, M(full, 18, 0, 0, 0), M(anim, 18, 0, 0, 0)), 0, 14, 0, 8), M(count, 0, 0, 0, 10)); if (useHub && Hub.Token == "") p.Children.Add(KeyCard()); p.Children.Add(grid); p.Children.Add(M(Row(more), 0, 4, 0, 10)); p.Children.Add(T(useHub ? "Images partagées par la communauté sur l'AWTRIX Hub (awtrix.de)." : "Icônes de 8 × 8 pixels partagées par la communauté LaMetric (developer.lametric.com). Elles s'affichent au centre de l'écran.", 12, false, "#5A6275")); filter(); page.Content = p;
        }
        UIElement KeyCard()
        {
            var k = new PasswordBox { Width = 280, Padding = new Thickness(8, 7, 8, 7), FontSize = 15 };
            return Card(Col(T("Une clé gratuite est nécessaire pour télécharger", 16, true, null), M(T("Tu peux déjà tout regarder. Pour ajouter une image, le Hub demande une clé personnelle, à créer une seule fois : connecte-toi sur le site, crée la clé dans ton compte, puis colle-la ici. Elle reste sur cet ordinateur.", 14, false, "#5A6275"), 0, 4, 0, 10),
                Row(Btn("Ouvrir le site", false, () => { System.Diagnostics.Process.Start("https://awtrix.de/account/settings"); return Task.FromResult(0); }), k, M(Btn("Enregistrer la clé", true, async () => { if (k.Password.Trim() == "") throw new ClockException("Colle d'abord ta clé.", 0); Hub.Token = k.Password.Trim(); Say("Clé enregistrée.", false); await here(); }), 8, 0, 0, 0))));
        }
        UIElement HubTile(HubIcon i, HashSet<string> have, int my)
        {
            var im = new Image { Stretch = Stretch.Uniform, Height = 48 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.NearestNeighbor);
            var box = new Border { Background = B("#0B0C10"), CornerRadius = new CornerRadius(6), Height = 56, Padding = new Thickness(4), Child = im }; string id = i.Free ? GalName(i) : HubName(i); Button b = null; bool got = have.Contains(id.ToLower());
            b = Btn(got ? "Ajoutée ✓" : "Ajouter", false, async () =>
            {
                if (!i.Free && Hub.Token == "") throw new ClockException("Il faut d'abord enregistrer ta clé du Hub (carte « Une clé gratuite est nécessaire »).", 0); Say("Téléchargement de " + i.Name + "…", false); byte[] d;
                ClockException no = null; d = null; try { d = i.Free ? await Hub.Picture(i.Slug) : await Hub.Download(i.Slug); } catch (ClockException e) { no = e; } if (no != null) { if (no.Status == 401) { Hub.Token = ""; await here(); } throw no; }
                if (i.Free || d.Length < 4 || d[0] != 'G') { int w = clock.W, h = clock.H; d = await Task.Run(() => Anim.Load(d, w, h).Encode()); }
                if (d.Length > MaxGif) throw new ClockException("Cette animation est trop lourde pour l'horloge.", 0); if (d.Length > await FreeSpace()) throw new ClockException("Plus assez de place dans l'horloge. Supprime une animation puis réessaie.", 0);
                await Store(id, d, true); have.Add(id.ToLower()); b.Content = "Ajoutée ✓"; Say(i.Name + " est dans « Mes animations ».", false);
            }); b.Margin = new Thickness(0, 8, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Stretch;
            var name = T(i.Name, 13, true, null); name.TextWrapping = TextWrapping.NoWrap; name.TextTrimming = TextTrimming.CharacterEllipsis; name.ToolTip = i.Name; var c = Card(Col(box, M(name, 0, 8, 0, 0), T(i.W + " × " + i.H + (i.Free ? i.Frames > 1 ? ", animée" : "" : ", " + Size(i.Bytes)), 12, false, "#5A6275"), b)); c.Width = 236; c.Margin = new Thickness(0, 0, 10, 10); c.Padding = new Thickness(12);
            if (i.Free) { var v = new Leds(6) { Width = 48, Height = 48 }; box.Child = v; v.Show(new int[64], 8, 8); Func<Task> lp = async () => { try { var d = await Hub.Picture(i.Slug); if (my != nav) return; var a = await Task.Run(() => Anim.Load(d, 8, 8)); if (my == nav) playing.Add(Tuple.Create(v, a)); } catch { } }; var ip = lp(); return c; }
            Func<Task> load = async () => { var s = await Hub.Preview(i.Slug); if (my != nav) return; if (s != null) im.Source = s; else box.Child = new TextBlock { Text = "pas d'aperçu", Foreground = B("#9AA3B5"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }; var ig = load(); return c;
        }
        static string HubName(HubIcon i) { var n = Regex.Replace(i.Slug, "[^A-Za-z0-9_-]+", "-"); return n.Length > 28 ? n.Substring(0, 28) : n; }
        async Task Store(string id, byte[] data, bool activate)
        {
            await clock.Upload(id + ".gif", data); cache.Remove(CacheKey(id + ".gif")); if (!activate) return;
            var l = await clock.Selected(); var ex = (await IconFiles()).Select(f => Clean(f.Item1)).ToList(); l.RemoveAll(x => !ex.Contains(x)); if (!l.Contains(id)) l.Add(id); await SaveSelection(l);
        }

        static string GalName(HubIcon i) { var n = Safe_(i.Name); if (n.Length > 20) n = n.Substring(0, 20); return n + "-" + i.Slug; }
        // ---------- convertisseur ----------
        async Task PickVideo()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = "Choisis une vidéo ou un GIF", Filter = "Vidéos et GIF|*.mp4;*.m4v;*.mov;*.avi;*.wmv;*.mkv;*.webm;*.3gp;*.mpg;*.mpeg;*.gif;*.png;*.jpg;*.jpeg" }; if (d.ShowDialog(this) != true) return; await ConvertVideo(d.FileName);
        }
        public class Preset { public string Name, Info; public int Fps, Colors, Hold; }
        static readonly Preset[] Presets = { new Preset { Name = "Léger", Info = "le plus long possible", Fps = 8, Colors = 16, Hold = 14 }, new Preset { Name = "Équilibré", Info = "conseillé", Fps = 10, Colors = 32, Hold = 9 }, new Preset { Name = "Belle qualité", Info = "clips courts et fluides", Fps = 15, Colors = 64, Hold = 5 } };
        const int Safe = 45000;   // au-dela, l'horloge risque de manquer de memoire vive
        public async Task ConvertVideo(string path)
        {
            int my = ++nav; Top(); playing.Clear(); extraTick = null; page.Content = M(T("Ouverture de la vidéo…", 14, false, "#5A6275"), 4, 8, 0, 0); double total = 0; Frames src = null; bool readable = true;
            try { total = await VideoReader.Duration(path); src = await VideoReader.Read(path, 0, .1, 10, () => false); if (src.W < 2) throw new Exception(); } catch (Exception) { readable = false; }
            if (!readable) { if (my == nav) await LoadTab(); throw new ClockException("Windows ne sait pas lire cette vidéo. Essaie un fichier MP4.", 0); }
            await clock.Screen(); long free = await FreeSpace(); if (my != nav) return; int w = clock.W, h = clock.H; double ratio = (double)w / h, frame = (double)src.W / src.H, maxW = Math.Min(1, ratio / frame);   // largeur maxi du cadre
            double cw = maxW, cx = (1 - cw) / 2, cy = 0, start = 0, len = Math.Min(8, Math.Max(.2, total)); var preset = Presets[1]; Anim result = null; byte[] gif = null; int job = 0; bool ready = false;
            Func<double> ch = () => cw * frame / ratio; cy = (1 - ch()) / 2; double vw = Math.Min(480, 270 * frame), vh = vw / frame;
            var im = new Image { Width = vw, Height = vh, Stretch = Stretch.Fill }; var shade = new System.Windows.Shapes.Path { Fill = B("#A6000000") }; var rect = new System.Windows.Shapes.Rectangle { Stroke = B("#FFD200"), StrokeThickness = 3 }; var cv = new Canvas { Width = vw, Height = vh, ClipToBounds = true, Cursor = Cursors.SizeAll, Background = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Left, Focusable = true }; cv.Children.Add(im); cv.Children.Add(shade); cv.Children.Add(rect);
            System.Windows.Automation.AutomationProperties.SetName(cv, "Zone à garder : déplace le cadre avec la souris ou les flèches"); WriteableBitmap wb = null; Action<int[]> draw = p => { if (wb == null || wb.PixelWidth != src.W || wb.PixelHeight != src.H) { wb = new WriteableBitmap(src.W, src.H, 96, 96, PixelFormats.Bgr32, null); im.Source = wb; } wb.WritePixels(new Int32Rect(0, 0, src.W, src.H), p, src.W * 4, 0); };
            Action place = () => { cx = Math.Max(0, Math.Min(1 - cw, cx)); cy = Math.Max(0, Math.Min(1 - ch(), cy)); var r = new Rect(cx * vw, cy * vh, cw * vw, ch() * vh); rect.Width = r.Width; rect.Height = r.Height; Canvas.SetLeft(rect, r.X); Canvas.SetTop(rect, r.Y); shade.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(0, 0, vw, vh)), new RectangleGeometry(r)); }; place(); draw(src.Px[0]);
            var led = new Leds(10) { Width = 400, HorizontalAlignment = HorizontalAlignment.Left }; led.Show(new int[w * h], w, h); var info = T("", 14, true, null); var gauge = new ProgressBar { Height = 8, Width = 400, HorizontalAlignment = HorizontalAlignment.Left, Maximum = 1, BorderThickness = new Thickness(0), Background = B("#DDE2EC"), Margin = new Thickness(0, 8, 0, 6) }; var room = T("", 13, false, "#5A6275"); Button fit = null, send = null, save = null;
            var name = new TextBox { Width = 240, MaxLength = 28 }; name.Text = Safe_(System.IO.Path.GetFileNameWithoutExtension(path)); var show = new CheckBox { Content = "L'activer dans « Mes animations »", IsChecked = true, Style = (Style)Resources["Switch"] };
            Func<bool, Task> work = null; work = async reload =>
            {
                int me = ++job; ready = false; send.IsEnabled = save.IsEnabled = false; fit.Visibility = Visibility.Collapsed; if (reload) { info.Text = "Lecture de la vidéo…"; info.Foreground = B("#5A6275"); }
                var pr = preset; double s0 = start, l0 = len; Frames f = src; if (reload) { f = await VideoReader.Read(path, s0, l0, pr.Fps, () => me != job || my != nav); if (me != job || my != nav) return; src = f; }
                double x = cx, y = cy, z = cw; byte[] g = null; var a = await Task.Run(() => { var q = VideoReader.Convert_(f, x, y, z, w, h, pr.Fps, pr.Colors, pr.Hold); g = q.Encode(); return q; }); if (me != job || my != nav) return;
                result = a; gif = g; ready = true; long limit = Math.Min(Safe, free); bool ok = g.Length <= limit; info.Text = (ok ? "Ça rentre : " : "Trop lourd : ") + Size(g.Length) + " sur " + Size(limit) + " possibles"; info.Foreground = B(ok ? "#1B7A45" : "#B3261E"); gauge.Value = Math.Min(1, (double)g.Length / Math.Max(1, limit)); gauge.Foreground = B(ok ? "#1E9E58" : "#B3261E");
                room.Text = "Écran de ton horloge : " + w + " × " + h + " pixels. Place libre : " + Size(free) + "." + (free < Safe ? " Supprime une animation pour en gagner." : ""); fit.Visibility = ok ? Visibility.Collapsed : Visibility.Visible; send.IsEnabled = ok; save.IsEnabled = true;
            };
            var late = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; bool again = false; Action<bool> soon = r => { again |= r; late.Stop(); late.Start(); }; late.Tick += async (o, e) => { late.Stop(); bool r = again; again = false; if (my == nav) await Try(() => work(r)); };
            Point grab = new Point(); double gx = 0, gy = 0; cv.MouseLeftButtonDown += (o, e) => { cv.Focus(); grab = e.GetPosition(cv); gx = cx; gy = cy; if (!rect.RenderedGeometry.Bounds.IsEmpty && (grab.X < cx * vw || grab.X > (cx + cw) * vw || grab.Y < cy * vh || grab.Y > (cy + ch()) * vh)) { cx = grab.X / vw - cw / 2; cy = grab.Y / vh - ch() / 2; place(); gx = cx; gy = cy; } cv.CaptureMouse(); };
            cv.MouseMove += (o, e) => { if (!cv.IsMouseCaptured) return; var p = e.GetPosition(cv); cx = gx + (p.X - grab.X) / vw; cy = gy + (p.Y - grab.Y) / vh; place(); }; cv.MouseLeftButtonUp += (o, e) => { if (cv.IsMouseCaptured) { cv.ReleaseMouseCapture(); soon(false); } };
            cv.KeyDown += (o, e) => { double d = .01; if (e.Key == Key.Left) cx -= d; else if (e.Key == Key.Right) cx += d; else if (e.Key == Key.Up) cy -= d; else if (e.Key == Key.Down) cy += d; else return; e.Handled = true; place(); soon(false); };
            var zoom = new Slider { Minimum = 1, Maximum = 6, Value = 1, Width = 240, VerticalAlignment = VerticalAlignment.Center }; zoom.ValueChanged += (o, e) => { double mx = cx + cw / 2, my2 = cy + ch() / 2; cw = maxW / zoom.Value; cx = mx - cw / 2; cy = my2 - ch() / 2; place(); soon(false); }; cv.MouseWheel += (o, e) => { zoom.Value += e.Delta > 0 ? .25 : -.25; e.Handled = true; };
            double most = Math.Min(30, Math.Max(.2, total)); var ls = new Slider { Minimum = Math.Min(1, most), Maximum = most, Value = len, Width = 240, VerticalAlignment = VerticalAlignment.Center }; var ll = T("", 14, false, null); var ss = new Slider { Minimum = 0, Maximum = Math.Max(0, total - .2), Value = 0, Width = 240, VerticalAlignment = VerticalAlignment.Center }; var sl = T("", 14, false, null);
            Action txt = () => { ll.Text = len.ToString("0.0") + " s"; sl.Text = ((int)start / 60) + " min " + (start % 60).ToString("00.0") + " s"; }; txt();
            ls.ValueChanged += (o, e) => { len = Math.Round(ls.Value, 1); if (start + len > total) { start = Math.Max(0, total - len); ss.Value = start; } txt(); soon(true); }; ss.ValueChanged += (o, e) => { start = Math.Round(ss.Value, 1); if (start + len > total) start = Math.Max(0, total - len); txt(); soon(true); };
            var pres = Row(); foreach (var q in Presets) { var pr = q; var r = new RadioButton { GroupName = "preset", IsChecked = pr == preset, Content = pr.Name + " (" + pr.Info + ")", Margin = new Thickness(0, 0, 18, 0), Tag = pr }; r.Checked += (o, e) => { preset = pr; soon(true); }; pres.Children.Add(r); }
            fit = Btn("Ajuster pour que ça rentre", true, async () =>
            {
                long limit = Math.Min(Safe, free); if (limit < 2000) throw new ClockException("L'horloge est pleine. Supprime une animation puis réessaie.", 0);
                for (int i = 0; i < 5 && gif.Length > limit; i++) { if (preset != Presets[0] && gif.Length < limit * 2) { preset = Presets[0]; foreach (RadioButton r in pres.Children) if (r.Tag == preset) r.IsChecked = true; } else { len = Math.Max(.5, Math.Floor(len * limit / gif.Length * 9.2) / 10); ls.Value = len; } late.Stop(); again = false; await work(true); }
            }); fit.HorizontalAlignment = HorizontalAlignment.Left; fit.Margin = new Thickness(0, 8, 0, 0);
            send = Btn("Envoyer sur l'horloge", true, async () =>
            {
                if (!ready) return; var id = Safe_(name.Text); if ((await IconFiles()).Any(f => Clean(f.Item1).ToLower() == id.ToLower()) && !Ask("« " + id + " » existe déjà sur l'horloge.")) return; if (gif.Length > await FreeSpace()) throw new ClockException("Plus assez de place dans l'horloge. Supprime une animation puis réessaie.", 0);
                await Store(id, gif, show.IsChecked == true); await LoadTab(); Say(id + (show.IsChecked == true ? " est sur l'horloge, dans « Mes animations »." : " est sur l'horloge."), false);
            });
            save = Btn("Enregistrer le GIF sur l'ordinateur…", false, () => { var d = new Microsoft.Win32.SaveFileDialog { FileName = Safe_(name.Text) + ".gif", Filter = "GIF|*.gif" }; if (d.ShowDialog(this) == true) { File.WriteAllBytes(d.FileName, gif); Say("GIF enregistré.", false); } return Task.FromResult(0); });
            Func<string, UIElement, UIElement, UIElement> line = (t, a, b) => { var l = T(t, 14, false, null); l.Width = 90; return M(b == null ? Row(l, a) : Row(l, a, M((FrameworkElement)b, 12, 0, 0, 0)), 0, 6, 0, 0); };
            page.Content = Col(Row(Back()), M(Card(Col(T("1. Choisis la partie à garder", 16, true, null), M(T("Déplace le cadre jaune : il a déjà la forme de ton écran.", 13, false, "#5A6275"), 0, 2, 0, 8), cv, line("Zoom", zoom, null), line("Début", ss, sl), line("Durée", ls, ll))), 0, 12, 0, 8),
                Card(Col(T("2. Choisis la qualité", 16, true, null), M(pres, 0, 8, 0, 0))), Card(Col(T("3. Vérifie et envoie", 16, true, null), M(led, 0, 8, 0, 8), info, gauge, room, fit, M(Row(M(T("Nom", 14, false, null), 0, 0, 10, 0), name, M(show, 18, 0, 0, 0)), 0, 14, 0, 14), Row(send, save))));
            extraTick = () => { if (my != nav) { extraTick = null; return; } if (result == null || src.Px.Count == 0) return; double t = (DateTime.Now - t0).TotalSeconds % Math.Max(.1, (double)src.Px.Count / preset.Fps); int i = Math.Min(src.Px.Count - 1, (int)(t * preset.Fps)); draw(src.Px[i]); if (i < result.Frames.Count) led.Show(result.Frames[i], w, h); };
            await work(true);
        }
        static string Safe_(string s) { s = Regex.Replace(s.Normalize(NormalizationForm.FormD), @"\p{Mn}", ""); s = Regex.Replace(s, "[^A-Za-z0-9_-]+", "-").Trim('-'); return s == "" ? "video" : s.Length > 28 ? s.Substring(0, 28) : s; }
        bool Ask(string q) { return Dialog("Remplacer l'animation ?", q, "Remplacer", "Garder l'ancienne"); }
        async Task Dropped(string[] f)
        {
            if (clock == null || f == null || f.Length == 0) return; if (f.Length == 1 && Regex.IsMatch(f[0], "^https?://")) { await VideoPage(f[0], true); return; } if (f.Length == 1 && VideoReader.IsVideo(f[0])) { await ConvertVideo(f[0]); return; } var im = f.Where(x => Regex.IsMatch(x, @"\.(gif|png|jpe?g|bmp)$", RegexOptions.IgnoreCase)).ToList(); if (im.Count == 0) throw new ClockException("Dépose une image, un GIF ou une vidéo.", 0); await AddFiles(im);
        }
    }
}
