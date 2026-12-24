// Resultats automatiques : l'horloge va les chercher elle-meme chez ESPN, meme ordinateur eteint
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace MonHorloge
{
    public class Resultat
    {
        public const string Name = "MesResultats", UrlF1 = "https://api.jolpi.ca/ergast/f1/current/last/results.json?limit=3";
        public string Team = "", TeamName = "", League = "fra.1"; public bool F1, Sound = true, Morning = true;
        static string Q(string s) { return "\"" + Regex.Replace(s, "[\"\\\\\\x00-\\x1f]", "") + "\""; }
        public static string Short(string n) { return n == "Troyes" ? "ESTAC" : n; }
        public static Resultat Parse(string s)
        {
            var m = Regex.Match(s, @"^# resultats: ([A-Za-z0-9+/=]*)", RegexOptions.Multiline); if (!m.Success) return null;
            try { var p = Encoding.UTF8.GetString(Convert.FromBase64String(m.Groups[1].Value)).Split('\n'); return new Resultat { Team = Regex.IsMatch(p[0], @"^\d*$") ? p[0] : "", TeamName = p[1], League = p[2] == "fra.2" ? "fra.2" : "fra.1", F1 = p[3] == "1", Sound = p[4] == "1", Morning = p[5] == "1" }; } catch { return null; }
        }
        public string Script()
        {
            // Sans HTTPS : une connexion securisee demande plus de memoire que l'horloge n'en a pendant une grosse animation
            var son = Sound ? ", \"sound\": {\"rtttl\": \"but:d=8,o=5,b=160:g,c6,e6,4g6,e6,2g6\"}" : "";
            return Tasse(("# @name     Mes resultats\n# @desc     Cree par MonHorloge\n# @headless true\n# resultats: " + Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("\n", Team, TeamName.Replace("\n", " "), League, F1 ? 1 : 0, Sound ? 1 : 0, Morning ? 1 : 0))) + @"
import json
import string
class MesResultats
  var t, u, w, k, m, h, a, s, l, e
  def init()
    self.t = 20
    self.u = 1
    self.w = true
  end
  def web(n, x, o)
    http.get(""http://sports.core.api.espn.com/v2/sports/"" + x, / b, st -> self.got(n, b, st), o)
  end
  def ask(n, x, o)
    if self.k == 0
      self.web(n, ""soccer/leagues/"" + store.get(""lg"", " + Q(League) + @") + ""/"" + x, o)
    else
      self.web(n, ""racing/leagues/f1/"" + x, o)
    end
  end
  def comp(n, x)
    self.ask(n, ""events/"" + self.m[0] + ""/competitions/"" + self.m[1] + x, {})
  end
  def next()
    if self.k == 0
      self.ask(1, ""teams/" + Team + @"/events?limit=1"", {})
    else
      self.ask(1, ""events?limit=1"", {})
    end
  end
  def go(k)
    self.k = k
    self.m = store.get(""match"" + str(k))
    if self.m == nil
      self.next()
    else
      self.comp(2, ""/status"")
    end
  end
  def say(s, c)
    store.set(""dire"" + str(self.k), [s, c])
    self.close()
    self.w = true
  end
  def flush()
" + (Morning ? @"    if hour() < 8 || hour() >= 22
      return
    end
" : "") + @"    self.w = false
    for k : [""dire0"", ""dire1""]
      var m = store.get(k)
      if m != nil
        notify({""text"": m[0], ""textColor"": m[1], ""wakeup"": true, ""durationMs"": 15000, ""repeat"": 2" + son + @"})
        store.set(k, nil)
      end
    end
  end
  def loop()
    if self.w
      self.flush()
    end
    if self.t > 0
      self.t -= 1
      return
    end
    self.t = 450
    self.u = 1 - self.u
" + (Team == "" ? "" : "    if self.u == 0\n      self.go(0)\n    end\n") + (!F1 ? "" : "    if self.u == 1\n      self.go(1)\n    end\n") + @"  end
  def got(n, b, st)
    if st != 200 || b == nil
      return
    end
    try
      self.step(n, b)
    except .. as x
      self.e = n
    end
  end
  def step(n, b)
    if n == 6
      self.fin(string.split(b, ""\"""")[3])
      return
    elif n == 8
      self.keep(string.split(string.split(b, ""/competitions/"")[1], ""?"")[0])
      return
    elif n == 9
      self.nom(string.split(b, ""\"""")[3])
      return
    elif n == 10
      self.ask(6, ""circuits/"" + string.split(string.split(b, ""/"")[2], ""?"")[0], {""find"": ""\""city\"":\"""", ""keep"": 60})
      return
    elif n == 7
      self.ask(8, ""events/"" + self.a + ""/competitions?limit=1&page="" + string.split(string.split(b, "":"")[1], "","")[0], {""find"": ""/competitions/"", ""keep"": 60})
      return
    end
    var d = json.load(b)
    if d == nil
      return
    end
    if n == 1
      self.suite(d[""items""])
    elif n == 2
      self.etat(d[""type""])
    elif n == 3
      self.qui(d[""items""])
    elif n == 4
      self.s = d[""displayValue""]
      self.comp(5, ""/competitors/"" + self.a + ""/score"")
    elif n == 5
      self.a = d[""displayValue""]
      self.ask(6, ""events/"" + self.m[0], {""find"": ""\""name\"":\"""", ""keep"": 120})
    end
  end
  def etat(y)
    var f = ""fini"" + str(self.k)
    if y[""completed""] && store.get(f) != nil
      self.comp(3, ""/competitors?limit=3"")
    elif y[""state""] == ""post""
      self.close()
    else
      if store.get(f) == nil
        store.set(f, ""0"")
      end
      if y[""state""] == ""pre""
        self.next()
      end
    end
  end
  def close()
    store.set(""fini"" + str(self.k), self.m[0])
    store.set(""match"" + str(self.k), nil)
  end
  def keep(c)
    self.m = [self.a, c]
    store.set(""match"" + str(self.k), self.m)
  end
  def suite(l)
    if size(l) == 0
      if self.k == 0
        if store.get(""lg"", " + Q(League) + @") == ""fra.1""
          store.set(""lg"", ""fra.2"")
        else
          store.set(""lg"", ""fra.1"")
        end
      end
      return
    end
    var i = string.split(string.split(l[0][""$ref""], ""/events/"")[1], ""?"")[0]
    if i == store.get(""fini"" + str(self.k)) || self.m != nil && i == self.m[0]
      return
    end
    self.a = i
    if self.k == 0
      self.keep(i)
    else
      self.ask(7, ""events/"" + i + ""/competitions?limit=1"", {""find"": ""\""count\"":"", ""keep"": 20})
    end
  end
  def qui(l)
    if self.k == 1
      self.l = l
      self.h = 0
      self.ask(10, ""events/"" + self.m[0], {""find"": ""/circuits/"", ""keep"": 30})
      return
    end
    for x : l
      if x[""homeAway""] == ""home""
        self.h = x[""id""]
      else
        self.a = x[""id""]
      end
    end
    self.comp(4, ""/competitors/"" + self.h + ""/score"")
  end
  def court(s)
    if s == ""Troyes""
      return ""ESTAC""
    elif s == ""Florida""
      return ""Miami""
    elif s == ""Nevada""
      return ""Las Vegas""
    end
    return s
  end
  def pilote()
    self.web(9, ""racing/athletes/"" + self.l[self.h][""id""], {""find"": ""\""lastName\"":\"""", ""keep"": 60})
  end
  def nom(x)
    self.h += 1
    self.s = self.s + ""  "" + str(self.h) + "" "" + x
    if self.h < size(self.l)
      self.pilote()
    else
      self.say(self.s, 0xFF3020)
    end
  end
  def fin(x)
    if self.k == 1
      self.s = ""GP "" + self.court(x) + "" :""
      self.pilote()
      return
    end
    var p = string.split(x, "" at "")
    var d = int(self.s) - int(self.a)
    if self.h != " + Q(Team) + @"
      d = 0 - d
    end
    var c = 0xFFD200
    if d > 0
      c = 0x00E040
    elif d < 0
      c = 0xFF5040
    end
    self.say(self.court(p[1]) + "" "" + self.s + "" - "" + self.a + "" "" + self.court(p[0]), c)
  end
end
return MesResultats()
").Replace("\r\n", "\n"));
        }
        // L'horloge peut refuser un programme de plus de 4,5 Ko quand sa memoire est basse : pas de retraits, inutiles en Berry
        static string Tasse(string t) { return Regex.Replace(t, "^ +", "", RegexOptions.Multiline); }
        // ----- les memes informations, lues par l'ordinateur pour les montrer tout de suite -----
        public static async Task<object> Web(string url)
        {
            try { return J.Parse(await Hub.http.GetStringAsync(url)); }
            catch (Exception e) { if (!(e is HttpRequestException || e is OperationCanceledException || e is ArgumentException || e is InvalidOperationException)) throw; throw new ClockException("Le site des résultats ne répond pas. Réessaie dans quelques minutes.", 0); }
        }
        const string Espn = "https://site.api.espn.com/apis/site/v2/sports/soccer/";
        public static async Task<List<string[]>> Teams()   // numero, nom, championnat
        {
            var l = new List<string[]>(); foreach (var g in new[] { "fra.1", "fra.2" }) { var o = await Web(Espn + g + "/teams"); foreach (var s in J.A(J.Get(o, "sports"))) foreach (var c in J.A(J.Get(s, "leagues"))) foreach (var t in J.A(J.Get(c, "teams"))) { var q = J.Get(t, "team"); if (Regex.IsMatch(J.S(q, "id"), @"^\d+$")) l.Add(new[] { J.S(q, "id"), J.S(q, "displayName"), g }); } }
            return l.OrderBy(x => x[2]).ThenBy(x => Short(x[1]), StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        public async Task<Tuple<string, string>> LastFoot()
        {
            var e = J.A(J.Get(await Web(Espn + League + "/teams/" + Team + "/schedule"), "events")).Select(x => new { D = J.S(x, "date"), C = J.A(J.Get(x, "competitions")).FirstOrDefault() }).Where(x => J.B(J.Get(J.Get(x.C, "status"), "type"), "completed")).OrderByDescending(x => x.D, StringComparer.Ordinal).FirstOrDefault(); if (e == null) return null;
            var t = J.A(J.Get(e.C, "competitors")); var h = t.First(x => J.S(x, "homeAway") == "home"); var a = t.First(x => J.S(x, "homeAway") != "home"); Func<object, string> sc = x => J.S(J.Get(x, "score"), "displayValue"), nm = x => Short(J.S(J.Get(x, "team"), "displayName")); int d = int.Parse(sc(h)) - int.Parse(sc(a)); if (J.S(h, "id") != Team) d = -d;
            return Tuple.Create(nm(h) + " " + sc(h) + " - " + sc(a) + " " + nm(a), d > 0 ? "#00E040" : d < 0 ? "#FF5040" : "#FFD200");
        }
        public static async Task<Tuple<string, string>> LastF1()
        {
            var r = J.A(J.Get(J.Get(J.Get(await Web(UrlF1), "MRData"), "RaceTable"), "Races")).FirstOrDefault(); if (r == null) return null;
            return Tuple.Create("GP " + J.S(r, "raceName").Replace(" Grand Prix", "") + " :" + string.Concat(J.A(J.Get(r, "Results")).Select(x => "  " + J.S(x, "position") + " " + J.S(J.Get(x, "Driver"), "familyName"))), "#FF3020");
        }
    }

    public partial class Main
    {
        async Task<Resultat> ReadResults()
        { try { return Resultat.Parse(Encoding.UTF8.GetString(await clock.Send("GET", "/api/v1/apps/script/" + Resultat.Name, null, null, 8000))); } catch (ClockException e) { if (e.Status == 404) return null; throw; } }
        async Task<UIElement> ResultCard()
        {
            var r = await ReadResults(); var l = new List<string>(); if (r != null && r.Team != "") l.Add("matchs de " + Resultat.Short(r.TeamName)); if (r != null && r.F1) l.Add("courses de Formule 1");
            return Card(Split(Col(T("Résultats de matchs et de courses", 16, true, null), T(l.Count == 0 ? "L'horloge les affiche toute seule dès qu'ils sont connus." : "Activé : " + string.Join(" et ", l), 13, false, l.Count == 0 ? "#5A6275" : "#1B7A45")), Btn(l.Count == 0 ? "Choisir…" : "Modifier", l.Count == 0, () => EditResults(r ?? new Resultat()))));
        }
        async Task EditResults(Resultat r)
        {
            int my = ++nav; Top(); playing.Clear(); extraTick = null; Say("", false); page.Content = M(T("Je cherche la liste des équipes…", 14, false, "#5A6275"), 4, 8, 0, 0); List<string[]> teams = null; try { teams = await Resultat.Teams(); } catch (ClockException) { } if (my != nav) return;
            var foot = new CheckBox { Content = "Les matchs de football de cette équipe", IsChecked = r.Team != "", Style = (Style)Resources["Switch"] }; var f1 = new CheckBox { Content = "Le podium des Grands Prix de Formule 1", IsChecked = r.F1, Style = (Style)Resources["Switch"] };
            var son = new CheckBox { Content = "Jouer un petit air", IsChecked = r.Sound, Style = (Style)Resources["Switch"] }; var nuit = new CheckBox { Content = "La nuit (22 h à 8 h), attendre le matin", IsChecked = r.Morning, Style = (Style)Resources["Switch"] };
            var cb = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left }; System.Windows.Automation.AutomationProperties.SetName(cb, "Équipe"); if (teams == null || teams.Count == 0) teams = r.Team == "" ? new List<string[]>() : new List<string[]> { new[] { r.Team, r.TeamName, r.League } };
            foreach (var t in teams) cb.Items.Add(new ComboBoxItem { Content = Resultat.Short(t[1]) + (t[2] == "fra.1" ? "  (Ligue 1)" : "  (Ligue 2)"), Tag = t }); int at = teams.FindIndex(t => t[0] == (r.Team == "" ? "170" : r.Team)); cb.SelectedIndex = at >= 0 ? at : teams.Count > 0 ? 0 : -1;
            Func<Resultat> get = () => { var n = new Resultat { F1 = f1.IsChecked == true, Sound = son.IsChecked == true, Morning = nuit.IsChecked == true }; if (foot.IsChecked == true) { var it = cb.SelectedItem as ComboBoxItem; if (it == null) throw new ClockException("La liste des équipes n'est pas disponible. Vérifie la connexion à Internet puis reviens ici.", 0); var t = (string[])it.Tag; n.Team = t[0]; n.TeamName = t[1]; n.League = t[2]; } return n; };
            var save = Btn("Enregistrer", true, async () =>
            {
                var n = get(); bool any = n.F1 || n.Team != "";
                if (!any) { try { await clock.Send("DELETE", "/api/v1/apps/" + Resultat.Name, null, null, 10000); } catch (ClockException e) { if (e.Status != 404) throw; } }
                else { var er = J.Get(J.Parse(Encoding.UTF8.GetString(await clock.Send("PUT", "/api/v1/apps/script/" + Resultat.Name, Encoding.UTF8.GetBytes(n.Script()), "text/plain", 20000))), "error"); if (er != null) throw new ClockException("L'horloge n'a pas accepté : " + J.Str(er), 0); }
                await LoadTab(); Say(any ? "C'est activé. Le prochain résultat s'affichera tout seul." : "Résultats automatiques désactivés.", false);
            });
            var show = Btn("Montrer le dernier résultat", false, async () =>
            {
                var n = get(); if (!n.F1 && n.Team == "") throw new ClockException("Active d'abord le football ou la Formule 1.", 0); var l = new List<Tuple<string, string>>(); if (n.Team != "") l.Add(await n.LastFoot()); if (n.F1) l.Add(await Resultat.LastF1()); l.RemoveAll(x => x == null); if (l.Count == 0) { Say("Aucun résultat pour l'instant cette saison.", false); return; }
                foreach (var x in l) await clock.Json("POST", "/api/v1/notifications", new Dictionary<string, object> { { "text", x.Item1 }, { "textColor", x.Item2 }, { "durationMs", 15000 }, { "repeat", 1 }, { "wakeup", true } }); Say(string.Join("   ·   ", l.Select(x => x.Item1)), false);
            });
            page.Content = Col(Row(Btn("◀  Retour à la programmation", false, LoadTab)), M(Card(Col(T("Résultats de matchs et de courses", 18, true, null), M(foot, 0, 16, 0, 6), M(cb, 50, 0, 0, 0), M(f1, 0, 16, 0, 0), M(son, 0, 16, 0, 0), M(nuit, 0, 16, 0, 0), M(Row(save, show), 0, 20, 0, 0),
                M(T("L'horloge regarde toutes les 15 minutes, même ordinateur éteint. Seuls les matchs de championnat sont suivis. Les résultats viennent d'ESPN et de Jolpica, gratuits, qui peuvent avoir du retard ou s'arrêter un jour.", 13, false, "#5A6275"), 0, 14, 0, 0))), 0, 12, 0, 0));
        }
#if TEST
        async Task TestLum(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); await Task.Delay(800); Func<string, Task> jour = async s => { using (var h = new HttpClient()) await h.PostAsync("http://" + host + "/essai/jour", new StringContent(s)); }; Func<Task<string>> lum = async () => { var s = await c.Get("/api/v1/settings"); return J.S(s, "autoBrightness") + " " + J.S(s, "brightness"); };
            var a = new Regle { Type = "lum", Text = "4;15" }; var l = new List<Regle> { a, new Regle { Type = "nuit", From = 1380, To = 360 }, new Regle { Type = "msg", From = 420, Text = "Bonjour" } }; var t = Regle.Script(l); File.WriteAllText(dir + "/lum.be", t); a.On = false; File.WriteAllText(dir + "/lum-off.be", Regle.Script(l)); a.On = true; File.WriteAllText(dir + "/lum-net.be", Regle.Script(new[] { new Regle { Type = "lum", Text = "1;0" } })); var z = Regle.Parse(t); ck("relue", z[0].Type == "lum" && z[0].Level == 4 && z[0].Ramp == 15 && z.Count == 3); ck("sans luminosite : programme inchange", !Regle.Script(l.Skip(1).ToList()).Contains("dims"));
            await Go("Programmation"); await Click(b => (b.Content as string) == "Baisser la luminosité la nuit"); await Task.Delay(300); Kids(page).OfType<Slider>().First().Value = 10; Kids(page).OfType<ComboBox>().First(x => System.Windows.Automation.AutomationProperties.GetName(x) == "Montée").SelectedIndex = 3; await Task.Delay(200); Snap(dir + "/50-lum.png"); await Click(b => (b.Content as string) == "Enregistrer"); await Task.Delay(900); var r = (await Rules())[0]; ck("enregistree : " + status.Text, r.Type == "lum" && r.Level == 10 && r.Ramp == 30 && r.From == 21 * 60 && r.To == 7 * 60); Snap(dir + "/51-liste.png");
            // en pleine nuit : le programme a baisse la lumiere et garde les reglages de jour (auto, 164)
            await jour("{\"jour\":[true,164,30,26]}"); await c.Json("PATCH", "/api/v1/settings", new Dictionary<string, object> { { "autoBrightness", false }, { "brightness", 26 } }); var st = await Copie.Read(c); ck("sauvegarde : reglages de jour gardes", J.S(Copie.Dic(st, "settings"), "brightness") == "164" && J.B(Copie.Dic(st, "settings"), "autoBrightness")); await Go("Apparence"); Snap(dir + "/52-apparence.png");
            await Try(() => c.Setting("timeColor", "#FF0000")); await Undo(); ck("annuler une couleur la nuit : lumiere intacte (" + status.Text + ")", await lum() == "False 26" && J.S(await c.Get("/api/v1/settings"), "timeColor") == ""); 
            var avant = Copie.Save(c, st, 'm', "nuit"); await Try(() => SaveRules(new List<Regle>(), false)); ck("supprimee la nuit : reglages de jour remis", await lum() == "True 164"); await jour("{}"); await Back(avant, false); ck("regle remise", (await Rules()).Count == 1);
            // retour a une sauvegarde d'avant la regle, en pleine nuit
            await jour("{\"jour\":[true,164,30,26]}"); await c.Json("PATCH", "/api/v1/settings", new Dictionary<string, object> { { "autoBrightness", false }, { "brightness", 26 } }); var vieux = Copie.All(c).Last(); await Back(vieux, false); ck("retour d'avant la regle : " + status.Text + " " + await lum(), (await Rules()).Count == 0 && await lum() == "False 120");
        }
        async Task TestNeuf(string host, string dir, Action<string, bool> ck, StringBuilder log)
        {
            if (scan != null) scan.Cancel(); var c = new Clock(host); await c.Identify(5000); await Open(c); await Task.Delay(800); int max = 0; var bad = new List<string>(); var sheet = new List<string>();
            var jobs = (from e in Effet.All from p in Effet.Palettes select Tuple.Create(e.Split('|')[0], p.Split('|')[0])).ToList(); var sizes = await Task.Run(() => jobs.AsParallel().Select(j => Tuple.Create(j, Effet.Gif(j.Item1, j.Item2, 70, 32, 8, Safe).Length)).ToList()); max = sizes.Max(x => x.Item2); log.AppendLine("  " + sizes.Count + " GIF, plus gros " + max + " " + sizes.First(x => x.Item2 == max).Item1); ck("effets : tous legers", sizes.All(x => x.Item2 <= Safe));
            foreach (var e in Effet.All) { var k = e.Split('|')[0]; var a = Effet.Make(k, "", 70, 32, 8); Func<int[], int[], double> ec = (x, y) => x.Zip(y, (u, v) => Math.Abs((u >> 16 & 255) - (v >> 16 & 255)) + Math.Abs((u >> 8 & 255) - (v >> 8 & 255)) + Math.Abs((u & 255) - (v & 255))).Average(); var st = Enumerable.Range(1, a.Frames.Count - 1).Select(i => ec(a.Frames[i], a.Frames[i - 1])).ToList(); double last = ec(a.Frames[0], a.Frames.Last()); if (last > st.Max() * 1.15 || st.Max() == 0) bad.Add(k + " " + last.ToString("0") + "/" + st.Max().ToString("0")); File.WriteAllBytes(dir + "/eff-" + k + ".gif", a.Encode()); }
            ck("effets : boucle sans coupure " + string.Join(", ", bad), bad.Count == 0); ck("grand ecran", Effet.Gif("plasma", "", 70, 64, 16, Safe).Length <= Safe);
            await Go("Animations"); await Click(b => (b.Content as string) == "Effets lumineux…"); await Task.Delay(1200); Snap(dir + "/40-effets.png"); await Click(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Ajouter Feu de camp"); await Task.Delay(1500); ck("effet ajoute : " + status.Text, (await c.Selected()).Contains("effet-feu"));
            await Click(b => System.Windows.Automation.AutomationProperties.GetName(b) == "En horloge Océan"); await Task.Delay(2000); Snap(dir + "/41-horloge.png"); await Click(b => (b.Content as string) == "Mettre sur l'horloge"); await Task.Delay(2500); var pd = await ReadEcran("MaPendule1") as Pendule; ck("horloge sur effet", pd != null && pd.Anim == "effet-ocean" && !(await c.Selected()).Contains("effet-ocean"));
            await Go("Programmation"); Snap(dir + "/42-prog.png"); await Click(b => (b.Content as string) == "Choisir…"); await Task.Delay(2500); var sw = Kids(page).OfType<CheckBox>().ToList(); var cb = Kids(page).OfType<ComboBox>().First(); ck("equipes (" + cb.Items.Count + "), ESTAC proposee", cb.Items.Count >= 30 && ((string)((ComboBoxItem)cb.SelectedItem).Content).StartsWith("ESTAC")); sw[0].IsChecked = sw[1].IsChecked = true;
            await Click(b => (b.Content as string) == "Montrer le dernier résultat"); await Task.Delay(2500); log.AppendLine("  " + status.Text); ck("derniers resultats", status.Text.Contains("ESTAC") && status.Text.Contains("GP ")); Snap(dir + "/43-resultats.png"); await Click(b => (b.Content as string) == "Enregistrer"); await Task.Delay(1200); var r = await ReadResults(); ck("active : " + status.Text, r != null && r.Team == "170" && r.F1 && r.Sound && r.Morning); File.WriteAllText(dir + "/res.be", r.Script()); File.WriteAllText(dir + "/res-nuit.be", new Resultat { F1 = true, Sound = false, Morning = false }.Script()); Snap(dir + "/44-active.png");
            await Undo(); ck("annulable", await ReadResults() == null); await Go("Programmation"); await EditResults(new Resultat { F1 = true }); await Task.Delay(300); Kids(page).OfType<CheckBox>().ElementAt(1).IsChecked = false; await Click(b => (b.Content as string) == "Enregistrer"); ck("tout decoche : retire", await ReadResults() == null);
        }
#endif
    }
}
