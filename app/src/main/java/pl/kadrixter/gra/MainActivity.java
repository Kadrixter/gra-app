package pl.kadrixter.gra;

import android.annotation.SuppressLint;
import android.app.Activity;
import android.content.Intent;
import android.graphics.Insets;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.os.VibratorManager;
import android.provider.Settings;
import android.view.WindowInsets;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;
import android.widget.Toast;
import android.window.OnBackInvokedDispatcher;

import org.json.JSONObject;

import java.io.File;
import java.lang.ref.WeakReference;

/**
 * Lekki szkielet gry: WebView z grą (assets/web) + aktualizacje z GitHub Releases.
 * Właściwa gra trafi do assets/web w kolejnych wersjach.
 */
public class MainActivity extends Activity {
    private static final long AUTO_CHECK_EVERY = 60 * 60 * 1000L;
    private static WeakReference<MainActivity> current = new WeakReference<>(null);

    private WebView web;
    private boolean pendingInstall = false;
    private boolean installing = false;

    @SuppressLint({"SetJavaScriptEnabled", "AddJavascriptInterface"})
    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        current = new WeakReference<>(this);

        FrameLayout root = new FrameLayout(this);
        root.setBackgroundColor(0xFF0F1013);
        web = new WebView(this);
        web.setBackgroundColor(0xFF0F1013);
        web.setOverScrollMode(WebView.OVER_SCROLL_NEVER);
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setAllowFileAccess(true);
        web.addJavascriptInterface(new Bridge(), "Android");
        web.setWebViewClient(new WebViewClient() {
            @Override
            public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest req) {
                if ("file".equals(req.getUrl().getScheme())) return false;
                openUrl(req.getUrl().toString());
                return true;
            }
        });
        root.addView(web, new FrameLayout.LayoutParams(-1, -1));
        root.setOnApplyWindowInsetsListener((v, insets) -> {
            Insets b = insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
            v.setPadding(b.left, b.top, b.right, b.bottom);
            return WindowInsets.CONSUMED;
        });
        setContentView(root);
        web.loadUrl("file:///android_asset/web/index.html");

        if (Build.VERSION.SDK_INT >= 33) {
            getOnBackInvokedDispatcher().registerOnBackInvokedCallback(
                    OnBackInvokedDispatcher.PRIORITY_DEFAULT, this::handleBack);
        }

        if (System.currentTimeMillis() - Updater.prefs(this).getLong("upLastCheck", 0) > AUTO_CHECK_EVERY) {
            checkUpdate(false);
        }
    }

    @Override
    protected void onResume() {
        super.onResume();
        current = new WeakReference<>(this);
        web.onResume();
        if (pendingInstall && getPackageManager().canRequestPackageInstalls()) {
            pendingInstall = false;
            startInstall();
        }
    }

    @Override
    protected void onPause() {
        js("window.onAppPause && onAppPause()");
        web.onPause();
        super.onPause();
    }

    @SuppressWarnings("deprecation")
    @Override
    public void onBackPressed() {
        if (Build.VERSION.SDK_INT >= 33) {
            super.onBackPressed();
            return;
        }
        handleBack();
    }

    private void handleBack() {
        web.evaluateJavascript("window.handleBack ? handleBack() : false", v -> {
            if (!"true".equals(v)) finish();
        });
    }

    private void js(String code) {
        if (web != null) web.evaluateJavascript(code, null);
    }

    static void sendProgress(int p) {
        MainActivity a = current.get();
        if (a != null) a.runOnUiThread(() -> {
            if (p < 0) a.installing = false;
            a.js("window.onUpdateProgress && onUpdateProgress(" + p + ")");
        });
    }

    private void openUrl(String url) {
        try {
            startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url)));
        } catch (Exception e) {
            Toast.makeText(this, "Nie mam czym otworzyć linku", Toast.LENGTH_SHORT).show();
        }
    }

    private void checkUpdate(boolean manual) {
        new Thread(() -> {
            JSONObject info = Updater.check(getApplicationContext());
            try { info.put("manual", manual); } catch (Exception ignored) {}
            runOnUiThread(() -> js("window.onUpdateInfo && onUpdateInfo(" + info + ")"));
        }).start();
    }

    private void startInstall() {
        if (installing) return;
        if (!getPackageManager().canRequestPackageInstalls()) {
            pendingInstall = true;
            sendProgress(-2);
            try {
                startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                        Uri.parse("package:" + getPackageName())));
            } catch (Exception e) {
                openUrl(Updater.PAGE);
            }
            return;
        }
        installing = true;
        new Thread(() -> {
            try {
                if (!Updater.info(this).optBoolean("available")) Updater.check(this);
                File apk = Updater.download(this, MainActivity::sendProgress);
                sendProgress(101);
                Updater.install(this, apk);
            } catch (Exception e) {
                sendProgress(-1);
                runOnUiThread(() -> openUrl(Updater.PAGE));
            }
        }).start();
    }

    private Vibrator vibrator() {
        return Build.VERSION.SDK_INT >= 31
                ? getSystemService(VibratorManager.class).getDefaultVibrator()
                : getSystemService(Vibrator.class);
    }

    /** Most JS -> Android (window.Android). */
    private class Bridge {
        /** Wzór: "ms" albo "on,off,on,...". */
        @JavascriptInterface
        public void vibrate(String pattern) {
            try {
                String[] p = pattern.split(",");
                Vibrator v = vibrator();
                if (v == null || !v.hasVibrator()) return;
                if (p.length == 1) {
                    v.vibrate(VibrationEffect.createOneShot(Math.max(1, Long.parseLong(p[0].trim())),
                            VibrationEffect.DEFAULT_AMPLITUDE));
                } else {
                    long[] t = new long[p.length + 1];
                    for (int i = 0; i < p.length; i++) t[i + 1] = Long.parseLong(p[i].trim());
                    v.vibrate(VibrationEffect.createWaveform(t, -1));
                }
            } catch (Exception ignored) {}
        }

        @JavascriptInterface
        public void keepAwake(boolean on) {
            runOnUiThread(() -> {
                if (on) getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
                else getWindow().clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
            });
        }

        @JavascriptInterface
        public String getUpdateInfo() {
            return Updater.info(getApplicationContext()).toString();
        }

        @JavascriptInterface
        public void checkUpdate(boolean manual) {
            MainActivity.this.checkUpdate(manual);
        }

        @JavascriptInterface
        public void installUpdate() {
            runOnUiThread(MainActivity.this::startInstall);
        }

        @JavascriptInterface
        public void openUrl(String url) {
            runOnUiThread(() -> MainActivity.this.openUrl(url));
        }
    }
}
