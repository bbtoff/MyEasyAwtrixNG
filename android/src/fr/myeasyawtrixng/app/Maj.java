package fr.myeasyawtrixng.app;

import java.io.*;
import java.net.*;

/** Lit la fiche de la derniere version publiee. Aucun code Android ici, pour pouvoir l'essayer sur un ordinateur. */
public class Maj {
    public static final String PAGE = "https://github.com/bbtoff/MyEasyAwtrixNG/releases/latest";
    public static String FICHE = "https://api.github.com/repos/bbtoff/MyEasyAwtrixNG/releases/latest";

    public static byte[] fiche() throws IOException {
        HttpURLConnection c = (HttpURLConnection) new URL(FICHE).openConnection(); c.setConnectTimeout(10000); c.setReadTimeout(20000); c.setUseCaches(false); c.setRequestProperty("User-Agent", "MyEasyAwtrixNG");
        try {
            if (c.getResponseCode() != 200) throw new IOException("reponse " + c.getResponseCode());
            ByteArrayOutputStream o = new ByteArrayOutputStream(); byte[] b = new byte[8192]; int k;
            try (InputStream i = c.getInputStream()) { while ((k = i.read(b)) >= 0) { o.write(b, 0, k); if (o.size() > 1000000) throw new IOException("reponse trop grande"); } }
            return o.toByteArray();
        } finally { c.disconnect(); }
    }
}
