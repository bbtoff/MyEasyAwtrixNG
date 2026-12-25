// Programmation horaire : un petit programme invisible tourne dans l'horloge, meme ordinateur eteint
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
    // Jours : 7 caracteres 0/1, dimanche en premier (comme l'horloge). Heures en minutes depuis minuit.
    public class Regle
    {
        public string Type = "nuit", Days = "1111111", Color = "#FFD200", Sound = "", Text = ""; public bool On = true, Hold; public int From = 21 * 60, To = 7 * 60;
        static string One(string s) { return Regex.Replace(s, @"[\x00-\x1f]+", " "); }
        static string Q(string s) { return "\"" + One(s).Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }
        public static string Pack(IEnumerable<Regle> l) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n", l.Select(r => string.Join("\t", r.Type, r.On ? 1 : 0, r.From, r.To, r.Days, r.Color, r.Sound, r.Hold ? 1 : 0, One(r.Text)))))); }
        public static List<Regle> Parse(string script)
        {
            var m = Regex.Match(script, @"^# regles: ([A-Za-z0-9+/=]*)", RegexOptions.Multiline); if (!m.Success) return null;
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(m.Groups[1].Value)).Split('\n').Where(x => x != "").Select(x => x.Split('\t')).Select(p => new Regle { Type = p[0], On = p[1] == "1", From = int.Parse(p[2]), To = int.Parse(p[3]), Days = p[4], Color = p[5], Sound = p[6], Hold = p[7] == "1", Text = p[8] }).ToList(); } catch { return null; }
        }
        public static bool Inside(int a, int b, string days, DateTime d) { int t = d.Hour * 60 + d.Minute, w = (int)d.DayOfWeek; bool now = days[w] == '1', eve = days[(w + 6) % 7] == '1'; return a < b ? now && t >= a && t < b : now && t >= a || eve && t < b; }
        public static bool Dark(IEnumerable<Regle> l, DateTime d) { return l.Any(r => r.On && r.Type == "nuit" && Inside(r.From, r.To, r.Days, d)); }
        // Luminosite reduite : niveau en % et montee au reveil en minutes, ranges dans Text
        public int Level { get { int v; return int.TryParse(Text.Split(';')[0], out v) ? Math.Max(1, Math.Min(100, v)) : 4; } }
        public int Ramp { get { int v; var p = Text.Split(';'); return p.Length > 1 && int.TryParse(p[1], out v) ? Math.Max(0, Math.Min(60, v)) : 15; } }
        public static int Raw(int percent) { return Math.Max(2, (int)Math.Round(percent * 2.55)); }
        public static bool Dim(IEnumerable<Regle> l, DateTime d) { return l.Any(r => r.On && r.Type == "lum" && Inside(r.From, r.To, r.Days, d)); }
        public static string Hm(int t) { return t / 60 + "h" + (t % 60).ToString("00"); }
        public static string DaysText(string d) { if (d == "1111111") return "tous les jours"; if (d == "0111110") return "du lundi au vendredi"; if (d == "1000001") return "le week-end"; var n = new[] { "dim.", "lun.", "mar.", "mer.", "jeu.", "ven.", "sam." }; return string.Join(" ", Enumerable.Range(1, 7).Select(i => i % 7).Where(i => d[i] == '1').Select(i => n[i])); }
        // « jour » garde les reglages d'avant la nuit, meme apres une coupure : [auto, luminosite, montee, niveau de nuit]
        const string Lum = "  def dim(r)\n    var j = store.get(\"jour\")\n    if r != nil\n      if j == nil\n        j = [settings.get(\"autoBrightness\"), settings.get(\"brightness\")]\n      end\n      if self.l != r[3]\n        self.l = r[3]\n        store.set(\"jour\", [j[0], j[1], r[4], r[3]])\n        settings.set(\"autoBrightness\", false)\n        settings.set(\"brightness\", r[3])\n      end\n      self.k = 0\n      return\n    end\n"
            + "    if j == nil\n      return\n    end\n    self.l = 0\n    self.k += 1\n    if self.k > j[2] || size(self.dims) == 0\n      settings.set(\"brightness\", j[1])\n      settings.set(\"autoBrightness\", j[0])\n      store.set(\"jour\", nil)\n      self.k = 0\n    else\n      settings.set(\"brightness\", j[3] + (j[1] - j[3]) * self.k / (j[2] + 1))\n    end\n  end\n";
        public static string Script(IList<Regle> all)
        {
            Func<Regle, string> say = r => "{\"text\": " + Q(r.Text) + ", \"textColor\": 0x" + r.Color.TrimStart('#') + ", \"wakeup\": true, " + (r.Hold ? "\"hold\": true" : "\"durationMs\": 15000, \"repeat\": " + (r.Text.Length > 7 ? 2 : 0))
                + (r.Sound == "" ? "" : ", \"sound\": {\"rtttl\": \"" + (r.Sound == "reveil" ? "reveil:d=8,o=6,b=140:c,e,g,e,c,e,g,p,p" : "doux:d=4,o=5,b=120:g,c6") + "\"" + (r.Hold && r.Sound == "reveil" ? ", \"loop\": true" : "") + "}") + "}";
            var n = all.Where(r => r.On && r.Type == "nuit").Select(r => "[" + r.From + ", " + r.To + ", \"" + r.Days + "\"]"); var m = all.Where(r => r.On && r.Type == "msg").Select(r => "[" + r.From + ", \"" + r.Days + "\", " + say(r) + "]");
            var k = all.Where(r => r.On && r.Type == "lum").Select(r => "[" + r.From + ", " + r.To + ", \"" + r.Days + "\", " + Raw(r.Level) + ", " + r.Ramp + "]"); bool lum = all.Any(r => r.Type == "lum");
            return "# @name     Ma programmation\n# @desc     Cree par MonHorloge\n# @headless true\n# regles: " + Pack(all) + "\nclass MaProgrammation\n  var m, off, nights, msgs" + (lum ? ", dims, l, k" : "") + "\n  def init()\n    self.m = -1\n    self.off = nil\n    self.nights = [" + string.Join(", ", n) + "]\n    self.msgs = [" + string.Join(", ", m) + "]\n" + (lum ? "    self.dims = [" + string.Join(", ", k) + "]\n    self.l = 0\n    self.k = 0\n" : "") + "  end\n" + (lum ? Lum : "")
                + "  def inside(r, t, w)\n    if r[0] < r[1]\n      return r[2][w] == \"1\" && t >= r[0] && t < r[1]\n    end\n    return r[2][w] == \"1\" && t >= r[0] || r[2][(w + 6) % 7] == \"1\" && t < r[1]\n  end\n"
                + "  def loop()\n    if hour() < 0\n      return\n    end\n    var t = hour() * 60 + minute()\n    var w = weekday()\n    if t == self.m\n      return\n    end\n    var first = self.m < 0\n    self.m = t\n    var n = false\n    for r : self.nights\n      if self.inside(r, t, w)\n        n = true\n      end\n    end\n"
                + "    if n != self.off\n      if n\n        display.power(false)\n      elif self.off == true\n        display.power(true)\n      end\n      self.off = n\n    end\n" + (lum ? "    var b = nil\n    for r : self.dims\n      if b == nil && self.inside(r, t, w)\n        b = r\n      end\n    end\n    self.dim(b)\n" : "") + "    if first\n      return\n    end\n    for a : self.msgs\n      if a[0] == t && a[1][w] == \"1\"\n        notify(a[2])\n      end\n    end\n  end\nend\nreturn MaProgrammation()\n";
        }
    }

    public partial class Main
    {
        const string Prog = "MaProgrammation";
        async Task<List<Regle>> Rules()
        {
            try { var l = Regle.Parse(Encoding.UTF8.GetString(await clock.Send("GET", "/api/v1/apps/script/" + Prog, null, null, 8000))); if (l == null) throw new ClockException("La programmation de l'horloge n'a pas été créée par cette appli.", 0); return l; }
            catch (ClockException e) { if (e.Status == 404) return new List<Regle>(); throw; }
        }
        // Reglages de jour mis de cote par le programme pendant qu'il baisse la luminosite ; null si rien n'est baisse
        public static async Task<Dictionary<string, object>> DaySettings(Clock c)
        {
            try { var o = await c.Get("/api/v1/apps/" + Prog + "/data"); var v = J.A(J.Get(o, "jour")); if (v.Length < 2 || !(v[0] is bool)) return null; return new Dictionary<string, object> { { "autoBrightness", v[0] }, { "brightness", v[1] } }; }
            catch (ClockException e) { if (e.Status == 404 || e.Status == 503) return null; throw; }
        }
        async Task SaveRules(List<Regle> l, bool wasDark)
        {
            var day = await DaySettings(clock); if (l.Count == 0) { try { await clock.Send("DELETE", "/api/v1/apps/" + Prog, null, null, 10000); } catch (ClockException e) { if (e.Status != 404) throw; } }
            else { var r = J.Parse(Encoding.UTF8.GetString(await clock.Send("PUT", "/api/v1/apps/script/" + Prog, Encoding.UTF8.GetBytes(Regle.Script(l)), "text/plain", 20000))); var er = J.Get(r, "error"); if (er != null) throw new ClockException("L'horloge n'a pas accepté la programmation : " + J.Str(er), 0); }
            // sans programme, plus personne ne remonterait la luminosite baissee pour la nuit
            if (day != null && !l.Any(r => r.Type == "lum")) await clock.Json("PATCH", "/api/v1/settings", day);
            // l'ecran avait ete eteint par une regle qui ne s'applique plus : le rallumer
            if (wasDark && !Regle.Dark(l, DateTime.Now)) await clock.Json("PATCH", "/api/v1/display", new Dictionary<string, object> { { "power", true } });
        }
        async Task<UIElement> Programme()
        {
            var l = await Rules(); var now = DateTime.Now; Func<bool> dark = () => Regle.Dark(l, now); var was = dark();
            var p = Col(M(T("Tout se passe dans l'horloge : ça marche même quand l'ordinateur est éteint.", 14, false, "#5A6275"), 2, 0, 0, 10), M(Row(Btn("Éteindre l'écran la nuit", true, () => EditRule(null, new Regle())), Btn("Baisser la luminosité la nuit", true, () => EditRule(null, new Regle { Type = "lum", Text = "4;15" }))), 0, 0, 0, 8), M(Row(Btn("Programmer un message ou un réveil", true, () => EditRule(null, new Regle { Type = "msg", From = 7 * 60, Days = "0111110", Sound = "doux" }))), 0, 0, 0, 12));
            foreach (var x in l)
            {
                var r = x; var title = r.Type == "nuit" ? "Écran éteint de " + Regle.Hm(r.From) + " à " + Regle.Hm(r.To) : r.Type == "lum" ? "Luminosité à " + r.Level + " % de " + Regle.Hm(r.From) + " à " + Regle.Hm(r.To) : Regle.Hm(r.From) + " : « " + r.Text + " »"; var sub = Regle.DaysText(r.Days) + (r.Type == "lum" && r.Ramp > 0 ? ", remonte en " + r.Ramp + " min" : "") + (r.Type == "msg" && r.Sound != "" ? r.Sound == "reveil" ? ", avec sonnerie de réveil" : ", avec un petit son" : "");
                var tt = T(title, 16, true, r.On ? null : "#6B7386"); tt.MaxWidth = 380; tt.TextWrapping = TextWrapping.NoWrap; tt.TextTrimming = TextTrimming.CharacterEllipsis; tt.ToolTip = title;
                p.Children.Add(Card(Split(Row(M(Switch(null, r.On, async v => { r.On = v; await SaveRules(l, was); Say(v ? "Activé." : "Désactivé.", false); await LoadTab(); }), 0, 0, 12, 0), Col(tt, T(sub, 13, false, "#5A6275"))), Row(Btn("Modifier", false, () => EditRule(l.IndexOf(r), r)), Btn("Supprimer", false, async () => { if (!Dialog("Supprimer cette programmation ?", title, "Supprimer", "Garder")) return; l.Remove(r); await SaveRules(l, was); Say("Programmation supprimée.", false); await LoadTab(); })))));
            }
            p.Children.Insert(3, await ResultCard());
            if (l.Count == 0) p.Children.Add(M(T("Rien de programmé pour l'instant.", 14, false, "#5A6275"), 2, 0, 0, 8));
            p.Children.Add(M(T("Heures de mes écrans", 17, true, null), 2, 14, 0, 6)); int n = 0;
            foreach (var a in J.A(await clock.Get("/api/v1/apps")).Where(a => IsEcran(J.S(a, "name")) || IsPendule(J.S(a, "name"))))
            {
                var id = J.S(a, "name"); var e = await ReadEcran(id); if (e == null) continue; n++;
                p.Children.Add(Card(Split(Col(T(e.Label, 16, true, null), T(e.From < 0 ? "Toujours affiché" : "De " + Regle.Hm(e.From) + " à " + Regle.Hm(e.To) + ", " + Regle.DaysText(e.Days), 13, false, "#5A6275")), Row(Btn("Choisir les heures", false, () => EditHours(id, e))))));
            }
            if (n == 0) p.Children.Add(M(T("Crée d'abord un écran avec une icône ou une horloge personnalisée dans l'onglet Écrans : tu pourras choisir ici quand il apparaît.", 14, false, "#5A6275"), 2, 0, 0, 0)); return p;
        }
        // Choix d'une heure ; renvoie le controle et la valeur en minutes
        Tuple<FrameworkElement, Func<int>> TimePick(int v, string name)
        {
            var h = new ComboBox { Width = 76, ItemsSource = Enumerable.Range(0, 24).ToList(), SelectedItem = v / 60 }; var m = new ComboBox { Width = 76, ItemsSource = Enumerable.Range(0, 60).Select(i => i.ToString("00")).ToList(), SelectedIndex = v % 60 };
            System.Windows.Automation.AutomationProperties.SetName(h, name + ", heure"); System.Windows.Automation.AutomationProperties.SetName(m, name + ", minutes"); return Tuple.Create<FrameworkElement, Func<int>>(Row(h, M(T("h", 14, false, null), 6, 0, 6, 0), m), () => (int)h.SelectedItem * 60 + m.SelectedIndex);
        }
        Tuple<FrameworkElement, Func<string>> DayPick(string v)
        {
            var names = new[] { "Lun", "Mar", "Mer", "Jeu", "Ven", "Sam", "Dim" }; var b = names.Select((n, i) => new CheckBox { Content = n, IsChecked = v[(i + 1) % 7] == '1', Foreground = B("#1C2230"), FontSize = 14, Margin = new Thickness(0, 0, 14, 0), VerticalContentAlignment = VerticalAlignment.Center }).ToArray(); var row = Row(); foreach (var x in b) row.Children.Add(x);
            Action<string> set = d => { for (int i = 0; i < 7; i++) b[i].IsChecked = d[(i + 1) % 7] == '1'; }; Func<string, string, Button> q = (t, d) => Btn(t, false, () => { set(d); return Task.FromResult(0); });
            return Tuple.Create<FrameworkElement, Func<string>>(Col(row, M(Row(q("Tous les jours", "1111111"), q("Lundi à vendredi", "0111110"), q("Week-end", "1000001")), 0, 10, 0, 0)), () => { var c = new char[7]; for (int i = 0; i < 7; i++) c[(i + 1) % 7] = b[i].IsChecked == true ? '1' : '0'; var s = new string(c); if (s == "0000000") throw new ClockException("Choisis au moins un jour.", 0); return s; });
        }
        FrameworkElement Line(string t, UIElement u) { return M(Col(T(t, 14, true, null), M((FrameworkElement)u, 0, 6, 0, 0)), 0, 14, 0, 0); }
        Task EditRule(int? at, Regle r)
        {
            ++nav; Top(); playing.Clear(); extraTick = null; bool lum = r.Type == "lum", night = r.Type == "nuit" || lum; int level = lum ? r.Level : 4, ramp = lum ? r.Ramp : 15; var a = TimePick(r.From, lum ? "Baisser" : night ? "Éteindre" : "Heure"); var b = TimePick(r.To, lum ? "Remonter" : "Rallumer"); var d = DayPick(r.Days);
            var t = new TextBox { Width = 420, HorizontalAlignment = HorizontalAlignment.Left, MaxLength = 100, Text = r.Text }; System.Windows.Automation.AutomationProperties.SetName(t, "Message"); var col = Colors_(r.Color, null); var son = new ComboBox { Width = 260, HorizontalAlignment = HorizontalAlignment.Left }; foreach (var x in new[] { "|Sans son", "doux|Petit son", "reveil|Sonnerie de réveil" }) { var k = x.Split('|'); son.Items.Add(new ComboBoxItem { Content = k[1], Tag = k[0], IsSelected = k[0] == r.Sound }); }
            var hold = new CheckBox { Content = "Rester affiché jusqu'à ce qu'on appuie sur le bouton du milieu", IsChecked = r.Hold, Style = (Style)Resources["Switch"], Margin = new Thickness(0, 16, 0, 0) };
            var save = Btn("Enregistrer", true, async () =>
            {
                var n = new Regle { Type = r.Type, On = true, From = a.Item2(), To = b.Item2(), Days = d.Item2(), Color = col.Item2(), Sound = (string)((ComboBoxItem)son.SelectedItem).Tag, Hold = hold.IsChecked == true, Text = lum ? level + ";" + ramp : t.Text.Trim() };
                if (night && n.From == n.To) throw new ClockException("Les deux heures doivent être différentes.", 0); if (!night && n.Text == "") throw new ClockException("Écris d'abord un message.", 0);
                var l = await Rules(); bool was = Regle.Dark(l, DateTime.Now); if (at == null && l.Count >= 12) throw new ClockException("Il y a déjà 12 programmations. Supprimes-en une d'abord.", 0); if (at != null && at < l.Count) l[at.Value] = n; else l.Add(n);
                await SaveRules(l, was); await LoadTab(); Say(lum ? Regle.Dim(new[] { n }, DateTime.Now) ? "Programmé. La luminosité baisse tout de suite, car on est dans ces heures-là." : "Programmé." : night && Regle.Dark(new[] { n }, DateTime.Now) ? "Programmé. L'écran s'éteint tout de suite, car on est dans ces heures-là." : "Programmé.", false);
            });
            var c = Col(T(lum ? "Baisser la luminosité" : night ? "Éteindre l'écran" : "Message ou réveil", 18, true, null)); if (night) { c.Children.Add(Line(lum ? "Baisser à" : "Éteindre à", a.Item1)); c.Children.Add(Line(lum ? "Remonter à (heure du réveil)" : "Rallumer à", b.Item1)); if (lum) { c.Children.Add(Line("Luminosité pendant la nuit", Slide(1, 60, level, v => v + " %", v => { level = (int)v; return Task.FromResult(0); }, 0))); var rs = new ComboBox { Width = 260, HorizontalAlignment = HorizontalAlignment.Left }; System.Windows.Automation.AutomationProperties.SetName(rs, "Montée"); foreach (var x in new[] { 0, 5, 15, 30, 60 }) rs.Items.Add(new ComboBoxItem { Content = x == 0 ? "D'un coup" : "En douceur, en " + x + " minutes", Tag = x, IsSelected = x == ramp }); rs.SelectionChanged += (o, e) => ramp = (int)((ComboBoxItem)rs.SelectedItem).Tag; c.Children.Add(Line("Au réveil, la lumière remonte", rs)); } } else { c.Children.Add(Line("À quelle heure ?", a.Item1)); c.Children.Add(Line("Message", t)); }
            c.Children.Add(Line(night ? "Quels soirs ?" : "Quels jours ?", d.Item1)); if (!night) { c.Children.Add(Line("Couleur", col.Item1)); c.Children.Add(Line("Son", son)); c.Children.Add(hold); } c.Children.Add(M(Row(save), 0, 20, 0, 0));
            c.Children.Add(M(T(lum ? "Ensuite, l'horloge reprend le réglage de l'onglet Apparence, y compris l'adaptation à la lumière de la pièce. Si l'écran paraît éteint la nuit, monte un peu la luminosité." : night ? "La nuit, un message ou un réveil programmé s'affiche quand même. Un appui sur « Couper / rallumer l'affichage » reste possible à tout moment." : "Le message s'affiche même si l'écran est éteint. Le son suit le volume réglé sur l'horloge.", 13, false, "#5A6275"), 0, 12, 0, 0)); page.Content = Col(Row(Btn("◀  Retour à la programmation", false, LoadTab)), M(Card(c), 0, 12, 0, 0)); return Task.FromResult(0);
        }
        Task EditHours(string id, Ecran e)
        {
            ++nav; Top(); playing.Clear(); extraTick = null; var a = TimePick(e.From < 0 ? 8 * 60 : e.From, "Début"); var b = TimePick(e.From < 0 ? 20 * 60 : e.To, "Fin"); var d = DayPick(e.Days); var always = new CheckBox { Content = "Toujours l'afficher", IsChecked = e.From < 0, Style = (Style)Resources["Switch"], Margin = new Thickness(0, 12, 0, 0) };
            var some = Col(Line("À partir de", a.Item1), Line("Jusqu'à", b.Item1), Line("Quels jours ?", d.Item1)); Action vis = () => some.Visibility = always.IsChecked == true ? Visibility.Collapsed : Visibility.Visible; always.Checked += (o, x) => vis(); always.Unchecked += (o, x) => vis(); vis();
            var save = Btn("Enregistrer", true, async () =>
            {
                if (always.IsChecked == true) { e.From = -1; e.Days = "1111111"; } else { int f = a.Item2(), t = b.Item2(); if (f == t) throw new ClockException("Les deux heures doivent être différentes.", 0); var days = d.Item2(); e.From = f; e.To = t; e.Days = days; }
                var r = J.Parse(Encoding.UTF8.GetString(await clock.Send("PUT", "/api/v1/apps/script/" + id, Encoding.UTF8.GetBytes(e.Script(id, clock.W, clock.H)), "text/plain", 20000))); var er = J.Get(r, "error"); if (er != null) throw new ClockException("L'horloge n'a pas accepté cet écran : " + J.Str(er), 0); await LoadTab(); Say("C'est programmé.", false);
            });
            page.Content = Col(Row(Btn("◀  Retour à la programmation", false, LoadTab)), M(Card(Col(T(e.Label, 18, true, null), always, some, M(Row(save), 0, 20, 0, 0))), 0, 12, 0, 0)); return Task.FromResult(0);
        }
    }
}
