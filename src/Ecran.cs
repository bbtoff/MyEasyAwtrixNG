// Ecrans composes : une icone a gauche ou a droite, et une information a cote
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace MonHorloge
{
    public class Ecran
    {
        public static readonly string[][] Infos = { new[] { "heure", "L'heure" }, new[] { "jour", "Le jour (JEU 24)" }, new[] { "date", "La date (24/12)" }, new[] { "temp", "La température de la pièce" }, new[] { "hum", "L'humidité de la pièce" }, new[] { "bat", "La batterie" }, new[] { "compte", "Compte à rebours jusqu'à une date (anniversaire, Noël…)" }, new[] { "texte", "Un texte à toi" }, new[] { "quot", "Compte à rebours chaque jour (goûter, école…)" }, new[] { "minut", "Un minuteur (bouton du milieu)" }, new[] { "depuis", "Le nombre de jours depuis une date" }, new[] { "meteo", "La température dehors" } };
        static readonly Dictionary<string, string> Short = new Dictionary<string, string> { { "heure", "Heure" }, { "jour", "Jour" }, { "date", "Date" }, { "temp", "Température" }, { "hum", "Humidité" }, { "bat", "Batterie" }, { "compte", "Compte à rebours" }, { "texte", "Texte" }, { "quot", "Chaque jour" }, { "minut", "Minuteur" }, { "depuis", "Jours depuis" }, { "meteo", "Météo" } };
        public int Hour = -1, Min, Minutes = 5, Year = DateTime.Now.Year; public string City = "", Lat = "", Lon = "", End = ""; public double? Now; public int From = -1, To; public string Days = "1111111";   // Hour = -1 : compte en jours seulement
        string EndText { get { return End.Trim() != "" ? End.Trim() : Info == "compte" ? "JOUR J" : Info == "quot" ? "C'EST L'HEURE" : "FINI !"; } }
        public string Info = "heure", Icon = "", Color = "#FFFFFF", Text = ""; public bool Right; public int Day = 25, Month = 12, IW = 8, IH = 8;
        public virtual string Label { get { return (Short.ContainsKey(Info) ? Short[Info] : "Écran") + " + " + Regex.Replace(Icon, @"-\d+$", ""); } }
        static string Q(string s) { return "\"" + Regex.Replace(s, @"[\x00-\x1f]+", " ").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
        string Pack() { return Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n", Info, Icon, Right ? "1" : "0", Color, Day, Month, IW, IH, One(Text), Hour, Min, Minutes, One(City), Lat, Lon, One(End), Year, From, To, Days))); }
        static string One(string x) { return Regex.Replace(x, @"[\r\n]+", " "); }
        public static Ecran Parse(string script)
        {
            var m = Regex.Match(script, @"^# ecran: ([A-Za-z0-9+/=]+)", RegexOptions.Multiline); if (!m.Success) return null;
            try { var p = Encoding.UTF8.GetString(Convert.FromBase64String(m.Groups[1].Value)).Split('\n'); var e = new Ecran { Info = p[0], Icon = p[1], Right = p[2] == "1", Color = p[3], Day = int.Parse(p[4]), Month = int.Parse(p[5]), IW = int.Parse(p[6]), IH = int.Parse(p[7]), Text = p[8] }; if (p.Length > 16) { e.Hour = int.Parse(p[9]); e.Min = int.Parse(p[10]); e.Minutes = int.Parse(p[11]); e.City = p[12]; e.Lat = p[13]; e.Lon = p[14]; e.End = p[15]; e.Year = int.Parse(p[16]); } if (p.Length > 19) { e.From = int.Parse(p[17]); e.To = int.Parse(p[18]); if (Regex.IsMatch(p[19], "^[01]{7}$")) e.Days = p[19]; } return e; } catch { return null; }
        }
        public void Place(int w, int h, out int ix, out int iy, out int tx, out int tw, out int ty) { ix = Right ? w - IW : 0; iy = Math.Max(0, (h - IH) / 2); tx = Right ? 0 : IW + 1; tw = w - IW - 1; ty = h / 2 + 2; }
        public virtual string Script(string cls, int w, int h)
        {
            int ix, iy, tx, tw, ty; Place(w, h, out ix, out iy, out tx, out tw, out ty); string body;
            if (Info == "texte") body = "self.s = " + Q(Text);
            else if (Info == "temp") body = "var t = sensor.temperature()\n    self.s = t == nil ? \"--\" : str(round(t)) + \"°C\"";
            else if (Info == "hum") body = "var t = sensor.humidity()\n    self.s = t == nil ? \"--\" : str(round(t)) + \"%\"";
            else if (Info == "bat") body = "var t = sensor.battery()\n    self.s = t == nil ? \"--\" : str(t) + \"%\"";
            else if (Info == "minut") body = "if self.fin == nil\n      self.s = \"" + Minutes + ":00\"\n      return\n    end\n    var r = (self.fin - now_ms() + 999) / 1000\n    if r <= 0\n      self.fin = nil\n      self.s = \"0:00\"\n      notify({\"text\": " + Q(EndText) + ", \"textColor\": 0x" + Color.TrimStart('#') + ", \"sound\": {\"rtttl\": \"fini:d=8,o=6,b=160:c,e,g,p,c,e,g\"}})\n      return\n    end\n    if r <= 10 && !self.near\n      self.near = true\n      rotation.show()\n    end\n    self.s = self.left(r)";
            else if (Info == "meteo") body = "if self.n > 0\n      self.n -= 1\n      return\n    end\n    self.n = 900\n    http.get(\"https://api.open-meteo.com/v1/forecast?current=temperature_2m&latitude=" + Lat + "&longitude=" + Lon + "\", / b, st -> self.got(b))";
            else
            {
                string next = "    var a = self.num_day(year(), month(), day())\n    var b = self.num_day(year(), " + Month + ", " + Day + ")\n    if b < a\n      b = self.num_day(year() + 1, " + Month + ", " + Day + ")\n    end\n", now = "(hour() * 3600 + minute() * 60 + second())";
                body = "if hour() < 0\n      return\n    end\n" + (Info == "heure" ? "    self.s = format(\"%02d:%02d\", hour(), minute())" : Info == "date" ? "    self.s = format(\"%02d/%02d\", day(), month())" : Info == "jour" ? "    self.s = self.names[weekday()] + \" \" + str(day())"
                    : Info == "depuis" ? "    var n = self.num_day(year(), month(), day()) - self.num_day(" + Year + ", " + Month + ", " + Day + ")\n    self.s = str(n) + \" J\""
                    : Info == "quot" ? "    var r = " + (Hour * 3600 + Min * 60) + " - " + now + "\n    if r <= 0\n      r += 86400\n    end\n    self.s = r > 86100 ? " + Q(EndText) + " : self.left(r)"
                    : Hour < 0 ? next + "    self.s = a == b ? " + Q(EndText) + " : \"J-\" + str(b - a)"
                    : next + "    var r = (b - a) * 86400 + " + (Hour * 3600 + Min * 60) + " - " + now + "\n    if r <= 0\n      self.s = " + Q(EndText) + "\n    elif r >= 86400\n      self.s = \"J-\" + str(b - a)\n    else\n      self.s = self.left(r)\n    end");
            }
            bool tick = Info == "quot" || Info == "minut" || Info == "compte" && Hour >= 0; var vars = "s, opts" + (Info == "jour" ? ", names" : "") + (tick ? ", q" : "") + (Info == "minut" ? ", fin, near" : "") + (Info == "meteo" ? ", n" : "");
            return ("# @name     " + Regex.Replace(Label, @"[^\w +'-]", "") + "\n# @desc     Cree par MonHorloge\n# ecran: " + Pack() + "\n" + (Info == "meteo" ? "import json\n" : "") + "class " + cls + "\n  var " + vars + "\n  def init()\n    self.s = \"" + (Info == "meteo" ? "--" : "") + "\"\n    self.opts = " + (Info == "texte" ? "{\"repeat\": 1}" : "{}") + "\n"
                + (Info == "jour" ? "    self.names = [\"DIM\", \"LUN\", \"MAR\", \"MER\", \"JEU\", \"VEN\", \"SAM\"]\n" : "") + (tick ? "    self.q = -1\n" : "") + (Info == "minut" ? "    self.fin = nil\n    self.near = false\n" : "") + (Info == "meteo" ? "    self.n = 0\n" : "") + "  end\n"
                + (Info == "compte" || Info == "depuis" ? "  def num_day(y, m, d)\n    var a = (14 - m) / 12\n    var b = y + 4800 - a\n    var c = m + 12 * a - 3\n    return d + (153 * c + 2) / 5 + 365 * b + b / 4 - b / 100 + b / 400\n  end\n" : "")
                + (tick ? "  def left(r)\n    if r >= 3600\n      return format(\"%dh%02d\", r / 3600, r % 3600 / 60)\n    end\n    return format(\"%d:%02d\", r / 60, r % 60)\n  end\n" : "")
                + (Info == "minut" ? "  def on_button(btn)\n    if btn != \"select\"\n      return false\n    end\n    self.fin = self.fin == nil ? now_ms() + " + Minutes * 60000 + " : nil\n    self.near = false\n    self.loop()\n    return true\n  end\n  def duration()\n    return self.fin == nil ? 0 : self.fin - now_ms() + 1000\n  end\n" : "")
                + (Info == "meteo" ? "  def got(body)\n    if body == nil\n      self.n = 15\n      return\n    end\n    var j = json.load(body)\n    if !isinstance(j, map)\n      return\n    end\n    var c = j.find(\"current\")\n    if !isinstance(c, map)\n      return\n    end\n    var t = c.find(\"temperature_2m\")\n    if t != nil\n      self.s = str(round(t)) + \"°C\"\n    end\n  end\n" : "")
                + ShowPart()
                + "  def loop()\n    " + body + "\n  end\n  def on_show()\n    self.loop()\n  end\n  def draw()\n" + (tick ? "    if second() != self.q\n      self.q = second()\n      self.loop()\n    end\n" : "") + "    clear()\n    icon(" + Q(Icon) + ", " + ix + ", " + iy + ")\n    scroll_text(" + tx + ", " + ty + ", " + tw + ", self.s, 0x" + Color.TrimStart('#') + ", self.opts)\n  end\nend\nreturn " + cls + "()\n");
        }
        protected string ShowPart() { return (From >= 0 ? "  def should_show()\n    if hour() < 0\n      return true\n    end\n    var t = hour() * 60 + minute()\n    var w = weekday()\n    var d = \"" + Days + "\"\n    return " + (From < To ? "d[w] == \"1\" && t >= " + From + " && t < " + To : "d[w] == \"1\" && t >= " + From + " || d[(w + 6) % 7] == \"1\" && t < " + To) + "\n  end\n" : ""); }
        static string Left(int r) { return r >= 3600 ? r / 3600 + "h" + (r % 3600 / 60).ToString("00") : r / 60 + ":" + (r % 60).ToString("00"); }
        // Cherche une ville et sa temperature (Open-Meteo, sans compte) ; position arrondie
        public async Task<string> Locate(string q)
        {
            try
            {
                var c = J.A(J.Get(J.Parse(await Hub.http.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=1&language=fr&name=" + Uri.EscapeDataString(q))), "results")).FirstOrDefault(); if (c == null) return null; var inv = System.Globalization.CultureInfo.InvariantCulture;
                City = q; Lat = J.N(c, "latitude", 0).ToString("0.00", inv); Lon = J.N(c, "longitude", 0).ToString("0.00", inv); Now = J.N(J.Get(J.Parse(await Hub.http.GetStringAsync("https://api.open-meteo.com/v1/forecast?current=temperature_2m&latitude=" + Lat + "&longitude=" + Lon)), "current"), "temperature_2m", 0);
                return J.S(c, "name") + (J.S(c, "admin1") == "" ? "" : ", " + J.S(c, "admin1")) + " (" + J.S(c, "country") + ")";
            }
            catch (System.Net.Http.HttpRequestException) { throw new ClockException("La météo ne répond pas. Vérifie la connexion internet.", 0); }
        }
        // Valeur montree dans l'apercu (temperature et humidite : exemples)
        public string Sample()
        {
            var n = DateTime.Now; if (Info == "heure") return n.ToString("HH:mm"); if (Info == "date") return n.ToString("dd'/'MM"); if (Info == "jour") return new[] { "DIM", "LUN", "MAR", "MER", "JEU", "VEN", "SAM" }[(int)n.DayOfWeek] + " " + n.Day; if (Info == "temp") return "21°C"; if (Info == "hum") return "45%"; if (Info == "bat") return "87%"; if (Info == "texte") return Text; if (Info == "meteo") return Now == null ? "--" : Math.Round(Now.Value) + "°C"; if (Info == "minut") return Minutes + ":00";
            if (Info == "depuis") return Day > DateTime.DaysInMonth(Year, Month) ? "--" : (n.Date - new DateTime(Year, Month, Day)).Days + " J"; int sec = (int)n.TimeOfDay.TotalSeconds, at = Hour * 3600 + Min * 60; if (Info == "quot") { int q = at - sec; if (q <= 0) q += 86400; return q > 86100 ? EndText : Left(q); }
            int y = n.Year; var t = new DateTime(y, Month, Math.Min(Day, DateTime.DaysInMonth(y, Month))); if (t < n.Date) { y++; t = new DateTime(y, Month, Math.Min(Day, DateTime.DaysInMonth(y, Month))); } int k = (t - n.Date).Days; if (Hour >= 0) { int q = k * 86400 + at - sec; return q <= 0 ? EndText : q >= 86400 ? "J-" + k : Left(q); } return k == 0 ? EndText : "J-" + k;
        }
        const string Font = "0:75557 1:26227 2:71747 3:71717 4:55711 5:74717 6:74757 7:71111 8:75757 9:75717 A:25755 B:65656 C:34443 D:65556 E:74647 F:74644 G:34553 H:55755 I:72227 J:11152 K:55655 L:44447 M:57755 N:65555 O:25552 P:65644 Q:25563 R:65655 S:34216 T:72222 U:55557 V:55522 W:55775 X:55255 Y:55222 Z:71247 -:00700 %:51245 /:11244 +:02720 ?:71202"; const string Thin = ".:00001 !:11101 ':11000 ::01010";
        static readonly Dictionary<char, int[]> glyphs = Font.Split(' ').Select(x => new { c = x[0], w = 3, r = x.Substring(2) }).Concat(Thin.Split(' ').Select(x => new { c = x[0], w = 1, r = x.Substring(2) })).ToDictionary(x => x.c, x => new[] { x.w }.Concat(x.r.Select(k => k - '0')).ToArray());
        public static void Write(int[] px, int w, int h, int x0, int tw, int baseline, string s, int color, double t)
        {
            s = Regex.Replace(s.Normalize(NormalizationForm.FormD), @"\p{Mn}", "").ToUpperInvariant(); var on = new List<bool[]>();
            foreach (var c in s) { int[] g; if (c == '°') g = new[] { 2, 3, 3, 0, 0, 0 }; else if (!glyphs.TryGetValue(c, out g)) { on.Add(new bool[5]); on.Add(new bool[5]); continue; } for (int x = 0; x < g[0]; x++) on.Add(Enumerable.Range(1, 5).Select(r => (g[r] >> (g[0] - 1 - x) & 1) == 1).ToArray()); on.Add(new bool[5]); }
            int n = on.Count - 1, off = n <= tw ? (tw - n) / 2 : tw - (int)(t * 12) % (n + tw); for (int i = 0; i < n; i++) { int x = off + i; if (x < 0 || x >= tw) continue; for (int r = 0; r < 5; r++) { int y = baseline - 5 + r; if (on[i][r] && y >= 0 && y < h) px[y * w + x0 + x] = color; } }
        }
    }

    public partial class Main
    {
        static bool IsEcran(string n) { return Regex.IsMatch(n, "^MonEcran[1-6]$"); }
        class Pick { public string Id; public byte[] Data; public Anim A; }
        async Task<Ecran> ReadEcran(string n) { var s = Encoding.UTF8.GetString(await clock.Send("GET", "/api/v1/apps/script/" + n, null, null, 8000)); return Pendule.Read(s) ?? Ecran.Parse(s); }
        // name = null : nouvel ecran
        async Task EditEcran(string name)
        {
            int my = ++nav; Top(); playing.Clear(); extraTick = null; page.Content = M(T("Chargement…", 14, false, "#5A6275"), 4, 8, 0, 0); int w = clock.W, h = clock.H;
            var e = new Ecran(); if (name != null) { e = await ReadEcran(name); if (e == null) throw new ClockException("Cet écran n'a pas été créé par cette appli.", 0); }
            Pick pick = null; var chosen = T("Aucune icône choisie", 13, false, "#5A6275");
            Action<Pick> choose = p => { pick = p; e.Icon = p.Id; e.IW = p.A.W; e.IH = p.A.H; chosen.Text = "Icône choisie : " + p.Id; };
            var icons = IconChoice(my, name == null ? null : e.Icon, choose);
            var left = new RadioButton { Content = "À gauche", GroupName = "cote", IsChecked = !e.Right, Margin = new Thickness(0, 0, 18, 0) }; var right = new RadioButton { Content = "À droite", GroupName = "cote", IsChecked = e.Right }; left.Checked += (o, a) => e.Right = false; right.Checked += (o, a) => e.Right = true;
            var txt = new TextBox { Width = 380, HorizontalAlignment = HorizontalAlignment.Left, MaxLength = 120, Text = e.Text }; txt.TextChanged += (o, a) => e.Text = txt.Text; var tx = M(Col(T("Ton texte (il défile s'il est long)", 14, false, null), txt), 0, 10, 0, 0);
            var months = new[] { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" }; var dd = new ComboBox { Width = 80, ItemsSource = Enumerable.Range(1, 31).ToList(), SelectedItem = e.Day }; var mm = new ComboBox { Width = 150, ItemsSource = months, SelectedIndex = e.Month - 1, Margin = new Thickness(8, 0, 0, 0) };
            dd.SelectionChanged += (o, a) => e.Day = (int)dd.SelectedItem; mm.SelectionChanged += (o, a) => e.Month = mm.SelectedIndex + 1; var yy = new TextBox { Width = 80, MaxLength = 4, Text = e.Year.ToString(), Margin = new Thickness(8, 0, 0, 0) }; yy.TextChanged += (o, a) => { int v; if (int.TryParse(yy.Text, out v) && v >= 1900 && v <= 2100) e.Year = v; }; System.Windows.Automation.AutomationProperties.SetName(yy, "Année");
            var dl = T("", 14, false, null); var dt = M(Col(dl, Row(dd, mm, yy)), 0, 10, 0, 0); var hh = new ComboBox { Width = 80, ItemsSource = Enumerable.Range(0, 24).ToList(), SelectedItem = Math.Max(0, e.Hour) }; var mi = new ComboBox { Width = 80, ItemsSource = Enumerable.Range(0, 60).ToList(), SelectedItem = e.Min }; mi.SelectionChanged += (o, a) => e.Min = (int)mi.SelectedItem; var exact = new CheckBox { Content = "Compter aussi les heures et les minutes", IsChecked = e.Hour >= 0, Style = (Style)Resources["Switch"], Margin = new Thickness(0, 10, 0, 0) };
            var hr = M(Row(hh, M(T("h", 14, false, null), 6, 0, 6, 0), mi), 0, 10, 0, 0); var end = new TextBox { Width = 380, HorizontalAlignment = HorizontalAlignment.Left, MaxLength = 60, Text = e.End }; end.TextChanged += (o, a) => e.End = end.Text; var en = M(Col(T("Message quand c'est le moment (facultatif)", 14, false, null), end), 0, 10, 0, 0);
            var mn = new ComboBox { Width = 100, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = new[] { 1, 2, 3, 5, 10, 15, 20, 30, 45, 60 }, SelectedItem = e.Minutes }; mn.SelectionChanged += (o, a) => e.Minutes = (int)mn.SelectedItem; var mt = M(Col(T("Durée en minutes", 14, false, null), mn, M(T("Quand l'écran est affiché, le bouton du milieu lance ou remet à zéro. À la fin, l'horloge sonne et affiche le message.", 13, false, "#5A6275"), 0, 6, 0, 0)), 0, 10, 0, 0);
            var ct = new TextBox { Width = 260, Text = e.City }; var cs = T("La ville sert seulement à demander la température à Open-Meteo.", 13, false, "#5A6275"); Func<Task> locate = async () => { var q = ct.Text.Trim(); if (q == "") throw new ClockException("Écris d'abord le nom de la ville.", 0); var f = await e.Locate(q); if (f == null) throw new ClockException("Ville introuvable. Essaie le nom d'une ville plus grande à côté.", 0); cs.Text = "Trouvée : " + f; }; ct.KeyDown += async (o, a) => { if (a.Key == Key.Enter) await Try(locate); };
            var cy = M(Col(T("Ville", 14, false, null), Row(ct, M(Btn("Trouver", false, locate), 8, 0, 0, 0)), M(cs, 0, 6, 0, 0)), 0, 10, 0, 0);
            var what = new ComboBox { Width = 380, HorizontalAlignment = HorizontalAlignment.Left }; foreach (var x in Ecran.Infos) what.Items.Add(new ComboBoxItem { Content = x[1], Tag = x[0], IsSelected = x[0] == e.Info }); System.Windows.Automation.AutomationProperties.SetName(what, "Information"); Func<bool, Visibility> si = v => v ? Visibility.Visible : Visibility.Collapsed;
            Action vis = () => { bool c = e.Info == "compte", j = e.Info == "quot"; if (j && e.Hour < 0) { e.Hour = 16; hh.SelectedItem = 16; } if (c) e.Hour = exact.IsChecked == true ? (int)hh.SelectedItem : -1; tx.Visibility = si(e.Info == "texte"); dt.Visibility = si(c || e.Info == "depuis"); dl.Text = c ? "Jour attendu (chaque année)" : "Date de départ"; yy.Visibility = si(!c); exact.Visibility = si(c); hr.Visibility = si(j || c && e.Hour >= 0); en.Visibility = si(c || j || e.Info == "minut"); mt.Visibility = si(e.Info == "minut"); cy.Visibility = si(e.Info == "meteo"); };
            hh.SelectionChanged += (o, a) => e.Hour = (int)hh.SelectedItem; exact.Checked += (o, a) => vis(); exact.Unchecked += (o, a) => vis(); what.SelectionChanged += (o, a) => { e.Info = (string)((ComboBoxItem)what.SelectedItem).Tag; vis(); }; vis();
            var col = Colors_(e.Color, null); var led = new Leds(10) { Width = 400, HorizontalAlignment = HorizontalAlignment.Left }; led.Show(new int[w * h], w, h);
            var save = Btn(name == null ? "Mettre sur l'horloge" : "Enregistrer", true, async () =>
            {
                if (pick == null) throw new ClockException("Choisis d'abord une icône.", 0); if (e.Info == "texte" && e.Text.Trim() == "") throw new ClockException("Écris d'abord ton texte.", 0); if (e.Info == "compte" && e.Day > DateTime.DaysInMonth(2024, e.Month)) throw new ClockException("Cette date n'existe pas.", 0); if (e.Info == "depuis" && (e.Year.ToString() != yy.Text.Trim() || e.Day > DateTime.DaysInMonth(e.Year, e.Month) || new DateTime(e.Year, e.Month, e.Day) > DateTime.Today)) throw new ClockException("Choisis une vraie date, déjà passée.", 0); if (e.Info == "meteo" && (e.Lat == "" || ct.Text.Trim() != e.City)) await locate();
                e.Color = col.Item2(); var n = name; if (n == null) { var used = new HashSet<string>(J.A(await clock.Get("/api/v1/apps")).Select(a => J.S(a, "name"))); n = Enumerable.Range(1, 6).Select(i => "MonEcran" + i).FirstOrDefault(x => !used.Contains(x)); if (n == null) throw new ClockException("Il y a déjà 6 écrans avec icône. Supprimes-en un d'abord.", 0); }
                if (pick.Data != null && !(await IconFiles()).Any(f => Clean(f.Item1) == pick.Id)) { if (pick.Data.Length > await FreeSpace()) throw new ClockException("Plus assez de place dans l'horloge.", 0); await clock.Upload(pick.Id + ".gif", pick.Data); }
                var r = J.Parse(Encoding.UTF8.GetString(await clock.Send("PUT", "/api/v1/apps/script/" + n, Encoding.UTF8.GetBytes(e.Script(n, w, h)), "text/plain", 20000))); var er = J.Get(r, "error"); if (er != null) throw new ClockException("L'horloge n'a pas accepté cet écran : " + J.Str(er), 0);
                Say("Presque fini…", false); await Task.Delay(1000); /* l'horloge recharge l'ecran avant de pouvoir le montrer */ try { await clock.Json("PUT", "/api/v1/apps/active", new Dictionary<string, object> { { "name", n } }); } catch (ClockException) { } tab = "Écrans"; await ShowClock(); Say("« " + e.Label + " » est sur l'horloge.", false);
            });
            var del = Btn("Supprimer cet écran", false, async () => { if (!Dialog("Supprimer cet écran ?", "L'icône reste sur l'horloge, tu pourras la réutiliser.", "Supprimer", "Garder")) return; await clock.Send("DELETE", "/api/v1/apps/" + name, null, null, 10000); await LoadTab(); Say("Écran supprimé.", false); }); del.Visibility = name == null ? Visibility.Collapsed : Visibility.Visible;
            page.Content = Col(Row(Btn("◀  Retour aux écrans", false, LoadTab)), M(Card(Col(led, M(T("Aperçu : les lettres sont un peu différentes sur l'horloge.", 12, false, "#5A6275"), 0, 6, 0, 10), Row(save, del))), 0, 12, 0, 8),
                Card(Col(T("1. L'information", 16, true, null), M(what, 0, 8, 0, 0), tx, dt, exact, hr, en, mt, cy, M(T("Couleur", 14, false, null), 0, 10, 0, 4), col.Item1)),
                Card(Col(T("2. L'icône", 16, true, null), M(Row(left, right), 0, 8, 0, 8), chosen, icons.Item1)));
            extraTick = () =>
            {
                if (my != nav) { extraTick = null; return; } double t = (DateTime.Now - t0).TotalSeconds; var px = new int[w * h]; int ix, iy, x0, tw, ty; e.Place(w, h, out ix, out iy, out x0, out tw, out ty);
                if (pick != null) { var a = pick.A; int k = (int)(t * 1000 % Math.Max(1, a.TotalMs)), i = 0; while (i < a.Frames.Count - 1 && k >= a.Delays[i]) k -= a.Delays[i++]; for (int y = 0; y < a.H && y + iy < h; y++) for (int x = 0; x < a.W; x++) px[(y + iy) * w + ix + x] = a.Frames[i][y * a.W + x]; }
                Ecran.Write(px, w, h, x0, tw, ty, e.Sample(), Convert.ToInt32(col.Item2().TrimStart('#'), 16), t); led.Show(px, w, h);
            };
            if (e.Info == "meteo" && e.City != "") { var ig = Try(locate); } await icons.Item2();
        }
    }
}
