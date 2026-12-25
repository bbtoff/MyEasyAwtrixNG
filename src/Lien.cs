// Recupere une video a partir d'un lien, avec l'outil libre yt-dlp (telecharge au premier usage, empreinte verifiee)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace MonHorloge
{
    public static class Lien
    {
        public static string Source = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/";
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MonHorloge");
        public static string Exe { get { return Path.Combine(Folder, "yt-dlp.exe"); } }
        static readonly string temp = Path.Combine(Path.GetTempPath(), "MonHorloge-" + Process.GetCurrentProcess().Id);
        // Petit moteur JavaScript demande par YouTube : version et empreinte figees
        public static string JsUrl = "https://github.com/quickjs-ng/quickjs/releases/download/v0.19.0/qjs-windows-x86_64.exe", JsHash = "b1315b129faab4fd7fa466946289f33446917476e86cbb5ad523124318e6628c";
        static string Js { get { return Path.Combine(Folder, "qjs.exe"); } }
        public static bool Ready { get { return File.Exists(Exe) && File.Exists(Js); } }

        // Accepte seulement une adresse web complete ; renvoie null sinon
        public static string Clean(string s)
        {
            s = (s ?? "").Trim(); var m = Regex.Match(s, @"https?://\S+"); if (m.Success) s = m.Value; else if (Regex.IsMatch(s, @"^[\w-]+(\.[\w-]+)+/\S+$")) s = "https://" + s; else return null;
            Uri u; if (!Uri.TryCreate(s, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http") || u.UserInfo != "" || !u.Host.Contains(".")) return null; s = u.AbsoluteUri; return s.IndexOfAny(new[] { '"', ' ', '\\' }) >= 0 ? null : s;
        }
        public static async Task Install(Action<string> say, CancellationToken stop)
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; Directory.CreateDirectory(Folder);
            try
            {
                using (var h = new HttpClient { Timeout = TimeSpan.FromMinutes(15) })
                {
                    h.DefaultRequestHeaders.UserAgent.ParseAdd("MonHorloge/1.3"); if (!File.Exists(Js)) await Fetch(h, JsUrl, JsHash, Js, say, stop);
                    var sums = await h.GetStringAsync(Source + "SHA2-256SUMS"); var m = Regex.Match(sums, @"^([0-9a-fA-F]{64})\s+\*?yt-dlp\.exe\s*$", RegexOptions.Multiline); if (!m.Success) throw new ClockException("Empreinte officielle introuvable, installation arrêtée.", 0);
                    await Fetch(h, Source + "yt-dlp.exe", m.Groups[1].Value, Exe, say, stop);
                }
            }
            catch (OperationCanceledException) { throw new ClockException("Téléchargement annulé.", 0); }
            catch (HttpRequestException) { throw new ClockException("Impossible de récupérer l'outil de téléchargement. Vérifie la connexion internet.", 0); }
        }
        public static async Task Fetch(HttpClient h, string url, string sha, string dest, Action<string> say, CancellationToken stop, string what = "Installation de l'outil de téléchargement")
        {
            var part = dest + ".part";
            try
            {
                using (var r = await h.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop))
                {
                    r.EnsureSuccessStatusCode(); long total = r.Content.Headers.ContentLength ?? 0, got = 0; var b = new byte[81920]; int n, last = -1;
                    using (var i = await r.Content.ReadAsStreamAsync()) using (var o = File.Create(part)) while ((n = await i.ReadAsync(b, 0, b.Length, stop)) > 0) { await o.WriteAsync(b, 0, n, stop); got += n; int p = total > 0 ? (int)(got * 100 / total) : 0; if (p != last) { last = p; say(what + "… " + p + " %"); } }
                }
                var hash = await Task.Run(() => { using (var f = File.OpenRead(part)) using (var s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(f)).Replace("-", ""); });
                if (!hash.Equals(sha, StringComparison.OrdinalIgnoreCase)) throw new ClockException("Le fichier reçu ne correspond pas à l'original : installation arrêtée par sécurité.", 0);
                if (File.Exists(dest)) File.Delete(dest); File.Move(part, dest);
            }
            finally { try { File.Delete(part); } catch { } }
        }
        public static async Task<string> Get(string url, Action<string> say, CancellationToken stop)
        {
            var direct = Direct(url); if (direct != null) return await Raw(direct, say, stop); if (!Ready) await Install(say, stop);
            for (int go = 0; ; go++)
            {
                Forget(); Directory.CreateDirectory(temp); var err = new StringBuilder(); int code = await Run(url, say, err, stop); if (stop.IsCancellationRequested) throw new ClockException("Téléchargement annulé.", 0);
                var f = new DirectoryInfo(temp).GetFiles().Where(x => x.Extension != ".part" && x.Extension != ".ytdl" && x.Length > 0).OrderByDescending(x => x.Length).FirstOrDefault(); if (code == 0 && f != null) return f.FullName;
                // les sites changent souvent : un outil un peu ancien est remplace par le plus recent, puis on reessaie une fois
                if (go == 0 && !Final(err.ToString()) && File.GetLastWriteTimeUtc(Exe) < DateTime.UtcNow.AddDays(-1)) { say("Mise à jour de l'outil de téléchargement…"); await Install(say, stop); continue; }
                throw new ClockException(Explain(err.ToString(), code), 0);
            }
        }
        // Lien qui mene tout droit a un GIF ou a une video (GIPHY compris) : pas besoin d'outil
        public static string Direct(string url)
        {
            var u = new Uri(url); if (Regex.IsMatch(u.Host, @"(^|\.)giphy\.com$", RegexOptions.IgnoreCase)) { var m = Regex.Match(u.AbsolutePath, @"^/(?:gifs|stickers|embed)/(?:.*-)?([A-Za-z0-9]{8,})/?$"); if (!m.Success) m = Regex.Match(u.AbsolutePath, @"/([A-Za-z0-9]{8,})(?:/[\w-]+)?\.(?:gif|mp4|webp)$"); if (!m.Success) m = Regex.Match(u.AbsolutePath, @"^/media/(?:v1\.[^/]+/)?([A-Za-z0-9]{8,})"); return m.Success ? "https://i.giphy.com/media/" + m.Groups[1].Value + "/giphy.mp4" : null; }
            return Regex.IsMatch(u.AbsolutePath, @"\.(gif|mp4|webm|mov|png|jpe?g)$", RegexOptions.IgnoreCase) ? url : null;
        }
        static async Task<string> Raw(string url, Action<string> say, CancellationToken stop)
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12; Forget(); Directory.CreateDirectory(temp); var f = Path.Combine(temp, "lien.bin");
            try
            {
                using (var h = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
                {
                    h.DefaultRequestHeaders.UserAgent.ParseAdd("MonHorloge/1.4");
                    using (var r = await h.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop))
                    {
                        if (!r.IsSuccessStatusCode) throw new ClockException("Ce lien ne donne pas d'image (erreur " + (int)r.StatusCode + ").", 0); long total = r.Content.Headers.ContentLength ?? 0, got = 0; var b = new byte[81920]; int n;
                        using (var i = await r.Content.ReadAsStreamAsync()) using (var o = File.Create(f)) while ((n = await i.ReadAsync(b, 0, b.Length, stop)) > 0) { got += n; if (got > 200L << 20) throw new ClockException("Ce fichier est trop gros.", 0); await o.WriteAsync(b, 0, n, stop); if (total > 0) say("Téléchargement… " + got * 100 / total + " %"); }
                    }
                }
            }
            catch (OperationCanceledException) { throw new ClockException("Téléchargement annulé.", 0); }
            catch (HttpRequestException) { throw new ClockException("Ce site ne répond pas.", 0); }
            var k = new byte[12]; using (var i = File.OpenRead(f)) i.Read(k, 0, 12); var t = Encoding.ASCII.GetString(k); var ext = t.StartsWith("GIF8") ? ".gif" : t.Substring(4, 4) == "ftyp" ? ".mp4" : k[0] == 0x1A && k[1] == 0x45 ? ".webm" : k[0] == 0x89 && k[1] == 'P' ? ".png" : k[0] == 0xFF && k[1] == 0xD8 ? ".jpg" : null;
            if (ext == null) throw new ClockException("Ce lien ne mène pas à un GIF ou à une vidéo.", 0); var name = url.Contains("giphy.com") ? "giphy-" + Regex.Match(url, "/media/(.{8})").Groups[1].Value : Regex.Replace(Path.GetFileNameWithoutExtension(new Uri(url).AbsolutePath), @"[^\w-]+", "-"); if (name == "") name = "lien"; var d = Path.Combine(temp, (name.Length > 40 ? name.Substring(0, 40) : name) + ext); File.Move(f, d); return d;
        }
        // Cherche des videos YouTube par mots, sans compte
        public static async Task<List<Clip>> Search(string q, CancellationToken stop)
        {
            q = Regex.Replace(q, "[\"\\\\\\s]+", " ").Trim(); var a = "--ignore-config --no-cache-dir --flat-playlist --socket-timeout 15 --print \"%(.{id,duration,title,channel})j\" -- \"ytsearch15:" + q + "\"";
            return await Task.Run(() =>
            {
                var l = new List<Clip>(); var sb = new StringBuilder();
                using (var p = new Process { StartInfo = new ProcessStartInfo(Exe, a) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true } })
                {
                    p.OutputDataReceived += (o, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); }; p.ErrorDataReceived += (o, e) => { };
                    try { p.Start(); } catch (System.ComponentModel.Win32Exception) { throw new ClockException("Windows ou l'antivirus bloque l'outil de recherche.", 0); }
                    p.BeginOutputReadLine(); p.BeginErrorReadLine(); int pid = p.Id; var end = DateTime.UtcNow.AddSeconds(40);
                    while (!p.WaitForExit(150)) if (stop.IsCancellationRequested || DateTime.UtcNow > end) { try { Process.Start(new ProcessStartInfo("taskkill.exe", "/T /F /PID " + pid) { UseShellExecute = false, CreateNoWindow = true }).WaitForExit(); } catch { } if (stop.IsCancellationRequested) return l; throw new ClockException("YouTube met trop de temps à répondre.", 0); }
                    p.WaitForExit(); if (p.ExitCode != 0 && sb.Length == 0) throw new ClockException("La recherche de vidéos ne répond pas. Réessaie dans un moment.", 0);
                }
                foreach (var line in sb.ToString().Split('\n')) { if (!line.StartsWith("{")) continue; object o; try { o = J.Parse(line); } catch { continue; } var id = J.S(o, "id"); int s = (int)J.N(o, "duration", 0); if (!Regex.IsMatch(id, @"^[\w-]{11}$") || s <= 0 || s > 3600) continue; l.Add(new Clip { Id = id, Title = J.S(o, "title"), Channel = J.S(o, "channel"), Seconds = s }); }
                return l.Take(12).ToList();
            });
        }
        static Task<int> Run(string url, Action<string> say, StringBuilder err, CancellationToken stop)
        {
            const string fmt = "b[vcodec~='^(avc|h264)'][height<=720][protocol=https]/bv*[vcodec~='^(avc|h264)'][height<=480][protocol^=m3u8]/b[vcodec~='^(avc|h264)'][protocol=https]/b[vcodec~='^(avc|h264)'][height<=1080]/b[ext=mp4]/b[vcodec~='^(avc|h264)']/bv*[vcodec~='^(avc|h264)']";
            var a = "--ignore-config --js-runtimes \"quickjs:" + Js + "\" --no-playlist --no-cache-dir --no-mtime --fixup never --no-part --max-filesize 400M --match-filter !is_live --socket-timeout 20 --retries 3 --windows-filenames --newline --no-colors --progress-template \"download:AVANCE %(progress._percent_str)s\" -f \"" + fmt + "\" -P \"" + temp + "\" -o \"%(title).60B.%(ext)s\" -- \"" + url + "\"";
            return Task.Run(() =>
            {
                using (var p = new Process { StartInfo = new ProcessStartInfo(Exe, a) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = temp } })
                {
                    p.OutputDataReceived += (o, e) => { if (e.Data == null) return; var m = Regex.Match(e.Data, @"AVANCE\s+(\d+)"); if (m.Success) say("Téléchargement de la vidéo… " + m.Groups[1].Value + " %"); else if (e.Data.Contains("larger than max-filesize") || e.Data.Contains("does not pass filter")) lock (err) err.AppendLine(e.Data); };
                    p.ErrorDataReceived += (o, e) => { if (e.Data != null) lock (err) err.AppendLine(e.Data); };
                    try { p.Start(); } catch (System.ComponentModel.Win32Exception) { throw new ClockException("Windows ou l'antivirus bloque l'outil de téléchargement.", 0); }
                    p.BeginOutputReadLine(); p.BeginErrorReadLine(); int pid = p.Id; var end = DateTime.UtcNow.AddMinutes(10);
                    while (!p.WaitForExit(200)) if (stop.IsCancellationRequested || DateTime.UtcNow > end) { try { Process.Start(new ProcessStartInfo("taskkill.exe", "/T /F /PID " + pid) { UseShellExecute = false, CreateNoWindow = true }).WaitForExit(); } catch { } p.WaitForExit(3000); return -1; }
                    p.WaitForExit(); return p.ExitCode;
                }
            });
        }
        static bool Has(string e, string r) { return Regex.IsMatch(e, r, RegexOptions.IgnoreCase); }
        static bool Final(string e) { return Has(e, "private|is not available|removed|unsupported url|max-filesize|does not pass filter|getaddrinfo|copyright"); }
        static string Explain(string e, int code)
        {
            if (Has(e, "max-filesize")) return "Cette vidéo est trop grosse. Choisis-en une plus courte."; if (Has(e, "does not pass filter")) return "C'est un direct : attends qu'il soit terminé.";
            if (Has(e, "not a bot|429|captcha")) return "Le site bloque les téléchargements pour le moment. Réessaie plus tard ou choisis une autre vidéo."; if (Has(e, "private|log ?in|sign in|cookies|age")&& Has(e, "private video|login|log in|sign in|cookies|confirm your age")) return "Cette vidéo est privée ou demande un compte. L'appli ne peut prendre que les vidéos publiques.";
            if (Has(e, "unsupported url|is not a valid url")) return "Ce lien ne mène pas à une vidéo reconnue. Copie le lien avec le bouton « Partager » du site."; if (Has(e, "not available|unavailable|removed|copyright|404")) return "Cette vidéo n'est plus disponible, ou pas dans ton pays.";
            if (Has(e, "getaddrinfo|timed out|connection")) return "Le site ne répond pas. Vérifie la connexion internet."; if (Has(e, "requested format")) return "Cette vidéo n'existe pas dans un format que Windows sait lire."; return "Impossible de récupérer cette vidéo. Le site a peut-être changé : réessaie dans quelques jours.";
        }
        public static void Forget() { try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { } }
    }

    public partial class Main
    {
        CancellationTokenSource fetching;
        Task VideoPage(string link, bool start)
        {
            int my = ++nav; Top(); playing.Clear(); extraTick = null; var box = new TextBox { Width = 440 }; if (link != null) box.Text = link; else try { var c = Clipboard.ContainsText() ? Clipboard.GetText() : ""; if (c.Length < 500 && Regex.IsMatch(c.Trim(), @"^https?://\S+$")) box.Text = c.Trim(); } catch { }
            System.Windows.Automation.AutomationProperties.SetName(box, "Lien de la vidéo"); var state = T("", 14, true, null); state.Visibility = Visibility.Collapsed; Button cancel = null; cancel = Btn("Annuler", false, () => { if (fetching != null) fetching.Cancel(); return Task.FromResult(0); }); cancel.Visibility = Visibility.Collapsed;
            var get = Btn("Récupérer la vidéo", true, async () =>
            {
                var url = Lien.Clean(box.Text); if (url == null) throw new ClockException("Colle le lien complet de la vidéo (il commence par https://).", 0);
                if (!Lien.Ready && Lien.Direct(url) == null && !AskTool()) return;
                var ct = fetching = new CancellationTokenSource(); string file; state.Visibility = cancel.Visibility = Visibility.Visible; state.Text = "Recherche de la vidéo…"; Say("", false);
                try { file = await Lien.Get(url, s => Dispatcher.BeginInvoke(new Action(() => { if (!ct.IsCancellationRequested) state.Text = s; })), ct.Token); } finally { state.Visibility = cancel.Visibility = Visibility.Collapsed; }
                if (my == nav) await ConvertVideo(file);
            });
            page.Content = Col(Row(start ? Btn("◀  Retour à la recherche", false, Find) : Back()), M(Card(Col(T("Depuis un lien", 16, true, null), M(T("YouTube, TikTok, Dailymotion, GIPHY… Sur le site, touche « Partager » puis « Copier le lien », et colle-le ici.", 14, false, "#5A6275"), 0, 4, 0, 10), Row(box, M(get, 8, 0, 0, 0)), M(Row(state, M(cancel, 12, 0, 0, 0)), 0, 8, 0, 0), M(T("Vidéos publiques seulement. Certains sites n'autorisent pas le téléchargement : prends de préférence tes vidéos, ou celles que tu as le droit de réutiliser.", 12, false, "#5A6275"), 0, 8, 0, 0))), 0, 12, 0, 8),
                Card(Col(T("Depuis l'ordinateur", 16, true, null), M(T("Une vidéo, un GIF ou une image déjà enregistrés. Tu peux aussi les déposer directement dans la fenêtre.", 14, false, "#5A6275"), 0, 4, 0, 10), Row(Btn("Choisir un fichier…", false, PickVideo)))));
            box.Focus(); if (start) get.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); return Task.FromResult(0);
        }
    }
}
