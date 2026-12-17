package com.criongames.portraits;

import android.app.Activity;
import android.app.Fragment;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Matrix;
import android.media.ExifInterface;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.MediaStore;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;

// The host can be either UnityPlayerActivity or UnityPlayerGameActivity.
@SuppressWarnings("deprecation")
public final class PortraitPicker extends Fragment {
    private static volatile String active;
    private static volatile String result;
    private String path;

    public static synchronized void pick(Activity activity, String output) {
        result = null;
        active = output;
        activity.runOnUiThread(() -> {
            try {
                if (!output.equals(active)) return;
                PortraitPicker fragment = new PortraitPicker();
                Bundle args = new Bundle();
                args.putString("output", output);
                fragment.setArguments(args);
                activity.getFragmentManager().beginTransaction()
                        .add(fragment, output).commitNow();
            } catch (RuntimeException ex) {
                finish(output, "error");
            }
        });
    }

    public static String poll(String output) {
        return output.equals(active) ? result : "cancel";
    }

    public static synchronized void release(Activity activity, String output) {
        if (output.equals(active)) {
            active = null;
            result = null;
        }
        new File(output).delete();
        activity.runOnUiThread(() -> {
            if (activity.isDestroyed()) return;
            Fragment fragment = activity.getFragmentManager().findFragmentByTag(output);
            if (fragment instanceof PortraitPicker) ((PortraitPicker) fragment).removeSelf();
        });
    }

    private static synchronized void finish(String output, String status) {
        if (output.equals(active)) result = status;
        else new File(output).delete();
    }

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        path = getArguments().getString("output");
        if (state != null) return;
        try {
            if (Build.VERSION.SDK_INT >= 33) {
                try {
                    startActivityForResult(new Intent(MediaStore.ACTION_PICK_IMAGES).setType("image/*"), 1);
                    return;
                } catch (android.content.ActivityNotFoundException ignored) { }
            }
            Intent files = new Intent(Intent.ACTION_OPEN_DOCUMENT)
                    .addCategory(Intent.CATEGORY_OPENABLE).setType("image/*");
            startActivityForResult(files, 1);
        } catch (RuntimeException ex) {
            finish(path, "error");
            removeSelf();
        }
    }

    private void removeSelf() {
        if (getFragmentManager() != null)
            getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }

    @Override public void onActivityResult(int requestCode, int code, Intent data) {
        Uri uri = data == null ? null : data.getData();
        android.content.ContentResolver resolver = getActivity().getContentResolver();
        removeSelf();
        if (!path.equals(active)) return;
        if (code != Activity.RESULT_OK || uri == null) {
            finish(path, "cancel");
            return;
        }
        String output = path;
        new Thread(() -> {
            try {
                convert(resolver, uri, output);
                finish(output, "ok");
            } catch (Exception | OutOfMemoryError ex) {
                new File(output).delete();
                finish(output, "error");
            }
        }, "PortraitDecode").start();
    }

    private static void convert(android.content.ContentResolver resolver, Uri uri, String path)
            throws IOException {
        BitmapFactory.Options options = new BitmapFactory.Options();
        options.inJustDecodeBounds = true;
        try (InputStream in = resolver.openInputStream(uri)) {
            BitmapFactory.decodeStream(in, null, options);
        }
        int longest = Math.max(options.outWidth, options.outHeight);
        if (longest <= 0) throw new IOException();
        options.inSampleSize = 1;
        while (longest / options.inSampleSize > 2048) options.inSampleSize *= 2;
        options.inJustDecodeBounds = false;
        options.inPreferredConfig = Bitmap.Config.ARGB_8888;
        int orientation = 1;
        try (InputStream in = resolver.openInputStream(uri)) {
            orientation = new ExifInterface(in).getAttributeInt(ExifInterface.TAG_ORIENTATION, 1);
        } catch (IOException ignored) { }

        Bitmap image;
        try (InputStream in = resolver.openInputStream(uri)) {
            image = BitmapFactory.decodeStream(in, null, options);
        }
        if (image == null) throw new IOException();
        try {
            Matrix matrix = new Matrix();
            switch (orientation) {
                case 2: matrix.setScale(-1, 1); break;
                case 3: matrix.setRotate(180); break;
                case 4: matrix.setScale(1, -1); break;
                case 5: matrix.setRotate(90); matrix.postScale(-1, 1); break;
                case 6: matrix.setRotate(90); break;
                case 7: matrix.setRotate(-90); matrix.postScale(-1, 1); break;
                case 8: matrix.setRotate(-90); break;
            }
            if (!matrix.isIdentity()) {
                Bitmap rotated = Bitmap.createBitmap(image, 0, 0, image.getWidth(), image.getHeight(), matrix, true);
                if (rotated != image) image.recycle();
                image = rotated;
            }
            try (FileOutputStream file = new FileOutputStream(path)) {
                if (!image.compress(Bitmap.CompressFormat.PNG, 100, file)) throw new IOException();
            }
        } finally {
            image.recycle();
        }
    }
}
