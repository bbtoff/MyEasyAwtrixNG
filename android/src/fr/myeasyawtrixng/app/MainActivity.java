package fr.myeasyawtrixng.app;

import android.app.Activity;
import android.content.Intent;
import android.net.*;
import android.os.Bundle;
import android.util.Base64;
import android.webkit.*;
import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.concurrent.*;
import javax.net.SocketFactory;
import org.json.*;

/** Une page locale pour les ecrans, et ce pont pour parler aux horloges et garder les reglages. */
public class MainActivity extends Activity {
    WebView vue;
    final ExecutorService travail = Executors.newFixedThreadPool(8);

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b);
        vue = new WebView(this); setContentView(vue);
        WebSettings s = vue.getSettings(); s.setJavaScriptEnabled(true); s.setAllowContentAccess(false); s.setBlockNetworkLoads(true);
        vue.setOverScrollMode(WebView.OVER_SCROLL_NEVER);
        vue.setWebViewClient(new WebViewClient() { @Override public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) { return true; } });
        vue.addJavascriptInterface(new Pont(), "Pont");
        vue.loadUrl("file:///android_asset/index.html");
    }
    @Override protected void onResume() { super.onResume(); vue.onResume(); js("window.visible&&visible(true)"); }
    @Override protected void onPause() { js("window.visible&&visible(false)"); vue.onPause(); super.onPause(); }
    @Override protected void onDestroy() { travail.shutdownNow(); vue.destroy(); vue = null; super.onDestroy(); }
    @Override public void onBackPressed() {
        vue.evaluateJavascript("window.retour?retour():false", new ValueCallback<String>() { public void onReceiveValue(String v) { if (!"true".equals(v)) moveTaskToBack(true); } });
    }
    void js(final String t) { runOnUiThread(new Runnable() { public void run() { if (vue != null) vue.evaluateJavascript(t, null); } }); }

    /** Le Wi-Fi de la maison, meme si le telephone prefere la 4G parce que ce Wi-Fi n'a pas Internet. */
    Network maison(ConnectivityManager c) {
        for (Network n : c.getAllNetworks()) {
            NetworkCapabilities k = c.getNetworkCapabilities(n);
            if (k != null && !k.hasTransport(NetworkCapabilities.TRANSPORT_VPN) && (k.hasTransport(NetworkCapabilities.TRANSPORT_WIFI) || k.hasTransport(NetworkCapabilities.TRANSPORT_ETHERNET))) return n;
        }
        return null;
    }
    ConnectivityManager reseaux() { return (ConnectivityManager) getSystemService(CONNECTIVITY_SERVICE); }
    SocketFactory prises() throws IOException { Network n = maison(reseaux()); if (n == null) throw new IOException("wifi"); return n.getSocketFactory(); }

    class Pont {
        @JavascriptInterface public String version() { try { return getPackageManager().getPackageInfo(getPackageName(), 0).versionName; } catch (Exception e) { return "0"; } }
        @JavascriptInterface public void majFiche(final int id) {
            new Thread(new Runnable() { public void run() {
                int code = -1; String r = ""; try { r = Base64.encodeToString(Maj.fiche(), Base64.NO_WRAP); code = 200; } catch (Exception e) { /* pas d'Internet */ }
                js("fini(" + id + "," + code + ",'" + r + "')");
            } }).start();
        }
        /** Ouvre la page des versions dans le navigateur. L'appli n'installe rien elle-meme. */
        @JavascriptInterface public void majPage() {
            runOnUiThread(new Runnable() { public void run() { try { startActivity(new Intent(Intent.ACTION_VIEW, android.net.Uri.parse(Maj.PAGE))); } catch (RuntimeException e) { js("majSansPage()"); } } });
        }
        @JavascriptInterface public String lit(String nom) {
            try (InputStream i = new FileInputStream(fichier(nom))) { return texte(i); } catch (IOException e) { return null; }
        }
        @JavascriptInterface public boolean ecrit(String nom, String t) {
            File f = fichier(nom), tmp = new File(f.getPath() + ".tmp");
            try { try (OutputStream o = new FileOutputStream(tmp)) { o.write(t.getBytes(StandardCharsets.UTF_8)); } return tmp.renameTo(f); } catch (IOException e) { return false; }
        }
        @JavascriptInterface public String depart(String nom) {
            try (InputStream i = getAssets().open("base-" + nom.replaceAll("[^\\w-]", "_") + ".json")) { return texte(i); } catch (IOException e) { return null; }
        }
        @JavascriptInterface public void demande(final int id, final String hote, final String methode, final String chemin, final String type, final String corps, final int delai) {
            travail.execute(new Runnable() { public void run() {
                int code = -1; String r = "";
                try { Net.Reponse x = Net.demande(prises(), hote, methode, chemin, type, corps == null ? null : Base64.decode(corps, Base64.DEFAULT), delai); code = x.code; r = Base64.encodeToString(x.corps, Base64.NO_WRAP); }
                catch (SecurityException e) { code = -3; } catch (Exception e) { code = "wifi".equals(e.getMessage()) ? -2 : -1; }
                js("fini(" + id + "," + code + ",'" + r + "')");
            } });
        }
        @JavascriptInterface public void cherche(final int id) {
            new Thread(new Runnable() { public void run() {
                int code = 200; JSONObject o = new JSONObject();
                try {
                    ConnectivityManager c = reseaux(); Network n = maison(c); if (n == null) throw new IOException("wifi");
                    Set<String> l = new LinkedHashSet<>(); LinkProperties p = c.getLinkProperties(n);
                    if (p != null) for (LinkAddress a : p.getLinkAddresses()) l.addAll(Net.voisins(a.getAddress()));
                    for (Map.Entry<String, String> e : Net.cherche(n.getSocketFactory(), l, new Net.Suivi() { public void avance(int f, int t) { if (f % 8 == 0) js("avance(" + f + "," + t + ")"); } }).entrySet()) o.put(e.getKey(), e.getValue());
                } catch (Exception e) { code = "wifi".equals(e.getMessage()) ? -2 : -1; }
                js("fini(" + id + "," + code + ",'" + Base64.encodeToString(o.toString().getBytes(StandardCharsets.UTF_8), Base64.NO_WRAP) + "')");
            } }).start();
        }
        File fichier(String nom) { return new File(getFilesDir(), nom.replaceAll("[^\\w.-]", "_").replace("..", "_")); }
        String texte(InputStream i) throws IOException { ByteArrayOutputStream o = new ByteArrayOutputStream(); byte[] b = new byte[16384]; int k; while ((k = i.read(b)) >= 0) o.write(b, 0, k); return new String(o.toByteArray(), StandardCharsets.UTF_8); }
    }
}
