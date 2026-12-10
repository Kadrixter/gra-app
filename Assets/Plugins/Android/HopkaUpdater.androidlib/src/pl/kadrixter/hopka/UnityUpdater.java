package pl.kadrixter.hopka;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.Intent;
import android.content.pm.PackageInstaller;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;

/** Instalacja pobranej aktualizacji z poziomu Unity (jak Updater.install w starej apce). */
public final class UnityUpdater {
    /** 0 — nic, 1 — instaluje, -1 — błąd (message), -3 — system pokazał okno potwierdzenia */
    public static volatile int status = 0;
    public static volatile String message = "";

    private UnityUpdater() {}

    public static boolean canInstall(Activity a) {
        return a.getPackageManager().canRequestPackageInstalls();
    }

    public static void openInstallSettings(Activity a) {
        try {
            a.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + a.getPackageName())));
        } catch (Exception e) {
            status = -1;
            message = String.valueOf(e.getMessage());
        }
    }

    public static void install(final Activity a, final String path) {
        status = 1;
        message = "";
        new Thread(() -> {
            try {
                File apk = new File(path);
                PackageInstaller pi = a.getPackageManager().getPackageInstaller();
                PackageInstaller.SessionParams params = new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
                params.setAppPackageName(a.getPackageName());
                if (Build.VERSION.SDK_INT >= 31)
                    params.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED);
                int id = pi.createSession(params);
                try (PackageInstaller.Session session = pi.openSession(id)) {
                    try (OutputStream out = session.openWrite("gra.apk", 0, apk.length());
                         InputStream in = new FileInputStream(apk)) {
                        byte[] buf = new byte[64 * 1024];
                        int n;
                        while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
                        session.fsync(out);
                    }
                    Intent i = new Intent(a, InstallReceiver.class);
                    PendingIntent sender = PendingIntent.getBroadcast(a, 7, i,
                            PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_MUTABLE);
                    session.commit(sender.getIntentSender());
                }
            } catch (Exception e) {
                status = -1;
                message = String.valueOf(e.getMessage());
            }
        }).start();
    }
}
