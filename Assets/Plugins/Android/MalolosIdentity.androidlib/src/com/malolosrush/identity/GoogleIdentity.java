package com.malolosrush.identity;

import android.app.Activity;
import android.content.Context;
import android.content.MutableContextWrapper;
import android.os.CancellationSignal;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import androidx.credentials.ClearCredentialStateRequest;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.ClearCredentialException;
import androidx.credentials.exceptions.GetCredentialException;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import java.nio.charset.StandardCharsets;
import java.security.KeyStore;
import java.util.concurrent.Executor;
import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/** JNI entry point. Never logs or persists Google ID tokens in plaintext. */
public final class GoogleIdentity {
    private static CancellationSignal pending;
    private static final String KEY = "malolos_identity_refresh_v1";
    private static final String FILE = "malolos_secure_identity";
    private GoogleIdentity() { }

    public static void signIn(Activity activity, String webClientId, String receiver) {
        activity.runOnUiThread(() -> {
            cancel();
            final CancellationSignal signal = new CancellationSignal();
            pending = signal;
            final Executor executor = activity::runOnUiThread;
            try {
                GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(webClientId).build();
                GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(option).build();
                CredentialManager.create(activity).getCredentialAsync(
                    new MutableContextWrapper(activity), request, signal, executor,
                    new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                        @Override public void onResult(GetCredentialResponse result) {
                            if (pending != signal || signal.isCanceled()) return;
                            pending = null;
                            try {
                                GoogleIdTokenCredential credential = GoogleIdTokenCredential.createFrom(result.getCredential().getData());
                                send(receiver, "OnGoogleToken", credential.getIdToken());
                            } catch (Exception ignored) { send(receiver, "OnGoogleError", "INVALID_CREDENTIAL"); }
                        }
                        @Override public void onError(GetCredentialException error) {
                            if (pending != signal || signal.isCanceled()) return;
                            pending = null;
                            send(receiver, "OnGoogleError", "CANCELLED_OR_UNAVAILABLE");
                        }
                    });
            } catch (Exception ignored) {
                pending = null; send(receiver, "OnGoogleError", "START_FAILED");
            }
        });
    }
    public static void cancel() {
        CancellationSignal old = pending; pending = null;
        if (old != null) old.cancel();
    }
    private static void send(String receiver, String method, String value) {
        // Reflection avoids a compile-time dependency on unity-classes.jar in this library module.
        try {
            Class.forName("com.unity3d.player.UnityPlayer")
                .getMethod("UnitySendMessage", String.class, String.class, String.class)
                .invoke(null, receiver, method, value);
        } catch (Exception ignored) { }
    }
    private static SecretKey key() throws Exception {
        KeyStore store = KeyStore.getInstance("AndroidKeyStore"); store.load(null);
        if (store.containsAlias(KEY)) return (SecretKey) store.getKey(KEY, null);
        KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, "AndroidKeyStore");
        generator.init(new KeyGenParameterSpec.Builder(KEY, KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
            .setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).build());
        return generator.generateKey();
    }
    public static void saveRefreshToken(Activity activity, String token) throws Exception {
        // noBackupFilesDir excludes even encrypted sessions from Android cloud/device-transfer backups.
        java.io.File file = new java.io.File(activity.getNoBackupFilesDir(), FILE);
        if (token == null || token.isEmpty()) {
            if (file.exists() && !file.delete()) throw new java.io.IOException("Session removal failed");
            clearState(activity);
            return;
        }
        Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding"); cipher.init(Cipher.ENCRYPT_MODE, key());
        String data = Base64.encodeToString(cipher.getIV(), Base64.NO_WRAP) + ":"
            + Base64.encodeToString(cipher.doFinal(token.getBytes(StandardCharsets.UTF_8)), Base64.NO_WRAP);
        android.util.AtomicFile atomic = new android.util.AtomicFile(file);
        java.io.FileOutputStream out = null;
        try {
            out = atomic.startWrite(); out.write(data.getBytes(StandardCharsets.UTF_8)); atomic.finishWrite(out);
        } catch (Exception error) { if (out != null) atomic.failWrite(out); throw error; }
    }
    public static String loadRefreshToken(Activity activity) {
        try {
            java.io.File file = new java.io.File(activity.getNoBackupFilesDir(), FILE);
            if (!file.exists()) return "";
            byte[] bytes = new android.util.AtomicFile(file).readFully();
            String[] parts = new String(bytes, StandardCharsets.UTF_8).split(":", 2);
            Cipher cipher = Cipher.getInstance("AES/GCM/NoPadding");
            cipher.init(Cipher.DECRYPT_MODE, key(), new GCMParameterSpec(128, Base64.decode(parts[0], Base64.NO_WRAP)));
            return new String(cipher.doFinal(Base64.decode(parts[1], Base64.NO_WRAP)), StandardCharsets.UTF_8);
        } catch (Exception ignored) { return ""; } // Reinstall/key loss requires fresh Google sign-in.
    }
    private static void clearState(Activity activity) {
        activity.runOnUiThread(() -> CredentialManager.create(activity).clearCredentialStateAsync(
            new ClearCredentialStateRequest(), null, activity::runOnUiThread,
            new CredentialManagerCallback<Void, ClearCredentialException>() {
                @Override public void onResult(Void result) { }
                @Override public void onError(ClearCredentialException ignored) { }
            }));
    }
}
