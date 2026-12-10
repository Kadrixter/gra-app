package pl.kadrixter.gra;

import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageInstaller;
import android.os.Build;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;

/** Aktualizacje z GitHub Releases: sprawdzanie, pobranie i instalacja APK. */
public final class Updater {
    static final String API = "https://api.github.com/repos/Kadrixter/gra-app/releases/latest";
    static final String PAGE = "https://github.com/Kadrixter/gra-app/releases/latest";

    private Updater() {}

    public interface Progress {
        void on(int pct);
    }

    static SharedPreferences prefs(Context c) {
        return c.getSharedPreferences("settings", Context.MODE_PRIVATE);
    }

    public static String current(Context c) {
        try {
            return c.getPackageManager().getPackageInfo(c.getPackageName(), 0).versionName;
        } catch (Exception e) {
            return "?";
        }
    }

    static String read(InputStream in) throws IOException {
        ByteArrayOutputStream bo = new ByteArrayOutputStream();
        byte[] buf = new byte[8192];
        int n;
        while ((n = in.read(buf)) > 0) bo.write(buf, 0, n);
        return bo.toString("UTF-8");
    }

    /** Pyta GitHuba o najnowsze wydanie. Wołać poza wątkiem UI. */
    public static JSONObject check(Context c) {
        SharedPreferences.Editor ed = prefs(c).edit();
        HttpURLConnection con = null;
        try {
            con = (HttpURLConnection) new URL(API).openConnection();
            con.setConnectTimeout(10000);
            con.setReadTimeout(10000);
            con.setRequestProperty("Accept", "application/vnd.github+json");
            con.setRequestProperty("User-Agent", "Gra-Android");
            if (con.getResponseCode() != 200) throw new IOException("HTTP " + con.getResponseCode());
            JSONObject r;
            try (InputStream in = con.getInputStream()) { r = new JSONObject(read(in)); }
            String url = null;
            JSONArray assets = r.optJSONArray("assets");
            if (assets != null) {
                for (int i = 0; i < assets.length(); i++) {
                    JSONObject a = assets.getJSONObject(i);
                    if (a.optString("name").endsWith(".apk")) url = a.optString("browser_download_url");
                }
            }
            ed.putString("upLatest", r.optString("tag_name", "").replaceFirst("^[vV]", ""))
                    .putString("upUrl", url)
                    .putString("upNotes", r.optString("body", ""))
                    .putBoolean("upError", false);
        } catch (Exception e) {
            ed.putBoolean("upError", true);
        } finally {
            if (con != null) con.disconnect();
            ed.putLong("upLastCheck", System.currentTimeMillis()).apply();
        }
        return info(c);
    }

    public static JSONObject info(Context c) {
        SharedPreferences p = prefs(c);
        JSONObject o = new JSONObject();
        try {
            String cur = current(c);
            String latest = p.getString("upLatest", null);
            o.put("current", cur);
            o.put("latest", latest == null ? JSONObject.NULL : latest);
            o.put("available", latest != null && p.getString("upUrl", null) != null && newer(latest, cur));
            o.put("notes", p.getString("upNotes", ""));
            o.put("lastCheck", p.getLong("upLastCheck", 0));
            o.put("error", p.getBoolean("upError", false));
        } catch (Exception ignored) {}
        return o;
    }

    static boolean newer(String a, String b) {
        int[] x = parse(a), y = parse(b);
        for (int i = 0; i < Math.max(x.length, y.length); i++) {
            int xi = i < x.length ? x[i] : 0, yi = i < y.length ? y[i] : 0;
            if (xi != yi) return xi > yi;
        }
        return false;
    }

    private static int[] parse(String v) {
        String[] parts = v.replaceAll("[^0-9.]", "").split("\\.");
        int[] out = new int[parts.length];
        for (int i = 0; i < parts.length; i++) {
            try { out[i] = Integer.parseInt(parts[i]); } catch (Exception e) { out[i] = 0; }
        }
        return out;
    }

    public static File download(Context c, Progress cb) throws Exception {
        String url = prefs(c).getString("upUrl", null);
        if (url == null) throw new IOException("brak adresu");
        HttpURLConnection con = (HttpURLConnection) new URL(url).openConnection();
        con.setInstanceFollowRedirects(true);
        con.setConnectTimeout(15000);
        con.setReadTimeout(20000);
        con.setRequestProperty("User-Agent", "Gra-Android");
        try {
            if (con.getResponseCode() != 200) throw new IOException("HTTP " + con.getResponseCode());
            long total = con.getContentLengthLong();
            File f = new File(c.getCacheDir(), "update.apk");
            try (InputStream in = con.getInputStream(); OutputStream out = new FileOutputStream(f)) {
                byte[] buf = new byte[64 * 1024];
                long done = 0;
                int n, lastPct = -1;
                while ((n = in.read(buf)) > 0) {
                    out.write(buf, 0, n);
                    done += n;
                    if (total > 0) {
                        int pct = (int) (done * 100 / total);
                        if (pct != lastPct) {
                            lastPct = pct;
                            cb.on(pct);
                        }
                    }
                }
            }
            return f;
        } finally {
            con.disconnect();
        }
    }

    public static void install(Context c, File apk) throws Exception {
        PackageInstaller pi = c.getPackageManager().getPackageInstaller();
        PackageInstaller.SessionParams params = new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
        params.setAppPackageName(c.getPackageName());
        if (Build.VERSION.SDK_INT >= 31) {
            params.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED);
        }
        int id = pi.createSession(params);
        try (PackageInstaller.Session session = pi.openSession(id)) {
            try (OutputStream out = session.openWrite("gra.apk", 0, apk.length());
                 InputStream in = new FileInputStream(apk)) {
                byte[] buf = new byte[64 * 1024];
                int n;
                while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
                session.fsync(out);
            }
            PendingIntent sender = PendingIntent.getBroadcast(c, 7, new Intent(c, InstallReceiver.class),
                    PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_MUTABLE);
            session.commit(sender.getIntentSender());
        }
    }
}
