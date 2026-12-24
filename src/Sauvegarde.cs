// Sauvegardes : une copie de l'affichage avant chaque changement, et le retour en arriere
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace MonHorloge
{
    // Un fichier par sauvegarde : 1re ligne = resume, 2e ligne = contenu (GIF compris).
    // Genre : m = faite a la main (jamais effacee toute seule), a = avant un changement, u = deja annulee, r = avant une annulation
    public class Copie
    {
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonHorloge", "sauvegardes");
        public const int Keep = 30;
        public const string Ours = "^(MesAnimations|MaProgrammation|MesResultats|MaPendule[1-3]|MonEcran[1-6])$";
        public string File_, Label, Info, Text; public char Kind; public DateTime Date;

        static string Dir(Clock c) { return Path.Combine(Folder, Regex.Replace(c.Uid == "" ? c.Name : c.Uid, @"[^\w-]", "_")); }
        public static List<Copie> All(Clock c)
        {
            var l = new List<Copie>(); if (!Directory.Exists(Dir(c))) return l;
            foreach (var f in Directory.GetFiles(Dir(c), "*.json"))
            {
                var m = Regex.Match(Path.GetFileName(f), @"^(\d{8}-\d{6}-\d{3})_([maur])\.json$"); DateTime d; if (!m.Success || !DateTime.TryParseExact(m.Groups[1].Value, "yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue;
                try { using (var r = new StreamReader(f)) { var h = J.Parse(r.ReadLine()); l.Add(new Copie { File_ = f, Date = d, Kind = m.Groups[2].Value[0], Label = J.S(h, "label"), Info = J.S(h, "info") }); } } catch { }
            }
            return l.OrderByDescending(x => x.Date).ToList();
        }
        public static Copie Save(Clock c, Dictionary<string, object> state, char kind, string label)
        {
            Directory.CreateDirectory(Dir(c)); var d = DateTime.Now; string f; do { f = Path.Combine(Dir(c), d.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + "_" + kind + ".json"); d = d.AddMilliseconds(1); } while (File.Exists(f));
            int n = Dic(state, "icons").Count, s = Dic(state, "scripts").Keys.Count(k => k != "MesAnimations" && k != "MaProgrammation" && k != "MesResultats"); var info = n + (n > 1 ? " images" : " image") + (s == 0 ? "" : ", " + s + (s > 1 ? " écrans créés" : " écran créé")) + (Dic(state, "scripts").ContainsKey("MaProgrammation") ? ", programmation" : "");
            File.WriteAllText(f + ".tmp", J.Str(new Dictionary<string, object> { { "label", label }, { "info", info }, { "horloge", c.Name } }) + "\n" + J.Str(state), new UTF8Encoding(false)); File.Move(f + ".tmp", f);
            foreach (var old in All(c).Where(x => x.Kind != 'm').Skip(Keep)) try { File.Delete(old.File_); } catch { }
            return new Copie { File_ = f, Kind = kind, Label = label, Info = info, Date = d };
        }
        public Dictionary<string, object> Load()
        {
            try { var l = Text != null ? Text.Split('\n') : File.ReadAllLines(File_); var o = J.Parse(l[1]) as Dictionary<string, object>; foreach (var k in new[] { "settings", "configs", "scripts", "icons" }) if (!(J.Get(o, k) is Dictionary<string, object>)) throw new FormatException(); if (J.A(o["apps"]).Length == 0) throw new FormatException(); return o; }
            catch (Exception) { throw new ClockException("Cette sauvegarde est abîmée. Rien n'a été changé.", 0); }
        }
        public void Mark(char k) { var f = Regex.Replace(File_, @"_\w\.json$", "_" + k + ".json"); File.Move(File_, f); File_ = f; Kind = k; }
        public static Dictionary<string, object> Dic(object o, string k) { return J.Get(o, k) as Dictionary<string, object> ?? new Dictionary<string, object>(); }

        // ----- etat de depart : celui choisi sur cet ordinateur, sinon celui livre dans l'appli pour cette horloge -----
        static string StartFile(Clock c) { return Path.Combine(Dir(c), "depart.json"); }
        static string Pack(Clock c, object state) { return J.Str(new Dictionary<string, object> { { "label", "état de départ" }, { "horloge", c.Name } }) + "\n" + J.Str(state); }
        public static string Shipped(string name) { using (var s = typeof(Copie).Assembly.GetManifestResourceStream("base." + name + ".json")) { if (s == null) return null; using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd(); } }
        public static Copie Start(Clock c) { var t = File.Exists(StartFile(c)) ? File.ReadAllText(StartFile(c)) : Shipped(c.Name); return t == null ? null : new Copie { Text = t, Label = "état de départ", Date = DateTime.Now }; }
        public static bool OwnStart(Clock c) { return File.Exists(StartFile(c)); }
        public static void SetStart(Clock c, Dictionary<string, object> state)
        {
            if (state == null) { File.Delete(StartFile(c)); return; } Directory.CreateDirectory(Dir(c)); var f = StartFile(c); File.WriteAllText(f + ".tmp", Pack(c, state), new UTF8Encoding(false)); if (File.Exists(f)) File.Delete(f); File.Move(f + ".tmp", f);
        }

        // ----- lecture de l'horloge -----
        public static async Task<Dictionary<string, object>> Read(Clock c)
        {
            await c.Reading.WaitAsync();
            try
            {
                var set = new Dictionary<string, object>(); var s = await c.Get("/api/v1/settings"); foreach (var k in Clock.SettingKeys) if (((Dictionary<string, object>)s).ContainsKey(k)) set[k] = J.Get(s, k);
                var all = J.A(await c.Get("/api/v1/apps")).Where(a => J.S(a, "origin") != "module" && J.B(a, "present")).ToList(); var scripts = new Dictionary<string, object>(); var configs = new Dictionary<string, object>();
                foreach (var a in all)
                {
                    var n = J.S(a, "name"); if (J.S(a, "origin") != "script") continue;
                    if (Regex.IsMatch(n, Ours)) scripts[n] = Encoding.UTF8.GetString(await c.Send("GET", "/api/v1/apps/script/" + n, null, null, 8000));
                    else if (J.B(a, "config") && !configs.ContainsKey(n)) { var v = new Dictionary<string, object>(); foreach (var f in J.A(J.Get(await c.Get("/api/v1/apps/" + n + "/config"), "fields"))) if (J.Get(f, "value") != null) v[J.S(f, "key")] = J.Get(f, "value"); configs[n] = v; }
                }
                // pendant la nuit programmee, garder les reglages de jour et non la luminosite baissee
                var day = scripts.ContainsKey("MaProgrammation") ? await Main.DaySettings(c) : null; if (day != null) foreach (var k in day) set[k.Key] = k.Value;
                var icons = new Dictionary<string, object>(); var skipped = new List<object>();
                foreach (var f in J.A(J.Get(await c.Get("/api/v1/files?dir=/ICONS"), "files")))
                {
                    var n = J.S(f, "name"); int size = (int)J.N(f, "size", -1); byte[] b;
                    if (!c.Known.TryGetValue(n, out b) || b.Length != size)
                    {
                        // une image illisible ne doit pas bloquer l'appli : elle est notee, et jamais touchee ensuite
                        try { b = await c.Icon(n); } catch (ClockException e) { if (e.Status < 0) throw; skipped.Add(n); continue; }
                        c.Known[n] = b;
                    }
                    icons[n] = Convert.ToBase64String(b);
                }
                return new Dictionary<string, object> { { "settings", set }, { "apps", all.Select(a => (object)new object[] { J.S(a, "name"), J.B(a, "enabled") }).ToArray() }, { "configs", configs }, { "scripts", scripts }, { "icons", icons }, { "skipped", skipped.ToArray() }, { "dim", day != null } };
            }
            finally { c.Reading.Release(); }
        }

        // ----- comparaison -----
        static IEnumerable<string> Names(object st, bool on) { return J.A(J.Get(st, "apps")).Select(a => J.A(a)).Where(a => (bool)a[1] == on).Select(a => (string)a[0]); }
        static bool Same(object a, object b) { return J.Str(a) == J.Str(b); }
        static Dictionary<string, object> SetDiff(object want, object now)
        { var w = Dic(want, "settings"); var n = Dic(now, "settings"); bool dim = J.B(now, "dim"); return w.Where(k => !(dim && (k.Key == "brightness" || k.Key == "autoBrightness")) && n.ContainsKey(k.Key) && !Same(k.Value, n[k.Key]) && (k.Value != null || k.Key.EndsWith("Color")) && !(k.Key == "brightness" && J.B(w, "autoBrightness"))).ToDictionary(k => k.Key, k => k.Value); }
        static Dictionary<string, object> CfgDiff(object want, object now, string app)
        { var n = Dic(Dic(now, "configs"), app); return Dic(Dic(want, "configs"), app).Where(k => n.ContainsKey(k.Key) && !Same(k.Value, n[k.Key])).ToDictionary(k => k.Key, k => k.Value); }
        static List<string>[] Order(object want, object now)
        {
            // les applis disparues depuis sont ignorees, celles ajoutees ailleurs gardent leur etat, a la fin
            var have = new HashSet<string>(Names(now, true).Concat(Names(now, false))); var on = Names(want, true).Where(have.Contains).ToList(); var off = Names(want, false).Where(have.Contains).ToList(); var known = new HashSet<string>(on.Concat(off));
            on.AddRange(Names(now, true).Where(x => !known.Contains(x))); off.AddRange(Names(now, false).Where(x => !known.Contains(x))); return new[] { on, off.Distinct().ToList() };
        }
        public static List<string> Diff(object want, object now)
        {
            var l = new List<string>(); var skip = new HashSet<string>(J.A(J.Get(want, "skipped")).Concat(J.A(J.Get(now, "skipped"))).Select(x => (string)x));
            var wi = Dic(want, "icons"); var ni = Dic(now, "icons"); if (wi.Keys.Union(ni.Keys).Any(k => !skip.Contains(k) && !(wi.ContainsKey(k) && ni.ContainsKey(k) && (string)wi[k] == (string)ni[k]))) l.Add("images");
            var ws = Dic(want, "scripts"); var ns = Dic(now, "scripts"); if (ws.Keys.Union(ns.Keys).Any(k => !(ws.ContainsKey(k) && ns.ContainsKey(k) && (string)ws[k] == (string)ns[k]))) l.Add("écrans créés");
            if (Dic(want, "configs").Keys.Any(a => CfgDiff(want, now, a).Count > 0)) l.Add("réglages d'un écran");
            var o = Order(want, now); if (!o[0].SequenceEqual(Names(now, true)) || !new HashSet<string>(o[1]).SetEquals(Names(now, false))) l.Add("ordre des écrans");
            if (SetDiff(want, now).Count > 0) l.Add("apparence"); return l;
        }

        // ----- retour en arriere ; « now » vient d'etre enregistre sur l'ordinateur, donc rien n'est perdu -----
        public static async Task Apply(Clock c, object want, object now, Action<string> say)
        {
            var skip = new HashSet<string>(J.A(J.Get(want, "skipped")).Concat(J.A(J.Get(now, "skipped"))).Select(x => (string)x)); var wi = Dic(want, "icons"); var ni = Dic(now, "icons");
            var send = wi.Where(k => !skip.Contains(k.Key) && !(ni.ContainsKey(k.Key) && (string)ni[k.Key] == (string)k.Value)).ToDictionary(k => k.Key, k => Convert.FromBase64String((string)k.Value));
            var drop = ni.Keys.Where(k => !skip.Contains(k) && (!wi.ContainsKey(k) || send.ContainsKey(k))).ToList();
            var fs = await c.Get("/api/v1/files?dir=/ICONS"); double free = J.N(fs, "totalBytes", 0) - J.N(fs, "usedBytes", 0) - 8192 + drop.Sum(k => (double)Convert.FromBase64String((string)ni[k]).Length);
            if (send.Sum(k => (double)k.Value.Length) > free) throw new ClockException("Plus assez de place dans l'horloge pour cette sauvegarde. Rien n'a été changé.", 0);
            foreach (var k in drop) await c.DeleteIcon(k);
            int i = 0; foreach (var k in send) { say("Je remets les images (" + ++i + " sur " + send.Count + ")…"); await c.Upload(k.Key, k.Value); }
            say("Je remets les écrans…"); var ws = Dic(want, "scripts"); var ns = Dic(now, "scripts"); bool wait = false;
            foreach (var k in ns.Keys.Where(k => !ws.ContainsKey(k))) { try { await c.Send("DELETE", "/api/v1/apps/" + k, null, null, 10000); } catch (ClockException e) { if (e.Status != 404) throw; } wait = true; }
            foreach (var k in ws.Where(k => !(ns.ContainsKey(k.Key) && (string)ns[k.Key] == (string)k.Value)))
            {
                var er = J.Get(J.Parse(Encoding.UTF8.GetString(await c.Send("PUT", "/api/v1/apps/script/" + k.Key, Encoding.UTF8.GetBytes((string)k.Value), "text/plain", 20000))), "error");
                if (er != null) throw new ClockException("L'horloge n'a pas accepté un écran : " + J.Str(er), 0); wait = true;
            }
            foreach (var a in Dic(want, "configs").Keys) { var d = CfgDiff(want, now, a); if (d.Count > 0) { await c.Json("PATCH", "/api/v1/apps/" + a + "/config", d); wait = true; } }
            if (wait) await Task.Delay(1000);   // l'horloge recharge ses ecrans
            var raw = J.A(await c.Get("/api/v1/apps")).Where(a => J.S(a, "origin") != "module").ToList(); var o = Order(want, new Dictionary<string, object> { { "apps", raw.Select(a => (object)new object[] { J.S(a, "name"), J.B(a, "enabled") }).ToArray() } });
            if (!o[0].SequenceEqual(raw.Where(a => J.B(a, "enabled")).Select(a => J.S(a, "name"))) || !new HashSet<string>(o[1]).SetEquals(raw.Where(a => !J.B(a, "enabled")).Select(a => J.S(a, "name"))))
                await c.Json("PUT", "/api/v1/apps/order", new Dictionary<string, object> { { "order", o[0] }, { "disabled", o[1] } });
            var sd = SetDiff(want, now); if (sd.Count > 0) await c.Json("PATCH", "/api/v1/settings", sd);
            Func<Dictionary<string, object>, bool> low = x => { var l = x.ContainsKey("MaProgrammation") ? Regle.Parse((string)x["MaProgrammation"]) : null; return l != null && l.Any(r => r.Type == "lum"); };
            if (J.B(now, "dim") && !low(ws)) await c.Json("PATCH", "/api/v1/settings", Dic(want, "settings").Where(k => k.Key == "brightness" || k.Key == "autoBrightness").ToDictionary(k => k.Key, k => k.Value));
            // une regle de nuit retiree peut avoir laisse l'ecran eteint
            Func<Dictionary<string, object>, bool> dark = x => { var l = x.ContainsKey("MaProgrammation") ? Regle.Parse((string)x["MaProgrammation"]) : null; return l != null && Regle.Dark(l, DateTime.Now); };
            if (dark(ns) && !dark(ws)) await c.Json("PATCH", "/api/v1/display", new Dictionary<string, object> { { "power", true } });
        }

        // Nom du changement qui va suivre, ou null si la demande ne change rien de durable
        public static string Describe(string method, string path, byte[] body)
        {
            if (method == "GET" || path.Contains("/notifications") || path == "/api/v1/display" || Regex.IsMatch(path, "/apps/(active|next|previous)$")) return null;
            var m = Regex.Match(path, "^/api/v1/apps/(?:script/)?([\\w-]+)"); var n = m.Success ? m.Groups[1].Value : "";
            if (path.StartsWith("/api/v1/files")) { var f = method == "DELETE" ? Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1)) : Regex.Match(Encoding.UTF8.GetString(body, 0, Math.Min(body.Length, 400)), "filename=\"([^\"]+)\"").Groups[1].Value; return (method == "DELETE" ? "suppression de " : "ajout de ") + Path.GetFileNameWithoutExtension(f); }
            if (path == "/api/v1/settings") return "apparence"; if (n == "order") return "ordre des écrans"; if (n == "MesAnimations") return "choix des animations"; if (n == "MaProgrammation") return "programmation"; if (n == "MesResultats") return "résultats automatiques";
            if (n.StartsWith("MaPendule")) return method == "DELETE" ? "suppression d'une horloge" : "horloge personnalisée"; if (n.StartsWith("MonEcran")) return method == "DELETE" ? "suppression d'un écran" : "écran avec icône";
            return path.EndsWith("/config") ? "réglages d'un écran" : "écran affiché ou masqué";
        }
    }
    public class Geste { public bool Fait; }

    public partial class Main
    {
        Border undoBox; bool restoring; string saveError;
        // Appele par l'horloge juste avant la premiere modification de chaque geste
        async Task BeforeChange(Clock c, string label)
        {
            if (restoring) return; var st = await Copie.Read(c);
            try { Copie.Save(c, st, 'a', label); saveError = null; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; saveError = e.Message; }
            if (c == clock) ShowUndo();
        }
        async Task FirstCopy(Clock c)
        {
            // lit les images d'avance (le 1er changement sera immediat) et garde l'etat de depart, une fois par horloge
            try { var st = await Copie.Read(c); if (!restoring && Copie.All(c).Count == 0) { Copie.Save(c, st, 'm', "État de départ"); if (c == clock && tab == "Sauvegardes") await LoadTab(); } } catch { }
        }
        static string When(DateTime d) { var t = d.ToString("HH:mm"); return d.Date == DateTime.Today ? "aujourd'hui à " + t : d.Date == DateTime.Today.AddDays(-1) ? "hier à " + t : "le " + d.ToString("d MMMM", CultureInfo.GetCultureInfo("fr-FR")) + " à " + t; }
        void ShowUndo()
        {
            if (undoBox == null || clock == null) return; if (saveError != null) { undoBox.Child = T("Sauvegarde impossible sur cet ordinateur", 13, false, "#B3261E"); return; }
            Copie last = null; try { last = Copie.All(clock).FirstOrDefault(x => x.Kind == 'a'); } catch { } if (last == null) { undoBox.Child = null; return; }
            var t = last.Label.Length > 30 ? last.Label.Substring(0, 29) + "…" : last.Label; var b = Btn("↶  Annuler : " + t, false, Undo); b.Margin = new Thickness(0); b.FontSize = 13; b.Padding = new Thickness(10, 4, 10, 4); b.ToolTip = "Remet l'horloge comme elle était " + When(last.Date); undoBox.Child = b;
        }
        async Task Undo()
        {
            var last = Copie.All(clock).FirstOrDefault(x => x.Kind == 'a'); if (last == null) { Say("Il n'y a rien à annuler.", false); return; }
            if (DateTime.Now - last.Date > TimeSpan.FromHours(12) && !Dialog("Annuler un ancien changement ?", "L'horloge redeviendra comme elle était " + When(last.Date) + ". Ce qui a changé depuis sera annulé aussi.", "Annuler ce changement", "Ne rien faire")) return;
            await Back(last, true);
        }
        async Task Back(Copie s, bool undo)
        {
            if (restoring) return; var c = clock; restoring = true; var root = Content as UIElement; root.IsEnabled = false; string end = null;
            try
            {
                Say("Je regarde l'état de l'horloge…", false); var now = await Copie.Read(c); var want = s.Load();
                // un changement qui avait echoue ne laisse rien a annuler : passer au precedent
                while (undo && Copie.Diff(want, now).Count == 0) { s.Mark('u'); s = Copie.All(c).FirstOrDefault(x => x.Kind == 'a'); if (s == null) { Say("Il n'y a rien à annuler.", false); return; } want = s.Load(); }
                if (Copie.Diff(want, now).Count == 0) { Say("L'horloge est déjà comme ça.", false); return; }
                try { Copie.Save(c, now, undo ? 'r' : 'a', undo ? "annulation : " + s.Label : s.Text != null ? "remise comme au départ" : "retour à une sauvegarde"); }
                catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; throw new ClockException("Impossible d'enregistrer l'état actuel sur cet ordinateur. Rien n'a été changé.", 0); }
                try { await Copie.Apply(c, want, now, x => Say(x, false)); }
                catch (ClockException e) { if (e.Message.EndsWith("Rien n'a été changé.")) throw; throw new ClockException("Le retour en arrière s'est arrêté en route : " + e.Message + " Recommence, tes sauvegardes sont intactes.", e.Status); }
                var rest = Copie.Diff(want, await Copie.Read(c)); if (rest.Count > 0) throw new ClockException("Presque tout est revenu, sauf : " + string.Join(", ", rest) + ". Tu peux recommencer.", 0);
                if (undo) s.Mark('u'); end = undo ? "C'est annulé : " + s.Label + "." : s.Text != null ? "L'horloge est remise comme au départ." : "L'horloge est revenue comme elle était " + When(s.Date) + ".";
            }
            finally
            { c.EndGroup();
                restoring = false; root.IsEnabled = true; foreach (var k in cache.Keys.Where(k => k.Contains(c.Host + "/")).ToList()) cache.Remove(k);
                if (c == clock) ShowUndo();
            }
            if (c == clock) { await LoadTab(); Say(end, false); }
        }

        static string AutoName(Clock c) { return c.Name + " - " + DateTime.Now.ToString("yyyy-MM-dd HH'h'mm", CultureInfo.InvariantCulture); }
        UIElement Saves()
        {
            var name = new TextBox { Width = 260, MaxLength = 40 }; System.Windows.Automation.AutomationProperties.SetName(name, "Nom de la sauvegarde");
            var p = Col(M(T("Avant chaque changement, l'appli garde une copie de ce que l'horloge affiche : écrans, animations, programmation et couleurs. En cas d'erreur, reviens en arrière ici.", 14, false, "#5A6275"), 2, 0, 0, 10),
                Card(Col(T("Garder l'horloge comme elle est maintenant", 16, true, null), M(T("Donne-lui un nom si tu veux, par exemple « Noël ». Sinon, elle s'appellera « " + AutoName(clock) + " ».", 13, false, "#5A6275"), 0, 2, 0, 8), Row(name, M(Btn("Sauvegarder", true, async () =>
                {
                    var c = clock; Say("Je sauvegarde…", false); var st = await Copie.Read(c); try { Copie.Save(c, st, 'm', name.Text.Trim() == "" ? AutoName(c) : name.Text.Trim()); } catch (IOException e) { throw new ClockException("Impossible d'écrire la sauvegarde : " + e.Message, 0); }
                    await LoadTab(); Say("C'est sauvegardé.", false);
                }), 8, 0, 0, 0)))));
            var start = Copie.Start(clock); bool own = Copie.OwnStart(clock), shipped = Copie.Shipped(clock.Name) != null;
            var reset = Btn("Remettre comme au départ", true, async () => { if (Dialog("Remettre comme au départ ?", "L'horloge retrouvera ses animations, ses écrans, sa programmation et ses couleurs de départ. Le Wi-Fi ne change pas. L'état actuel est sauvegardé d'abord, tu pourras donc annuler.", "Remettre comme au départ", "Ne rien changer")) await Back(start, false); });
            var pickStart = Btn("Choisir l'état actuel comme départ", false, async () =>
            {
                var c = clock; if (start != null && !Dialog("Changer l'état de départ ?", "« Remettre comme au départ » ramènera l'horloge à ce qu'elle affiche en ce moment.", "Changer", "Garder l'ancien")) return;
                Say("J'enregistre…", false); var st = await Copie.Read(c); try { Copie.SetStart(c, st); } catch (IOException e) { throw new ClockException("Impossible d'écrire le fichier : " + e.Message, 0); } await LoadTab(); Say("C'est le nouvel état de départ.", false);
            });
            var orig = Btn("Reprendre celui d'origine", false, async () => { Copie.SetStart(clock, null); await LoadTab(); Say("L'état de départ d'origine est de nouveau utilisé.", false); });
            var line = Row(); if (start != null) line.Children.Add(reset); line.Children.Add(pickStart); if (own && shipped) line.Children.Add(orig);
            p.Children.Add(Card(Col(T("État de départ", 16, true, null), M(T(start == null ? "Choisis d'abord l'état auquel tu voudras pouvoir revenir en un clic." : own ? "Remet l'horloge dans l'état que tu as choisi, en un clic." : "Remet l'horloge comme le jour où tu l'as reçue, en un clic.", 13, false, "#5A6275"), 0, 2, 0, 10), line)));
            var all = Copie.All(clock);
            foreach (var part in new[] { true, false })
            {
                var l = all.Where(x => (x.Kind == 'm') == part).ToList(); if (l.Count == 0) continue;
                p.Children.Add(M(T(part ? "Mes sauvegardes" : "Copies automatiques", 16, true, null), 2, 12, 0, 2)); if (!part) p.Children.Add(M(T("Les " + Copie.Keep + " dernières sont gardées.", 13, false, "#5A6275"), 2, 0, 0, 6));
                foreach (var x in l)
                {
                    var s = x; var title = part ? s.Label : "Avant : " + s.Label;
                    var go = Btn("Revenir à cet état", false, async () => { if (Dialog("Revenir à cet état ?", "L'horloge affichera ce qu'elle montrait " + When(s.Date) + ". L'état actuel est sauvegardé d'abord, tu pourras donc changer d'avis.", "Revenir en arrière", "Ne rien changer")) await Back(s, false); });
                    var del = part ? (UIElement)Btn("Supprimer", false, async () => { if (!Dialog("Supprimer cette sauvegarde ?", "« " + s.Label + " » sera effacée de cet ordinateur. L'horloge ne change pas.", "Supprimer", "Garder")) return; File.Delete(s.File_); await LoadTab(); Say("Sauvegarde supprimée.", false); }) : new Border();
                    var tx = T(title, 15, true, null); tx.TextTrimming = TextTrimming.CharacterEllipsis; tx.TextWrapping = TextWrapping.NoWrap; p.Children.Add(Card(Split(Col(tx, T(char.ToUpper(When(s.Date)[0]) + When(s.Date).Substring(1) + " · " + s.Info, 13, false, "#5A6275")), Row(go, del))));
                }
            }
            return p;
        }
#if TEST
        async Task TestSauve(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (Directory.Exists(Copie.Folder)) Directory.Delete(Copie.Folder, true); if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); await Task.Delay(1500);
            Func<int> nb = () => Copie.All(c).Count; Func<Task<string>> etat = async () => { c.Known.Clear(); return Net(await Copie.Read(c)); }; Func<string, bool> bouton = x => undoBox.Child is Button && ((string)((Button)undoBox.Child).Content).Contains(x);
            ck("etat de depart garde", nb() == 1 && Copie.All(c)[0].Kind == 'm'); ck("rien a annuler au debut", undoBox.Child == null); var e0 = await etat();
            await Click(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Descendre Heure"); ck("ordre : copie faite", nb() == 2 && bouton("ordre des écrans") && await etat() != e0);
            await Click(b => b == undoBox.Child); await Task.Delay(900); ck("ordre annule", await etat() == e0); ck("plus rien a annuler", undoBox.Child == null); log.AppendLine("  " + status.Text);
            Func<Func<Task>, string, Task> cas = async (f, lab) =>
            {
                var av = await etat(); int n0 = nb(); bool ok = await Try(f); var ap = await etat(); ck(lab + " : change, 1 copie", ok && ap != av && nb() == n0 + 1); await Undo(); var re = await etat(); ck(lab + " : revenu a l'identique", re == av); if (re != av) log.AppendLine("  avant " + Court(av) + "\n  apres " + Court(re));
            };
            var gif = File.ReadAllBytes(Directory.GetFiles(dir, "essai-*.gif")[0]); var f0 = (await IconFiles())[0].Item1; Func<string, Task<string>> bytes = async n => Convert.ToBase64String(await c.Icon(n));
            await cas(async () => { await c.Setting("timeColor", "#FF0000"); await c.Setting("timeMode", 5); }, "couleur et style");
            await cas(() => c.Json("PUT", "/api/v1/apps/Date/enabled", false), "ecran masque"); await cas(() => c.Json("PATCH", "/api/v1/apps/PixelArt/config", new Dictionary<string, object> { { "count", 7 }, { "b", true } }), "reglage d'un ecran");
            await cas(async () => { await c.Upload("nouveau.gif", gif); await SaveSelection(new List<string> { "nouveau" }); }, "ajout d'animation"); await cas(() => c.Upload(f0, gif), "animation remplacee"); await cas(() => c.DeleteIcon(f0), "animation supprimee");
            await cas(() => c.Send("PUT", "/api/v1/apps/script/MaPendule1", Encoding.UTF8.GetBytes(Pendule.Models[0].Script("MaPendule1", 32, 8)), "text/plain", 9000), "horloge creee");
            await cas(() => SaveRules(new List<Regle> { new Regle { Type = "nuit", From = 0, To = 1439 } }, false), "programmation"); ck("ecran rallume", J.B(await c.Get("/api/v1/display"), "power"));
            // suppression du programme puis retour ; pas de copie pour ce qui ne change rien
            await Try(() => SaveSelection(new List<string> { Clean(f0) })); await cas(() => SaveSelection(new List<string>()), "diaporama vide"); int k0 = nb(); await Try(() => c.Json("PUT", "/api/v1/apps/active", new Dictionary<string, object> { { "name", "Time" } })); await Try(() => c.Json("POST", "/api/v1/notifications", new Dictionary<string, object> { { "text", "a" } })); ck("montrer ou envoyer : pas de copie", nb() == k0);
            for (int q = 0; q < 5; q++) { var v = 50 + q; await Try(() => c.Setting("brightness", v)); } ck("curseur : une seule copie", nb() == k0 + 1); await Undo(); ck("curseur annule d'un coup", J.N(await c.Get("/api/v1/settings"), "brightness", 0) == 120);
            // plusieurs annulations de suite, dont un changement qui a echoue
            var s0 = await etat(); await Try(() => c.Setting("timeColor", "#00FF00")); var s1 = await etat(); await Try(() => c.Json("PUT", "/api/v1/apps/Humidity/enabled", false)); await Try(async () => { await c.Upload("casse.gif", gif); }); ck("envoi refuse", status.Text.Contains("place"));
            await Undo(); ck("annule 1 (echec saute)", await etat() == s1); await Undo(); ck("annule 2", await etat() == s0);
            // sauvegarde a la main, plusieurs changements, retour, puis retour annule
            tab = "Sauvegardes"; await ShowClock(); await Task.Delay(500); Kids(page).OfType<TextBox>().First().Text = "Noël"; await Click(b => (b.Content as string) == "Sauvegarder"); var noel = Copie.All(c)[0]; await LoadTab(); await Task.Delay(400); await Click(b => (b.Content as string) == "Sauvegarder"); var auto = Copie.All(c)[0]; ck("nom automatique : " + auto.Label, Regex.IsMatch(auto.Label, "^" + Regex.Escape(c.Name) + @" - \d{4}-\d\d-\d\d \d\dh\d\d$")); File.Delete(auto.File_); Say("C'est sauvegardé.", false); ck("sauvegarde nommee", noel.Kind == 'm' && noel.Label == "Noël" && status.Text == "C'est sauvegardé."); var n1 = await etat();
            await Try(() => c.DeleteIcon(f0)); await Try(() => c.Setting("appDurationMs", 20000)); await Try(() => c.Send("DELETE", "/api/v1/apps/MesAnimations", null, null, 5000)); var n2 = await etat(); await LoadTab(); await Task.Delay(300); Snap(dir + "/30-sauvegardes.png");
            await Back(noel, false); var n3 = await etat(); ck("retour a Noel", n3 == n1); log.AppendLine("  " + status.Text); if (n3 != n1) log.AppendLine("  avant " + Court(n1) + "\n  apres " + Court(n3)); await Undo(); ck("retour annule", await etat() == n2); await Back(noel, false); ck("deja comme ca", await Avec(() => Back(noel, false)) == "" && status.Text.Contains("déjà"));
            // pannes
            var plein = noel.Load(); Copie.Dic(plein, "icons")["gros.gif"] = Convert.ToBase64String(new byte[600000]); var gros = Copie.Save(c, plein, 'm', "gros"); var p1 = await etat(); ck("trop gros : refuse", (await Avec(() => Back(gros, false))).Contains("Rien n'a été changé") && await etat() == p1);
            Copie.Dic(plein, "icons").Remove("gros.gif"); Copie.Dic(plein, "icons")["casse.gif"] = Convert.ToBase64String(gif); var arret = Copie.Save(c, plein, 'm', "arret"); var msg = await Avec(() => Back(arret, false)); ck("arret en route : dit et rattrapable", msg.Contains("arrêté en route") && !restoring && ((UIElement)Content).IsEnabled); await Back(noel, false); ck("etat retrouve", await etat() == n1);
            File.WriteAllText(gros.File_, "{\"label\":\"x\"}\n{abime"); ck("fichier abime : refuse", (await Avec(() => Back(gros, false))).Contains("abîmée") && await etat() == n1); File.WriteAllText(arret.File_, ""); ck("fichier vide : ignore", !Copie.All(c).Any(x => x.File_ == arret.File_));
            var autre = new Clock(host) { Uid = "zzz" }; ck("autre horloge : liste a part", Copie.All(autre).Count == 0); for (int q = 0; q < 40; q++) Copie.Save(autre, plein, q < 5 ? 'm' : 'a', "x" + q); ck("tri automatique", Copie.All(autre).Count(x => x.Kind == 'a') == Copie.Keep && Copie.All(autre).Count(x => x.Kind == 'm') == 5);
            var plus = Encoding.UTF8.GetBytes("# essai 507 x3\n" + Pendule.Models[0].Script("MaPendule3", 32, 8)); ck("memoire juste : reessaie", await Try(() => c.Send("PUT", "/api/v1/apps/script/MaPendule3", plus, "text/plain", 9000))); await Undo(); ck("  et s'annule", await etat() == n1);
            // etat de depart : fichiers livres, choix sur place, retour, annulation
            foreach (var nom in new[] { "AwtrixNG-Amaury", "AwtrixNG-Camille" }) { var b0 = new Copie { Text = Copie.Shipped(nom), Label = "état de départ" }; var w0 = b0.Load(); await Back(b0, false); ck("depart livre " + nom + " : " + Copie.Dic(w0, "icons").Count + " images, " + Copie.Dic(w0, "scripts").Count + " programmes", Copie.Dic(w0, "icons").Count >= 4 && status.Text.Contains("départ") && Copie.Diff(w0, await Copie.Read(c)).Count == 0); await Undo(); } ck("  annules", await etat() == n1);
            tab = "Sauvegardes"; await LoadTab(); Func<string, bool> vu = x => Kids(page).OfType<Button>().Any(b => (b.Content as string) == x); await Task.Delay(300); ck("horloge inconnue : pas de depart", !vu("Remettre comme au départ")); await Click(b => (b.Content as string) == "Choisir l'état actuel comme départ"); await Task.Delay(600); ck("depart choisi", vu("Remettre comme au départ") && Copie.OwnStart(c) && !vu("Reprendre celui d'origine")); await Try(() => c.DeleteIcon(f0)); await Try(() => c.Setting("timeColor", "#123456")); await Back(Copie.Start(c), false); ck("remis comme au depart", await etat() == n1); Snap(dir + "/33-depart.png");
            var ok_ = Copie.Folder; File.WriteAllText(dir + "/bouchon", "x"); Copie.Folder = dir + "/bouchon"; bool fait = await Try(() => c.Setting("timeColor", "#0000FF")); ck("disque refuse : prevenu", fait && saveError != null && undoBox.Child is TextBlock); Copie.Folder = ok_; await Try(() => c.Setting("timeMode", 2)); ck("disque revenu", saveError == null && undoBox.Child is Button);
            tab = "Écrans"; await LoadTab(); await Task.Delay(400); Width = 740; await Task.Delay(300); Snap(dir + "/31-annuler.png"); theme = "Sombre"; ApplyTheme(); tab = "Sauvegardes"; await ShowClock(); await Task.Delay(500); Snap(dir + "/32-sombre.png");
        }
        // l'ordre des fichiers et des ecrans masques n'a pas de sens : il est ignore
        static string Net(Dictionary<string, object> st)
        {
            Func<string, string> tri = k => string.Join(",", Copie.Dic(st, k).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + "=" + J.Str(x.Value))); var ap = J.A(st["apps"]).Select(x => J.A(x)).ToList();
            return tri("settings") + "\nactifs " + string.Join(",", ap.Where(x => (bool)x[1]).Select(x => x[0])) + "\nmasques " + string.Join(",", ap.Where(x => !(bool)x[1]).Select(x => (string)x[0]).OrderBy(x => x)) + "\n" + tri("configs") + "\n" + tri("scripts") + "\n" + tri("icons") + "\n" + J.Str(st["skipped"]);
        }
        static string Court(string s) { return Regex.Replace(s, "\"[A-Za-z0-9+/=]{200,}\"", m => "\"#" + m.Value.GetHashCode() + "\""); }
        static async Task<string> Avec(Func<Task> f) { try { await f(); return ""; } catch (ClockException e) { return e.Message; } }
#endif
    }
}
