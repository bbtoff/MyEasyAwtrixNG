import com.sun.net.httpserver.*;
import fr.myeasyawtrixng.app.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.util.*;
import java.util.concurrent.*;
import javax.net.SocketFactory;

/** Sert les ecrans de l'appli dans un navigateur, avec le vrai Net.java derriere. args : port, dossier assets, horloges... */
public class Banc {
    static void out(HttpExchange x, int c, String t, byte[] b) throws java.io.IOException { x.getResponseHeaders().set("Content-Type", t); x.getResponseHeaders().set("Cache-Control", "no-store"); x.sendResponseHeaders(c, b.length == 0 ? -1 : b.length); if (b.length > 0) x.getResponseBody().write(b); x.close(); }
    static final Map<String, byte[]> faux = new ConcurrentHashMap<>();
    public static void main(final String[] a) throws Exception {
        HttpServer s = HttpServer.create(new InetSocketAddress("127.0.0.1", Integer.parseInt(a[0])), 0); s.setExecutor(Executors.newFixedThreadPool(24)); final Path d = Paths.get(a[1]); final List<String> h = Arrays.asList(a).subList(2, a.length);
        Maj.FICHE = "http://127.0.0.1:" + a[0] + "/faux/fiche";
        s.createContext("/", x -> { try {
            String p = x.getRequestURI().getPath(); Map<String, String> q = new HashMap<>(); byte[] b = x.getRequestBody().readAllBytes();
            if (p.startsWith("/faux/")) { if (b.length > 0) { faux.put(p, b); out(x, 200, "text/plain", new byte[0]); } else if (faux.containsKey(p)) out(x, 200, "application/octet-stream", faux.get(p)); else out(x, 404, "text/plain", new byte[0]); }
            else if (p.equals("/maj")) { String r = "-1,"; try { r = "200," + Base64.getEncoder().encodeToString(Maj.fiche()); } catch (Exception e) { } out(x, 200, "text/plain", r.getBytes()); }
            else if (p.equals("/demande")) {
                String[] l = new String(b, StandardCharsets.UTF_8).split("\n", 6); int code = -1; byte[] r = {};
                try { Net.Reponse y = Net.demande(SocketFactory.getDefault(), l[0], l[1], l[2], l[3], l[5].equals("-") ? null : Base64.getDecoder().decode(l[5]), Integer.parseInt(l[4])); code = y.code; r = y.corps; } catch (SecurityException e) { code = -3; } catch (Exception e) { }
                out(x, 200, "text/plain", (code + "," + Base64.getEncoder().encodeToString(r)).getBytes());
            } else if (p.equals("/cherche")) {
                StringBuilder t = new StringBuilder(); for (Map.Entry<String, String> e : Net.cherche(SocketFactory.getDefault(), h, (f, n) -> { }).entrySet()) t.append(e.getKey()).append('\t').append(e.getValue().replace("\n", "")).append('\n'); out(x, 200, "text/plain", t.toString().getBytes(StandardCharsets.UTF_8));
            } else { Path f = d.resolve(p.equals("/") ? "index.html" : p.substring(1)).normalize(); if (p.equals("/pont.js") || p.equals("/essai.js")) f = d.resolve("../essais" + p); if (!Files.exists(f)) { out(x, 404, "text/plain", new byte[0]); return; }
                byte[] c = Files.readAllBytes(f); if (p.equals("/")) c = new String(c, StandardCharsets.UTF_8).replace("<script src=\"app.js\">", "<script src=\"pont.js\"></script><script src=\"app.js\">").getBytes(StandardCharsets.UTF_8);
                out(x, 200, p.endsWith(".js") ? "text/javascript; charset=utf-8" : p.endsWith(".json") ? "application/json" : "text/html; charset=utf-8", c); }
        } catch (Exception e) { e.printStackTrace(); out(x, 500, "text/plain", new byte[0]); } }); s.start(); System.out.println("pret");
    }
}
