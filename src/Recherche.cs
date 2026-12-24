// Recherche unique : icones, animations plein ecran et videos
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MonHorloge
{
    public class Clip { public string Id, Title, Channel; public int Seconds; }

    public static class Chercher
    {
        // Les images ont presque toutes un nom anglais : les mots francais courants sont traduits
        const string Words = "voiture=car auto=car course=race,racing fusee=rocket ballon=ball football=football,soccer foot=football,soccer but=goal joueur=player equipe=team drapeau=flag coeur=heart etoile=star lune=moon soleil=sun nuage=cloud pluie=rain neige=snow orage=storm,thunder eclair=lightning,bolt vent=wind arbre=tree fleur=flower feu=fire flamme=flame,fire eau=water mer=sea,wave vague=wave poisson=fish requin=shark baleine=whale dauphin=dolphin chat=cat chaton=kitten,cat chien=dog chiot=puppy,dog cheval=horse licorne=unicorn lapin=rabbit,bunny oiseau=bird chouette=owl hibou=owl canard=duck poule=chicken cochon=pig vache=cow mouton=sheep ours=bear renard=fox loup=wolf lion=lion tigre=tiger singe=monkey elephant=elephant girafe=giraffe grenouille=frog tortue=turtle serpent=snake papillon=butterfly abeille=bee araignee=spider dragon=dragon dinosaure=dinosaur,dino souris=mouse noel=christmas,xmas sapin=tree,christmas cadeau=gift,present pere=santa bonhomme=snowman citrouille=pumpkin fantome=ghost sorciere=witch squelette=skeleton,skull crane=skull anniversaire=birthday gateau=cake bougie=candle fete=party confetti=confetti artifice=fireworks paques=easter oeuf=egg gagner=win,winner trophee=trophy coupe=cup,trophy medaille=medal couronne=crown roi=king reine=queen princesse=princess chevalier=knight epee=sword pirate=pirate robot=robot extraterrestre=alien,ufo espace=space planete=planet terre=earth avion=plane,airplane helicoptere=helicopter bateau=boat,ship train=train camion=truck moto=motorcycle,bike velo=bike,bicycle bus=bus police=police pompier=fire maison=house home=home ecole=school livre=book crayon=pencil musique=music guitare=guitar danse=dance micro=mic jeu=game jeux=game manette=controller,gamepad console=console horloge=clock heure=clock,time reveil=alarm cloche=bell oeil=eye yeux=eyes sourire=smile rire=laugh,lol content=happy triste=sad colere=angry amour=love bisou=kiss main=hand pouce=thumb pomme=apple banane=banana fraise=strawberry cerise=cherry citron=lemon pasteque=watermelon ananas=pineapple champignon=mushroom pizza=pizza burger=burger glace=ice,icecream bonbon=candy chocolat=chocolate cafe=coffee the=tea biere=beer pain=bread fromage=cheese arc=rainbow ciel=rainbow,sky rose=pink rouge=red bleu=blue vert=green jaune=yellow violet=purple noir=black blanc=white panier=basketball tennis=tennis natation=swim ski=ski patin=skate basket=basketball rugby=rugby argent=money,coin piece=coin diamant=diamond bombe=bomb telephone=phone ordinateur=computer cle=key cadenas=lock lumiere=light ampoule=bulb,light";
        static readonly Dictionary<string, string[]> dico = Words.Split(' ').Select(x => x.Split('=')).GroupBy(x => x[0]).ToDictionary(g => g.Key, g => g.First()[1].Split(','));
        static readonly HashSet<string> skip = new HashSet<string> { "de", "du", "des", "la", "le", "les", "un", "une", "et", "a", "au", "aux", "en", "l", "d", "qui", "sur" };
        static string Plain(string s) { return Regex.Replace(Regex.Replace(s.Normalize(NormalizationForm.FormD), @"\p{Mn}", "").ToLowerInvariant().Replace("œ", "oe"), "[^a-z0-9]+", " ").Trim(); }
        public static List<string[]> Terms(string q)
        {
            var o = new List<string[]>(); foreach (var w in Plain(q).Split(' ')) { if (w == "" || skip.Contains(w)) continue; var l = new List<string> { w }; var one = w.Length > 3 ? w.TrimEnd('s', 'x') : w; if (one != w && one.Length > 2) l.Add(one); string[] t; if (dico.TryGetValue(w, out t) || dico.TryGetValue(one, out t)) l.AddRange(t); o.Add(l.Distinct().ToArray()); } return o;
        }
        // 0 = aucun rapport ; plus c'est grand, plus le nom correspond
        public static int Score(string name, List<string[]> terms)
        {
            if (terms.Count == 0) return 0; var ws = Plain(name).Split(' '); int s = 0, hit = 0;
            foreach (var t in terms) { int b = 0; foreach (var x in t) foreach (var w in ws) b = Math.Max(b, w == x || w == x + "s" ? 10 : x.Length > 3 && w.StartsWith(x) ? 6 : x.Length > 4 && w.Contains(x) ? 3 : 0); if (b > 0) hit++; s += b; }
            return hit * 2 < terms.Count ? 0 : s * 10 + (hit == terms.Count ? 1000 : 0) - Math.Min(9, ws.Length);
        }
        public static async Task<List<HubIcon>> Icons(string q, int w, int h, Action<int, int> step)
        {
            var terms = Terms(q); int done = 0; var jobs = Hub.Categories.Select(async c => { List<HubIcon> l; try { l = await Hub.Gallery(c[0]); } catch (ClockException) { l = new List<HubIcon>(); } step(++done, Hub.Categories.Length); return l; }).ToList(); var all = await Task.WhenAll(jobs);
            if (all.All(l => l.Count == 0)) throw new ClockException("La galerie d'icônes ne répond pas. Vérifie la connexion internet.", 0);
            return Rank(all.SelectMany(l => l).GroupBy(i => i.Slug).Select(g => g.First()), terms, w, h);
        }
        public static async Task<List<HubIcon>> Full(string q, int w, int h) { return Rank((await Hub.Load()).Where(i => i.W == w && i.H == h), Terms(q), w, h); }
        static List<HubIcon> Rank(IEnumerable<HubIcon> l, List<string[]> t, int w, int h) { return l.Where(i => i.W <= w && i.H <= h).Select(i => Tuple.Create(Score(i.Name, t), i)).Where(x => x.Item1 > 0).OrderByDescending(x => x.Item1 + (x.Item2.Frames > 1 ? 5 : 0)).Select(x => x.Item2).ToList(); }
    }

    public partial class Main
    {
        string findQ = ""; Func<Task> here; CancellationTokenSource finding; static readonly Dictionary<string, List<Clip>> clips = new Dictionary<string, List<Clip>>();
        async Task Find()
        {
            int my = ++nav; Top(); playing.Clear(); extraTick = null; here = Find; if (finding != null) finding.Cancel(); var ct = finding = new CancellationTokenSource(); var query = findQ;
            var box = new TextBox { Text = query, Width = 380 }; Func<Task> go = () => { if (box.Text.Trim() == "") return Task.FromResult(0); findQ = box.Text.Trim(); return Find(); }; box.KeyDown += async (o, e) => { if (e.Key == Key.Enter) await Try(go); }; System.Windows.Automation.AutomationProperties.SetName(box, "Que cherches-tu ?");
            var icons = new StackPanel(); var full = new StackPanel(); var vids = new StackPanel(); page.Content = Col(Row(Back()), M(Row(box, M(Btn("Rechercher", true, go), 8, 0, 0, 0)), 0, 12, 0, 6), icons, full, vids, Giphy(query)); box.Focus(); box.CaretIndex = box.Text.Length;
            if (query == "") { page.Content = Col(Row(Back()), M(Row(box, M(Btn("Rechercher", true, go), 8, 0, 0, 0)), 0, 12, 0, 6), T("Écris un mot, en français ou en anglais : « fusée », « football », « licorne »…", 14, false, "#5A6275")); return; }
            var have = new HashSet<string>((await IconFiles()).Select(f => Clean(f.Item1).ToLower())); if (my != nav) return;
            await Task.WhenAll(
                Part(icons, "Icônes animées ou fixes (sans compte)", my, async say => Tiles(await Chercher.Icons(query, clock.W, clock.H, (a, b) => { if (my == nav) say("Recherche dans les icônes… " + a * 100 / b + " %"); }), have, my)),
                Part(full, "Animations plein écran (clé gratuite)", my, async say => { var l = await Chercher.Full(query, clock.W, clock.H); if (l.Count == 0) return null; var t = Tiles(l, have, my); return Hub.Token == "" ? Col(KeyCard(), t) : t; }),
                Part(vids, "Vidéos à convertir (YouTube)", my, async say => await Videos(query, my, ct.Token)));
        }
        async Task Part(StackPanel p, string title, int my, Func<Action<string>, Task<UIElement>> job)
        {
            var s = T("Recherche…", 14, false, "#5A6275"); p.Children.Add(M(T(title, 17, true, null), 0, 14, 0, 6)); p.Children.Add(s); string msg = "Rien trouvé ici."; UIElement r = null;
            try { r = await job(t => s.Text = t); } catch (ClockException e) { msg = e.Message; } catch (Exception) { msg = "Cette recherche n'a pas abouti."; }
            if (my != nav) return; if (r == null) s.Text = msg; else { p.Children.Remove(s); p.Children.Add(r); }
        }
        UIElement Tiles(List<HubIcon> l, HashSet<string> have, int my)
        {
            if (l.Count == 0) return null; var g = new WrapPanel(); int n = 0; Button more = null; Func<Task> next = () => { int k = n == 0 ? 6 : 12; foreach (var i in l.Skip(n).Take(k)) g.Children.Add(HubTile(i, have, my)); n += k; more.Visibility = n < l.Count ? Visibility.Visible : Visibility.Collapsed; return Task.FromResult(0); };
            more = Btn("Voir plus (" + l.Count + " trouvées)", false, next); next(); return Col(g, Row(more));
        }
        async Task<UIElement> Videos(string q, int my, CancellationToken ct)
        {
            if (!Lien.Ready) return Card(Col(T("Pour chercher des vidéos, l'appli a besoin d'un outil gratuit, à installer une seule fois.", 14, false, "#5A6275"), M(Row(Btn("Activer la recherche de vidéos", false, async () => { if (!AskTool()) return; await Lien.Install(s => Dispatcher.BeginInvoke(new Action(() => Say(s, false))), CancellationToken.None); Say("La recherche de vidéos est prête.", false); if (my == nav) await Find(); })), 0, 10, 0, 0)));
            List<Clip> l; if (!clips.TryGetValue(q, out l)) { l = await Lien.Search(q, ct); if (l.Count > 0) clips[q] = l; } if (l.Count == 0) return null; var g = new WrapPanel();
            foreach (var x in l)
            {
                var c = x; var im = new Image { Stretch = Stretch.UniformToFill }; try { var b = new BitmapImage(); b.BeginInit(); b.UriSource = new Uri("https://i.ytimg.com/vi/" + c.Id + "/mqdefault.jpg"); b.DecodePixelWidth = 320; b.EndInit(); im.Source = b; } catch { }
                var time = new Border { Background = B("#CC000000"), CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 2), Margin = new Thickness(6), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Child = new TextBlock { Text = c.Seconds / 60 + ":" + (c.Seconds % 60).ToString("00"), Foreground = Brushes.White, FontSize = 12 } };
                var pic = new Grid { Height = 119, ClipToBounds = true, Background = B("#0B0C10") }; pic.Children.Add(im); pic.Children.Add(time); var name = T(c.Title, 13, true, null); name.Height = 36; name.TextTrimming = TextTrimming.CharacterEllipsis; name.ToolTip = c.Title; var ch = T(c.Channel, 12, false, "#5A6275"); ch.TextWrapping = TextWrapping.NoWrap; ch.TextTrimming = TextTrimming.CharacterEllipsis;
                var go = Btn("Convertir", false, () => VideoPage("https://www.youtube.com/watch?v=" + c.Id, true)); go.Margin = new Thickness(0, 8, 0, 0); go.HorizontalAlignment = HorizontalAlignment.Stretch; var card = Card(Col(pic, M(name, 0, 8, 0, 0), ch, go)); card.Width = 236; card.Margin = new Thickness(0, 0, 10, 10); card.Padding = new Thickness(12); g.Children.Add(card);
            }
            return g;
        }
        UIElement Giphy(string q)
        {
            return M(Card(Col(T("Pas trouvé ? Essaie GIPHY", 16, true, null), M(T("GIPHY s'ouvre dans ton navigateur. Choisis un GIF, touche « Share » puis « Copy link », et colle le lien dans « Convertir une vidéo ».", 14, false, "#5A6275"), 0, 4, 0, 10), Row(Btn("Chercher sur GIPHY", false, () => { Process.Start("https://giphy.com/search/" + Uri.EscapeDataString(Regex.Replace(q, @"[^\p{L}\p{N} -]", " ").Trim().Replace(' ', '-'))); return Task.FromResult(0); }), Btn("Coller un lien", false, VideoHome)))), 0, 14, 0, 0);
        }
        void Top() { var v = page == null ? null : page.Parent as ScrollViewer; if (v != null) v.ScrollToTop(); }
        UIElement SearchBar()
        {
            var box = new TextBox { Text = findQ, Width = 380 }; System.Windows.Automation.AutomationProperties.SetName(box, "Chercher un GIF, une icône ou une vidéo"); Func<Task> go = () => { findQ = box.Text.Trim(); return Find(); }; box.KeyDown += async (o, e) => { if (e.Key == Key.Enter) await Try(go); };
            return M(Col(T("Chercher un GIF, une icône ou une vidéo", 14, true, null), M(Row(box, M(Btn("Rechercher", true, go), 8, 0, 0, 0)), 0, 6, 0, 0)), 2, 0, 0, 10);
        }
        bool AskTool() { return Dialog("Installer l'outil de téléchargement ?", "Pour chercher et lire des vidéos, l'appli a besoin de deux outils libres et gratuits : yt-dlp et QuickJS (environ 26 Mo en tout, venant de github.com). C'est à faire une seule fois ; l'appli le mettra à jour si un site change.", "Installer", "Pas maintenant"); }
        Task VideoHome() { return VideoPage(null, false); }
    }
}
