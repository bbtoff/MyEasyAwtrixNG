package fr.myeasyawtrixng.app;

import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.concurrent.*;
import java.util.regex.Pattern;
import javax.net.SocketFactory;

/** Parle aux horloges. Aucun code Android ici, pour pouvoir l'essayer sur un ordinateur. */
public class Net {
    public static class Reponse { public int code; public byte[] corps = new byte[0]; }
    public interface Suivi { void avance(int faits, int total); }

    static final String NOUS = "(MesAnimations|MaProgrammation|MesResultats|MaPendule[1-3]|MonEcran[1-6]|MonMinuteur)";
    // Garde-fou : seules ces demandes peuvent partir. Wi-Fi, systeme, mise a jour, remise a zero et redemarrage n'y figurent pas.
    static final Pattern PERMIS = Pattern.compile(
        "GET /api/v1/(device|settings|display|display/screen|apps)|GET /api/v1/files\\?dir=/ICONS|GET /ICONS/[^/?#\\s]+"
        + "|GET /api/v1/apps/script/" + NOUS + "|GET /api/v1/apps/[\\w-]+/config|GET /api/v1/apps/MaProgrammation/data"
        + "|PATCH /api/v1/(settings|display)|PUT /api/v1/apps/(active|order)|PUT /api/v1/apps/[\\w-]+/enabled|POST /api/v1/apps/next"
        + "|PATCH /api/v1/apps/[\\w-]+/config|(PUT /api/v1/apps/script/|DELETE /api/v1/apps/)" + NOUS
        + "|POST /api/v1/notifications|DELETE /api/v1/notifications/(active|mea|mea-effet)"
        + "|POST /api/v1/files\\?dir=/ICONS|DELETE /api/v1/files\\?path=/ICONS/[^/&#\\s]+");
    static final Pattern HOTE = Pattern.compile("\\d{1,3}(\\.\\d{1,3}){3}(:\\d{1,5})?");
    static final int MAX = 4000000;
    static final ConcurrentHashMap<String, Object> verrous = new ConcurrentHashMap<>();

    public static boolean permis(String methode, String chemin) { return PERMIS.matcher(methode + " " + chemin).matches(); }

    static InetSocketAddress adresse(String hote) throws IOException {
        if (!HOTE.matcher(hote).matches()) throw new IOException("adresse");
        String[] p = hote.split(":"); InetAddress a = InetAddress.getByName(p[0]);
        // jamais vers Internet : seulement le reseau de la maison
        if (!a.isSiteLocalAddress() && !a.isLoopbackAddress()) throw new IOException("adresse");
        return new InetSocketAddress(a, p.length > 1 ? Integer.parseInt(p[1]) : 80);
    }

    /** Une seule demande a la fois par horloge. */
    public static Reponse demande(SocketFactory f, String hote, String methode, String chemin, String type, byte[] corps, int delai) throws IOException {
        if (!permis(methode, chemin)) throw new SecurityException("Action non autorisee : " + methode + " " + chemin);
        InetSocketAddress ou = adresse(hote);
        verrous.putIfAbsent(hote, new Object());
        synchronized (verrous.get(hote)) {
            try (Socket s = f.createSocket()) {
                s.connect(ou, Math.min(delai, 5000)); s.setSoTimeout(delai);
                StringBuilder t = new StringBuilder(methode + " " + chemin + " HTTP/1.1\r\nHost: " + hote + "\r\nConnection: close\r\n");
                if (corps != null) t.append("Content-Type: ").append(type.replaceAll("[\\r\\n]", "")).append("\r\n");
                if (corps != null || !methode.equals("GET")) t.append("Content-Length: ").append(corps == null ? 0 : corps.length).append("\r\n");
                OutputStream o = s.getOutputStream(); ByteArrayOutputStream tout = new ByteArrayOutputStream();
                tout.write(t.append("\r\n").toString().getBytes(StandardCharsets.ISO_8859_1)); if (corps != null) tout.write(corps);
                o.write(tout.toByteArray()); o.flush();
                return lire(new BufferedInputStream(s.getInputStream()));
            }
        }
    }

    static String ligne(InputStream i) throws IOException {
        StringBuilder b = new StringBuilder(); int c;
        while ((c = i.read()) >= 0 && c != '\n') { if (c != '\r') b.append((char) c); if (b.length() > 8192) throw new IOException("ligne trop longue"); }
        if (c < 0 && b.length() == 0) throw new EOFException("reponse coupee");
        return b.toString();
    }
    static void bloc(InputStream i, ByteArrayOutputStream o, long n) throws IOException {
        byte[] b = new byte[8192];
        while (n > 0) { int k = i.read(b, 0, (int) Math.min(b.length, n)); if (k < 0) throw new EOFException("reponse coupee"); o.write(b, 0, k); n -= k; if (o.size() > MAX) throw new IOException("reponse trop grande"); }
    }
    static Reponse lire(InputStream i) throws IOException {
        Reponse r = new Reponse(); long taille; boolean morceaux;
        do {
            String[] p = ligne(i).split(" ", 3); if (p.length < 2 || !p[0].startsWith("HTTP/")) throw new IOException("reponse illisible");
            try { r.code = Integer.parseInt(p[1]); } catch (NumberFormatException e) { throw new IOException("reponse illisible"); }
            taille = -1; morceaux = false; String l;
            while (!(l = ligne(i)).isEmpty()) {
                String b = l.toLowerCase(Locale.ROOT);
                if (b.startsWith("content-length:")) try { taille = Long.parseLong(b.substring(15).trim()); } catch (NumberFormatException e) { throw new IOException("reponse illisible"); }
                if (b.startsWith("transfer-encoding:") && b.contains("chunked")) morceaux = true;
            }
        } while (r.code / 100 == 1);
        ByteArrayOutputStream o = new ByteArrayOutputStream();
        if (r.code == 204 || r.code == 304) return r;
        if (morceaux) {
            while (true) {
                long n; try { n = Long.parseLong(ligne(i).split(";")[0].trim(), 16); } catch (NumberFormatException e) { throw new IOException("reponse illisible"); }
                if (n < 0) throw new IOException("reponse illisible"); if (n == 0) break; bloc(i, o, n); ligne(i);
            }
        } else if (taille >= 0) bloc(i, o, taille);
        else { byte[] b = new byte[8192]; int k; while ((k = i.read(b)) >= 0) { o.write(b, 0, k); if (o.size() > MAX) throw new IOException("reponse trop grande"); } }
        r.corps = o.toByteArray(); return r;
    }

    /** Toutes les adresses voisines d'une adresse du reseau de la maison. */
    public static List<String> voisins(InetAddress a) {
        List<String> l = new ArrayList<>(); if (!(a instanceof Inet4Address) || !a.isSiteLocalAddress()) return l;
        byte[] b = a.getAddress(); for (int i = 1; i < 255; i++) l.add((b[0] & 255) + "." + (b[1] & 255) + "." + (b[2] & 255) + "." + i); return l;
    }

    /** Demande a chaque adresse si c'est une horloge. Renvoie adresse -> description. */
    public static Map<String, String> cherche(final SocketFactory f, final Collection<String> hotes, final Suivi suivi) throws InterruptedException {
        final Map<String, String> trouve = new ConcurrentSkipListMap<>(); final java.util.concurrent.atomic.AtomicInteger n = new java.util.concurrent.atomic.AtomicInteger();
        ExecutorService ex = Executors.newFixedThreadPool(40);
        for (final String h : hotes) ex.execute(new Runnable() { public void run() {
            try {
                try (Socket s = f.createSocket()) { s.connect(adresse(h), 1200); }
                Reponse r = demande(f, h, "GET", "/api/v1/device", null, null, 5000); String t = new String(r.corps, StandardCharsets.UTF_8);
                if (r.code == 200 && t.contains("\"uid\"") && t.contains("\"boardType\"")) trouve.put(h, t);
            } catch (Exception e) { /* pas une horloge */ }
            finally { suivi.avance(n.incrementAndGet(), hotes.size()); }
        } });
        ex.shutdown(); ex.awaitTermination(60, TimeUnit.SECONDS); ex.shutdownNow(); return trouve;
    }
}
