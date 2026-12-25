// Mise a jour de l'appli : regarde la derniere version publiee sur GitHub, ne remplace rien sans accord
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace MonHorloge
{
    public class NewVersion { public Version V; public string Url, Hash; }
    public static class Maj
    {
        public static string Api = "https://api.github.com/repos/bbtoff/MyEasyAwtrixNG/releases/latest", Files = "https://github.com/bbtoff/MyEasyAwtrixNG/releases/download/";
        public static string Me = Assembly.GetExecutingAssembly().Location;
        static string Old { get { return Me + ".ancien"; } }
        public static Version Current { get { return Assembly.GetExecutingAssembly().GetName().Version; } }
        static HttpClient Http(TimeSpan t) { System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; var h = new HttpClient { Timeout = t }; h.DefaultRequestHeaders.UserAgent.ParseAdd("MyEasyAwtrixNG/" + Current.ToString(3)); return h; }
        static string Hash(string f) { using (var i = File.OpenRead(f)) using (var s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(i)).Replace("-", ""); }

        // null = deja a jour. Sans empreinte officielle, rien n'est propose
        public static async Task<NewVersion> Check()
        {
            string s; using (var h = Http(TimeSpan.FromSeconds(15))) s = await h.GetStringAsync(Api);
            var r = J.Parse(s); var m = Regex.Match(J.S(r, "tag_name"), @"^v?(\d{1,5})\.(\d{1,5})(?:\.(\d{1,5}))?$"); if (!m.Success) return null;
            var v = new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0, 0); if (v <= Current) return null;
            var a = J.A(J.Get(r, "assets")).FirstOrDefault(x => J.S(x, "name") == "MyEasyAwtrixNG.exe"); if (a == null) return null;
            var d = Regex.Match(J.S(a, "digest"), "^sha256:([0-9a-fA-F]{64})$"); var u = J.S(a, "browser_download_url"); if (!d.Success || !u.StartsWith(Files, StringComparison.Ordinal)) return null;
            // une version publiee pour Android seulement garde le meme fichier Windows
            if (await Task.Run(() => Hash(Me)) == d.Groups[1].Value.ToUpperInvariant()) return null;
            return new NewVersion { V = v, Url = u, Hash = d.Groups[1].Value };
        }
        // Telecharge, verifie, puis echange les deux fichiers. L'ancien revient si l'echange rate
        public static async Task Install(NewVersion n, Action<string> say, CancellationToken stop)
        {
            var neuf = Me + ".nouveau";
            try
            {
                using (var h = Http(TimeSpan.FromMinutes(15))) await Lien.Fetch(h, n.Url, n.Hash, neuf, say, stop, "Téléchargement de la version " + n.V.ToString(3));
                var i = FileVersionInfo.GetVersionInfo(neuf); Version v; if (i.ProductName != "MyEasyAwtrixNG" || !Version.TryParse(i.FileVersion, out v) || v <= Current) throw new ClockException("Le fichier publié n'est pas plus récent que cette version : rien n'a été changé.", 0);
                File.Delete(Old); File.Move(Me, Old);
                try { File.Move(neuf, Me); } catch { File.Move(Old, Me); throw; }
            }
            catch (OperationCanceledException) { throw new ClockException("Le téléchargement s'est arrêté : rien n'a été changé.", 0); }
            catch (HttpRequestException) { throw new ClockException("Téléchargement impossible. Vérifie la connexion internet, rien n'a été changé.", 0); }
            catch (UnauthorizedAccessException) { throw new ClockException("Windows m'empêche de remplacer l'appli dans ce dossier. Déplace-la par exemple dans Documents, puis recommence.", 0); }
            catch (IOException) { throw new ClockException("Je n'ai pas pu remplacer l'appli : rien n'a été changé. Ferme ses autres fenêtres, puis recommence.", 0); }
            finally { try { File.Delete(neuf); } catch { } }
        }
        public static void Restart()
        {
            try { Process.Start(new ProcessStartInfo(Me) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(Me) }); }
            catch { File.Delete(Me); File.Move(Old, Me); throw new ClockException("La nouvelle version n'a pas voulu démarrer : l'ancienne est remise en place.", 0); }
        }
        // Au demarrage suivant, l'ancienne version peut mettre un instant a se fermer
        public static async Task Clean() { for (int i = 0; i < 10 && File.Exists(Old); i++) { try { File.Delete(Old); } catch { } if (File.Exists(Old)) await Task.Delay(1000); } }
    }

    public partial class Main
    {
        NewVersion maj; bool majBusy; string majText = ""; Border majBox;
        // Au lancement, en silence : sans internet, l'appli marche comme d'habitude
        async Task LookForUpdate() { await Maj.Clean(); try { maj = await Maj.Check(); } catch { } if (maj != null) ShowMaj(); }
        // La meme bande sur la page de recherche et sur la page de l'horloge
        Border MajSlot() { majBox = new Border { Visibility = Visibility.Collapsed }; ShowMaj(); return majBox; }
        void ShowMaj()
        {
            if (majBox == null) return; if (maj == null) { majBox.Visibility = Visibility.Collapsed; return; }
            var t = T(majText != "" ? majText : "La version " + maj.V.ToString(3) + " de l'appli est disponible.", 14, false, null); var go = Btn("Mettre à jour", true, Update); var later = Btn("Plus tard", false, () => { maj = null; ShowMaj(); return Task.FromResult(0); });
            majBox.Background = B("#DCE4FF"); majBox.CornerRadius = new CornerRadius(10); majBox.Padding = new Thickness(14, 8, 6, 8); majBox.Margin = new Thickness(0, 0, 0, 12); majBox.Child = majBusy ? (UIElement)t : Split(t, Row(go, later)); majBox.Visibility = Visibility.Visible;
        }
        async Task Update()
        {
            if (majBusy || maj == null) return; majBusy = true;
            try { await Maj.Install(maj, s => { majText = s; ShowMaj(); }, CancellationToken.None); majText = "La nouvelle version démarre…"; ShowMaj(); Maj.Restart(); Application.Current.Shutdown(); }
            catch (Exception e) { majText = e is ClockException ? e.Message : "La mise à jour a échoué : " + e.Message; }
            majBusy = false; ShowMaj();
        }
        async Task AskUpdate(TextBlock info)
        {
            info.Text = "Je regarde…"; try { maj = await Maj.Check(); majText = ""; info.Text = maj == null ? "Tu as la dernière version." : ""; } catch { info.Text = "Impossible de vérifier. Regarde la connexion internet."; } ShowMaj();
        }
#if TEST
        async Task TestMaj(string dir, Action<string, bool> ck, Action fini)
        {
            var web = Environment.GetEnvironmentVariable("MAJ"); Maj.Files = web; Func<string, Task<NewVersion>> look = async n => { Maj.Api = web + n + ".json"; return await Maj.Check(); };
            ck("maj : meme version, rien", await look("meme") == null); ck("maj : version plus ancienne, rien", await look("vieille") == null); ck("maj : Android seul, rien", await look("android") == null); ck("maj : sans empreinte, rien", await look("sans") == null); ck("maj : autre adresse, rien", await look("ailleurs") == null);
            maj = null; Maj.Api = "http://127.0.0.1:9/x"; await LookForUpdate(); ck("maj : sans internet, silence", maj == null && majBox.Visibility == Visibility.Collapsed); var tb = T("", 14, false, null); await AskUpdate(tb); ck("maj : sans internet, dit si on demande", tb.Text.StartsWith("Impossible"));
            Maj.Api = web + "meme.json"; await AskUpdate(tb); ck("maj : a jour", tb.Text == "Tu as la dernière version."); var h0 = File.ReadAllBytes(Maj.Me).Length; Func<bool> intact = () => File.ReadAllBytes(Maj.Me).Length == h0 && !File.Exists(Maj.Me + ".nouveau") && !File.Exists(Maj.Me + ".ancien") && !File.Exists(Maj.Me + ".nouveau.part");
            foreach (var n in new[] { "abime", "fausse", "absent" }) { maj = await look(n); majText = ""; await Update(); ck("maj : " + n + " refuse, appli intacte (" + majText + ")", maj != null && majText != "" && intact()); }
            majText = ""; maj = await look("bonne"); ShowMaj(); await Task.Delay(400); Snap(dir + "/40-maj.png"); ck("maj : bande visible", majBox.Visibility == Visibility.Visible && Kids(majBox).OfType<Button>().Count() == 2);
            await Click(b => (b.Content as string) == "Plus tard"); ck("maj : plus tard", maj == null && majBox.Visibility == Visibility.Collapsed && intact());
            var f0 = Maj.Files; Maj.Files = "https://github.com/bbtoff/MyEasyAwtrixNG/releases/download/"; var vrai = await look("vrai"); ck("maj : vraie fiche GitHub comprise", vrai != null && vrai.Url.EndsWith("/MyEasyAwtrixNG.exe") && vrai.Hash.Length == 64); Maj.Files = f0;
            // l'appli se ferme pour de bon ici : la suite est verifiee par le script
            maj = await look("bonne"); ShowMaj(); Application.Current.Exit += (o, e) => File.WriteAllText(dir + "/fermee.txt", FileVersionInfo.GetVersionInfo(Maj.Me).FileVersion + " " + File.Exists(Maj.Me + ".ancien")); fini(); await Click(b => (b.Content as string) == "Mettre à jour"); await Task.Delay(8000); ck("maj : l'appli aurait du se fermer", false);
        }
#endif
    }
}
