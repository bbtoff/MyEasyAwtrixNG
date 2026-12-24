// Effets lumineux dans l'esprit de WLED, redessines pour un petit ecran et envoyes comme animations (boucle sans coupure)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace MonHorloge
{
    public static class Effet
    {
        // identifiant | nom | couleurs conseillees
        public static readonly string[] All = { "feu|Feu de camp|feu", "lave|Lampe à lave|lave", "plasma|Plasma|arc", "arc|Arc-en-ciel|arc", "ocean|Océan|ocean", "aurore|Aurore boréale|aurore", "cometes|Comètes|ocean", "scanner|Scanner|feu", "adn|Double hélice|bonbon", "artifice|Feux d'artifice|arc", "code|Pluie de code|foret", "ondes|Gouttes d'eau|ocean", "balles|Balles rebondissantes|arc", "egaliseur|Égaliseur|disco", "etoiles|Étoiles scintillantes|glace", "theatre|Guirlande|bonbon", "noel|Sucre d'orge|noel", "nuages|Nuages colorés|bonbon" };
        public static readonly string[] Palettes = { "|Conseillées", "arc|Arc-en-ciel", "feu|Feu", "ocean|Océan", "foret|Forêt", "bonbon|Bonbon", "glace|Glace", "lave|Lave", "aurore|Aurore", "disco|Disco", "noel|Noël" };
        static readonly Dictionary<string, int[]> Stops = new Dictionary<string, int[]> {
            { "arc", new[] { 0xFF0000, 0xFF8000, 0xFFE000, 0x00E020, 0x00C0FF, 0x3030FF, 0xD000FF, 0xFF0000 } }, { "feu", new[] { 0x600000, 0xC01000, 0xFF4000, 0xFF9000, 0xFFE060 } }, { "ocean", new[] { 0x001050, 0x0040B0, 0x0090E0, 0x30E0F0, 0xE0FFFF } },
            { "foret", new[] { 0x003008, 0x008018, 0x20D030, 0x90FF50, 0xE8FFC0 } }, { "bonbon", new[] { 0xFF2090, 0xFF70C0, 0xB040FF, 0x5060FF, 0x40D0FF } }, { "glace", new[] { 0x2040A0, 0x60A0FF, 0xB0E0FF, 0xFFFFFF } }, { "lave", new[] { 0x400040, 0xC00030, 0xFF3000, 0xFFA000, 0xFFF080 } },
            { "aurore", new[] { 0x00FF80, 0x00E0B0, 0x20A0FF, 0x8040FF, 0xE040C0 } }, { "disco", new[] { 0x00E030, 0x90E000, 0xFFD000, 0xFF7000, 0xFF1010 } }, { "noel", new[] { 0xFF1010, 0xFFFFFF, 0x10C030, 0xFFD040 } } };

        static int Pal(string p, double x, double light)
        {
            var s = Stops[p]; x = Math.Max(0, Math.Min(1, Math.Round(x * 40) / 40)) * (s.Length - 1); light = Math.Max(0, Math.Min(1, Math.Round(light * 14) / 14)); int i = Math.Min(s.Length - 2, (int)x); double k = x - i; int c = 0;
            for (int b = 16; b >= 0; b -= 8) c |= (int)(((s[i] >> b & 255) * (1 - k) + (s[i + 1] >> b & 255) * k) * light) << b; return c;
        }
        static double Mod(double a, double n) { return (a % n + n) % n; }
        static double Tri(double x) { return 1 - Math.Abs(2 * Mod(x, 1) - 1); }   // aller-retour, pour qu'une palette ouverte boucle
        static double Loop(string p, double x) { return p == "arc" ? Mod(x, 1) : Tri(x); }
        static double Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263 + 1013); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xFFFF) / 65535.0; } }
        // bruit doux ; « per » est la periode en y, qui sert de temps
        static double Noise(double x, double y, int per, int seed)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y); double u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); Func<int, int, double> g = (a, b) => Hash(a + seed * 97, (int)Mod(b, per));
            return (g(i, j) * (1 - u) + g(i + 1, j) * u) * (1 - v) + (g(i, j + 1) * (1 - u) + g(i + 1, j + 1) * u) * v;
        }
        static int Max(int a, int b) { int c = 0; for (int k = 16; k >= 0; k -= 8) c |= Math.Max(a >> k & 255, b >> k & 255) << k; return c; }

        public static Anim Make(string kind, string pal, int delay, int w, int h, int n = 80)
        {
            if (pal == "") pal = All.First(x => x.StartsWith(kind + "|")).Split('|')[2]; if (kind == "noel") n = 54; if (kind == "theatre") n = 48; var a = new Anim { W = w, H = h };
            for (int f = 0; f < n; f++) { var px = new int[w * h]; Frame(kind, pal, (double)f / n, px, w, h); a.Frames.Add(px); a.Delays.Add(delay); } return a;
        }
        static void Frame(string kind, string pal, double t, int[] px, int w, int h)
        {
            const double P = 2 * Math.PI; Action<double, double, int> dot = (x, y, c) => { int i = (int)Math.Round(x), j = (int)Math.Round(y); if (i >= 0 && j >= 0 && i < w && j < h) px[j * w + i] = Max(px[j * w + i], c); };
            Action<Func<int, int, int>> all = g => { for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = g(x, y); }; double z = 8.0 / h;   // z : meme dessin sur un ecran plus haut
            if (kind == "feu") all((x, y) => { double up = (h - 1.0 - y) / (h - 1), v = .65 * Noise(x * z / 2.4, y * z / 2.6 + t * 12, 12, 1) + .35 * Noise(x * z / 1.2, y * z / 1.4 + t * 24, 24, 2), e = v * 1.5 + .28 - up * 1.15; return e <= .05 ? 0 : Pal(pal, e, .25 + e * 1.6); });
            else if (kind == "lave") all((x, y) => { double s = 0; for (int i = 0; i < 6; i++) { double cx = w * (i + .5) / 6 + 3 / z * Math.Sin(P * (t + Hash(i, 1))), cy = h / 2.0 + h * .55 * Math.Sin(P * (t * (1 + i % 2) + Hash(i, 2))), r = (1.7 + 1.3 * Hash(i, 3)) / z; s += r * r / ((x - cx) * (x - cx) + (y - cy) * (y - cy) + .6); } return Pal(pal, (s - .35) / 1.6, .18 + s * .75); });
            else if (kind == "plasma") all((x, y) => { double q = x * z, r = y * z, d = Math.Sqrt((q - 16) * (q - 16) + (r - 4) * (r - 4)); return Pal(pal, Loop(pal, (Math.Sin(q * .28 + P * t) + Math.Sin(r * .6 - P * t) + Math.Sin(q * .17 + r * .4 + P * 2 * t) + Math.Sin(d * .5 - P * 2 * t)) / 8 + t), 1); });
            else if (kind == "arc") all((x, y) => Pal(pal, Loop(pal, (double)x / w + y / (3.0 * h) - t), 1));
            else if (kind == "nuages") all((x, y) => { double v = .6 * Noise(x * z / 6, y * z / 5 + t * 5, 5, 3) + .4 * Noise(x * z / 3 + 40, y * z / 3 - t * 6, 6, 4); return Pal(pal, Loop(pal, v * 1.3 + t), .35 + v * .8); });
            else if (kind == "ocean") all((x, y) => { double q = x * z, r = y * z, v = Math.Sin(q * .35 + r * .5 + P * 2 * t) + Math.Sin(q * .19 - r * .7 - P * t) + Math.Sin(q * .55 + Math.Sin(P * t) * 1.5 + r * .3); v = v / 6 + .5; return Pal(pal, v * v * 1.15, .3 + v * .8); });
            else if (kind == "aurore") all((x, y) => { double b = Noise(x * z / 3.2, t * 6, 6, 5), top = 1 + 4.5 * Noise(x * z / 5, t * 4, 4, 6), r = y * z, e = r < top ? Math.Max(0, 1 - (top - r) / 1.6) : 1 - (r - top) / 6.5; return Pal(pal, Loop(pal, x * z / 40 + .25 * Math.Sin(P * t)), Math.Max(0, e) * (.25 + b)); });
            else if (kind == "cometes") for (int i = 0; i < 5; i++) { int laps = 1 + i % 2; double len = w * .42, head = Mod(t * laps + Hash(i, 7), 1) * (w + len), y = (i * 3 + 1) % 8 / z; for (int k = 0; k < len; k++) if (k < 3 || Hash(k + (int)head, i) > .22) for (int e = 0; e < Math.Max(1, h / 8); e++) dot(Math.Floor(head) - k, y + e, k == 0 ? 0xFFFFFF : Pal(pal, i / 5.0 + .2, Math.Pow(1 - k / len, 1.6))); }
            else if (kind == "scanner") { double c = (w - 1) / 2.0 * (1 - Math.Cos(P * t)), v = Math.Sin(P * t) >= 0 ? 1 : -1; all((x, y) => { double d = (c - x) * v, e = d < -1.5 ? 0 : d < 0 ? 1 + d / 1.5 : Math.Pow(Math.Max(0, 1 - d / (w * .38)), 1.7), edge = 1 - .45 * Math.Abs(y - (h - 1) / 2.0) / (h / 2.0); return Pal(pal, e * .85, e * edge * 1.1); }); }
            else if (kind == "adn") { for (int x = 0; x < w; x++) { double q = P * t + x * z * .38, s = Math.Sin(q), c = Math.Cos(q), y1 = (h - 1) / 2.0 * (1 + s), y2 = (h - 1) / 2.0 * (1 - s); if (x % 3 == 0) for (int y = (int)Math.Ceiling(Math.Min(y1, y2)); y <= Math.Max(y1, y2); y++) dot(x, y, Pal(pal, .5, .22)); dot(x, y1, Pal(pal, .05 + .25 * Tri(x / (double)w), .6 + .4 * c)); dot(x, y2, Pal(pal, .95 - .25 * Tri(x / (double)w), .6 - .4 * c)); } }
            else if (kind == "artifice") for (int i = 0; i < 6; i++)
                {
                    double g = Mod(t * 1 + i / 6.0 + .05 * Hash(i, 9), 1), cx = w * (.12 + .76 * Mod(i * .381966 + .1, 1)), cy = h * (.25 + .25 * Hash(i, 11)); if (g < .14) { dot(cx, h - (h - cy) * g / .14, 0xFFE0A0); dot(cx, h - (h - cy) * g / .14 + 1, 0x604020); continue; }
                    double u = (g - .14) / .34; if (u > 1) continue; if (u < .06) dot(cx, cy, 0xFFFFFF); for (int k = 0; k < 16; k++) { double an = P * k / 16, sp = (k % 2 == 0 ? 6.2 : 3.6) / z * (1 - (1 - u) * (1 - u)); dot(cx + Math.Cos(an) * sp, cy + Math.Sin(an) * sp * .75 + 2.2 / z * u * u, Pal(pal, i / 6.0, (1 - u) * 1.25)); }
                }
            else if (kind == "code") for (int x = 0; x < w; x++) { int laps = 1 + (int)(Hash(x, 13) * 3), tail = (int)Math.Round(6 / z); double head = Mod(t * laps + Hash(x, 14), 1) * (h + tail + 3); for (int k = 0; k <= tail; k++) dot(x, Math.Floor(head) - k, k == 0 ? Pal(pal, .95, 1) : Pal(pal, .45, (1 - k / (tail + 1.0)) * .85)); }
            else if (kind == "ondes") { var add = new double[w * h]; for (int i = 0; i < 6; i++) { double g = Mod(t + i / 6.0, 1), cx = w * Mod(i * .618034 + .13, 1), cy = h * (.25 + .5 * Hash(i, 16)), r = g * 15 / z; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r; add[y * w + x] += Math.Exp(-d * d / (.7 / z / z)) * (1 - g) * (1 - g) * 1.3; } } all((x, y) => { double e = add[y * w + x]; return Pal(pal, .15 + e * .8, .1 + e); }); }
            else if (kind == "balles") for (int i = 0; i < 6; i++) for (int k = 5; k >= 0; k--) { double g = t - k * .008, y = (h - 1) * (1 - Math.Abs(Math.Sin(P / 2 * (g * (3 + i % 4) + Hash(i, 17)))) * (.75 + .25 * Hash(i, 18))), x = w * (i + .5) / 6 + 2.2 / z * Math.Sin(P * (g + Hash(i, 19))); double li = k == 0 ? 1 : .45 * (1 - k / 6.0); for (int e = 0; e < 2; e++) dot(x + e, y, Pal(pal, i / 6.0, li)); }
            else if (kind == "egaliseur") { int bw = Math.Max(2, (int)Math.Round(2 / z)), step = bw + 1; for (int i = 0; i * step < w; i++) { Func<double, double> lev = q => Math.Max(.08, Math.Min(1, (.25 + .95 * Noise(i * .9, q * 20, 20, 7)) * (.55 + .45 * Math.Pow(Math.Abs(Math.Sin(P * 4 * q)), .5)) * (1.1 - .35 * i * step / w))); double top = lev(t) * h, peak = 0; for (int k = 0; k < 8; k++) peak = Math.Max(peak, lev(Mod(t - k / 80.0, 1)) * h - k * .45); for (int y = 0; y < h; y++) { int up = h - 1 - y; for (int e = 0; e < bw; e++) if (up < Math.Round(top)) dot(i * step + e, y, Pal(pal, up / (h - 1.0), .85)); else if (up == (int)Math.Round(peak)) dot(i * step + e, y, 0xC0C0C0); } } }
            else if (kind == "etoiles") all((x, y) => { double k = Hash(x, y + 300); if (k > .3) return 0; double e = Math.Sin(P * (t * (1 + (int)(k * 10)) + Hash(y, x + 50))); return e <= 0 ? Pal(pal, k * 3.3, .07) : Pal(pal, k * 3.3, .07 + e * e * e); });
            else if (kind == "theatre") { int s = (int)Math.Round(t * 24); all((x, y) => { int m = (int)Mod(x / Math.Max(1, h / 8) + y / Math.Max(1, h / 8) - s, 4); return m == 3 ? 0 : Pal(pal, Loop(pal, (double)x / w + t), m == 1 ? 1 : .3); }); }
            else if (kind == "noel") { int s = (int)Math.Round(t * 27); all((x, y) => { int u = Math.Max(1, h / 8), m = (int)Mod(x / u + y / u - s, 9); double b = m % 3 == 1 ? 1 : .55; return pal == "noel" ? m < 3 ? Pal(pal, 0, b) : m < 6 ? Pal(pal, 1 / 3.0, b * .8) : Pal(pal, 2 / 3.0, b) : Pal(pal, m / 3 / 2.0, b); }); }
        }
        // Fabrique le GIF ; sur un grand ecran, moins d'images pour rester leger
        public static byte[] Gif(string kind, string pal, int delay, int w, int h, int max) { int n = 80; var d = Make(kind, pal, delay, w, h).Encode(); while (d.Length > max && n > 16 && kind != "noel" && kind != "theatre") { n = n * 3 / 4; d = Make(kind, pal, delay * 80 / n, w, h, n).Encode(); } return d; }
    }

    public partial class Main
    {
        string effPal = "", effSpeed = "70";
        async Task Effects()
        {
            int my = ++nav; Top(); Say("", false); playing.Clear(); extraTick = null; page.Content = M(T("Je prépare les effets…", 14, false, "#5A6275"), 4, 8, 0, 0); int w = clock.W, h = clock.H, delay = int.Parse(effSpeed); var pal = effPal;
            var made = await Task.Run(() => Effet.All.AsParallel().AsOrdered().Select(x => Effet.Make(x.Split('|')[0], pal, delay, w, h)).ToList()); if (my != nav) return;
            Func<string, string[], string, Action<string>, UIElement> pick = (g, l, cur, set) => { var r = new WrapPanel(); foreach (var x in l) { var k = x.Split('|'); var b = new RadioButton { Content = k[1], GroupName = g, IsChecked = k[0] == cur, Style = (Style)Resources["Tab"], FontSize = 14, Margin = new Thickness(0, 0, 4, 4) }; b.Checked += async (o, e) => { set(k[0]); await Try(Effects); }; r.Children.Add(b); } return r; };
            var grid = new WrapPanel(); int i = 0;
            foreach (var x in Effet.All)
            {
                var k = x.Split('|'); var v = new Leds(clock.H > 8 ? 4 : 6) { Width = 196 }; v.Show(made[i].Frames[0], w, h); playing.Add(Tuple.Create(v, made[i++])); var id = "effet-" + k[0];
                Func<bool, Task> put = async on => { var gif = await Task.Run(() => Effet.Gif(k[0], pal, delay, w, h, Safe)); if (gif.Length > await FreeSpace()) throw new ClockException("Plus assez de place dans l'horloge. Supprime une animation puis réessaie.", 0); await Store(id, gif, on); };
                var add = Btn("Ajouter", true, async () => { await put(true); Say("« " + k[1] + " » est dans « Mes animations ».", false); }); var clk = Btn("En horloge", false, async () => { await put(false); await EditPendule(null, new Pendule { Style = "gras", Back = "anim", Anim = id, Edge = true }); }); clk.Margin = new Thickness(0); clk.ToolTip = "Affiche l'heure par-dessus cet effet"; System.Windows.Automation.AutomationProperties.SetName(add, "Ajouter " + k[1]); System.Windows.Automation.AutomationProperties.SetName(clk, "En horloge " + k[1]);
                var c = Card(Col(v, M(T(k[1], 14, true, null), 0, 8, 0, 8), Row(add, clk))); c.Width = 228; c.Padding = new Thickness(14, 12, 14, 12); c.Margin = new Thickness(0, 0, 10, 10); grid.Children.Add(c);
            }
            page.Content = Col(Row(Btn("◀  Retour aux animations", false, () => { tab = "Animations"; return LoadTab(); })), M(Card(Col(T("Effets lumineux", 18, true, null), M(T("« Ajouter » met l'effet dans « Mes animations ». « En horloge » affiche l'heure par-dessus.", 13, false, "#5A6275"), 0, 2, 0, 0), Line("Couleurs", pick("effpal", Effet.Palettes, effPal, v => effPal = v)), Line("Vitesse", pick("effvit", new[] { "120|Lente", "70|Normale", "40|Rapide" }, effSpeed, v => effSpeed = v)))), 0, 12, 0, 10), grid);
        }
    }
}
