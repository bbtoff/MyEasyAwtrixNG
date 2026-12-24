// Horloges personnalisees : chiffres, couleurs, fond et petite barre au choix
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace MonHorloge
{
    public class Pendule : Ecran
    {
        public string Style = "grand", Pos = "centre", Mode = "unie", C1 = "#FFFFFF", C2 = "#00D2FF", Back = "noir", Anim = "", Bar = "rien", Move = ""; public bool Secs, Edge, Blink = true; public int AX, AY;
        public override string Label { get { return "Horloge " + (Back == "anim" ? Regex.Replace(Anim, @"-\d+$", "") : Back != "noir" ? Back : Tour ? "secondes" : Move != "" ? Move : Style); } }
        // Secondes autour de l'ecran : une ligne de points qui fait le tour, chiffres petits et centres
        bool Tour { get { return Bar == "tour"; } } string St { get { return Tour ? "fin" : Style; } }
        static int Dim(int c, int p) { return (c >> 16) * p / 100 << 16 | (c >> 8 & 255) * p / 100 << 8 | (c & 255) * p / 100; }
        static int Glow(int c, int p) { return (c >> 16) * p / 1000 << 16 | (c >> 8 & 255) * p / 1000 << 8 | (c & 255) * p / 1000; }
        // k-ieme point du tour, depuis le milieu du haut, dans le sens des aiguilles
        static int[] Point(int k, int w, int h) { int a = w - w / 2; if (k < a) return new[] { w / 2 + k, 0 }; k -= a; if (k < h - 1) return new[] { w - 1, k + 1 }; k -= h - 1; if (k < w - 1) return new[] { w - 2 - k, h - 1 }; k -= w - 1; return k < h - 1 ? new[] { 0, h - 2 - k } : new[] { k - (h - 1) + 1, 0 }; }
        // Chiffres : une ligne = un nombre en base 16 (2 caracteres par ligne pour les gras)
        static readonly Dictionary<string, string[]> Rows = new Dictionary<string, string[]> {
            { "fin", "75557 26227 71747 71717 55711 74717 74757 71111 75757 75717".Split(' ') }, { "grand", "6999996 2622227 691248F 6916196 999F111 F8E1196 688E996 F112244 6996996 6997116".Split(' ') },
            { "carre", "F99999F 1111111 F11F88F F11F11F 999F111 F88F11F F88F99F F111111 F99F99F F99F11F".Split(' ') }, { "gras", "0E1B1B1B1B1B0E 060E060606060F 0E1B03060C181F 1E03030E03031E 1B1B1B1F030303 1F181E03031B0E 0E18181E1B1B0E 1F030306060C0C 0E1B1B0E1B1B0E 0E1B1B0F03030E".Split(' ') } };
        int DW { get { return St == "fin" ? 3 : St == "gras" ? 5 : 4; } } int DH { get { return St == "fin" ? 5 : 7; } } bool S6 { get { return Secs && St == "fin"; } }
        // Un chiffre = quelques rectangles x, y, l, h
        List<int> Rects(int n)
        {
            int k = St == "gras" ? 2 : 1, w = DW; var o = new List<int>(); var s = Rows[St][n];
            for (int y = 0; y < DH; y++) { int v = Convert.ToInt32(s.Substring(y * k, k), 16); for (int x = 0; x < w; x++) { int x0 = x; while (x < w && (v >> (w - 1 - x) & 1) == 1) x++; if (x == x0) continue; int i = 0; while (i < o.Count && !(o[i] == x0 && o[i + 2] == x - x0 && o[i + 1] + o[i + 3] == y)) i += 4; if (i < o.Count) o[i + 3]++; else o.AddRange(new[] { x0, y, x - x0, 1 }); } }
            return o;
        }
        int Width { get { return S6 ? 27 : DW * 4 + 5; } } int X0(int w) { return Tour ? (w - Width) / 2 : Pos == "gauche" ? 1 : Pos == "droite" ? w - Width - 1 : (w - Width) / 2; } int Y0(int h) { return (h - 8) / 2 + (DH == 5 ? 1 : 0); }
        int[] Xs(int w) { int x = X0(w), d = DW + 1; return S6 ? new[] { x, x + 4, x + 10, x + 14, x + 20, x + 24 } : new[] { x, x + d, x + 2 * d + 2, x + 3 * d + 2 }; }
        int[] Colons(int w) { int x = X0(w), d = DW + 1; return S6 ? new[] { x + 8, x + 18 } : new[] { x + 2 * d }; }
        public static int Hsv(int h, int s, int v) { h = (h % 360 + 360) % 360; double c = v * s / 10000.0, m = v / 100.0 - c, x = c * (1 - Math.Abs(h / 60.0 % 2 - 1)); double r = h < 60 || h >= 300 ? c : h < 120 || h >= 240 ? x : 0, g = h < 60 || h >= 180 && h < 240 ? x : h < 180 ? c : 0, b = h < 120 ? 0 : h < 180 || h >= 300 ? x : c; return (int)Math.Round((r + m) * 255) << 16 | (int)Math.Round((g + m) * 255) << 8 | (int)Math.Round((b + m) * 255); }
        static int Col(string c) { return Convert.ToInt32(c.TrimStart('#'), 16); }
        string PackP() { return Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n", Style, Pos, Mode, C1, C2, Back, Anim, AX, AY, Bar, Secs ? 1 : 0, Blink ? 1 : 0, From, To, Days, Edge ? 1 : 0, Move))); }
        public static Pendule Read(string script)
        {
            var m = Regex.Match(script, @"^# pendule: ([A-Za-z0-9+/=]+)", RegexOptions.Multiline); if (!m.Success) return null;
            try { var p = Encoding.UTF8.GetString(Convert.FromBase64String(m.Groups[1].Value)).Split('\n'); return Rows.ContainsKey(p[0]) ? new Pendule { Style = p[0], Pos = p[1], Mode = p[2], C1 = p[3], C2 = p[4], Back = p[5], Anim = p[6], AX = int.Parse(p[7]), AY = int.Parse(p[8]), Bar = p[9], Secs = p[10] == "1", Blink = p[11] == "1", From = int.Parse(p[12]), To = int.Parse(p[13]), Days = p[14], Edge = p.Length > 15 && p[15] == "1", Move = p.Length > 16 ? p[16] : "" } : null; } catch { return null; }
        }
        // Changement d'heure anime. Les 0,98 s apres chaque seconde servent a faire bouger les chiffres qui changent ; le vehicule passe toutes les 10 s
        bool Ride { get { return Move == "voiture" || Move == "cheval"; } }
        static readonly string[][] Car = { new[] { "................", "..o....yy.......", "r.....rrrr......", "rr...rrrrrrr....", "rrrrrrrrrrrrrr..", ".ggrrrrrrrggrrww", ".ggg.....ggg....", "................" } };
        static readonly string[][] Horse = { new[] { "..........b....", ".........mbkb..", "........mmbbbb.", "........mbb.btt", ".mmbbbbbbbb....", "mm.bbbbbbb.....", "..bb....bbb....", ".b.d.....d.b..." }, new[] { "..........b....", ".........mbkb..", ".......mmmbbbb.", "........mbb.btt", "mmmbbbbbbbb....", "m..bbbbbbb.....", "...bd..bd......", "....bbdd......." } };
        string[][] Sprite { get { return Move == "cheval" ? Horse : Car; } }
        static string SpriteColor(char c) { return "0x" + (c == 'r' ? "FF0000" : c == 'y' ? "FFD200" : c == 'g' ? "8C8CA0" : c == 'w' ? "FFFFFF" : c == 'o' ? "FF7000" : c == 'b' ? "BE550F" : c == 'm' ? "FFA03C" : c == 'd' ? "6E2A08" : c == 't' ? "FFAA6E" : "000000"); }
        static List<object[]> SpriteRects(string[] s) { var o = new List<object[]>(); for (int y = 0; y < s.Length; y++) for (int x = 0; x < s[y].Length; x++) { char c = s[y][x]; if (c == '.') continue; int a = x; while (x + 1 < s[y].Length && s[y][x + 1] == c) x++; o.Add(new object[] { a, y, x - a + 1, SpriteColor(c) }); } return o; }
        // Etat d'un chiffre qui change, a l'instant k (0 a 1000) : ancien decale de a, nouveau de b, ligne de coupure c (-1 = aucune)
        static void Step(string mv, int k, out int a, out int b, out int c) { c = -1; if (mv == "coulisse") { b = 9 - 9 * k / 1000; a = b - 9; } else if (mv == "chute") { int f = 9 * k / 1000 * k / 1000; b = f - 9; a = f; } else { a = b = 0; c = 8 * k / 1000; } }
        public static readonly string[] Moves = { "|Aucun", "coulisse|Chiffres qui coulissent", "chute|Chiffres qui tombent", "volets|Panneau à volets", "voiture|Une F1 passe", "cheval|Un cheval passe" };
        public Pendule Copy() { return (Pendule)MemberwiseClone(); }

        // Pour l'apercu : une minute dure 4 secondes, sinon on ne verrait presque jamais le mouvement
        public DateTime Demo(DateTime n) { if (Move == "" || Tour || S6 || Bar == "secondes") return n; long s = n.Ticks / 10000000; return n.Date.AddHours(n.Hour).AddMinutes((n.Minute + s / 4) % 60).AddSeconds(s % 4).AddMilliseconds(n.Millisecond); }
        // Meme dessin que le programme de l'horloge ; t en millisecondes
        public void Render(int[] px, int w, int h, DateTime n, int t, MonHorloge.Anim bg)
        {
            Action<int, int, int, int, int> box = (x, y, l, k, c) => { for (int j = Math.Max(0, y); j < Math.Min(h, y + k); j++) for (int i = Math.Max(0, x); i < Math.Min(w, x + l); i++) px[j * w + i] = c; };
            if (Back == "arc") for (int x = 0; x < w; x++) box(x, 0, 1, h, Hsv((x * 360 / w + t / 30) % 360, 100, 35));
            else if (Back == "etoiles") for (int i = 0; i < 14; i++) box((i * 13 + 5) % w, (i * 5 + i / 3) % h, 1, 1, (t / 300 + i * 3) % 7 < 2 ? 0xFFFFFF : 0x40406A);
            else if (Back == "neige") for (int i = 0; i < 14; i++) box((i * 11 + 3) % w, (t / (160 + i % 3 * 70) + i * 5) % h, 1, 1, 0xA0B4FF);
            else if (Back == "pong") { int u = t / 60 % (2 * (w - 3)), q = t / 110 % (2 * (h - 1)); u = 1 + (u < w - 3 ? u : 2 * (w - 3) - u); q = q < h - 1 ? q : 2 * (h - 1) - q; int j = Math.Max(0, Math.Min(h - 3, q - 1)); box(0, j, 1, 3, 0xFFFFFF); box(w - 1, j, 1, 3, 0xFFFFFF); box(u, q, 1, 1, 0xFFD200); }
            else if (Back == "code") for (int i = 0; i < 11; i++) { int y = (t / (90 + i % 4 * 30) + i * 7) % (h + 6), x = (i * 13 + 2) % w; box(x, y - 3, 1, 3, 0x003C0A); box(x, y, 1, 1, 0x00A028); }
            else if (Back == "anim" && bg != null) { int k = t % Math.Max(1, bg.TotalMs), i = 0; while (i < bg.Frames.Count - 1 && k >= bg.Delays[i]) k -= bg.Delays[i++]; for (int y = 0; y < Math.Min(h, bg.H); y++) for (int x = 0; x < Math.Min(w, bg.W); x++) px[y * w + x] = bg.Frames[i][y * bg.W + x]; }
            int beat = Ride ? n.Second % 10 * 1000 + n.Millisecond : n.Millisecond; var b4 = n.AddMilliseconds(-beat - 1); Func<DateTime, int[]> cut = z => new[] { z.Hour / 10, z.Hour % 10, z.Minute / 10, z.Minute % 10, z.Second / 10, z.Second % 10 };
            var v = cut(n); var o = Move == "" ? v : cut(b4); var xs = Xs(w); int y0 = Y0(h), pos = beat * 24 / 1000 - 17;
            Action<int, int, int, int, int, int, int> dig = (d, x, c, g, dy, a, b) => { var r = Rects(d); for (int q = 0; q < r.Count; q += 4) { int y = y0 + r[q + 1] - g + dy, e = y + r[q + 3] + 2 * g; if (y < a) y = a; if (e > b) e = b; if (e > y) box(x + r[q] - g, y, r[q + 2] + 2 * g, e - y, c); } };
            for (int pass = Edge && !Tour && Back != "noir" ? 0 : 1; pass < 2; pass++)
            {
                int g = 1 - pass; for (int i = 0; i < xs.Length; i++)
                {
                    int c = pass == 0 ? 0 : Mode == "arc" ? Hsv((t / 20 + i * 40) % 360, 100, 100) : Col(Mode == "deux" && i > 1 ? C2 : C1), k = (beat - i * 80) * 2; if (Ride) { dig(i < 4 && pos + 8 < xs[i] ? o[i] : v[i], xs[i], c, g, 0, -9, 99); continue; }
                    if (Move == "" || o[i] == v[i] || k >= 1000) dig(v[i], xs[i], c, g, 0, -9, 99); else if (k <= 0) dig(o[i], xs[i], c, g, 0, -9, 99);
                    else { int a, b, f; Step(Move, k, out a, out b, out f); if (f < 0) { dig(o[i], xs[i], c, g, a, -9, 99); dig(v[i], xs[i], c, g, b, -9, 99); } else { dig(v[i], xs[i], c, g, 0, -9, y0 + f); dig(o[i], xs[i], c, g, 0, y0 + f, 99); if (pass == 1) box(xs[i], y0 + f, DW, 1, 0x606070); } }
                }
                if (!Blink || n.Second % 2 == 0) foreach (var x in Colons(w)) foreach (var y in DH == 5 ? new[] { 1, 3 } : new[] { 2, 4 }) box(x - g, y0 + y - g, 1 + 2 * g, 1 + 2 * g, pass == 0 ? 0 : Col(C1));
            }
            if (Bar == "secondes") box(0, h - 1, n.Second * w / 59, 1, Col(C2));
            else if (Tour) { int P = 2 * w + 2 * h - 4, turn = (n.Second * 1000 + n.Millisecond) * P / 60, lit = turn / 1000, e = turn % 1000, c = Col(C2); for (int k = 0; k <= lit; k++) { var z = Point(k, w, h); box(z[0], z[1], 1, 1, k < lit ? Dim(c, 45) : Glow(c, e * 45 / 100)); } for (int m = 0; m < 12; m++) { int k = m * P / 12; var z = Point(k, w, h); box(z[0], z[1], 1, 1, k < lit ? c : Glow(c, k == lit ? 250 + e * 3 / 4 : 250)); } }
            else if (Bar == "jours") for (int i = 0; i < 7; i++) box((w - 27) / 2 + i * 4, h - 1, 3, 1, i == ((int)n.DayOfWeek + 6) % 7 ? Col(C2) : 0x303038);
            if (Ride && pos < w) { int y1 = (h - 8) / 2; box(pos, y1, 16, 8, 0); var f = Sprite; foreach (var r in SpriteRects(f[(pos + 20) / 2 % f.Length])) box(pos + (int)r[0], y1 + (int)r[1], (int)r[2], 1, Convert.ToInt32((string)r[3], 16)); }
        }
        public override string Script(string cls, int w, int h)
        {
            string c1 = "0x" + C1.TrimStart('#'), c2 = "0x" + C2.TrimStart('#'); int y0 = Y0(h); var xs = Xs(w); bool edge = Edge && !Tour && Back != "noir", time = Back == "pong" || Back == "code" || Back == "arc" || Back == "etoiles" || Back == "neige" || Mode == "arc"; var s = new StringBuilder(); Action<string> l = x => s.Append(x).Append('\n');
            l("# @name     " + Regex.Replace(Label, @"[^\w +'-]", "")); l("# @desc     Cree par MonHorloge"); l("# pendule: " + PackP()); l("class " + cls); bool mv = Move != "", ms = Tour || mv; l("  var d, v, q" + (Tour ? ", p" : "") + (ms ? ", m" : "") + (mv ? ", o" : "") + (Ride ? ", s" : "")); l("  def init()"); int tour = 2 * w + 2 * h - 4; if (ms) l("    self.m = 0"); if (mv) l("    self.o = [10, 10, 10, 10, 10, 10]"); if (Ride) l("    self.s = [" + string.Join(", ", Sprite.Select(f => "[" + string.Join(",", SpriteRects(f).Select(z => z[0] + "," + z[1] + "," + z[2] + "," + z[3])) + "]")) + "]"); if (Tour) l("    self.p = [" + string.Join(", ", Enumerable.Range(0, 12).Select(m => { var z = Point(m * tour / 12, w, h); return m * tour / 12 + "," + z[0] + "," + z[1]; })) + "]"); l("    self.q = -1"); l("    self.v = [0, 0, 0, 0, 0, 0]"); l("    self.d = [" + string.Join(", ", Enumerable.Range(0, 10).Select(i => "[" + string.Join(",", Rects(i)) + "]")) + (mv ? ", []" : "") + "]"); l("  end"); s.Append(ShowPart());
            if (!mv) { l("  def g(i, x, c, e)"); l("    var r = self.d[self.v[i]]"); l("    var k = 0"); l("    while k < size(r)"); l("      rect_fill(x + r[k] - e, " + y0 + " + r[k + 1] - e, r[k + 2] + 2 * e, r[k + 3] + 2 * e, c)"); l("      k += 4"); l("    end"); l("  end"); }
            else
            {
                // chiffre n, decale de h, dessine seulement entre les lignes a et b
                l("  def f(n, x, c, e, h, a, b)"); l("    var r = self.d[n]"); l("    var k = 0"); l("    while k < size(r)"); l("      var y = " + y0 + " + r[k + 1] - e + h"); l("      var z = y + r[k + 3] + 2 * e"); l("      if y < a"); l("        y = a"); l("      end"); l("      if z > b"); l("        z = b"); l("      end"); l("      if z > y"); l("        rect_fill(x + r[k] - e, y, r[k + 2] + 2 * e, z - y, c)"); l("      end"); l("      k += 4"); l("    end"); l("  end");
                l("  def g(i, x, c, e)"); l("    var v = self.v[i]"); l("    var o = self.o[i]"); l("    var k = now_ms() - self.m"); l("    if k < 0"); l("      k = 0"); l("    end");
                if (Ride) { l("    k = self.q % 10 * 1000 + k"); l("    k = k * 24 / 1000 - 17"); l("    if i < 4"); l("      if k + 8 < x"); l("        v = o"); l("      end"); l("    end"); l("    self.f(v, x, c, e, 0, -9, 99)"); }
                else
                {
                    l("    k = (k - i * 80) * 2"); l("    if o == v"); l("      k = 1000"); l("    end"); l("    if k >= 1000"); l("      self.f(v, x, c, e, 0, -9, 99)"); l("      return"); l("    end"); l("    if k <= 0"); l("      self.f(o, x, c, e, 0, -9, 99)"); l("      return"); l("    end");
                    if (Move == "volets") { l("    k = " + y0 + " + 8 * k / 1000"); l("    self.f(v, x, c, e, 0, -9, k)"); l("    self.f(o, x, c, e, 0, k, 99)"); l("    if e == 0"); l("      rect_fill(x, k, " + DW + ", 1, 0x606070)"); l("    end"); }
                    else { l(Move == "chute" ? "    k = 9 * k / 1000 * k / 1000" : "    k = 0 - 9 * k / 1000"); l("    self.f(o, x, c, e, k, -9, 99)"); l("    self.f(v, x, c, e, k " + (Move == "chute" ? "-" : "+") + " 9, -9, 99)"); }
                }
                l("  end");
            }
            l("  def draw()"); l("    clear()"); if (time) { l("    var t = now_ms()"); l("    if t < 0"); l("      t = 0 - t"); l("    end"); } if (Back != "noir" && Back != "anim") l("    var i = 0");
            if (Back == "arc") { l("    while i < " + w); l("      rect_fill(i, 0, 1, " + h + ", hsv((i * 360 / " + w + " + t / 30) % 360, 100, 35))"); l("      i += 1"); l("    end"); }
            if (Back == "etoiles") { l("    while i < 14"); l("      var c = (t / 300 + i * 3) % 7 < 2 ? 0xFFFFFF : 0x40406A"); l("      pixel((i * 13 + 5) % " + w + ", (i * 5 + i / 3) % " + h + ", c)"); l("      i += 1"); l("    end"); }
            if (Back == "neige") { l("    while i < 14"); l("      pixel((i * 11 + 3) % " + w + ", (t / (160 + i % 3 * 70) + i * 5) % " + h + ", 0xA0B4FF)"); l("      i += 1"); l("    end"); }
            if (Back == "pong") { l("    i = t / 60 % " + 2 * (w - 3)); l("    if i > " + (w - 3)); l("      i = " + 2 * (w - 3) + " - i"); l("    end"); l("    var pa = t / 110 % " + 2 * (h - 1)); l("    if pa > " + (h - 1)); l("      pa = " + 2 * (h - 1) + " - pa"); l("    end"); l("    var pj = pa - 1"); l("    if pj < 0"); l("      pj = 0"); l("    end"); l("    if pj > " + (h - 3)); l("      pj = " + (h - 3)); l("    end"); l("    rect_fill(0, pj, 1, 3, 0xFFFFFF)"); l("    rect_fill(" + (w - 1) + ", pj, 1, 3, 0xFFFFFF)"); l("    pixel(1 + i, pa, 0xFFD200)"); }
            if (Back == "code") { l("    while i < 11"); l("      var a = (t / (90 + i % 4 * 30) + i * 7) % " + (h + 6)); l("      var j = (i * 13 + 2) % " + w); l("      rect_fill(j, a - 3, 1, 3, 0x003C0A)"); l("      pixel(j, a, 0x00A028)"); l("      i += 1"); l("    end"); }
            if (Back == "anim") l("    icon(\"" + Anim + "\", " + AX + ", " + AY + ")");
            l("    if hour() < 0"); l("      return"); l("    end"); l("    if second() != self.q"); if (mv)
            {
                // ecran qui revient : les chiffres entrent en scene (10 = vide), sauf avec un vehicule
                var pad2 = "      "; if (Ride) { l("      if second() % 10 == 0"); pad2 = "        "; } l(pad2 + "var n = 0"); l(pad2 + "while n < 6"); l(pad2 + "  self.o[n] = self.v[n]"); l(pad2 + "  n += 1"); l(pad2 + "end"); if (Ride) l("      end");
                l("      if second() != (self.q + 1) % 60"); l("        self.q = -1"); l("      end");
            }
            if (mv) l("      var w = self.q"); l("      self.q = second()"); if (ms) l("      self.m = now_ms()"); l("      self.v[0] = hour() / 10"); l("      self.v[1] = hour() % 10"); l("      self.v[2] = minute() / 10"); l("      self.v[3] = minute() % 10"); l("      self.v[4] = second() / 10"); l("      self.v[5] = second() % 10"); if (mv) { l("      if w < 0"); l("        w = 0"); l("        while w < 6"); l("          self.o[w] = " + (Ride ? "self.v[w]" : "10")); l("          w += 1"); l("        end"); l("      end"); } l("    end");
            for (int pass = edge ? 0 : 1; pass < 2; pass++)
            {
                int g = 1 - pass; for (int i = 0; i < xs.Length; i++) l("    self.g(" + i + ", " + xs[i] + ", " + (pass == 0 ? "0" : Mode == "arc" ? "hsv((t / 20 + " + i * 40 + ") % 360, 100, 100)" : Mode == "deux" && i > 1 ? c2 : c1) + ", " + g + ")");
                var pad = "    "; if (Blink) { l("    if self.q % 2 == 0"); pad = "      "; } foreach (var x in Colons(w)) foreach (var y in DH == 5 ? new[] { 1, 3 } : new[] { 2, 4 }) l(pad + "rect_fill(" + (x - g) + ", " + (y0 + y - g) + ", " + (1 + 2 * g) + ", " + (1 + 2 * g) + ", " + (pass == 0 ? "0" : c1) + ")"); if (Blink) l("    end");
            }
            if (Bar == "secondes") { l("    if self.q > 1"); l("      rect_fill(0, " + (h - 1) + ", self.q * " + w + " / 59, 1, " + c2 + ")"); l("    end"); }
            if (Tour)
            {
                int c = Col(C2), a = w - w / 2; string mid = "0x" + Dim(c, 45).ToString("X6"), low = "0x" + Glow(c, 250).ToString("X6"); Func<string, string> glow = v => string.Join(" + ", new[] { (c >> 16) + " * " + v + " / 1000 * 65536", (c >> 8 & 255) + " * " + v + " / 1000 * 256", (c & 255) + " * " + v + " / 1000" });
                // le point de tete s'allume peu a peu : e = sa lumiere, de 0 a 999
                l("    var e = now_ms() - self.m"); l("    if e < 0"); l("      e = 0"); l("    end"); l("    if e > 999"); l("      e = 999"); l("    end"); l("    e = (self.q * 1000 + e) * " + tour + " / 60"); l("    var n = e / 1000"); l("    e = e % 1000");
                l("    var x = " + w / 2 + " + n"); l("    var y = 0"); Action<int, string, string> corner = (at, hx, hy) => { l("    if n >= " + at); l("      x = " + hx); l("      y = " + hy); l("    end"); };
                corner(a, (w - 1).ToString(), "n - " + (a - 1)); corner(a + h - 1, (w - 2 + a + h - 1) + " - n", (h - 1).ToString()); corner(a + h + w - 2, "0", (h - 2 + a + h + w - 2) + " - n"); corner(a + 2 * h + w - 3, "n - " + (a + 2 * h + w - 4), "0");
                l("    var u = e * 45 / 100"); l("    var b = " + glow("u")); l("    pixel(x, y, b)"); l("    u = 250 + e * 3 / 4"); l("    b = " + glow("u")); l("    var k = n"); int from = 0;
                Action<int, string> side = (len, box) => { l("    k = n - " + from); l("    if k > " + len); l("      k = " + len); l("    end"); l("    if k > 0"); l("      rect_fill(" + box + ", " + mid + ")"); l("    end"); from += len; };
                side(a, w / 2 + ", 0, k, 1"); side(h - 1, (w - 1) + ", 1, 1, k"); side(w - 1, (w - 1) + " - k, " + (h - 1) + ", k, 1"); side(h - 1, "0, " + (h - 1) + " - k, 1, k"); side(w / 2 - 1, "1, 0, k, 1");
                l("    var m = 0"); l("    while m < 36"); l("      var c = self.p[m] < n ? " + c2 + " : " + low); l("      if self.p[m] == n"); l("        c = b"); l("      end"); l("      pixel(self.p[m + 1], self.p[m + 2], c)"); l("      m += 3"); l("    end");
            }
            if (Bar == "jours") { l("    var j = 0"); l("    while j < 7"); l("      var c = j == (weekday() + 6) % 7 ? " + c2 + " : 0x303038"); l("      rect_fill(" + (w - 27) / 2 + " + j * 4, " + (h - 1) + ", 3, 1, c)"); l("      j += 1"); l("    end"); }
            if (Ride)
            {
                int y1 = (h - 8) / 2; l("    var z = now_ms() - self.m"); l("    if z < 0"); l("      z = 0"); l("    end"); l("    z = (self.q % 10 * 1000 + z) * 24 / 1000 - 17"); l("    if z < " + w); l("      rect_fill(z, " + y1 + ", 16, 8, 0)"); l("      var r = self.s[(z + 20) / 2 % " + Sprite.Length + "]"); l("      var a = 0"); l("      while a < size(r)"); l("        rect_fill(z + r[a], " + y1 + " + r[a + 1], r[a + 2], 1, r[a + 3])"); l("        a += 4"); l("      end"); l("    end");
            }
            l("  end"); l("end"); l("return " + cls + "()"); return s.ToString();
        }
        public static readonly string[] Titles = { "Barre des secondes", "Jours de la semaine", "Rouge et orange", "Ciel étoilé", "Fond arc-en-ciel", "Neige et secondes", "Secondes tout autour", "Chiffres qui coulissent", "Panneau à volets", "Chiffres qui tombent", "Une F1 passe", "Un cheval passe", "Partie de Pong", "Pluie de code" };
        public static readonly Pendule[] Models = {
            new Pendule { Style = "gras", C1 = "#FFFFFF", C2 = "#FF3CB4", Mode = "deux", Bar = "secondes" }, new Pendule { Style = "grand", Mode = "arc", Bar = "jours", C2 = "#FFD200", C1 = "#FFFFFF" },
            new Pendule { Style = "carre", C1 = "#FF0000", C2 = "#FF7000", Bar = "secondes" }, new Pendule { Style = "grand", Back = "etoiles", C1 = "#FFD200" }, new Pendule { Style = "gras", Back = "arc", C1 = "#FFFFFF" }, new Pendule { Style = "fin", Secs = true, Back = "neige", C1 = "#00D2FF", Blink = false }, new Pendule { Style = "fin", Bar = "tour", C1 = "#FF0000", C2 = "#FF0000" },
            new Pendule { Style = "gras", Move = "coulisse", C1 = "#00D2FF" }, new Pendule { Style = "carre", Move = "volets", C1 = "#FFD200" }, new Pendule { Style = "grand", Move = "chute", Mode = "arc", C1 = "#FFFFFF" }, new Pendule { Style = "gras", Move = "voiture", C1 = "#FFFFFF" }, new Pendule { Style = "gras", Move = "cheval", C1 = "#FF3CB4" }, new Pendule { Style = "fin", Back = "pong", C1 = "#00C850" }, new Pendule { Style = "grand", Back = "code", C1 = "#FFFFFF" } };
    }

    public partial class Main
    {
        static bool IsPendule(string n) { return Regex.IsMatch(n, "^MaPendule[1-3]$"); }
        async Task EditPendule(string name, Pendule p = null)
        {
            int my = ++nav; Top(); Say("", false); playing.Clear(); extraTick = null; page.Content = M(T("Chargement…", 14, false, "#5A6275"), 4, 8, 0, 0); int w = clock.W, h = clock.H;
            if (p == null) { p = name == null ? Pendule.Models[0].Copy() : await ReadEcran(name) as Pendule; if (p == null) throw new ClockException("Cette horloge n'a pas été créée par cette appli.", 0); }
            var files = (await IconFiles()).Where(f => f.Item1.ToLower().EndsWith(".gif") && f.Item2 <= Safe).ToList(); if (my != nav) return; Anim bg = null; Func<bool, Visibility> si = v => v ? Visibility.Visible : Visibility.Collapsed;
            var led = new Leds(10) { Width = Math.Min(320, w * 10), HorizontalAlignment = HorizontalAlignment.Left }; led.Show(new int[w * h], w, h); Action vis = null; FrameworkElement shapes = null, place = null;
            Func<string, string[], string, Action<string>, UIElement> choice = (g, l, cur, set) => { var r = new WrapPanel(); foreach (var x in l) { var k = x.Split('|'); var b = new RadioButton { Content = k[1], GroupName = g, IsChecked = k[0] == cur, Style = (Style)Resources["Tab"], FontSize = 14, Margin = new Thickness(0, 0, 4, 4) }; b.Checked += (o, e) => { set(k[0]); if (vis != null) vis(); }; r.Children.Add(b); } return r; };
            var models = new WrapPanel(); var mini = new List<Tuple<Leds, Pendule>>(); foreach (var x in Pendule.Models) { var q = x; var v = new Leds(4) { Width = 128 }; v.Show(new int[w * h], w, h); mini.Add(Tuple.Create(v, q)); var title = Pendule.Titles[mini.Count - 1]; var b = new Button { Content = v, Padding = new Thickness(4), Margin = new Thickness(0, 0, 0, 2) }; System.Windows.Automation.AutomationProperties.SetName(b, "Modèle " + title); var cap = T(title, 12, false, "#5A6275"); cap.HorizontalAlignment = HorizontalAlignment.Center; b.Click += async (o, e) => { var c = q.Copy(); c.From = p.From; c.To = p.To; c.Days = p.Days; await Try(() => EditPendule(name, c)); }; models.Children.Add(M(Col(b, cap), 0, 0, 8, 10)); }
            var col1 = Colors_(p.C1, c => { p.C1 = c; return Task.FromResult(0); }); var col2 = Colors_(p.C2, c => { p.C2 = c; return Task.FromResult(0); }); var secs = Switch("Afficher les secondes", p.Secs, v => { p.Secs = v; return Task.FromResult(0); }); var blink = Switch("Les deux points clignotent", p.Blink, v => { p.Blink = v; return Task.FromResult(0); });
            var edge = Switch("Contour noir autour des chiffres", p.Edge, v => { p.Edge = v; return Task.FromResult(0); }); var l1 = Line("Couleur", col1.Item1); var l2 = Line("Deuxième couleur", col2.Item1); var tiles = new WrapPanel(); var none = T("", 13, false, "#5A6275"); var anims = M(Col(tiles, none, M(Row(Btn("Dessiner un fond…", false, () => Draw(null))), 0, 6, 0, 0)), 0, 10, 0, 0);
            vis = () => { bool ring = p.Bar == "tour"; secs.Visibility = si(ring || p.Style == "fin"); if (shapes != null) shapes.Visibility = place.Visibility = si(!ring); l1.Visibility = Visibility.Visible; l2.Visibility = si(p.Mode == "deux" || p.Bar != "rien"); anims.Visibility = si(p.Back == "anim"); edge.Visibility = si(p.Back != "noir" && !ring); };
            shapes = M((FrameworkElement)choice("chiffres", new[] { "fin|Petits", "grand|Grands", "carre|Carrés", "gras|Épais" }, p.Style, v => p.Style = v), 0, 8, 0, 0); place = M((FrameworkElement)choice("pos", new[] { "gauche|À gauche", "centre|Au centre", "droite|À droite" }, p.Pos, v => p.Pos = v), 0, 6, 0, 8); vis();
            var hide = new CheckBox { Content = "Masquer l'écran « Heure » habituel", IsChecked = true, Style = (Style)Resources["Switch"], Margin = new Thickness(0, 10, 0, 0), Visibility = si(name == null) };
            var save = Btn(name == null ? "Mettre sur l'horloge" : "Enregistrer", true, async () =>
            {
                if (p.Back == "anim" && p.Anim == "") throw new ClockException("Choisis d'abord l'animation du fond.", 0); var n = name; var apps = J.A(await clock.Get("/api/v1/apps")); if (n == null) { n = Enumerable.Range(1, 3).Select(i => "MaPendule" + i).FirstOrDefault(x => !apps.Any(a => J.S(a, "name") == x)); if (n == null) throw new ClockException("Il y a déjà 3 horloges personnalisées. Supprimes-en une d'abord.", 0); }
                var r = J.Parse(Encoding.UTF8.GetString(await clock.Send("PUT", "/api/v1/apps/script/" + n, Encoding.UTF8.GetBytes(p.Script(n, w, h)), "text/plain", 20000))); var er = J.Get(r, "error"); if (er != null) throw new ClockException("L'horloge n'a pas accepté ce modèle : " + J.Str(er), 0);
                if (name == null && hide.IsChecked == true && apps.Any(a => J.S(a, "name") == "Time" && J.B(a, "enabled"))) await clock.Json("PUT", "/api/v1/apps/Time/enabled", false);
                Say("Presque fini…", false); await Task.Delay(1000); try { await clock.Json("PUT", "/api/v1/apps/active", new Dictionary<string, object> { { "name", n } }); } catch (ClockException) { } tab = "Écrans"; await ShowClock(); Say("Ton horloge personnalisée est en place.", false);
            });
            var del = Btn("Supprimer cette horloge", false, async () => { if (!Dialog("Supprimer cette horloge ?", "Pense à réactiver l'écran « Heure » si tu l'avais masqué.", "Supprimer", "Garder")) return; await clock.Send("DELETE", "/api/v1/apps/" + name, null, null, 10000); await LoadTab(); Say("Horloge supprimée.", false); }); del.Visibility = si(name != null);
            var home = Row(Btn("◀  Retour aux écrans", false, () => { tab = "Écrans"; return ShowClock(); })); var right = Col(save, del); del.Margin = new Thickness(0, 8, 0, 0); var bar = M(Card(Split(led, right)), 0, 12, 0, 8);
            page.Content = Col(home, bar,
                Card(Col(T("Partir d'un modèle", 16, true, null), M(T("Volets, chiffres qui tombent ou qui coulissent : regarde quelques secondes, l'aperçu change d'heure pour te montrer le mouvement.", 13, false, "#5A6275"), 0, 2, 0, 0), M(models, 0, 8, 0, 0), hide)),
                Card(Col(T("Les chiffres", 16, true, null), shapes, place, M(secs, 0, 6, 0, 0), M(blink, 0, 6, 0, 0), Line("Couleurs", choice("mode", new[] { "unie|Une seule", "deux|Heures et minutes", "arc|Arc-en-ciel" }, p.Mode, v => p.Mode = v)), l1, l2, Line("Quand l'heure change", choice("change", Pendule.Moves, p.Move, v => p.Move = v)), M(T("L'aperçu accélère le temps pour montrer le mouvement. La F1 et le cheval passent toutes les 10 secondes.", 13, false, "#5A6275"), 0, 6, 0, 0))),
                Card(Col(T("Le fond", 16, true, null), M((FrameworkElement)choice("fond", new[] { "noir|Noir", "etoiles|Étoiles", "neige|Neige", "pong|Partie de Pong", "code|Pluie de code", "arc|Arc-en-ciel", "anim|Une de mes animations" }, p.Back, v => p.Back = v), 0, 8, 0, 0), anims, M(edge, 0, 10, 0, 0), Line("Autour de l'heure", choice("bas", new[] { "rien|Rien", "tour|Secondes tout autour", "secondes|Secondes en bas", "jours|Jour de la semaine" }, p.Bar, v => p.Bar = v))))); Stick(home, bar);
            extraTick = () =>
            {
                if (my != nav) { extraTick = null; return; } int t = (int)((DateTime.Now - t0).TotalMilliseconds % 100000000); foreach (var m in mini) { var q = new int[w * h]; m.Item2.Render(q, w, h, m.Item2.Demo(DateTime.Now), t, null); m.Item1.Show(q, w, h); }
                var px = new int[w * h]; p.Render(px, w, h, p.Demo(DateTime.Now), t, bg); led.Show(px, w, h);
            };
            var tb = new List<Button>(); foreach (var f in files)
            {
                try
                {
                    var a = await GetAnim(f.Item1); if (my != nav) return; if (a.OffX > 0) continue; var id = Clean(f.Item1); if (Regex.IsMatch(id, "[\"\\\\]")) continue; var v = new Leds(4) { Width = 128 }; v.Show(a.Frames[0], w, h); playing.Add(Tuple.Create(v, a)); if (id == p.Anim) bg = a;
                    var b = new Button { Content = v, Padding = new Thickness(4), Margin = new Thickness(0, 0, 8, 8), ToolTip = id }; System.Windows.Automation.AutomationProperties.SetName(b, "Fond " + id); if (id == p.Anim) b.Background = B("#4668F2"); b.Click += (o, e) => { p.Anim = id; p.AX = a.OffX; p.AY = a.OffY; bg = a; foreach (var z in tb) z.ClearValue(Control.BackgroundProperty); b.Background = B("#4668F2"); }; tb.Add(b); tiles.Children.Add(b);
                }
                catch (ClockException) { }
            }
            none.Text = tb.Count == 0 ? "Aucune animation plein écran sur l'horloge pour l'instant." : "";
        }
    }
}
