using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: System.Reflection.AssemblyTitle("MyEasyAwtrixNG")]
[assembly: System.Reflection.AssemblyProduct("MyEasyAwtrixNG")]
[assembly: System.Reflection.AssemblyVersion("1.0.5.0")]

namespace MonHorloge
{
    // Affichage facon LED
    public class Leds : Image
    {
        WriteableBitmap bmp; readonly int cell;
        public Leds(int cell) { this.cell = cell; Stretch = Stretch.Uniform; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); }
        public void Show(int[] px, int w, int h)
        {
            if (px.Length < w * h) return;
            if (bmp == null || bmp.PixelWidth != w * cell || bmp.PixelHeight != h * cell) { bmp = new WriteableBitmap(w * cell, h * cell, 96, 96, PixelFormats.Bgr32, null); Source = bmp; }
            var o = new int[w * cell * h * cell]; int gap = cell >= 8 ? 1 : 0;
            for (int y = 0; y < h * cell; y++) for (int x = 0; x < w * cell; x++)
            {
                bool edge = gap > 0 && (x % cell < gap || y % cell < gap || x % cell >= cell - gap || y % cell >= cell - gap);
                int c = px[(y / cell) * w + x / cell] & 0xFFFFFF; o[y * w * cell + x] = edge ? 0x0B0C10 : c == 0 ? 0x1A1C22 : c;
            }
            bmp.WritePixels(new Int32Rect(0, 0, w * cell, h * cell), o, w * cell * 4, 0);
        }
    }

    public partial class Main : Window
    {
        const string Theme = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style TargetType='Button'><Setter Property='Background' Value='#E8EBF2'/><Setter Property='Foreground' Value='#1C2230'/><Setter Property='Padding' Value='14,8'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FontSize' Value='14'/>
<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}' BorderThickness='2' BorderBrush='Transparent'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border>
<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='.85'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#7FA0FF'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='.35'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Go' TargetType='Button' BasedOn='{StaticResource {x:Type Button}}'><Setter Property='Background' Value='#2952E3'/><Setter Property='Foreground' Value='White'/><Setter Property='FontWeight' Value='SemiBold'/></Style>
<Style x:Key='Tab' TargetType='RadioButton'><Setter Property='Padding' Value='18,9'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FontSize' Value='15'/><Setter Property='Foreground' Value='#5A6275'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'><Border x:Name='b' CornerRadius='7' Padding='{TemplateBinding Padding}' Background='Transparent'><ContentPresenter/></Border>
<ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#FEFEFE'/><Setter Property='Foreground' Value='#1C2230'/><Setter Property='FontWeight' Value='SemiBold'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Background' Value='#DCE4FF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='Switch' TargetType='CheckBox'><Setter Property='Foreground' Value='#1C2230'/><Setter Property='Cursor' Value='Hand'/><Setter Property='VerticalAlignment' Value='Center'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><StackPanel Orientation='Horizontal' Background='Transparent'><Border x:Name='t' Width='46' Height='26' CornerRadius='13' Background='#C3C9D6' BorderThickness='2' BorderBrush='Transparent'><Ellipse x:Name='k' Width='18' Height='18' Fill='White' HorizontalAlignment='Left' Margin='2,0'/></Border><ContentPresenter Margin='10,0,0,0' VerticalAlignment='Center'/></StackPanel>
<ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='t' Property='Background' Value='#1E9E58'/><Setter TargetName='k' Property='HorizontalAlignment' Value='Right'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='t' Property='BorderBrush' Value='#7FA0FF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='TextBox'><Setter Property='Padding' Value='8,7'/><Setter Property='FontSize' Value='15'/><Setter Property='Background' Value='#FDFDFD'/><Setter Property='Foreground' Value='#1C2230'/><Setter Property='CaretBrush' Value='#1C2230'/><Setter Property='BorderThickness' Value='1.5'/><Setter Property='BorderBrush' Value='#B9C0CF'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='8'><ScrollViewer x:Name='PART_ContentHost'/></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#2952E3'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>";

        static readonly Dictionary<string, string> Nice = new Dictionary<string, string> { { "Time", "Heure" }, { "Date", "Date" }, { "Temperature", "Température" }, { "Humidity", "Humidité" }, { "Battery", "Batterie" }, { "MesAnimations", "Mes animations" } };
        static readonly string[] Swatches = { "#FFFFFF", "#FF0000", "#FF6E00", "#FFD200", "#00C850", "#00D2FF", "#005AFF", "#A000FF", "#FF3CB4" };
        const int MaxGif = 64000;
        Clock clock; CancellationTokenSource scan; readonly DispatcherTimer live = new DispatcherTimer(), play = new DispatcherTimer();
        Leds screen; ContentControl page; TextBlock status; int liveErrors; bool liveBusy; string tab = "Écrans"; int nav;
        readonly List<Tuple<Leds, Anim>> playing = new List<Tuple<Leds, Anim>>(); DateTime t0 = DateTime.Now;

        public Main()
        {
            LoadTheme();
            Title = AppTitle; Width = 860; Height = Math.Min(840, SystemParameters.WorkArea.Height - 10); MinWidth = 740; MinHeight = 520;
            FontFamily = new FontFamily("Segoe UI"); FontSize = 14; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true;
            live.Interval = TimeSpan.FromMilliseconds(450); live.Tick += async (s, e) => await LiveTick();
            play.Interval = TimeSpan.FromMilliseconds(60); play.Tick += (s, e) => { PlayTick(); if (extraTick != null) extraTick(); }; AllowDrop = true; Closed += (s, e) => { if (fetching != null) fetching.Cancel(); Lien.Forget(); }; Drop += async (s, e) => await Try(() => Dropped(e.Data.GetData(DataFormats.FileDrop) as string[] ?? (e.Data.GetDataPresent(DataFormats.UnicodeText) ? new[] { ((string)e.Data.GetData(DataFormats.UnicodeText)).Trim() } : null))); play.Start();
            ShowFinder();
        }
        // ---------- petites aides ----------
        static Brush B(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(C(c))); b.Freeze(); return b; }
        static TextBlock T(string s, double size, bool bold, string col)
        { return new TextBlock { Text = s, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Foreground = B(col ?? "#1C2230"), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }; }
        static Border Card(UIElement c) { return new Border { Background = B("#FEFEFE"), CornerRadius = new CornerRadius(12), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 8), Child = c }; }
        Button Btn(string s, bool go, Func<Task> f)
        {
            var b = new Button { Content = s, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }; if (go) b.Style = (Style)Resources["Go"];
            b.Click += async (o, e) => { b.IsEnabled = false; await Try(f); b.IsEnabled = true; }; return b;
        }
        static StackPanel Row(params UIElement[] c) { var p = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in c) p.Children.Add(x); return p; }
        static StackPanel Col(params UIElement[] c) { var p = new StackPanel(); foreach (var x in c) p.Children.Add(x); return p; }
        static DockPanel Split(UIElement left, UIElement right) { var d = new DockPanel(); DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); d.Children.Add(left); return d; }
        static T0 M<T0>(T0 e, double l, double t, double r, double b) where T0 : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }
        CheckBox Switch(string label, bool on, Func<bool, Task> f)
        {
            var c = new CheckBox { Content = label, IsChecked = on, Style = (Style)Resources["Switch"] };
            c.Click += async (o, e) => { bool v = c.IsChecked == true; c.IsEnabled = false; if (!await Try(() => f(v))) c.IsChecked = !v; c.IsEnabled = true; }; return c;
        }
        void Say(string s, bool err) { if (status != null) { status.Text = s; status.Foreground = B(err ? "#B3261E" : "#1B7A45"); } }
        async Task<bool> Try(Func<Task> f)
        {
            string m; Clock.Action.Value = new Geste(); try { await f(); return true; }
            catch (ClockException e) { m = e.Message; }
            catch (Exception e) { m = "Un problème est survenu : " + e.Message; }
            Say(m, true); return false;
        }
        static string Clean(string n) { return Regex.Replace(n, @"\.(gif|jpg|jpeg)$", "", RegexOptions.IgnoreCase); }

        // ---------- recherche ----------
        readonly List<Clock> known = new List<Clock>();
        static readonly string Numero = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3), AppTitle = "MyEasyAwtrixNG " + Numero; // vient de AssemblyVersion
        void ShowFinder(bool search = true)
        {
            live.Stop(); clock = null; Title = AppTitle; playing.Clear(); nav++; status = null;
            var hello = new Leds(10) { MaxHeight = 110 }; hello.Show(HelloFrame(0), 32, 8); var list = new StackPanel(); var bar = new ProgressBar { Height = 6, Maximum = 1, Margin = new Thickness(0, 14, 0, 18), BorderThickness = new Thickness(0), Foreground = B("#2952E3"), Background = B("#DDE2EC") };
            var info = T("", 15, false, "#5A6275"); var upInfo = T("", 14, false, "#5A6275"); Button again = null;
            Func<Task> go = async () =>
            {
                if (scan != null) scan.Cancel(); var my = scan = new CancellationTokenSource(); list.Children.Clear(); known.Clear(); int n = 0;
                bar.Visibility = Visibility.Visible; info.Text = "Je cherche les horloges sur ton réseau…";
                await Finder.Scan(p => { if (scan == my) bar.Value = p; }, c => { if (scan != my) return; n++; known.Add(c); list.Children.Add(ClockCard(c)); if (wanted != null && c.Name == wanted && clock == null) { wanted = null; var ig = Try(() => Open(c)); } }, my.Token);
                if (scan != my) return; bar.Visibility = Visibility.Collapsed;
                info.Text = n == 0 ? "Aucune horloge trouvée. Vérifie qu'elle est allumée et que cet ordinateur est sur la même box (pas sur un réseau « invité »), puis recommence." : n == 1 ? "Une horloge trouvée." : n + " horloges trouvées. Laquelle veux-tu personnaliser ?";
            };
            again = Btn("Chercher à nouveau", false, go);
            var ip = new TextBox { Width = 200, VerticalAlignment = VerticalAlignment.Center };
            var err = T("", 14, false, "#B3261E");
            var man = Btn("Se connecter", false, async () =>
            {
                var h = Regex.Replace(ip.Text.Trim(), "^https?://", "").TrimEnd('/'); err.Text = ""; if (h == "") return;
                if (!Regex.IsMatch(h, @"^[\w.-]+(:\d+)?$")) { err.Text = "Cette adresse n'est pas valable."; return; }
                var c = new Clock(h); if (await c.Identify(6000)) await Open(c); else err.Text = "Aucune horloge AWTRIX NG ne répond à cette adresse.";
            });
            ip.KeyDown += (o, e) => { if (e.Key == Key.Enter) man.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); };
            var exp = new Expander { Header = "Je connais l'adresse de mon horloge", Margin = new Thickness(0, 18, 0, 0), Foreground = B("#5A6275"), Content = Col(M(Row(ip, M(man, 8, 0, 0, 0)), 4, 10, 0, 6), err, T("Elle s'affiche quelques secondes sur l'horloge quand on la rebranche.", 13, false, "#5A6275")) };
            Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = M(Col(MajSlot(), Split(Col(T("MyEasyAwtrixNG", 30, true, null), Row(T("Version " + Numero, 14, false, "#5A6275"), M(Btn("Chercher une mise à jour", false, () => AskUpdate(upInfo)), 12, 4, 10, 0), upInfo)), ThemePicker()), M(new Border { Background = B("#0B0C10"), CornerRadius = new CornerRadius(14), Padding = new Thickness(16), Child = hello }, 0, 16, 0, 14), M(info, 0, 6, 0, 12), bar, list, M(Row(again), 0, 8, 0, 0), exp), 40, 36, 40, 30) };
            extraTick = () => { if (clock != null) { extraTick = null; return; } hello.Show(HelloFrame((DateTime.Now - t0).TotalSeconds), 32, 8); };
            if (!search && known.Count > 0) { bar.Visibility = Visibility.Collapsed; info.Text = "Choisis l'horloge à personnaliser."; foreach (var c in known) list.Children.Add(ClockCard(c)); return; }
            // au lancement, attendre que la fenetre soit prete : avant, les resultats du scan n'arrivent pas a l'ecran
            if (IsLoaded) { var ig = Try(go); }
            else { RoutedEventHandler first = null; first = async (o, e) => { Loaded -= first; await Try(async () => { if (!await Resume(info)) await go(); wanted = null; }); }; Loaded += first; }
        }
        // Au lancement : rouvre la derniere horloge. Si son adresse a change, le scan la retrouve par son nom (wanted)
        public static string LastFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonHorloge", "derniere.txt"); string wanted;
        async Task<bool> Resume(TextBlock info)
        {
            string[] l; try { l = File.ReadAllText(LastFile).Trim().Split('|'); } catch { return false; } if (l.Length != 2 || !Regex.IsMatch(l[0], @"^[\w.-]+(:\d+)?$")) return false;
            info.Text = "J'ouvre " + l[1] + "…"; var c = new Clock(l[0]); if (await c.Identify(3000) && (c.Name == l[1] || c.Locked)) { if (clock == null) await Open(c); if (clock != null) return true; } wanted = l[1]; return clock != null;
        }
        UIElement ClockCard(Clock c)
        {
            var v = new Leds(8) { Width = 224, Margin = new Thickness(0, 0, 18, 0) }; v.Show(new int[256], 32, 8);
            if (!c.Locked) { var ig = Try(async () => { var p = await c.Screen(); v.Show(p, c.W, c.H); }); }
            var card = Card(Split(Row(v, Col(T(c.Name, 18, true, null), T(c.Locked ? "Protégée par un mot de passe" : c.Host, 13, false, "#5A6275"))), Btn("Personnaliser", true, () => Open(c))));
            return card;
        }
        async Task Open(Clock c)
        {
            if (c.Locked && !await AskLogin(c)) return;
            if (scan != null) scan.Cancel(); scan = null; clock = c; wanted = null; c.Before = x => BeforeChange(c, x); try { Directory.CreateDirectory(Path.GetDirectoryName(LastFile)); File.WriteAllText(LastFile, c.Host + "|" + c.Name); } catch { } await ShowClock(); var ig = FirstCopy(c);
        }
        async Task<bool> AskLogin(Clock c)
        {
            var w = new Window { Title = "Mot de passe de l'horloge", Owner = this, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Background, Resources = Resources, Foreground = Foreground, FontFamily = FontFamily }; w.SourceInitialized += (o, e) => TitleBar(w);
            var u = new TextBox { Width = 260 }; var p = new PasswordBox { Width = 260, Padding = new Thickness(8, 7, 8, 7), FontSize = 15 };
            var ok = new Button { Content = "Continuer", IsDefault = true, Style = (Style)Resources["Go"], Margin = new Thickness(0, 14, 0, 0) }; ok.Click += (o, e) => w.DialogResult = true;
            w.Content = M(Col(T("Nom d'utilisateur", 13, false, null), u, M(T("Mot de passe", 13, false, null), 0, 10, 0, 0), p, ok), 24, 20, 24, 24);
            if (w.ShowDialog() != true) return false;
            c.Login(u.Text, p.Password); if (await c.Identify(6000) && !c.Locked) return true;
            MessageBox.Show(this, "Le nom ou le mot de passe n'est pas bon.", "MyEasyAwtrixNG"); return false;
        }

        // ---------- page de l'horloge ----------
        async Task ShowClock()
        {
            screen = new Leds(14) { MaxHeight = 132 }; screen.Show(new int[clock.W * clock.H], clock.W, clock.H); liveErrors = 0;
            status = T("", 14, false, null); page = new ContentControl { Focusable = false };
            var power = Btn("Couper / rallumer l'affichage", false, async () => { bool on = J.B(await clock.Get("/api/v1/display"), "power"); await clock.Json("PATCH", "/api/v1/display", new Dictionary<string, object> { { "power", !on } }); Say(on ? "Affichage coupé, l'horloge reste allumée. Pour le rallumer : ce bouton, ou deux appuis rapides sur le bouton du milieu de l'horloge." : "Affichage rallumé.", false); });
            Title = clock.Name + " – " + AppTitle;
            var head = Split(Row(T(clock.Name, 24, true, null)), Row(Btn("Interface web…", false, OpenWeb), Btn("Changer d'horloge", false, () => { ShowFinder(); return Task.FromResult(0); }), ThemePicker()));
            var ctl = M(Row(Btn("◀  Écran précédent", false, async () => { await clock.Json("POST", "/api/v1/apps/previous", null); }), Btn("Écran suivant  ▶", false, async () => { await clock.Json("POST", "/api/v1/apps/next", null); }), power), 0, 10, 0, 16); ctl.HorizontalAlignment = HorizontalAlignment.Center;
            var tabs = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var n in new[] { "Écrans", "Animations", "Message", "Programmation", "Apparence", "Sauvegardes" })
            {
                var name = n; var r = new RadioButton { Content = n, GroupName = "tabs", IsChecked = n == tab, Style = (Style)Resources["Tab"], Margin = new Thickness(0, 0, 2, 0) };
                r.Checked += async (o, e) => { tab = name; Say("", false); await Try(LoadTab); }; tabs.Children.Add(r);
            }
            var top = Col(MajSlot(), head, M(new Border { Background = B("#0B0C10"), CornerRadius = new CornerRadius(12), Padding = new Thickness(14), Child = screen }, 0, 12, 0, 0), ctl, new Border { Background = B("#DDE2EC"), CornerRadius = new CornerRadius(10), Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Child = tabs }, M(Split(status, undoBox = new Border()), 2, 8, 0, 6)); ShowUndo();
            var g = new DockPanel { Margin = new Thickness(28, 20, 28, 16) }; DockPanel.SetDock(top, Dock.Top); g.Children.Add(top);
            g.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = page, Focusable = false }); Content = g;
            live.Start(); await Try(LoadTab);
        }
        async Task LiveTick()
        {
            if (clock == null || liveBusy || WindowState == WindowState.Minimized) return; liveBusy = true; var c = clock;
            try { var p = await c.Screen(); if (c == clock) { screen.Show(p, c.W, c.H); if (liveErrors >= 4) Say("L'horloge est de nouveau là.", false); liveErrors = 0; } }
            catch { if (c == clock && ++liveErrors == 4) Say("L'horloge ne répond plus. Vérifie qu'elle est allumée.", true); }
            finally { liveBusy = false; }
        }
        void PlayTick()
        {
            double t = (DateTime.Now - t0).TotalMilliseconds;
            foreach (var p in playing) { int k = (int)(t % Math.Max(1, p.Item2.TotalMs)), i = 0; while (i < p.Item2.Frames.Count - 1 && k >= p.Item2.Delays[i]) k -= p.Item2.Delays[i++]; p.Item1.Show(p.Item2.Frames[i], p.Item2.W, p.Item2.H); }
        }
        async Task LoadTab()
        {
            int my = ++nav; Top(); playing.Clear(); page.Content = M(T("Chargement…", 14, false, "#5A6275"), 4, 8, 0, 0);
            UIElement u = tab == "Écrans" ? await Screens() : tab == "Animations" ? await Animations(my) : tab == "Message" ? Message() : tab == "Programmation" ? await Programme() : tab == "Sauvegardes" ? Saves() : await Look();
            if (my == nav) page.Content = u;
        }

        // ---------- Écrans ----------
        async Task<UIElement> Screens()
        {
            var apps = J.A(await clock.Get("/api/v1/apps")).Where(Clock.IsVisible).ToList(); var names = new HashSet<string>();
            var p = Col(M(T("Choisis ce que l'horloge affiche et dans quel ordre. Tout est appliqué tout de suite.", 14, false, "#5A6275"), 2, 0, 0, 10), M(Row(Btn("Créer un écran avec une icône…", true, () => EditEcran(null)), Btn("Créer mon horloge (volets, F1, cheval…)", true, () => EditPendule(null))), 0, 0, 0, 10));
            var rot = apps.Where(a => !J.B(a, "ondemand") && names.Add(J.S(a, "name"))).ToList(); var onlyOn = rot.Where(a => J.B(a, "enabled")).ToList();
            foreach (var a in rot) p.Children.Add(AppCard(a, false, onlyOn.IndexOf(a), onlyOn.Count));
            var od = apps.Where(a => J.B(a, "ondemand") && names.Add(J.S(a, "name"))).ToList();
            if (od.Count > 0) p.Children.Add(M(T("Jeux et outils à lancer", 16, true, null), 2, 12, 0, 8));
            foreach (var a in od) p.Children.Add(AppCard(a, true, -1, 0));
            return p;
        }
        static string Label(object a) { string n = J.S(a, "name"), m = J.S(J.Get(a, "meta"), "name"); return Nice.ContainsKey(n) ? Nice[n] : m != "" ? m : n; }
        UIElement AppCard(object a, bool game, int pos, int count)
        {
            string n = J.S(a, "name"); bool on = J.B(a, "enabled"), err = J.Get(a, "error") != null; var lab = Label(a);
            var left = Row(); var sub = err ? "Cette appli a un problème." : IsPendule(n) ? "Horloge personnalisée" : IsEcran(n) ? "Icône et information" : J.S(J.Get(a, "meta"), "desc");
            if (!game) left.Children.Add(M(Switch(null, on, async v => { await clock.Json("PUT", "/api/v1/apps/" + n + "/enabled", v); Say(lab + (v ? " s'affiche maintenant." : " est masqué."), false); await LoadTab(); }), 0, 0, 12, 0));
            var txt = Col(T(lab, 16, true, on ? null : "#6B7386")); if (sub != "") txt.Children.Add(new TextBlock { Text = sub, FontSize = 13, Foreground = B(err ? "#B3261E" : "#5A6275"), MaxWidth = 330, TextTrimming = TextTrimming.CharacterEllipsis }); txt.VerticalAlignment = VerticalAlignment.Center; left.Children.Add(txt);
            var right = Row();
            if (J.B(a, "config") && J.S(a, "origin") == "script" && n != "MesAnimations") right.Children.Add(Btn("Régler", false, () => Config(n, lab)));
            if (IsPendule(n)) right.Children.Add(Btn("Modifier", false, () => EditPendule(n)));
            if (IsEcran(n)) right.Children.Add(Btn("Modifier", false, () => EditEcran(n)));
            if (on) right.Children.Add(Btn(game ? "Lancer" : "Montrer", false, async () => { await clock.Json("PUT", "/api/v1/apps/active", new Dictionary<string, object> { { "name", n } }); Say(lab + " est à l'écran.", false); }));
            if (!game && on)
            {
                var up = Btn("▲", false, async () => { await clock.Move(n, -1); await LoadTab(); }); var dn = Btn("▼", false, async () => { await clock.Move(n, 1); await LoadTab(); });
                up.IsEnabled = pos > 0; dn.IsEnabled = pos < count - 1; up.ToolTip = "Afficher plus tôt"; dn.ToolTip = "Afficher plus tard"; System.Windows.Automation.AutomationProperties.SetName(up, "Monter " + lab); System.Windows.Automation.AutomationProperties.SetName(dn, "Descendre " + lab); dn.Margin = new Thickness(0);
                right.Children.Add(up); right.Children.Add(dn);
            }
            return Card(Split(left, right));
        }
        async Task Config(string n, string lab)
        {
            var o = await clock.Get("/api/v1/apps/" + n + "/config"); var icons = (await IconFiles()).Select(f => Clean(f.Item1)).ToList(); var get = new List<Tuple<string, object, Func<object>>>(); var p = Col();
            foreach (var f in J.A(J.Get(o, "fields")))
            {
                string key = J.S(f, "key"), type = J.S(f, "type"), l = J.S(f, "label"), unit = J.S(f, "unit"); object val = J.Get(f, "value"); FrameworkElement e; Func<object> g;
                if (type == "bool") { var c = new CheckBox { IsChecked = val is bool && (bool)val, Style = (Style)Resources["Switch"], Content = l }; e = c; g = () => c.IsChecked == true; }
                else if (type == "select") { var c = new ComboBox { ItemsSource = J.A(J.Get(f, "options")).Select(x => Convert.ToString(x)).ToList(), SelectedItem = Convert.ToString(val) }; e = c; g = () => c.SelectedItem; }
                else if (type == "color") { var c = Colors_("#" + ((int)J.N(f, "value", 0)).ToString("X6"), null); e = c.Item1; g = () => Convert.ToInt32(c.Item2().Substring(1), 16); }
                else if (type == "number" || type == "slider")
                {
                    var c = new TextBox { Text = J.S(f, "value"), Width = 120, HorizontalAlignment = HorizontalAlignment.Left }; e = c;
                    g = () => { double d; if (!double.TryParse(c.Text.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) throw new ClockException("« " + l + " » doit être un nombre.", 0); return d == Math.Floor(d) && Math.Abs(d) < 1e9 ? (object)(int)d : d; };
                }
                else if ((key + l).ToLower().Contains("icon")) { var c = new ComboBox { IsEditable = true, ItemsSource = icons, Text = Convert.ToString(val) }; e = c; g = () => c.Text; }
                else { var c = new TextBox { Text = Convert.ToString(val), MaxLength = (int)J.N(f, "maxlen", 0) }; e = c; g = () => c.Text; }
                if (type != "bool") p.Children.Add(M(T(l + (unit == "" ? "" : " (" + unit + ")"), 14, true, null), 0, 12, 0, 4)); else e.Margin = new Thickness(0, 14, 0, 0);
                p.Children.Add(e); if (J.S(f, "help") != "") p.Children.Add(T(J.S(f, "help"), 13, false, "#5A6275")); get.Add(Tuple.Create(key, val, g));
            }
            if (get.Count == 0) p.Children.Add(T("Rien à régler ici.", 14, false, null));
            var back = Btn("Retour", false, LoadTab);
            var save = Btn("Enregistrer", true, async () =>
            {
                var d = new Dictionary<string, object>(); foreach (var x in get) { var v = x.Item3(); if (J.Str(v) != J.Str(x.Item2)) d[x.Item1] = v; }
                if (d.Count > 0) { var r = await clock.Json("PATCH", "/api/v1/apps/" + n + "/config", d); if (J.Get(r, "error") != null) throw new ClockException("Enregistré, mais l'appli signale une erreur.", 0); }
                Say("Réglages de " + lab + " enregistrés.", false); await LoadTab();
            });
            nav++; page.Content = Card(Col(T(lab, 18, true, null), p, M(Row(save, back), 0, 18, 0, 0)));
        }

        // ---------- Animations ----------
        async Task<List<Tuple<string, long>>> IconFiles()
        { return J.A(J.Get(await clock.Get("/api/v1/files?dir=/ICONS"), "files")).Select(f => Tuple.Create(J.S(f, "name"), (long)J.N(f, "size", 0))).OrderBy(f => f.Item1, StringComparer.OrdinalIgnoreCase).ToList(); }
        async Task<UIElement> Animations(int my)
        {
            var o = await clock.Get("/api/v1/files?dir=/ICONS"); double used = J.N(o, "usedBytes", 0), tot = Math.Max(1, J.N(o, "totalBytes", 1));
            var files = J.A(J.Get(o, "files")).Select(f => Tuple.Create(J.S(f, "name"), (long)J.N(f, "size", 0))).Where(f => f.Item1.ToLower().EndsWith(".gif")).OrderBy(f => f.Item1).ToList(); var sel = await clock.Selected();
            var p = Col(M(T("Ajoute des GIF et active ceux que l'horloge doit montrer. Ils passent l'un après l'autre dans « Mes animations ». Bouton du milieu de l'horloge : animation suivante.", 14, false, "#5A6275"), 2, 0, 0, 10),
                M(Split(T("Mémoire de l'horloge utilisée : " + Math.Round(100 * used / tot) + " %", 14, false, "#5A6275"), new Border()), 2, 0, 0, 10), M(Row(Btn("Dessiner une animation…", true, () => Draw(null)), Btn("Effets lumineux…", true, Effects), brouillon == null ? new Border() : (UIElement)Btn("Reprendre mon dessin", false, () => Draw(null, brouillon))), 0, 0, 0, 10), SearchBar(), M(Row(Btn("Parcourir les GIF", false, Explore), Btn("Convertir une vidéo ou recadrer un GIF…", false, VideoHome), Btn("Ajouter un fichier…", false, Add)), 0, 0, 0, 12));
            if (files.Count == 0) p.Children.Add(Card(T("Aucune animation pour l'instant. Une image trop grande est réduite automatiquement à la taille de l'écran.", 14, false, null)));
            foreach (var f in files)
            {
                string file = f.Item1, id = Clean(file); var v = new Leds(clock.H > 8 ? 4 : 6) { Width = 176, Margin = new Thickness(0, 0, 16, 0) }; v.Show(new int[clock.W * clock.H], clock.W, clock.H);
                var info = T(Size(f.Item2), 13, false, "#5A6275"); bool heavy = f.Item2 > MaxGif; if (heavy) { info.Text += ", trop lourde pour l'horloge"; info.Foreground = B("#B3261E"); }
                var sw = Switch(null, sel.Contains(id), async on =>
                {
                    if (on && heavy) throw new ClockException("Cette animation est trop lourde pour l'horloge.", 0); if (on && id.Contains(",")) throw new ClockException("Ce nom contient une virgule : renomme le fichier et ajoute-le à nouveau.", 0);
                    var l = await clock.Selected(); l.RemoveAll(x => !files.Any(y => Clean(y.Item1) == x)); l.Remove(id); if (on) l.Add(id); await SaveSelection(l); Say(on ? id + " est dans « Mes animations »." : id + " est retirée.", false);
                });
                var show = Btn("Montrer", false, async () => { await clock.Json("POST", "/api/v1/notifications", new Dictionary<string, object> { { "icon", id }, { "text", "" }, { "durationMs", 15000 }, { "stack", false }, { "wakeup", true } }); Say(id + " s'affiche pendant 15 secondes.", false); });
                var del = M(Btn("Supprimer", false, async () =>
                {
                    if (!Dialog("Supprimer « " + id + " » ?", "Elle sera retirée de l'horloge. En cas d'erreur, tu pourras la remettre avec « Annuler ».", "Supprimer", "Garder")) return;
                    var l = await clock.Selected(); if (l.Remove(id)) await SaveSelection(l); await clock.DeleteIcon(file); cache.Remove(CacheKey(file)); Say(id + " est supprimée.", false); await LoadTab();
                }), 0, 0, 0, 0);
                p.Children.Add(Card(Split(Row(M(sw, 0, 0, 14, 0), v, Col(T(id, 16, true, null), info)), Row(show, heavy ? new Border() : (UIElement)Btn("Modifier", false, () => Draw(file)), del))));
                var ff = f; var vv = v; var ig = heavy ? null : Preview(ff.Item1, vv, my);
            }
            return p;
        }
        readonly Dictionary<string, Anim> cache = new Dictionary<string, Anim>();
        string CacheKey(string file) { return clock.Host + "/" + file; }
        async Task<Anim> GetAnim(string file) { Anim a; if (cache.TryGetValue(CacheKey(file), out a)) return a; var k = CacheKey(file); int w = clock.W, h = clock.H; var d = await clock.Icon(file); a = await Task.Run(() => Anim.Load(d, w, h).Pad(w, h)); cache[k] = a; return a; }
        async Task Preview(string file, Leds v, int my) { try { if (my != nav) return; var a = await GetAnim(file); if (my == nav) playing.Add(Tuple.Create(v, a)); } catch { } }
        async Task SaveSelection(List<string> l)
        {
            var files = await IconFiles(); var ms = new List<int>();
            foreach (var id in l) { var f = files.First(x => Clean(x.Item1) == id); int t = (int)((await GetAnim(f.Item1)).TotalMs * 1.08); ms.Add(Math.Max(5000, Math.Min(75000, t < 7000 && t > 0 ? t * (int)Math.Ceiling(7000.0 / t) : t))); }
            var xy = new List<int[]>(); foreach (var id in l) { var a = await GetAnim(files.First(x => Clean(x.Item1) == id).Item1); xy.Add(new[] { a.OffX, a.OffY }); }
            await clock.SetSelected(l, ms, xy);
        }
        static string Size(long b) { return b < 1024 ? b + " octets" : Math.Round(b / 1024.0) + " Ko"; }
        async Task Add()
        {
            var d = new Microsoft.Win32.OpenFileDialog { Filter = "Images et GIF|*.gif;*.png;*.jpg;*.jpeg;*.bmp", Multiselect = true, Title = "Choisis une ou plusieurs images" }; if (d.ShowDialog(this) != true) return;
            await AddFiles(d.FileNames);
        }
        public async Task AddFiles(IEnumerable<string> paths)
        {
            var have = (await IconFiles()).Select(f => f.Item1.ToLower()).ToList(); int ok = 0; var bad = new List<string>();
            foreach (var path in paths)
            {
                string n = Regex.Replace(Path.GetFileNameWithoutExtension(path).Normalize(NormalizationForm.FormD), @"\p{Mn}", ""); n = Regex.Replace(n, "[^A-Za-z0-9_-]+", "-").Trim('-'); if (n == "") n = "image"; if (n.Length > 28) n = n.Substring(0, 28);
                Say("Envoi de " + n + "…", false);
                try
                {
                    int w = clock.W, h = clock.H; var raw = File.ReadAllBytes(path);
                    var a = await Task.Run(() => Anim.Load(raw, w, h)); bool same = raw.Length > 6 && raw[0] == 'G' && raw[1] == 'I'; using (var ms = new MemoryStream(raw)) using (var im = System.Drawing.Image.FromStream(ms)) same &= im.Width <= w && im.Height <= h;
                    var small = await Task.Run(() => a.Encode()); var data = same && raw.Length <= small.Length ? raw : small;
                    if (data.Length > MaxGif) { bad.Add(n + " (trop longue : " + Size(data.Length) + ", maximum " + Size(MaxGif) + ")"); continue; }
                    if (have.Contains(n.ToLower() + ".gif") && !Ask("« " + n + " » existe déjà sur l'horloge.")) continue;
                    await clock.Upload(n + ".gif", data); cache.Remove(CacheKey(n + ".gif")); ok++;
                }
                catch (ClockException e) { bad.Add(n + " (" + e.Message + ")"); }
                catch (Exception) { bad.Add(n + " (fichier illisible)"); }
            }
            await LoadTab(); string m = ok == 0 ? "" : ok == 1 ? "Animation ajoutée. Active-la pour la voir sur l'horloge. " : ok + " animations ajoutées. ";
            Say(m + (bad.Count > 0 ? "Non ajouté : " + string.Join(", ", bad) + "." : ""), bad.Count > 0);
        }

        // ---------- Message ----------
        Tuple<FrameworkElement, Func<string>> Colors_(string current, Func<string, Task> changed)
        {
            var p = new WrapPanel(); string val = current; var all = Swatches.ToList(); if (!all.Contains(current.ToUpper())) all.Add(current.ToUpper());
            Action paint = null; var bs = new List<Button>();
            foreach (var s in all)
            {
                var c = s; var b = new Button { Width = 38, Height = 38, Padding = new Thickness(0), Margin = new Thickness(0, 0, 8, 0), Background = B(c), ToolTip = c }; System.Windows.Automation.AutomationProperties.SetName(b, "Couleur " + c);
                b.Click += async (o, e) => { val = c; paint(); if (changed != null) await Try(() => changed(c)); }; bs.Add(b);
                p.Children.Add(new Border { Child = b, BorderThickness = new Thickness(1), BorderBrush = B("#C3C9D6"), CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 8, 6) }); b.Margin = new Thickness(0);
            }
            paint = () => { for (int i = 0; i < bs.Count; i++) { bool on = all[i] == val.ToUpper(); bs[i].Content = on ? "✓" : ""; bs[i].Foreground = "#FFFFFF#FFD200#00D2FF".Contains(all[i]) ? Brushes.Black : Brushes.White; } }; paint();
            return Tuple.Create((FrameworkElement)p, new Func<string>(() => val));
        }

        // ---------- Apparence ----------
        async Task<UIElement> Look()
        {
            var s = await clock.Get("/api/v1/settings"); Func<string, string, string> color = (k, d) => { var v = J.S(s, k); return Regex.IsMatch(v, "^#[0-9A-Fa-f]{6}$") ? v.ToUpper() : d; }; string text = color("textColor", "#FFFFFF");
            var br = Slide(1, 255, J.N(s, "brightness", 120), v => Math.Round(v / 2.55) + " %", v => clock.Setting("brightness", (int)v)); br.IsEnabled = !J.B(s, "autoBrightness");
            var auto = Switch("Adapter automatiquement à la lumière de la pièce", J.B(s, "autoBrightness"), async v => { await clock.Setting("autoBrightness", v); br.IsEnabled = !v; Say("C'est fait.", false); });
            var dur = Slide(3, 60, J.N(s, "appDurationMs", 7000) / 1000, v => v + " secondes", v => clock.Setting("appDurationMs", (int)v * 1000));
            var rot = Switch("Passer tout seul d'un écran à l'autre", J.B(s, "autoTransition"), async v => { await clock.Setting("autoTransition", v); Say("C'est fait.", false); });
            var low = await DaySettings(clock) != null; var note = T(low ? "En ce moment, ta programmation baisse la luminosité pour la nuit : un réglage fait ici ne tient que jusqu'au réveil." : "Pour une lumière douce la nuit, va dans l'onglet Programmation.", 13, false, low ? "#B3261E" : "#5A6275");
            var p = Col(Card(Col(T("Luminosité", 16, true, null), M(auto, 0, 10, 0, 12), br, M(note, 0, 10, 0, 0))), Card(Col(T("Défilement des écrans", 16, true, null), M(rot, 0, 10, 0, 12), T("Durée de chaque écran", 14, false, null), dur)));
            var styles = new[] { "Heure et jours de la semaine", "Calendrier, jours en bas", "Calendrier, jours en haut", "Calendrier découpé, jours en bas", "Calendrier découpé, jours en haut", "Grande horloge", "Binaire (pour les curieux)" };
            var face = new ComboBox { ItemsSource = styles, SelectedIndex = (int)J.N(s, "timeMode", 1), Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
            face.SelectionChanged += async (o, e) => await Try(async () => { await clock.Setting("timeMode", face.SelectedIndex); await clock.Json("PUT", "/api/v1/apps/active", new Dictionary<string, object> { { "name", "Time" } }); Say("Nouveau style d'horloge.", false); });
            var clk = Col(T("Horloge", 16, true, null), M(face, 0, 10, 0, 12), Switch("Afficher les secondes (style « Heure et jours » seulement)", J.B(s, "timeShowSeconds"), async v => { await clock.Setting("timeShowSeconds", v); Say("C'est fait.", false); })); if (clock.H == 8) p.Children.Add(Card(clk));
            var cs = Col(T("Couleurs", 16, true, null));
            foreach (var k in new[] { "timeColor|Heure", "dateColor|Date", "temperatureColor|Température", "humidityColor|Humidité" }) { var q = k.Split('|'); cs.Children.Add(M(T(q[1], 14, false, null), 0, 10, 0, 4)); cs.Children.Add(Colors_(color(q[0], text), async c => { await clock.Setting(q[0], c); Say("Couleur changée.", false); }).Item1); }
            p.Children.Add(Card(cs)); return p;
        }
        FrameworkElement Slide(double min, double max, double val, Func<double, string> fmt, Func<double, Task> f, int wait = 350)
        {
            var s = new Slider { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, val)), IsSnapToTickEnabled = true, TickFrequency = 1, Width = 340, VerticalAlignment = VerticalAlignment.Center }; var l = T(fmt(s.Value), 14, false, null); var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            tm.Tick += async (o, e) => { tm.Stop(); await Try(() => f(s.Value)); }; s.ValueChanged += (o, e) => { l.Text = fmt(s.Value); if (wait == 0) { var ig = f(s.Value); return; } tm.Stop(); tm.Start(); }; return Row(s, M(l, 14, 0, 0, 0));
        }

#if TEST
        // Essai automatique contre une horloge simulee : clique dans l'appli et enregistre des captures
        void Snap(string f) { UpdateLayout(); var r = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32); var v = new DrawingVisual(); using (var c = v.RenderOpen()) { c.DrawRectangle(Background, null, new Rect(0, 0, ActualWidth, ActualHeight)); c.DrawRectangle(new VisualBrush((Visual)Content) { Stretch = Stretch.None, AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, ActualWidth, ActualHeight)); } r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(f)) e.Save(s); }
        static IEnumerable<DependencyObject> Kids(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); yield return c; foreach (var k in Kids(c)) yield return k; } }
        async Task Go(string t) { tab = t; await Try(LoadTab); await Task.Delay(1500); }
        async Task Click(Func<Button, bool> w) { for (int i = 0; i < 40 && !Kids(this).OfType<Button>().Any(w); i++) await Task.Delay(100); Kids(this).OfType<Button>().First(w).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); await Task.Delay(1200); }
        async Task TestReprise(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            var w = System.Diagnostics.Stopwatch.StartNew(); while (clock == null && w.ElapsedMilliseconds < 8000) await Task.Delay(50); log.AppendLine("rouverte en " + w.ElapsedMilliseconds + " ms"); ck("derniere horloge rouverte", clock != null && clock.Host == host);
            await Task.Delay(500); ShowFinder(); await Task.Delay(6000); ck("changer d'horloge : reste sur la recherche", clock == null && known.Count > 0);
            File.WriteAllText(LastFile, host + "|autre-nom"); ck("autre horloge a la meme adresse : pas ouverte", !await Resume(new TextBlock()) && clock == null); File.WriteAllText(LastFile, "n'importe quoi"); ck("memoire abimee : ignoree", !await Resume(new TextBlock())); wanted = null;
            File.WriteAllText(LastFile, "192.0.2.1|x"); w.Restart(); ck("horloge eteinte : recherche", !await Resume(new TextBlock()) && w.ElapsedMilliseconds < 5000); wanted = null;
        }
        async Task TestFind(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); Lien.Folder = dir + "/vide"; Func<string, bool> has = x => Kids(page).OfType<TextBlock>().Any(t => t.Text.Contains(x)); Func<string, int> nb = x => Kids(page).OfType<Button>().Count(b => (b.Content as string) == x);
            ck("liens directs", Lien.Direct("https://giphy.com/gifs/cat-funny-3o7TKSjRrfIPjeiVyM") == "https://i.giphy.com/media/3o7TKSjRrfIPjeiVyM/giphy.mp4" && Lien.Direct("https://media1.giphy.com/media/v1.Y2lkPTc5/3o7TKSjRrfIPjeiVyM/giphy.gif?cid=1") == "https://i.giphy.com/media/3o7TKSjRrfIPjeiVyM/giphy.mp4" && Lien.Direct("https://a.fr/x.gif") == "https://a.fr/x.gif" && Lien.Direct("https://www.youtube.com/watch?v=aqz-KE-bpKQ") == null && Lien.Direct("https://giphy.com/search/cat") == null);
            await Go("Animations"); await Task.Delay(600); Snap(dir + "/14-animations.png"); findQ = "fusée"; var w = System.Diagnostics.Stopwatch.StartNew(); await Find(); log.AppendLine("recherche fusee " + w.ElapsedMilliseconds + " ms"); await Task.Delay(1500); Snap(dir + "/15-recherche.png"); ck("fusee : icones trouvees (" + nb("Ajouter") + ")", nb("Ajouter") >= 6); ck("sans outil : activation proposee", nb("Activer la recherche de vidéos") == 1);
            Lien.Folder = dir + "/../e/outil"; w.Restart(); findQ = "but rocket league"; await Find(); log.AppendLine("recherche avec videos " + w.ElapsedMilliseconds + " ms"); await Task.Delay(2500); foreach (var x in Kids(this).OfType<ScrollViewer>()) x.ScrollToVerticalOffset(600); await Task.Delay(300); Snap(dir + "/16-videos.png"); ck("videos trouvees (" + nb("Convertir") + ")", nb("Convertir") >= 6);
            findQ = "zzqxwv \" & calc"; await Find(); ck("recherche bizarre : pas d'erreur", has("Rien trouvé")); findQ = "football"; await Find(); await Task.Delay(300); ck("football", nb("Ajouter") >= 6); await Click(b => (b.Content as string) == "Ajouter"); await Task.Delay(3000); ck("ajout depuis la recherche", status.Text.Contains("Mes animations"));
            Lien.Folder = dir + "/vide"; await VideoPage("https://giphy.com/gifs/cat-funny-3o7TKSjRrfIPjeiVyM", true); w.Restart(); while (w.ElapsedMilliseconds < 12000 && !has("possibles")) await Task.Delay(100); ck("lien GIPHY converti sans outil", has("possibles")); await Task.Delay(700); ck("nouvelle page affichee depuis le haut", Kids(this).OfType<ScrollViewer>().Where(x => x.Content == page).All(x => x.VerticalOffset == 0)); foreach (var x in Kids(this).OfType<ScrollViewer>()) x.ScrollToEnd(); await Task.Delay(300); Snap(dir + "/17-giphy.png"); Lien.Forget();
        }
        async Task TestEcran(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); await Task.Delay(500); Func<Task<string>> code = async () => Encoding.UTF8.GetString(await c.Send("GET", "/api/v1/apps/script/MonEcran1", null, null, 5000));
            ck("bloque MonEcran7 et autres", !Clock.IsAllowed("PUT", "/api/v1/apps/script/MonEcran7") && !Clock.IsAllowed("DELETE", "/api/v1/apps/MonEcran12") && !Clock.IsAllowed("PUT", "/api/v1/apps/script/XMonEcran1"));
            foreach (var i in Ecran.Infos) { var x = new Ecran { Info = i[0], Icon = "a\"b", Text = "dit \"oui\" \\ é\nfin", Right = true, Color = "#12AB34", Hour = i[0] == "quot" ? 16 : -1, Min = 30, City = "Troyes", Lat = "48.30", Lon = "4.09", Year = 2024, Day = 29, Month = 2 }; if (i[0] == "compte") { x.Day = 25; x.Month = 12; x.Hour = 18; File.WriteAllText(dir + "/compteh.be", x.Script("MonEcran1", 32, 8)); x.Hour = -1; } var s = x.Script("MonEcran1", 32, 8); File.WriteAllText(dir + "/" + i[0] + ".be", s); var y = Ecran.Parse(s); int opens = Regex.Matches(s, @"^\s*(class|def|if)\b", RegexOptions.Multiline).Count, ends = Regex.Matches(s, @"^\s*end$", RegexOptions.Multiline).Count; ck("script " + i[0], y != null && y.Info == i[0] && y.Right && y.Color == "#12AB34" && y.City == "Troyes" && y.Min == 30 && y.Year == 2024 && opens == ends && !s.Contains("\r") && s.Length < 2600); }
            await Click(b => (b.Content as string) == "Créer un écran avec une icône…"); await Task.Delay(3500); var tiles = Kids(page).OfType<Button>().Where(b => b.Content is Leds).ToList(); ck("icones proposees (" + tiles.Count + ")", tiles.Count >= 12); await Click(b => (b.Content as string) == "Mettre sur l'horloge"); ck("sans icone : message", status.Text.Contains("icône"));
            tiles[2].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); await Task.Delay(400); Snap(dir + "/18-ecran.png"); await Click(b => (b.Content as string) == "Mettre sur l'horloge"); await Task.Delay(2300); var k = await code(); ck("ecran heure cree", k.Contains("hour(), minute()") && k.Contains("scroll_text(9, 6, 23")); ck("icone envoyee", (await IconFiles()).Any(f => Clean(f.Item1) == Ecran.Parse(k).Icon)); Snap(dir + "/19-liste.png");
            await Click(b => (b.Content as string) == "Modifier"); await Task.Delay(2500); Kids(page).OfType<RadioButton>().First(r => (r.Content as string) == "À droite").IsChecked = true; Kids(page).OfType<ComboBox>().First().SelectedIndex = 6; await Task.Delay(500); Snap(dir + "/20-droite.png"); await Click(b => (b.Content as string) == "Enregistrer"); await Task.Delay(2300); k = await code(); ck("ecran modifie : compte a rebours a droite", k.Contains("num_day(year(), 12, 25)") && k.Contains(", 24, 0)") && k.Contains("scroll_text(0, 6, 23")); await Click(b => (b.Content as string) == "Modifier"); await Task.Delay(2500); Kids(page).OfType<ComboBox>().First().SelectedIndex = 9; await Task.Delay(400); Snap(dir + "/21-minuteur.png"); Kids(page).OfType<ComboBox>().First().SelectedIndex = 8; await Task.Delay(400); Snap(dir + "/22-chaquejour.png"); Kids(page).OfType<ComboBox>().First().SelectedIndex = 11; await Task.Delay(300); Kids(page).OfType<TextBox>().First(x => x.IsVisible).Text = "Troyes"; await Click(b => (b.Content as string) == "Trouver"); await Task.Delay(1500); Snap(dir + "/23-meteo.png"); await Click(b => (b.Content as string) == "Enregistrer"); await Task.Delay(2800); k = await code(); ck("meteo enregistree", k.Contains("latitude=48.30&longitude=4.09"));
            var old = Ecran.Parse("# ecran: " + Convert.ToBase64String(Encoding.UTF8.GetBytes("compte\nx-1\n1\n#FFFFFF\n25\n12\n8\n8\nsalut"))); ck("ecran cree par la 1.5 relu", old != null && old.Hour == -1 && old.Day == 25 && old.Text == "salut");
            ck("un seul ecran", J.A(await c.Get("/api/v1/apps")).Count(a => IsEcran(J.S(a, "name"))) == 1);
        }
        async Task TestProg(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); await Task.Delay(500); Func<Task<List<Regle>>> rd = () => Rules();
            var l = new List<Regle> { new Regle(), new Regle { Type = "nuit", From = 13 * 60, To = 14 * 60, Days = "1000001" }, new Regle { Type = "msg", From = 420, Days = "0111110", Text = "Debout \"champion\" \\ !", Sound = "reveil", Hold = true }, new Regle { Type = "msg", From = 1000, Text = "coupe", On = false } }; var s = Regle.Script(l); File.WriteAllText(dir + "/prog.be", s); var z = Regle.Parse(s); ck("regles relues", z.Count == 4 && z[2].Text == l[2].Text && z[2].Hold && !z[3].On && z[1].Days == "1000001" && !s.Contains("coupe"));
            var ee = new Ecran { Icon = "a", From = 1200, To = 480, Days = "0100000" }; File.WriteAllText(dir + "/plage.be", ee.Script("MonEcran1", 32, 8)); File.WriteAllText(dir + "/plage2.be", new Ecran { Icon = "a", From = 480, To = 1200, Days = "0111110" }.Script("MonEcran1", 32, 8)); var e2 = Ecran.Parse(ee.Script("MonEcran1", 32, 8)); ck("plage relue", e2.From == 1200 && e2.To == 480 && e2.Days == "0100000");
            ck("version dans le titre", Title == c.Name + " – MyEasyAwtrixNG " + System.Diagnostics.FileVersionInfo.GetVersionInfo(System.Reflection.Assembly.GetExecutingAssembly().Location).FileVersion.Substring(0, 5)); await Go("Programmation"); ck("vide au depart", (await rd()).Count == 0); await Click(b => (b.Content as string) == "Couper / rallumer l'affichage"); await Task.Delay(400); ck("affichage coupe", !J.B(await c.Get("/api/v1/display"), "power")); Snap(dir + "/23-coupe.png"); await Click(b => (b.Content as string) == "Couper / rallumer l'affichage"); await Task.Delay(400); ck("affichage rallume", J.B(await c.Get("/api/v1/display"), "power")); await Click(b => (b.Content as string) == "Éteindre l'écran la nuit"); await Task.Delay(300); Snap(dir + "/24-nuit.png"); int soon = (DateTime.Now.Hour + 2) % 24; Kids(page).OfType<ComboBox>().ElementAt(0).SelectedItem = soon; Kids(page).OfType<ComboBox>().ElementAt(2).SelectedItem = (soon + 1) % 24; await Click(b => (b.Content as string) == "Enregistrer"); await Task.Delay(700); var r = await rd(); ck("nuit programmee", r.Count == 1 && r[0].From == soon * 60);
            await Click(b => (b.Content as string) == "Programmer un message ou un réveil"); await Task.Delay(300); await Click(b => (b.Content as string) == "Enregistrer"); ck("message vide refuse", status.Text.Contains("Écris")); Kids(page).OfType<TextBox>().First(x => x.IsVisible).Text = "Bonne journée !"; Snap(dir + "/25-message.png"); await Click(b => (b.Content as string) == "Enregistrer"); await Task.Delay(700); r = await rd(); ck("message programme", r.Count == 2 && r[1].Text == "Bonne journée !" && r[1].Days == "0111110");
            await c.Send("PUT", "/api/v1/apps/script/MonEcran1", Encoding.UTF8.GetBytes(new Ecran { Icon = "a" }.Script("MonEcran1", 32, 8)), "text/plain", 5000); await Go("Programmation"); await Task.Delay(300); Snap(dir + "/26-programmation.png"); await Click(b => (b.Content as string) == "Choisir les heures"); await Task.Delay(200); Kids(page).OfType<CheckBox>().First().IsChecked = false; await Task.Delay(200); Snap(dir + "/27-heures.png"); await Click(b => (b.Content as string) == "Enregistrer"); await Task.Delay(500); ck("heures d'un ecran", (await ReadEcran("MonEcran1")).From == 480);
            ck("invisible dans Ecrans", !J.A(await c.Get("/api/v1/apps")).Where(Clock.IsVisible).Any(a => J.S(a, "name") == Prog)); var sw = Kids(page).OfType<CheckBox>().First(); sw.IsChecked = false; sw.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); await Task.Delay(700); r = await rd(); ck("regle desactivee", !r[0].On && r[1].On); await SaveRules(new List<Regle>(), false); ck("tout supprime", (await rd()).Count == 0); ck("nom dans le titre", Title == c.Name + " – " + AppTitle && c.Name != ""); ShowFinder(false); ck("titre sans horloge", Title == AppTitle);
        }
        async Task TestDessin(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); await Task.Delay(500); Func<string, Task> hit = t => Click(b => (b.Content as string) == t); int fw = c.W;
            // memes images dans l'appli et dans le programme de l'horloge : verifie ensuite par berry.py
            var when = new DateTime(2026, 12, 24, 17, 3, 42); int nb = 0; var outp = new StringBuilder(); foreach (var st in new[] { "fin", "grand", "carre", "gras" }) foreach (var bk in new[] { "noir", "arc", "etoiles", "neige", "anim" }) { var x = new Pendule { Style = st, Back = bk, Anim = "a", Mode = new[] { "unie", "deux", "arc" }[nb % 3], Bar = new[] { "rien", "secondes", "jours" }[nb / 2 % 3], Pos = new[] { "centre", "gauche", "droite" }[nb % 3], Secs = nb % 2 == 0, Blink = nb % 4 != 1, Edge = nb % 3 == 1, C1 = "#12AB34", C2 = "#FF7000", From = 480, To = 1200 }; var s = x.Script("MaPendule1", 32, 8); File.WriteAllText(dir + "/pend" + nb + ".be", s); var y = Pendule.Read(s); if (y == null || y.Script("MaPendule1", 32, 8) != s || s.Length > 3600) ck("pendule relue " + nb + " " + s.Length, false); var px = new int[256]; x.Render(px, 32, 8, when, 123456, null); outp.AppendLine(string.Join(",", px)); nb++; }
            foreach (var at in Enumerable.Range(0, 60)) { int sec = at, ms = new[] { 0, 130, 370, 500, 790, 999 }[at % 6]; var x = new Pendule { Style = nb % 2 == 0 ? "gras" : "fin", Bar = "tour", Pos = "droite", Secs = nb % 3 == 0, Edge = true, Back = nb % 4 == 1 ? "etoiles" : "noir", C1 = "#12AB34", C2 = "#FF7000", From = 480, To = 1200 }; var s = x.Script("MaPendule1", 32, 8); File.WriteAllText(dir + "/pend" + nb + ".be", s); var y = Pendule.Read(s); if (y == null || y.Script("MaPendule1", 32, 8) != s || s.Length > 4400) ck("tour relu " + nb + " " + s.Length, false); var px = new int[256]; x.Render(px, 32, 8, new DateTime(2026, 12, 24, 17, 3, sec, ms), 123456, null); outp.AppendLine(string.Join(",", px)); nb++; if (sec == 59 && Enumerable.Range(0, 256).Any(i => (i < 32 || i >= 224 || i % 32 == 0 || i % 32 == 31) && px[i] == 0)) ck("tour complet a 59 s", false); }
            File.WriteAllText(dir + "/pend.txt", outp.ToString()); int nm = 0; var o2 = new StringBuilder(); foreach (var mo in Pendule.Moves.Select(z => z.Split('|')[0])) foreach (var bk in new[] { "noir", "pong", "code" }) foreach (var at in new[] { 0, 90, 260, 470, 700, 999, 1500 })
            {
                var x = new Pendule { Move = mo, Back = bk, Style = new[] { "fin", "grand", "carre", "gras" }[nm % 4], Secs = nm % 3 == 0, Edge = nm % 5 == 0, Bar = new[] { "rien", "secondes", "jours", "tour" }[nm / 2 % 4], Mode = new[] { "unie", "deux", "arc" }[nm % 3], Blink = nm % 2 == 0, C1 = "#12AB34", C2 = "#FF7000" }; var s = x.Script("MaPendule1", 32, 8); File.WriteAllText(dir + "/mouv" + nm + ".be", s); var y = Pendule.Read(s); if (y == null || y.Script("MaPendule1", 32, 8) != s || s.Length > 7000) ck("mouvement relu " + nm + " " + s.Length, false);
                var px = new int[256]; var when2 = new DateTime(2026, 12, 24, 20, 0, 0).AddMilliseconds(at); x.Render(px, 32, 8, when2, 123456, null); o2.AppendLine(at + ";" + string.Join(",", px)); nm++;
            }
            File.WriteAllText(dir + "/mouv.txt", o2.ToString()); ck("126 mouvements", nm == 126); ck("80 modeles d'horloge", nb == 80);
            await Go("Animations"); await hit("Dessiner une animation…"); await hit("Enregistrer"); ck("sans nom : message", status.Text.Contains("nom")); Func<Brouillon> br = () => brouillon;
            souris(2, 3, "down"); souris(6, 3, "move"); souris(6, 3, "up"); ck("trait au crayon", br().A.Frames[0].Skip(3 * fw + 2).Take(5).All(v => v == 0xFFFFFF) && br().A.Frames[0].Count(v => v != 0) == 5); souris(4, 3, "erase"); souris(4, 3, "up"); ck("gomme", br().A.Frames[0].Count(v => v != 0) == 4); await hit("Annuler"); ck("annuler", br().A.Frames[0].Count(v => v != 0) == 5);
            await Click(b => (b.ToolTip as string) == "#005AFF"); Kids(page).OfType<RadioButton>().First(b => (b.Content as string) == "Remplir").IsChecked = true; souris(20, 0, "down"); souris(20, 0, "up"); ck("remplir", br().A.Frames[0].Count(v => v == 0x005AFF) == fw * c.H - 5);
            await hit("+ Image vide"); ck("image vide", br().A.Frames.Count == 2 && br().Cur == 1); await Click(b => (b.ToolTip as string) == "Cheval"); souris(16, 4, "down"); souris(16, 4, "up"); ck("tampon", br().A.Frames[1].Count(v => v != 0) > 35); await hit("Animer cette image"); ck("defilement", br().A.Frames.Count == 1 + fw && br().A.Delays.Count == 1 + fw); Snap(dir + "/28-dessin.png"); Kids(page).OfType<ScrollViewer>().Any(); 
            foreach (var k in Enumerable.Range(0, Dessin.Moves.Length)) if (Dessin.Animate(br().A.Frames[1], fw, c.H, k).Any(f => f.Length != fw * c.H)) ck("mouvement " + k, false); await Go("Animations"); ck("reprise proposee", Kids(page).OfType<Button>().Any(b => (b.Content as string) == "Reprendre mon dessin")); await hit("Reprendre mon dessin"); Kids(page).OfType<TextBox>().Last(x => System.Windows.Automation.AutomationProperties.GetName(x) == "Nom de l'animation").Text = "Mon été"; Kids(this).OfType<ScrollViewer>().Last(x => x.Content == page).ScrollToVerticalOffset(520); await Task.Delay(300); Snap(dir + "/29-dessin-bas.png"); await hit("Enregistrer"); await Task.Delay(1000);
            var got = (await IconFiles()).Select(f => Clean(f.Item1)).FirstOrDefault(f => f.StartsWith("Mon")); ck("enregistre " + got, got != null && (await c.Selected()).Contains(got) && brouillon == null); var an = Anim.Load(await c.Icon(got + ".gif"), fw, c.H); ck("relu : " + an.Frames.Count + " images", an.Frames.Count == 1 + fw); Snap(dir + "/30-animations.png");
            await Draw(got + ".gif"); await Task.Delay(300); souris(0, 0, "down"); souris(0, 0, "up"); await hit("Enregistrer"); await Task.Delay(1000); ck("modifie sans question", (await IconFiles()).Count(f => f.Item1.StartsWith("Mon")) == 1 && Anim.Load(await c.Icon(got + ".gif"), fw, c.H).Frames[0][0] == 0xFFFFFF);
            await Draw(null); await Task.Delay(400); Kids(page).OfType<RadioButton>().First(b => (b.Content as string) == "Petite icône 8 × 8").IsChecked = true; await Click(b => (b.ToolTip as string) == "Cœur"); souris(4, 4, "down"); souris(4, 4, "up"); Kids(page).OfType<TextBox>().Last(x => System.Windows.Automation.AutomationProperties.GetName(x) == "Nom de l'animation").Text = "coeur"; await hit("Enregistrer"); await Task.Delay(800); var ic = Anim.Load(await c.Icon("coeur.gif"), fw, c.H); ck("icone 8 x 8", ic.W == 8 && ic.H == 8 && !(await c.Selected()).Contains("coeur"));
            await Go("Écrans"); await hit("Créer mon horloge (volets, F1, cheval…)"); await Task.Delay(1500); Snap(dir + "/31-horloge.png"); Kids(page).OfType<RadioButton>().First(b => (b.Content as string) == "Une de mes animations").IsChecked = true; await hit("Mettre sur l'horloge"); ck("fond manquant : message", status.Text.Contains("fond")); await Click(b => (b.ToolTip as string) == got); Kids(this).OfType<ScrollViewer>().Last(x => x.Content == page).ScrollToVerticalOffset(330); await Task.Delay(400); Snap(dir + "/32-fond.png"); await hit("Mettre sur l'horloge"); await Task.Delay(2300); var pd = await ReadEcran("MaPendule1") as Pendule; ck("horloge creee", pd != null && pd.Anim == got && pd.Back == "anim"); ck("heure habituelle masquee", !J.B(J.A(await c.Get("/api/v1/apps")).First(a => J.S(a, "name") == "Time"), "enabled")); Snap(dir + "/33-ecrans.png");
            await Go("Programmation"); ck("heures de l'horloge", Kids(page).OfType<Button>().Any(b => (b.Content as string) == "Choisir les heures")); await Go("Écrans"); await EditPendule(null); await Task.Delay(500); await Click(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Modèle Secondes tout autour"); await Task.Delay(1200); ck("tour : reglages utiles seulement", !Kids(page).OfType<RadioButton>().Any(b => (b.Content as string) == "Grands" && b.IsVisible) && Kids(page).OfType<RadioButton>().First(b => (b.Content as string) == "Secondes tout autour").IsChecked == true); Snap(dir + "/37-tour.png"); { var pl = new System.Text.StringBuilder(); foreach (var q in Pendule.Models.Skip(6)) for (int z = 0; z < 6; z++) { var px = new int[256]; var hh = new DateTime(2026, 12, 24, 20, 0, 0).AddMilliseconds(q.Move == "voiture" || q.Move == "cheval" ? 150 + z * 330 : z * 150); q.Render(px, 32, 8, hh, 4000 + z * 700, null); pl.AppendLine(string.Join(",", px)); } File.WriteAllText(dir + "/modeles.txt", pl.ToString()); Kids(this).OfType<ScrollViewer>().Last(x => x.Content == page).ScrollToVerticalOffset(330); await Task.Delay(300); Snap(dir + "/38-mouv.png"); } await hit("Mettre sur l'horloge"); await Task.Delay(2300); var pt = await ReadEcran("MaPendule2") as Pendule; ck("tour cree", pt != null && pt.Bar == "tour"); ck("noms bloques", !Clock.IsAllowed("PUT", "/api/v1/apps/script/MaPendule4") && !Clock.IsAllowed("DELETE", "/api/v1/apps/Time"));
        }
        async Task TestMessage(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); await Task.Delay(500); Func<string, Task> hit = t => Click(b => (b.Content as string) == t); Action<string> on = t => Kids(page).OfType<RadioButton>().First(b => (b.Content as string) == t).IsChecked = true; Func<string> last = () => { using (var f = new FileStream(dir + "/requetes.txt", FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var r = new StreamReader(f)) return r.ReadToEnd().Split('\n').Last(l => l.StartsWith("POST /api/v1/notifications")); };
            int bad = 0; var word = Tampon.Word("Un message assez long pour defiler", 1); foreach (var m in Envoi.Moves) foreach (var x in Envoi.Effets) foreach (var d in new[] { "", "overlay:snow" }) for (int q = 0; q < 40; q++) { var v = new Envoi { Text = "a", Move = m.Split('|')[0], Fx = x.Split('|')[0], Decor = d, Push = q % 2 == 0 }; var px = new int[256]; var ic = new Anim { W = 8, H = 8 }; ic.Frames.Add(Enumerable.Repeat(0xFF, 64).ToArray()); ic.Delays.Add(100); v.Render(px, 32, 8, q * 0.37, q % 5 == 0 ? Tampon.Word("OK", 1) : word, q % 3 == 0 ? null : ic); if (px.Any(p => p < 0 || p > 0xFFFFFF)) bad++; } ck("apercus sans erreur", bad == 0);
            await Go("Message"); await hit("Envoyer sur l'horloge"); ck("message vide refuse", status.Text.Contains("Écris")); Kids(page).OfType<TextBox>().First(x => x.IsVisible).Text = "Bravo Camille !"; await hit("Envoyer sur l'horloge"); ck("simple", last().Contains("Bravo Camille") && last().Contains("\"mode\":\"wrap\"") && !last().Contains("palette") && !last().Contains("\"icon\""));
            on("Aller-retour"); on("Fondu"); on("Rapide"); await Task.Delay(300); Snap(dir + "/34-message.png"); await hit("Envoyer sur l'horloge"); ck("rebond, fondu, rapide", last().Contains("bounce") && last().Contains("textFadeMs") && last().Contains("160")); await hit("Anniversaire"); ck("ambiance garde mon texte", envoi.Text == "Bravo Camille !" && envoi.Fx == "arc" && envoi.Decor == "effect:Fireworks"); await hit("Envoyer sur l'horloge"); ck("couleurs par lettre et decor", last().Contains("\"color\":\"#FF0000\"") && !last().Contains("Rainbow") && J.Str(envoi.Body("")).Contains("Fireworks"));
            await Task.Delay(2000); var tiles = Kids(page).OfType<Button>().Where(b => b.Content is Leds).ToList(); ck("icones proposees (" + tiles.Count + ")", tiles.Count >= 12); tiles.Last().RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); await Task.Delay(300); int nf = (await IconFiles()).Count; await hit("Envoyer sur l'horloge"); ck("icone de la galerie jointe", last().Contains("data:image/gif;base64,") || (await IconFiles()).Count > nf); Kids(this).OfType<ScrollViewer>().Last(x => x.Content == page).ScrollToVerticalOffset(560); await Task.Delay(400); Snap(dir + "/35-icones.png"); await Go("Écrans"); await Go("Message"); ck("message garde en changeant d'onglet", Kids(page).OfType<TextBox>().First(x => x.IsVisible).Text == "Bravo Camille !" && envoiPick != null); Snap(dir + "/36-garde.png");
            envoi.Text = new string('é', 200); envoi.Fx = "arc"; envoi.Decor = "effect:Matrix"; var rnd = new Random(1); var big = new Anim { W = 8, H = 8 }; for (int q = 0; q < 40; q++) { big.Frames.Add(Enumerable.Range(0, 64).Select(z => rnd.Next(8) * 0x202020).ToArray()); big.Delays.Add(100); } envoiPick = new Pick { Id = "lourde", A = big, Data = big.Encode() }; log.AppendLine("icone lourde : " + envoiPick.Data.Length + " octets"); await LoadTab(); await Task.Delay(500); await hit("Envoyer sur l'horloge"); await Task.Delay(500); ck("message long : icone enregistree a part", (await IconFiles()).Any(f => f.Item1 == "lourde.gif") && last().Contains("\"icon\":\"lourde\"") && !last().Contains("base64"));
        }
        async Task TestVrai(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); Lien.Folder = dir + "/outil"; var w = System.Diagnostics.Stopwatch.StartNew(); if (!Lien.Ready) await Lien.Install(x => { }, System.Threading.CancellationToken.None); log.AppendLine("installation " + w.ElapsedMilliseconds + " ms"); ck("vrais outils installes et verifies", Lien.Ready);
            int k = 0; foreach (var u in File.ReadAllLines(dir + "/liens.txt")) { k++; w.Restart(); try { var f = await Lien.Get(u, x => { }, System.Threading.CancellationToken.None); long t1 = w.ElapsedMilliseconds; await ConvertVideo(f); var ss = Kids(page).OfType<Slider>().ElementAt(1); ss.Value = 20; await Task.Delay(3000); Snap(dir + "/vrai-" + k + ".png"); ck("vrai lien " + k + " (telecharge en " + t1 + " ms)", Kids(page).OfType<TextBlock>().Any(t => t.Text.Contains("possibles"))); } catch (ClockException e) { log.AppendLine((u.Contains("vimeo") ? "OK    vimeo explique : " : "ECHEC " + u + " : ") + e.Message); } }
            Lien.Forget();
        }
        async Task TestLien(Clock c, string dir, Action<string, bool> ck, StringBuilder log)
        {
            ck("liens : nettoyage", Lien.Clean("Regarde https://vm.tiktok.com/abc/ !") == "https://vm.tiktok.com/abc/" && Lien.Clean("youtu.be/abc") == "https://youtu.be/abc" && Lien.Clean("file:///C:/x") == null && Lien.Clean("bonjour") == null && Lien.Clean("--exec calc") == null && !(Lien.Clean("https://a.fr/x\" --exec calc") ?? "").Contains("exec") && !(Lien.Clean("https://a.fr/x\"--exec") ?? "").Contains("\""));
            Lien.Folder = dir + "/outil"; if (File.Exists(Lien.Exe)) File.Delete(Lien.Exe); File.Delete(Path.Combine(Lien.Folder, "qjs.exe")); Lien.JsUrl = "http://" + c.Host + "/yt/bon/qjs.exe"; bool js = false; try { await Lien.Install(x => { }, System.Threading.CancellationToken.None); } catch (ClockException e) { js = e.Message.Contains("ne correspond pas"); } ck("moteur JS falsifie : refuse", js && !Lien.Ready); using (var fs = File.OpenRead(dir + "/faux-ytdlp.exe")) using (var sh = System.Security.Cryptography.SHA256.Create()) Lien.JsHash = BitConverter.ToString(sh.ComputeHash(fs)).Replace("-", "");
            Lien.Source = "http://" + c.Host + "/yt/faux/"; bool bad = false; try { await Lien.Install(x => { }, System.Threading.CancellationToken.None); } catch (ClockException e) { bad = e.Message.Contains("ne correspond pas"); } ck("empreinte fausse : refuse", bad && !Lien.Ready);
            Lien.Source = "http://" + c.Host + "/yt/bon/"; await Lien.Install(x => { }, System.Threading.CancellationToken.None); ck("empreinte juste : installe", Lien.Ready);
            await Go("Animations"); await VideoHome(); await Task.Delay(300); Snap(dir + "/10-lien.png"); Func<TextBox> tb = () => Kids(page).OfType<TextBox>().First();
            tb().Text = "coucou"; await Click(b => (b.Content as string) == "Récupérer la vidéo"); ck("texte sans lien : message", status.Text.Contains("lien complet"));
            tb().Text = "https://exemple.fr/prive"; await Click(b => (b.Content as string) == "Récupérer la vidéo"); await Task.Delay(2500); ck("video privee : message", status.Text.Contains("privée"));
            tb().Text = "https://exemple.fr/lent"; var g = Kids(page).OfType<Button>().First(b => (b.Content as string) == "Récupérer la vidéo"); g.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); await Task.Delay(1500); Snap(dir + "/11-lien-attente.png"); ck("avancement affiche", Kids(page).OfType<TextBlock>().Any(t => t.Text.Contains("42 %"))); await Click(b => (b.Content as string) == "Annuler"); await Task.Delay(1500); ck("annulation", status.Text.Contains("annulé") && !System.Diagnostics.Process.GetProcessesByName("yt-dlp").Any(x => { try { return Path.GetFullPath(x.MainModule.FileName) == Path.GetFullPath(Lien.Exe); } catch { return false; } }));
            File.SetLastWriteTimeUtc(Lien.Exe, DateTime.UtcNow.AddDays(-9)); tb().Text = "https://exemple.fr/perime"; await Click(b => (b.Content as string) == "Récupérer la vidéo"); await Task.Delay(3000); ck("outil ancien : mis a jour puis reussite", File.GetLastWriteTimeUtc(Lien.Exe) > DateTime.UtcNow.AddDays(-1) && Kids(page).OfType<TextBlock>().Any(t => t.Text.StartsWith("Ça rentre")));
            Lien.Forget();
        }
        async Task TestPlus(Clock c, string dir, Action<string, bool> ck, StringBuilder log)
        {
            useHub = false; await Go("Animations"); await Explore(); for (int z = 0; z < 48 && (z < 8 || playing.Count < 16); z++) await Task.Delay(250); Snap(dir + "/12-galerie.png"); ck("galerie : apercus animes (" + playing.Count + ")", playing.Count > 15); await Click(b => (b.Content as string) == "Ajouter"); await Task.Delay(1200); ck("ajout depuis la galerie, sans cle", status.Text.Contains("Mes animations")); gallery = "sport"; await Explore(); await Task.Delay(1500); Snap(dir + "/13-sport.png"); ck("galerie : sport", Kids(page).OfType<TextBlock>().Any(t => t.Text.Contains("images compatibles"))); useHub = true;
            Hub.TestToken(""); await Explore(); for (int z = 0; z < 48 && (z < 4 || Kids(page).OfType<Image>().Count(i => i.Source != null) < 24); z++) await Task.Delay(250); Snap(dir + "/6-explorer.png"); int tiles = Kids(page).OfType<Button>().Count(b => (b.Content as string) == "Ajouter"), pics = Kids(page).OfType<Image>().Count(i => i.Source != null); ck("explorateur : 24 vignettes", tiles == 24); ck("explorateur : apercus lus (" + pics + ")", pics > 20);
            await Click(b => (b.Content as string) == "Ajouter"); ck("sans cle : explication", status.Text.Contains("clé"));
            Hub.TestToken("cle-essai"); Hub.DownloadBase = "http://" + c.Host + "/hub/"; await Explore(); await Task.Delay(500); await Click(b => (b.Content as string) == "Ajouter"); await Task.Delay(1500); ck("ajout depuis le Hub", status.Text.Contains("Mes animations")); 
            Hub.TestToken("mauvaise"); await Explore(); await Task.Delay(400); await Click(b => (b.Content as string) == "Ajouter"); ck("cle refusee : message", status.Text.Contains("refuse la clé")); Say("", false);
            var sw = System.Diagnostics.Stopwatch.StartNew(); await ConvertVideo(dir + "/essai.mp4"); log.AppendLine("conversion en " + sw.ElapsedMilliseconds + " ms"); await Task.Delay(600); Snap(dir + "/7-video.png"); var sv = Kids(page).OfType<Slider>().First(); sv.Value = 2; await Task.Delay(1500); foreach (var x in Kids(this).OfType<ScrollViewer>()) x.ScrollToEnd(); await Task.Delay(300); Snap(dir + "/8-video-bas.png");
            Kids(page).OfType<RadioButton>().Last().IsChecked = true; await Task.Delay(3000); await Click(b => (b.Content as string) == "Envoyer sur l'horloge"); await Task.Delay(1500); ck("video envoyee", status.Text.StartsWith("essai est sur")); ck("video animee", (await GetAnim("essai.gif")).Frames.Count > 20); ck("video activee", (await c.Selected()).Contains("essai"));
            await ConvertVideo(dir + "/grand.gif"); Kids(page).OfType<RadioButton>().Last().IsChecked = true; Kids(page).OfType<Slider>().Last().Value = 30; var w2 = System.Diagnostics.Stopwatch.StartNew(); await Task.Delay(600); while (w2.ElapsedMilliseconds < 15000 && Kids(page).OfType<TextBlock>().Any(t => t.Text.StartsWith("Lecture de la"))) await Task.Delay(100); log.AppendLine("30 s de GIF bruite lues en " + w2.ElapsedMilliseconds + " ms : " + string.Join(" / ", Kids(page).OfType<TextBlock>().Where(t => t.Text.Contains("possibles") || t.Text.EndsWith(" s")).Select(t => t.Text)) + " ; boutons : " + string.Join(", ", Kids(page).OfType<Button>().Select(b => b.Content + "=" + b.IsVisible))); ck("GIF bruite trop lourd detecte", Kids(page).OfType<Button>().Any(b => (b.Content as string) == "Ajuster pour que ça rentre" && b.IsVisible)); await Click(b => (b.Content as string) == "Ajuster pour que ça rentre"); await Task.Delay(3500); foreach (var x in Kids(this).OfType<ScrollViewer>()) x.ScrollToEnd(); await Task.Delay(200); ck("ajuste automatiquement", Kids(page).OfType<TextBlock>().Any(t => t.Text.StartsWith("Ça rentre"))); Snap(dir + "/9-ajuste.png");
            bool bad = false; File.WriteAllText(dir + "/faux.mp4", "x"); try { await ConvertVideo(dir + "/faux.mp4"); } catch (ClockException) { bad = true; } ck("video illisible : message", bad); await clock.SetSelected(new List<string>(), new List<int>(), new List<int[]>()); Say("", false);
        }
        public async Task RunTest(string host, string dir, string gif)
        {
            var log = new StringBuilder(); Action<string, bool> ck = (n, ok) => log.AppendLine((ok ? "OK    " : "ECHEC ") + n);
            try
            {
                Copie.Folder = dir + "/sauvegardes"; var part = Environment.GetEnvironmentVariable("PART"); if (part == "N") { await TestMaj(dir, ck, () => File.WriteAllText(dir + "/resultatN.txt", log.ToString())); File.WriteAllText(dir + "/resultatN.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "M") { await TestLum(host, dir, ck, log); File.WriteAllText(dir + "/resultatM.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "L") { await TestNeuf(host, dir, ck, log); File.WriteAllText(dir + "/resultatL.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "K") { await TestSauve(host, dir, ck, log); File.WriteAllText(dir + "/resultatK.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "J") { await TestMessage(host, dir, ck, log); File.WriteAllText(dir + "/resultatJ.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "I") { await TestDessin(host, dir, ck, log); File.WriteAllText(dir + "/resultatI.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "H") { await TestProg(host, dir, ck, log); File.WriteAllText(dir + "/resultatH.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "G") { await TestEcran(host, dir, ck, log); File.WriteAllText(dir + "/resultatG.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "F") { await TestFind(host, dir, ck, log); File.WriteAllText(dir + "/resultatF.txt", log.ToString()); Application.Current.Shutdown(); return; } if (part == "D" || part == "E") { if (part == "D") await TestReprise(host, dir, ck, log); else await TestVrai(host, dir, ck, log); File.WriteAllText(dir + "/resultat" + part + ".txt", log.ToString()); Application.Current.Shutdown(); return; }
                foreach (var x in new[] { "GET /api/v1/system", "PUT /api/v1/system", "POST /update", "POST /api/v1/device/reboot", "POST /api/v1/device/factory-reset", "POST /api/v1/settings/reset", "POST /api/v1/restore", "PUT /api/v1/apps/script/Autre", "DELETE /api/v1/apps/Autre", "DELETE /api/v1/files?path=/ICONS/../x" }) { var q = x.Split(' '); ck("bloque " + x, !Clock.IsAllowed(q[0], q[1])); }
                bool thrown = false; try { await new Clock(host).Setting("volume", 1); } catch (ClockException) { thrown = true; } ck("bloque reglage hors liste", thrown);
                for (int i = 0; i < 60 && (i < 4 || Kids(this).OfType<ProgressBar>().Any(x => x.IsVisible)); i++) await Task.Delay(250); Snap(dir + "/0-recherche.png"); int cards = Kids(this).OfType<Button>().Count(x => (x.Content as string) == "Personnaliser");
                log.AppendLine("horloges affichees au lancement, sans clic : " + cards); ck("scan automatique termine", Kids(this).OfType<ProgressBar>().All(x => x.Visibility == Visibility.Collapsed)); ck("scan automatique affiche les horloges", cards > 0); var c = new Clock(host); ck("identification", await c.Identify(4000)); var lst = Kids(this).OfType<StackPanel>().First(); 
                await Open(c); await Task.Delay(1500); Snap(dir + "/1-ecrans.png");
                await Click(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Descendre Heure"); ck("ordre : Heure apres Date", string.Join(",", J.A(await c.Get("/api/v1/apps")).Select(a => J.S(a, "name"))).StartsWith("Date,Time")); 
                await Click(b => (b.Content as string) == "Régler"); await Task.Delay(500); Snap(dir + "/2-regler.png"); await Click(b => (b.Content as string) == "Enregistrer");
                await AddFiles(new[] { gif, dir + "/photo.png" }); if (Environment.GetEnvironmentVariable("PART") == "C") { await TestLien(c, dir, ck, log); File.WriteAllText(dir + "/resultatC.txt", log.ToString()); Application.Current.Shutdown(); return; } if (Environment.GetEnvironmentVariable("PART") == "B") { await TestPlus(c, dir, ck, log); File.WriteAllText(dir + "/resultatB.txt", log.ToString()); Application.Current.Shutdown(); return; } await Go("Animations"); var sw = Kids(page).OfType<CheckBox>().ToList(); ck("animations listees", sw.Count >= 3);
                foreach (var w in sw.Take(2)) { w.IsChecked = true; w.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); await Task.Delay(1500); } ck("selection relue", (await c.Selected()).Count == 2); Snap(dir + "/3-animations.png");
                await Go("Message"); Kids(page).OfType<TextBox>().First().Text = "Joyeux Noël Amaury !"; await Click(b => (b.Content as string) == "Envoyer sur l'horloge"); ck("message", status.Text == "Message envoyé !"); Snap(dir + "/4-message.png");
                await Go("Apparence"); await Click(b => (b.ToolTip as string) == "#FF0000"); Kids(page).OfType<Slider>().First().Value = 200; await Task.Delay(2200); var st = await c.Get("/api/v1/settings"); ck("couleur", J.S(st, "timeColor") == "#FF0000"); ck("luminosite", J.N(st, "brightness", 0) == 200); Snap(dir + "/5-apparence.png"); foreach (var th in new[] { "Gris", "Sombre", "Clair" }) { theme = th; ApplyTheme(); tab = th == "Gris" ? "Apparence" : "Écrans"; await ShowClock(); await Task.Delay(900); Snap(dir + "/t-" + th + ".png"); if (th == "Sombre") { ShowFinder(false); await Task.Delay(900); Snap(dir + "/t-recherche.png"); clock = c; page.Content = null; await ShowClock(); page.Content = Card(DialogBody(WebTitle, WebText, "Promis, je fais attention", "Je reste ici", null)); await Task.Delay(300); Snap(dir + "/t-web.png"); } }
            }
            catch (Exception e) { log.AppendLine("ECHEC exception " + e); }
            File.WriteAllText(dir + "/resultat.txt", log.ToString()); Application.Current.Shutdown();
        }
#endif
        public static void Start(string[] a)
        {
            
#if TEST
            LastFile = a[1] + "/derniere.txt"; try { File.Delete(LastFile); } catch { } if (Environment.GetEnvironmentVariable("PART") == "D") File.WriteAllText(LastFile, a[0] + "|amaury");
#endif
            var app = new Application(); var w = new Main();
            app.DispatcherUnhandledException += (o, e) => { e.Handled = true; w.Say("Un problème est survenu : " + e.Exception.Message, true); };
#if TEST
            if (a.Length == 1) { var sb = new StringBuilder(); var sw = System.Diagnostics.Stopwatch.StartNew(); Task.Run(() => Finder.Scan(p => { }, c => sb.AppendLine("trouvee : version " + c.Version + ", protegee : " + c.Locked), CancellationToken.None)).Wait(); File.WriteAllText(a[0], sb + "duree " + sw.ElapsedMilliseconds + " ms"); return; }
            w.Loaded += async (o, e) => await w.RunTest(a[0], a[1], a[2]);
#else
            w.Loaded += async (o, e) => await w.LookForUpdate();
#endif
            app.Run(w);
        }
    }
    static class Program { [STAThread] static void Main(string[] a) { MonHorloge.Main.Start(a); } }
}
