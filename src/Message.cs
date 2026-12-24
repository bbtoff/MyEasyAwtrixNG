// Messages : texte, icone animee, mouvement, effet et decor
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MonHorloge
{
    public class Envoi
    {
        public string Text = "", Color = "#FFD200", Move = "auto", Fx = "aucun", Decor = "", Son = "", Icon = ""; public int Speed = 100, Secs = 10, IW, IH; public bool Push; public byte[] Data;
        public static readonly string[] Moves = { "auto|Automatique", "gauche|Vers la gauche", "droite|Vers la droite", "rebond|Aller-retour", "boucle|En boucle", "fixe|Immobile" };
        public static readonly string[] Effets = { "aucun|Aucun", "fondu|Fondu", "clignote|Clignotant", "arc|Arc-en-ciel", "feu|Feu", "ocean|Océan" };
        public static readonly string[] Decors = { "|Aucun", "effect:Fireworks|Feux d'artifice", "effect:TwinklingStars|Étoiles qui brillent", "effect:ColorWaves|Vagues de couleurs", "effect:PlasmaCloud|Nuages colorés", "effect:SwirlIn|Tourbillon", "effect:Matrix|Pluie de code", "effect:Ripple|Ondes", "overlay:snow|Neige", "overlay:rain|Pluie", "overlay:thunder|Orage", "overlay:frost|Givre" };
        public static readonly string[] Sons = { "|Aucun", "doux:d=4,o=5,b=120:g,c6|Petit son", "fete:d=8,o=5,b=160:c,c,d,c,f,4e|Anniversaire", "joie:d=8,o=6,b=180:c,e,g,p,e,4g|Joyeux" };
        // nom, texte propose, couleur, mouvement, effet, decor
        public static readonly string[][] Ambiances = { new[] { "Anniversaire", "Joyeux anniversaire !", "#FFD200", "auto", "arc", "effect:Fireworks" }, new[] { "Noël", "Joyeux Noël !", "#FFFFFF", "auto", "aucun", "overlay:snow" }, new[] { "Mot doux", "Je t'aime", "#FF3CB4", "auto", "fondu", "" }, new[] { "À table !", "À table !", "#FF0000", "rebond", "clignote", "" } };
        public void Apply(string[] a) { if (Text.Trim() == "" || Ambiances.Any(x => x[1] == Text)) Text = a[1]; Color = a[2]; Move = a[3]; Fx = a[4]; Decor = a[5]; }
        public Dictionary<string, object> Body(string icon)
        {
            var d = new Dictionary<string, object> { { "text", Text.Trim() }, { "textColor", Color }, { "durationMs", Secs * 1000 }, { "repeat", Move == "fixe" ? 0 : 1 }, { "wakeup", true } };
            var s = new Dictionary<string, object> { { "speed", Speed }, { "direction", Move == "droite" ? "right" : "left" }, { "mode", Move == "rebond" ? "bounce" : Move == "boucle" ? "loop" : Move == "fixe" ? "static" : "wrap" }, { "whenFits", Move == "auto" || Move == "fixe" ? "static" : "scroll" }, { "entry", Move == "gauche" || Move == "droite" ? "offscreen" : "inline" }, { "holdMs", Move == "auto" ? 1000 : Move == "rebond" ? 400 : 0 } }; d["scroll"] = s;
            if (Fx == "fondu") d["textFadeMs"] = 2000; else if (Fx == "clignote") d["textBlinkMs"] = 700;
            else if (Fx != "aucun" && Decor != "")   // l'horloge n'a qu'une palette pour le texte et le decor : couleurs lettre par lettre
            {
                var cs = Fx == "arc" ? Enumerable.Range(0, 9).Select(i => "#" + Pendule.Hsv(i * 40, 100, 100).ToString("X6")).ToArray() : Fx == "feu" ? new[] { "#FFE000", "#FFA000", "#FF5000", "#FF2000", "#FF5000", "#FFA000" } : new[] { "#00FFE0", "#00C8FF", "#50A0FF", "#00C8FF" };
                d["text"] = Text.Trim().Select((c, i) => (object)new Dictionary<string, object> { { "text", c.ToString() }, { "color", cs[i % cs.Length] } }).ToList();
            }
            else if (Fx != "aucun") { d["textColor"] = "palette"; d["palette"] = Fx == "arc" ? (object)"Rainbow" : Fx == "feu" ? new List<object> { "#FFE000", "#FF5000", "#FF0000", "#FF5000" } : new List<object> { "#00FFE0", "#0090FF", "#2040FF", "#0090FF" }; d["paletteSpan"] = 24; d["paletteSpeed"] = 0.5; }
            if (Decor != "") { var k = Decor.Split(':'); d[k[0]] = k[1]; if (k[0] == "effect") d["effectSpeed"] = 0.5; if (k[1] == "ColorWaves" || k[1] == "PlasmaCloud" || k[1] == "SwirlIn") d["palette"] = new List<object> { "#000028", "#200038", "#001430", "#002818" }; }
            if (icon != "") { d["icon"] = icon; d["iconMode"] = Push && Move != "droite" ? "push" : "fixed"; } if (Son != "") d["sound"] = new Dictionary<string, object> { { "rtttl", Son } }; return d;
        }
        // Apercu proche de l'horloge : t en secondes, m = le texte dessine
        public void Render(int[] px, int w, int h, double t, Tampon m, MonHorloge.Anim ic)
        {
            if (m != null)
            {
                int x0 = ic == null ? 0 : ic.W + 1, area = w - x0, y0 = h / 2 - 3; double v = 21 * Speed / 100.0; bool moves = Move != "fixe" && (Move != "auto" || m.W > area); int x = m.W > area ? x0 : x0 + (area - m.W) / 2, copies = 1, ix = 0;
                if (moves)
                {
                    if (Move == "auto") { double c = 1 + (x0 + m.W) / v, u = t % c; x = x0 - (int)(Math.Max(0, u - 1) * v); }
                    else if (Move == "gauche") x = w - (int)(t * v % (w + m.W)); else if (Move == "droite") x = x0 - m.W + (int)(t * v % (area + m.W));
                    else if (Move == "boucle") { x = x0 - (int)(t * v % (m.W + 8)); copies = 2 + w / (m.W + 8); }
                    else { int a = x0, b = w - m.W, len = Math.Max(1, Math.Abs(b - a)); double u = t * v % (2 * len); x = a + Math.Sign(b - a) * (int)(u < len ? u : 2 * len - u); }
                    if (Push && ic != null && Move != "droite") ix = Math.Min(0, x - x0);
                }
                for (int k = 0; k < copies; k++) for (int j = 0; j < m.H; j++) for (int i = 0; i < m.W; i++) { int X = x + i + k * (m.W + 8), Y = y0 + j; if (m.Px[j * m.W + i] >= 0 && X >= x0 + ix && X >= 0 && X < w && Y >= 0 && Y < h) px[Y * w + X] = Tint(X, t); }
                if (ic != null) { int k = (int)(t * 1000 % Math.Max(1, ic.TotalMs)), i = 0; while (i < ic.Frames.Count - 1 && k >= ic.Delays[i]) k -= ic.Delays[i++]; int iy = Math.Max(0, (h - ic.H) / 2); for (int y = 0; y < ic.H && y + iy < h; y++) for (int z = 0; z < ic.W; z++) if (z + ix >= 0) px[(y + iy) * w + z + ix] = ic.Frames[i][y * ic.W + z]; }
            }
            if (Decor == "overlay:snow" || Decor == "overlay:rain") for (int i = 0; i < 10; i++) { int X = (i * 11 + 3) % w, Y = (int)(t * 1000 / (Decor == "overlay:snow" ? 160 + i % 3 * 70 : 60) + i * 5) % h; px[Y * w + X] = Decor == "overlay:snow" ? 0xE0E8FF : 0x3060FF; }
        }
        int Tint(int x, double t)
        {
            if (Fx == "arc") return Pendule.Hsv((int)(x * 15 + t * 180) % 360, 100, 100); if (Fx == "feu" || Fx == "ocean") { double q = Math.Abs(((x / 24.0 + t * 0.5) % 1) * 2 - 1); return Fx == "feu" ? 0xFF0000 | (int)(224 * q) << 8 : (int)(32 * (1 - q)) << 16 | (int)(64 + 191 * q) << 8 | 0xFF; }
            int c = Convert.ToInt32(Color.TrimStart('#'), 16); double k = Fx == "clignote" ? (t % 0.7 < 0.35 ? 0 : 1) : Fx == "fondu" ? 0.5 - 0.5 * Math.Cos(t * Math.PI) : 1; return (int)((c >> 16) * k) << 16 | (int)((c >> 8 & 255) * k) << 8 | (int)((c & 255) * k);
        }
    }

    public partial class Main
    {
        Envoi envoi = new Envoi(); Pick envoiPick; string envoiHost;
        UIElement Choice(string group, string[] l, string cur, Action<string> set)
        {
            var r = new WrapPanel(); foreach (var x in l) { var k = x.Split('|'); var b = new RadioButton { Content = k[1], GroupName = group, IsChecked = k[0] == cur, Style = (Style)Resources["Tab"], FontSize = 14, Margin = new Thickness(0, 0, 4, 4) }; b.Checked += (o, e) => set(k[0]); r.Children.Add(b); } return r;
        }
        // Choix d'une petite icone : celles de l'horloge puis la galerie. current = icone deja choisie, ou null
        Tuple<UIElement, Func<Task>> IconChoice(int my, string current, Action<Pick> choose)
        {
            int w = clock.W, h = clock.H; var mine = new WrapPanel(); var found = new WrapPanel();
            Action<Panel, Pick> tile = (to, p) => { var v = new Leds(6) { Width = 48, Height = 48 }; v.Show(p.A.Frames[0], p.A.W, p.A.H); playing.Add(Tuple.Create(v, p.A)); var b = new Button { Content = v, Padding = new Thickness(4), Margin = new Thickness(0, 0, 8, 8), ToolTip = p.Id }; System.Windows.Automation.AutomationProperties.SetName(b, "Icône " + p.Id); b.Click += (o, a) => choose(p); to.Children.Add(b); };
            Func<Task> loadMine = async () =>
            {
                foreach (var f in (await IconFiles()).Where(f => f.Item2 < 12000).Take(60)) { try { Anim a; var k = "petit:" + CacheKey(f.Item1); if (!cache.TryGetValue(k, out a)) { var d = await clock.Icon(f.Item1); a = await Task.Run(() => Anim.Load(d, w, h)); cache[k] = a; } if (my != nav) return; if (a.W > w / 2) continue; var p = new Pick { Id = Clean(f.Item1), A = a }; tile(mine, p); if (p.Id == current) choose(p); } catch (ClockException) { } }
                if (mine.Children.Count == 0) mine.Children.Add(T("Aucune petite icône sur l'horloge pour l'instant : choisis-en une plus bas.", 13, false, "#5A6275"));
            };
            int hunt = 0; var info = T("", 13, false, "#5A6275"); Func<string, Task> search = async q =>
            {
                int me = ++hunt; info.Text = "Recherche…"; found.Children.Clear(); List<HubIcon> l; try { l = q == "" ? (await Hub.Gallery("popular")).Where(i => i.Frames > 1).ToList() : (await Chercher.Icons(q, w, h, (a, b) => { })).ToList(); } catch (ClockException x) { if (me == hunt) info.Text = x.Message; return; }
                if (me != hunt || my != nav) return; info.Text = l.Count == 0 ? "Rien trouvé : essaie un autre mot." : q == "" ? "Quelques icônes populaires :" : l.Count + " icônes trouvées, voici les premières :";
                await Task.WhenAll(l.Take(24).Select(async i => { try { var d = await Hub.Picture(i.Slug); var r = await Task.Run(() => { var a = Anim.Load(d, w, h); return Tuple.Create(a, a.Encode()); }); if (me == hunt && my == nav) tile(found, new Pick { Id = GalName(i), Data = r.Item2, A = r.Item1 }); } catch (Exception) { } }));
            };
            var box = new TextBox { Width = 260 }; System.Windows.Automation.AutomationProperties.SetName(box, "Chercher une icône"); box.KeyDown += async (o, a) => { if (a.Key == Key.Enter) await Try(() => search(box.Text.Trim())); };
            var ui = Col(M(T("Déjà sur l'horloge", 14, true, null), 0, 10, 0, 6), mine, M(T("Dans la galerie", 14, true, null), 0, 6, 0, 6), Row(box, M(Btn("Chercher", false, () => search(box.Text.Trim())), 8, 0, 0, 0)), M(info, 0, 8, 0, 8), found);
            return Tuple.Create<UIElement, Func<Task>>(ui, () => Task.WhenAll(loadMine(), search("")));
        }
        UIElement Message()
        {
            int my = nav, w = clock.W, h = clock.H; var e = envoi; if (envoiHost != clock.Host) { envoiHost = clock.Host; if (envoiPick != null && envoiPick.Data == null) envoiPick = null; }   // une icone d'une autre horloge n'existe pas ici
            var led = new Leds(10) { Width = Math.Min(320, w * 10), HorizontalAlignment = HorizontalAlignment.Left }; led.Show(new int[w * h], w, h); Tampon word = null; var t1 = DateTime.Now; Action again = () => t1 = DateTime.Now;
            var t = new TextBox { MaxLength = 200, FontSize = 18, Text = e.Text }; System.Windows.Automation.AutomationProperties.SetName(t, "Ton message"); Action shape = () => { word = e.Text.Trim() == "" ? null : Tampon.Word(e.Text.Trim(), 1); again(); }; t.TextChanged += (o, a) => { e.Text = t.Text; shape(); }; shape();
            var col = Colors_(e.Color, c => { e.Color = c; return Task.FromResult(0); }); var chosen = T("", 13, false, "#5A6275"); var push = Switch("L'icône s'en va avec le texte", e.Push, v => { e.Push = v; again(); return Task.FromResult(0); }); Button none = null;
            Action<Pick> choose = p => { envoiPick = p; chosen.Text = p == null ? "Aucune icône" : "Icône choisie : " + p.Id; none.Visibility = push.Visibility = p == null ? Visibility.Collapsed : Visibility.Visible; again(); };
            none = Btn("Sans icône", false, () => { choose(null); return Task.FromResult(0); }); choose(envoiPick);
            var moods = new WrapPanel(); foreach (var x in Envoi.Ambiances) { var a = x; moods.Children.Add(M(Btn(a[0], false, () => { e.Apply(a); return LoadTab(); }), 0, 0, 0, 6)); }
            Func<string, string[], string, Action<string>, ComboBox> list = (name, l, cur, set) => { var c = new ComboBox { Width = 230 }; System.Windows.Automation.AutomationProperties.SetName(c, name); foreach (var x in l) { int i = x.LastIndexOf('|'); c.Items.Add(new ComboBoxItem { Content = x.Substring(i + 1), Tag = x.Substring(0, i), IsSelected = x.Substring(0, i) == cur }); } c.SelectionChanged += (o, a) => set((string)((ComboBoxItem)c.SelectedItem).Tag); return c; };
            var send = Btn("Envoyer sur l'horloge", true, async () =>
            {
                if (e.Text.Trim() == "") throw new ClockException("Écris d'abord un message.", 0); var id = ""; var p = envoiPick;
                if (p != null) { id = p.Id; if (p.Data != null) { var joined = "data:image/gif;base64," + Convert.ToBase64String(p.Data); if (System.Text.Encoding.UTF8.GetByteCount(J.Str(e.Body(joined))) <= 7800) id = joined; else if (!(await IconFiles()).Any(f => Clean(f.Item1) == p.Id)) { if (p.Data.Length > await FreeSpace()) throw new ClockException("Plus assez de place dans l'horloge pour cette icône.", 0); await clock.Upload(p.Id + ".gif", p.Data); } } }
                await clock.Json("POST", "/api/v1/notifications", e.Body(id)); Say("Message envoyé !", false);
            });
            t.KeyDown += (o, a) => { if (a.Key == Key.Enter) send.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }; var pick = IconChoice(my, null, choose); var top = new Border { Height = 0 }; var bar = M(Card(Split(led, send)), 0, 0, 0, 8);
            Func<string, UIElement, FrameworkElement> cell = (n, u) => M(Col(M(T(n, 14, true, null), 0, 0, 0, 4), u), 0, 0, 16, 0);
            var ui = Col(top, bar, Card(Col(T("Ton message", 14, true, null), M(t, 0, 6, 0, 0), M(T("Idées toutes prêtes", 14, true, null), 0, 14, 0, 6), moods, Line("Couleur", col.Item1))),
                Card(Col(T("Mouvement", 16, true, null), M((FrameworkElement)Choice("mouvement", Envoi.Moves, e.Move, v => { e.Move = v; again(); }), 0, 8, 0, 0), M((FrameworkElement)Choice("vitesse", new[] { "50|Lent", "100|Normal", "160|Rapide" }, e.Speed.ToString(), v => { e.Speed = int.Parse(v); again(); }), 0, 4, 0, 0),
                    M(T("Effet des lettres", 16, true, null), 0, 12, 0, 0), M((FrameworkElement)Choice("effet", Envoi.Effets, e.Fx, v => { e.Fx = v; again(); }), 0, 8, 0, 0), M(Row(cell("Décor", list("Décor", Envoi.Decors, e.Decor, v => e.Decor = v)), cell("Son", list("Son", Envoi.Sons, e.Son, v => e.Son = v))), 0, 12, 0, 0), M(T("L'aperçu est simplifié. Après l'envoi, le vrai résultat se voit en direct en haut de la fenêtre.", 13, false, "#5A6275"), 0, 8, 0, 0),
                    Line("Durée", Choice("dur", new[] { "5|5 secondes", "10|10 secondes", "30|30 secondes", "60|1 minute" }, e.Secs.ToString(), v => e.Secs = int.Parse(v))))),
                Card(Col(T("Icône", 16, true, null), M(Row(M(chosen, 0, 0, 14, 0), none), 0, 8, 0, 0), M(push, 0, 8, 0, 0), pick.Item1)));
            Stick(top, bar); extraTick = () => { if (my != nav) { extraTick = null; return; } var px = new int[w * h]; e.Render(px, w, h, (DateTime.Now - t1).TotalSeconds, word, envoiPick == null ? null : envoiPick.A); led.Show(px, w, h); };
            Dispatcher.BeginInvoke(new Action(() => { if (my == nav) { var ig = Try(pick.Item2); } })); return ui;
        }
    }
}
