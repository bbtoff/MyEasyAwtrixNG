// Editeur d'animations : on dessine image par image, avec des tampons et des mouvements tout prets
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MonHorloge
{
    // Petit dessin a poser ; -1 = transparent
    public class Tampon
    {
        public string Name; public int W, H; public int[] Px;
        static readonly Dictionary<char, int> C = new Dictionary<char, int> { { 'w', 0xFFFFFF }, { 'r', 0xFF0000 }, { 'o', 0xFF7000 }, { 'y', 0xFFD200 }, { 'g', 0x00C850 }, { 'd', 0x006020 }, { 'c', 0x00D2FF }, { 'b', 0x005AFF }, { 'p', 0xFF3CB4 }, { 'v', 0xA000FF }, { 'n', 0xBE550F }, { 'm', 0x502008 }, { 's', 0xFFAA6E }, { 'k', 0x000000 }, { 'a', 0x787896 } };
        static Tampon Of(string name, params string[] r) { return new Tampon { Name = name, W = r[0].Length, H = r.Length, Px = r.SelectMany(l => l.Select(c => C.ContainsKey(c) ? C[c] : -1)).ToArray() }; }
        public static readonly Tampon[] All = {
            Of("Cœur", ".r.r.", "rrrrr", "rrrrr", ".rrr.", "..r.."),
            Of("Étoile", "...y...", "...y...", "yyyyyyy", ".yyyyy.", "..yyy..", ".yy.yy.", ".y...y."),
            Of("Sourire", ".yyyyy.", "yyyyyyy", "yykykyy", "yyyyyyy", "ykyyyky", "yykkkyy", ".yyyyy."),
            Of("Cheval", "..........n....", ".........mnkn..", "........mmnnnn.", "........mnn.nss", ".mmnnnnnnnn....", "mm.nnnnnnn.....", "..nm....nm.....", ".n.m....n.m...."),
            Of("Chat", "a...a", "aaaaa", "akaka", "aapaa", ".aaa."),
            Of("Fleur", "..p..", ".pyp.", "..p..", "..g..", ".gg..", "..g.."),
            Of("Voiture", "...rrrr...", "..rccrcr..", "rrrrrrrrrr", "rrrrrrrrry", ".aa....aa."),
            Of("Ballon", ".www.", "wwkww", "wkkkw", "wwkww", ".www."),
            Of("Soleil", "y..y..y", ".yyyyy.", ".yyyyy.", "yyyyyyy", ".yyyyy.", ".yyyyy.", "y..y..y"),
            Of("Nuage", "...www...", ".wwwwwww.", "wwwwwwwww"),
            Of("Sapin", "...y...", "...g...", "..ggg..", ".grggg.", "..ggg..", ".gggyg.", "ggrgggg", "...n..."),
            Of("Cadeau", ".y.y..", "..y...", "rryrrr", "rryrrr", "yyyyyy", "rryrrr", "rryrrr") };
        public static Tampon Word(string s, int color)
        {
            int w = Math.Max(200, s.Length * 6 + 8); var px = Enumerable.Repeat(-1, w * 5).ToArray(); Ecran.Write(px, w, 5, 0, w, 5, s, color, 0); var used = Enumerable.Range(0, w).Where(x => Enumerable.Range(0, 5).Any(y => px[y * w + x] >= 0)).ToList(); if (used.Count == 0) return null;
            int a = used.Min(), n = used.Max() - a + 1; return new Tampon { Name = s, W = n, H = 5, Px = Enumerable.Range(0, n * 5).Select(i => px[i / n * w + a + i % n]).ToArray() };
        }
        public void Put(int[] f, int w, int h, int x0, int y0) { for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int c = Px[y * W + x], X = x0 + x, Y = y0 + y; if (c >= 0 && X >= 0 && X < w && Y >= 0 && Y < h) f[Y * w + X] = c; } }
    }

    public static class Dessin
    {
        public const int MaxImages = 300;
        public static readonly string[] Paint = { "#FFFFFF", "#FF0000", "#FF7000", "#FFD200", "#00C850", "#006020", "#00D2FF", "#005AFF", "#000A50", "#A000FF", "#FF3CB4", "#FFAA6E", "#BE550F", "#502008", "#787896" };
        public static readonly string[] Moves = { "Défiler vers la gauche", "Défiler vers la droite", "Sauter", "Clignoter", "Apparaître", "Scintiller", "Couleurs arc-en-ciel" };
        public static int[] Shift(int[] f, int w, int h, int dx, int dy, bool wrap)
        {
            var o = new int[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int X = x - dx, Y = y - dy; if (wrap) { X = (X % w + w) % w; Y = (Y % h + h) % h; } else if (X < 0 || X >= w || Y < 0 || Y >= h) continue; o[y * w + x] = f[Y * w + X]; } return o;
        }
        public static void Fill(int[] f, int w, int h, int x, int y, int c)
        {
            int old = f[y * w + x]; if (old == c) return; var q = new Stack<int>(); q.Push(y * w + x);
            while (q.Count > 0) { int i = q.Pop(); if (f[i] != old) continue; f[i] = c; if (i % w > 0) q.Push(i - 1); if (i % w < w - 1) q.Push(i + 1); if (i >= w) q.Push(i - w); if (i < w * (h - 1)) q.Push(i + w); }
        }
        public static void Line(int[] f, int w, int h, int x0, int y0, int x1, int y1, int c)
        {
            int n = Math.Max(1, Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0))); for (int i = 0; i <= n; i++) { int x = (int)Math.Round(x0 + (x1 - x0) * (double)i / n), y = (int)Math.Round(y0 + (y1 - y0) * (double)i / n); if (x >= 0 && x < w && y >= 0 && y < h) f[y * w + x] = c; }
        }
        // Images fabriquees a partir d'un dessin ; la premiere remplace le dessin de depart
        public static List<int[]> Animate(int[] f, int w, int h, int kind)
        {
            var l = new List<int[]>(); var r = new Random(7);
            if (kind == 0 || kind == 1) for (int k = 0; k < w; k++) l.Add(Shift(f, w, h, kind == 0 ? -k : k, 0, true));
            else if (kind == 2) foreach (int k in new[] { 0, -1, -2, -3, -3, -2, -1, 0, 0 }) l.Add(Shift(f, w, h, 0, k, false));
            else if (kind == 3) { l.Add((int[])f.Clone()); l.Add((int[])f.Clone()); l.Add(new int[w * h]); }
            else if (kind == 4) { for (int k = 0; k <= w; k += Math.Max(1, w / 16)) l.Add(f.Select((c, i) => i % w < k ? c : 0).ToArray()); for (int k = 0; k < 6; k++) l.Add((int[])f.Clone()); }
            else if (kind == 5) for (int k = 0; k < 8; k++) l.Add(f.Select(c => c != 0 && r.Next(7) == 0 ? 0xFFFFFF : c).ToArray());
            else for (int k = 0; k < 12; k++) l.Add(f.Select((c, i) => c == 0 ? 0 : Pendule.Hsv(((i % w) * 12 + k * 30) % 360, 100, 100)).ToArray());
            return l;
        }
    }

    public partial class Main
    {
        class Brouillon { public Anim A; public string Name = "", Old; public int Cur; }
        Brouillon brouillon;                               // dessin pas encore enregistre
        Action<int, int, string> souris;                   // acces direct a la grille, pour les essais
        // Garde l'apercu et le bouton d'enregistrement visibles quand on descend dans la page
        void Stick(FrameworkElement above, FrameworkElement bar)
        {
            var sv = page.Parent as ScrollViewer; int my = nav; if (sv == null) return; var move = new System.Windows.Media.TranslateTransform(); bar.RenderTransform = move; Panel.SetZIndex(bar, 5); var edge = bar as Border; if (edge != null) { edge.BorderBrush = B("#C3C9D6"); edge.BorderThickness = new Thickness(1); } ScrollChangedEventHandler h = null;
            h = (o, e) => { if (my != nav) { sv.ScrollChanged -= h; return; } if (e.OriginalSource == sv) move.Y = Math.Max(0, sv.VerticalOffset - above.ActualHeight - bar.Margin.Top); }; sv.ScrollChanged += h;
        }
        // file = null : nouveau dessin (ou reprise de d)
        async Task Draw(string file, Brouillon d = null)
        {
            int my = ++nav; Top(); Say("", false); playing.Clear(); extraTick = null; page.Content = M(T("Chargement…", 14, false, "#5A6275"), 4, 8, 0, 0); int W = clock.W, H = clock.H;
            if (d == null)
            {
                d = new Brouillon { A = new Anim { W = W, H = H } }; d.A.Frames.Add(new int[W * H]); d.A.Delays.Add(200);
                if (file != null)
                {
                    var raw = await clock.Icon(file); d.A = await Task.Run(() => Anim.Load(raw, W, H)); if (my != nav) return; d.Name = d.Old = Clean(file);
                    if (d.A.Frames.Count > Dessin.MaxImages) throw new ClockException("Cette animation a trop d'images (" + d.A.Frames.Count + ") pour être modifiée ici.", 0);
                }
            }
            var a = d.A; const int cell = 20; string tool = "Crayon"; int color = 0xFFFFFF; Tampon stamp = null; Point? last = null; int hx = -1, hy = -1; bool down = false, onion = false;
            var undo = new List<Tuple<List<int[]>, List<int>, int, int, int>>(); var thumbs = new List<Leds>(); var strip = new WrapPanel();
            var grid = new Leds(cell) { HorizontalAlignment = HorizontalAlignment.Left, Cursor = Cursors.Pen }; System.Windows.Automation.AutomationProperties.SetName(grid, "Grille de dessin"); var live = new Leds(8) { HorizontalAlignment = HorizontalAlignment.Left, Height = 48 }; var count = T("", 13, false, "#5A6275"); count.VerticalAlignment = VerticalAlignment.Center;
            Func<Action, Func<Task>> now = f => () => { f(); return Task.FromResult(0); };
            Action show = () =>
            {
                var f = (int[])a.Frames[d.Cur].Clone(); if (onion && d.Cur > 0) { var p = a.Frames[d.Cur - 1]; for (int i = 0; i < f.Length; i++) if (f[i] == 0 && p[i] != 0) f[i] = (p[i] >> 2 & 0x3F3F3F); }
                if (stamp != null && hx >= 0) stamp.Put(f, a.W, a.H, hx - stamp.W / 2, hy - stamp.H / 2); grid.Width = Math.Min(700, a.W * cell); grid.Show(f, a.W, a.H); if (d.Cur < thumbs.Count) thumbs[d.Cur].Show(a.Frames[d.Cur], a.W, a.H);
            };
            Action rebuild = null; rebuild = () =>
            {
                strip.Children.Clear(); thumbs.Clear(); d.Cur = Math.Max(0, Math.Min(d.Cur, a.Frames.Count - 1));
                for (int i = 0; i < a.Frames.Count; i++) { int k = i; var v = new Leds(3) { Height = 24 }; v.Show(a.Frames[i], a.W, a.H); thumbs.Add(v); var b = new Button { Content = v, Padding = new Thickness(3), Margin = new Thickness(0, 0, 6, 6), BorderThickness = new Thickness(2), BorderBrush = B(i == d.Cur ? "#4668F2" : "#C3C9D6"), ToolTip = "Image " + (i + 1) }; if (i == d.Cur) b.Background = B("#4668F2"); System.Windows.Automation.AutomationProperties.SetName(b, "Image " + (i + 1)); b.Click += (o, e) => { d.Cur = k; rebuild(); }; strip.Children.Add(b); }
                count.Text = "Image " + (d.Cur + 1) + " sur " + a.Frames.Count + ", durée " + (a.TotalMs / 1000.0).ToString("0.0") + " s"; show();
            };
            Action keep = () => { undo.Add(Tuple.Create(a.Frames.Select(f => (int[])f.Clone()).ToList(), a.Delays.ToList(), d.Cur, a.W, a.H)); if (undo.Count > 30) undo.RemoveAt(0); brouillon = d; };
            Action<List<int[]>, int> insert = (l, pos) => { int ms = a.Delays[d.Cur]; a.Frames.InsertRange(pos, l); a.Delays.InsertRange(pos, l.Select(x => ms)); };
            Action<int> room = n => { if (a.Frames.Count + n > Dessin.MaxImages) throw new ClockException("Il y a déjà beaucoup d'images : " + Dessin.MaxImages + " au maximum.", 0); };

            var tools = Row(); var bs = new Dictionary<string, RadioButton>();
            foreach (var x in new[] { "Crayon", "Gomme", "Remplir", "Pipette" }) { var n = x; var b = new RadioButton { Content = n, GroupName = "outil", IsChecked = n == tool, Style = (Style)Resources["Tab"], FontSize = 14 }; b.Checked += (o, e) => { tool = n; stamp = null; show(); }; bs[n] = b; tools.Children.Add(b); }
            var paint = new WrapPanel(); var cs = new List<Button>(); Action<int> choose = c => { color = c; foreach (var b in cs) b.Content = Convert.ToInt32(((string)b.Tag).Substring(1), 16) == c ? "✓" : ""; };
            Action<string> swatch = s => { var b = new Button { Width = 34, Height = 34, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 6), Background = B(s), Tag = s, ToolTip = s, Foreground = "#FFFFFF#FFD200#00D2FF#FFAA6E".Contains(s) ? System.Windows.Media.Brushes.Black : System.Windows.Media.Brushes.White }; System.Windows.Automation.AutomationProperties.SetName(b, "Peindre en " + s); b.Click += (o, e) => { choose(Convert.ToInt32(s.Substring(1), 16)); if (tool != "Remplir") bs["Crayon"].IsChecked = true; }; cs.Add(b); paint.Children.Add(b); };
            foreach (var s in Dessin.Paint) swatch(s); choose(color);
            souris = (x, y, ev) =>
            {
                bool inside = x >= 0 && x < a.W && y >= 0 && y < a.H; hx = x; hy = y; if (ev == "up") { down = false; last = null; return; } if (ev == "out") { hx = -1; show(); return; }
                bool press = ev == "down" || ev == "erase"; if (!press && !down) { if (stamp != null) show(); return; } if (press && !inside) return; var f = a.Frames[d.Cur]; int c = tool == "Gomme" || Mouse.RightButton == MouseButtonState.Pressed || ev == "erase" ? 0 : color;
                if (press && stamp == null && tool == "Pipette") { if (f[y * a.W + x] != 0) { var s = "#" + f[y * a.W + x].ToString("X6"); if (!cs.Any(b => (string)b.Tag == s)) swatch(s); choose(f[y * a.W + x]); } bs["Crayon"].IsChecked = true; return; }
                if (press) { keep(); down = true; }
                if (stamp != null) { if (press) stamp.Put(f, a.W, a.H, x - stamp.W / 2, y - stamp.H / 2); } else if (tool == "Remplir") { if (press) Dessin.Fill(f, a.W, a.H, x, y, c); } else { var p = last ?? new Point(x, y); Dessin.Line(f, a.W, a.H, (int)p.X, (int)p.Y, x, y, c); last = new Point(x, y); }
                show();
            };
            Action<MouseEventArgs, string> at = (e, ev) => { var p = e.GetPosition(grid); double k = grid.ActualWidth / a.W; if (k > 0) souris((int)Math.Floor(p.X / k), (int)Math.Floor(p.Y / k), ev); };
            grid.MouseDown += (o, e) => { grid.CaptureMouse(); at(e, "down"); e.Handled = true; }; grid.MouseMove += (o, e) => at(e, "move"); grid.MouseUp += (o, e) => { at(e, "up"); grid.ReleaseMouseCapture(); }; grid.MouseLeave += (o, e) => { if (!down) at(e, "out"); };
            Func<string, string, int, int, Button> arrow = (t, tip, dx, dy) => { var b = Btn(t, false, now(() => { keep(); a.Frames[d.Cur] = Dessin.Shift(a.Frames[d.Cur], a.W, a.H, dx, dy, true); show(); })); b.ToolTip = tip; System.Windows.Automation.AutomationProperties.SetName(b, tip); return b; };
            var back = Btn("Annuler", false, now(() => { if (undo.Count == 0) { Say("Rien à annuler.", false); return; } var u = undo.Last(); undo.RemoveAt(undo.Count - 1); a.Frames.Clear(); a.Frames.AddRange(u.Item1); a.Delays.Clear(); a.Delays.AddRange(u.Item2); d.Cur = u.Item3; a.W = u.Item4; a.H = u.Item5; rebuild(); }));

            // images
            var add = Btn("+ Copier l'image", true, now(() => { room(1); keep(); insert(new List<int[]> { (int[])a.Frames[d.Cur].Clone() }, d.Cur + 1); d.Cur++; rebuild(); })); var blank = Btn("+ Image vide", false, now(() => { room(1); keep(); insert(new List<int[]> { new int[a.W * a.H] }, d.Cur + 1); d.Cur++; rebuild(); }));
            var del = Btn("Supprimer l'image", false, now(() => { keep(); if (a.Frames.Count == 1) a.Frames[0] = new int[a.W * a.H]; else { a.Frames.RemoveAt(d.Cur); a.Delays.RemoveAt(d.Cur); } rebuild(); }));
            var ghost = new CheckBox { Content = "Voir l'image d'avant en transparence", Style = (Style)Resources["Switch"], VerticalAlignment = VerticalAlignment.Center }; ghost.Click += (o, e) => { onion = ghost.IsChecked == true; show(); };
            var speed = new ComboBox { Width = 170 }; System.Windows.Automation.AutomationProperties.SetName(speed, "Vitesse"); if (file != null || a.Delays.Distinct().Count() > 1) speed.Items.Add(new ComboBoxItem { Content = "Vitesse d'origine", Tag = 0, IsSelected = true }); foreach (var x in new[] { "500|Très lente", "300|Lente", "200|Normale", "100|Rapide", "60|Très rapide" }) { var k = x.Split('|'); int ms = int.Parse(k[0]); speed.Items.Add(new ComboBoxItem { Content = k[1], Tag = ms, IsSelected = file == null && a.Delays.All(q => q == ms) }); }
            var orig = a.Delays.ToList(); speed.SelectionChanged += (o, e) => { var it = speed.SelectedItem as ComboBoxItem; if (it == null) return; int ms = (int)it.Tag; keep(); for (int i = 0; i < a.Delays.Count; i++) a.Delays[i] = ms > 0 ? ms : i < orig.Count ? orig[i] : 200; rebuild(); };

            // tampons, texte, mouvements
            var st = new WrapPanel(); foreach (var x in Tampon.All) { var s = x; var v = new Leds(4) { Height = 32, Stretch = System.Windows.Media.Stretch.None }; v.Show(s.Px.Select(c => Math.Max(0, c)).ToArray(), s.W, s.H); var b = new Button { Content = v, Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 8, 8), ToolTip = s.Name }; System.Windows.Automation.AutomationProperties.SetName(b, "Tampon " + s.Name); b.Click += (o, e) => { stamp = s; Say("Clique sur la grille pour poser : " + s.Name + ". Choisis un outil pour arrêter.", false); }; st.Children.Add(b); }
            var word = new TextBox { Width = 220, MaxLength = 20 }; System.Windows.Automation.AutomationProperties.SetName(word, "Mot à poser"); var putWord = Btn("Poser ce mot", false, now(() => { var s = word.Text.Trim() == "" ? null : Tampon.Word(word.Text.Trim(), color); if (s == null) throw new ClockException("Écris d'abord un mot.", 0); stamp = s; Say(s.W > a.W ? "Ce mot est plus large que l'écran : le bord sera coupé. Clique sur la grille pour le poser." : "Clique sur la grille pour poser le mot.", false); }));
            var move = new ComboBox { Width = 240, ItemsSource = Dessin.Moves, SelectedIndex = 0 }; System.Windows.Automation.AutomationProperties.SetName(move, "Mouvement"); var go = Btn("Animer cette image", true, now(() =>
            {
                if (a.Frames[d.Cur].All(c => c == 0)) throw new ClockException("Dessine d'abord quelque chose sur cette image.", 0); var l = Dessin.Animate(a.Frames[d.Cur], a.W, a.H, move.SelectedIndex); room(l.Count - 1); keep(); a.Frames[d.Cur] = l[0]; insert(l.Skip(1).ToList(), d.Cur + 1); rebuild(); Say("C'est animé : regarde l'aperçu en haut.", false);
            }));

            // taille et enregistrement
            var size = Row(); foreach (var x in new[] { false, true }) { bool small = x; var b = new RadioButton { Content = small ? "Petite icône 8 × 8" : "Plein écran", GroupName = "taille", IsChecked = small == (a.W != W), Style = (Style)Resources["Tab"], FontSize = 14 }; b.Checked += (o, e) => { int w = small ? 8 : W, h = small ? 8 : H; if (w == a.W && h == a.H) return; keep(); for (int i = 0; i < a.Frames.Count; i++) { var n = new int[w * h]; for (int y = 0; y < Math.Min(h, a.H); y++) for (int z = 0; z < Math.Min(w, a.W); z++) n[y * w + z] = a.Frames[i][y * a.W + z]; a.Frames[i] = n; } a.W = w; a.H = h; rebuild(); }; size.Children.Add(b); } size.Visibility = d.Old == null ? Visibility.Visible : Visibility.Collapsed;
            var name = new TextBox { Width = 190, VerticalAlignment = VerticalAlignment.Center, MaxLength = 28, Text = d.Name }; System.Windows.Automation.AutomationProperties.SetName(name, "Nom de l'animation"); name.TextChanged += (o, e) => d.Name = name.Text;
            var save = Btn("Enregistrer", true, async () =>
            {
                if (name.Text.Trim() == "") throw new ClockException("Donne d'abord un nom à ton animation.", 0); if (a.Frames.All(f => f.All(c => c == 0))) throw new ClockException("Dessine d'abord quelque chose.", 0);
                var id = Safe_(name.Text); var gif = await Task.Run(() => a.Encode()); if (gif.Length > Safe) throw new ClockException("Cette animation est trop lourde (" + Size(gif.Length) + ", maximum " + Size(Safe) + "). Supprime quelques images.", 0); if (gif.Length > await FreeSpace()) throw new ClockException("Plus assez de place dans l'horloge.", 0);
                var have = (await IconFiles()).Select(f => Clean(f.Item1)).FirstOrDefault(f => f.ToLower() == id.ToLower()); if (have != null && have != d.Old && !Ask("« " + have + " » existe déjà sur l'horloge.")) return;
                bool full = a.W == W && a.H == H; await Store(have ?? id, gif, d.Old == null && full); if (d.Old != null && (await clock.Selected()).Contains(have ?? id)) await SaveSelection(await clock.Selected()); brouillon = null; tab = "Animations"; await LoadTab(); Say(full ? "« " + (have ?? id) + " » est sur l'horloge." : "L'icône « " + (have ?? id) + " » est prête : utilise-la dans un écran avec icône.", false);
            });
            playing.Add(Tuple.Create(live, a)); rebuild();
            var home = Row(Back()); var bar = M(Card(Split(live, Row(M(T("Nom", 14, true, null), 0, 0, 10, 0), name, M(save, 10, 0, 0, 0)))), 0, 12, 0, 8);
            var film = new ScrollViewer { Content = strip, MaxHeight = 118, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
            page.Content = Col(home, bar,
                Card(Col(Split(tools, Row(arrow("◀", "Décaler à gauche", -1, 0), arrow("▲", "Décaler vers le haut", 0, -1), arrow("▼", "Décaler vers le bas", 0, 1), arrow("▶", "Décaler à droite", 1, 0), back)), M(paint, 0, 10, 0, 4), grid, M(Row(add, blank, del), 0, 10, 0, 0), M(count, 0, 8, 0, 0), M(film, 0, 8, 0, 0), M(Row(T("Vitesse", 14, true, null), M(speed, 10, 0, 20, 0), ghost), 0, 12, 0, 0), M(size, 0, 12, 0, 0))),
                Card(Col(T("Dessins à poser", 16, true, null), M(st, 0, 8, 0, 4), Row(word, M(putWord, 8, 0, 0, 0)))),
                Card(Col(T("Animer sans rien redessiner", 16, true, null), M(T("L'appli fabrique les images toute seule à partir de celle que tu vois.", 13, false, "#5A6275"), 0, 2, 0, 8), Row(move, M(go, 10, 0, 0, 0))))); Stick(home, bar);
        }
    }
}
