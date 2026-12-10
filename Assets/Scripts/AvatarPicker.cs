using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Picks a photo from the phone gallery (needs the free NativeGallery plugin + scripting define USE_NATIVE_GALLERY)
/// and shrinks it to a tiny square JPEG string that can be stored directly in Firestore.
/// In the Unity Editor it opens a file dialog so you can test.
/// </summary>
public static class AvatarPicker
{
    public static void Pick(Action<Texture2D> onPicked)
    {
#if UNITY_EDITOR
        string p = UnityEditor.EditorUtility.OpenFilePanel("Choose profile picture", "", "png,jpg,jpeg");
        if (!string.IsNullOrEmpty(p))
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(p));
            onPicked(t);
        }
#elif USE_NATIVE_GALLERY
        NativeGallery.GetImageFromGallery(path =>
        {
            if (string.IsNullOrEmpty(path)) return;
            var t = NativeGallery.LoadImageAtPath(path, 1024, false);
            if (t != null) onPicked(t);
        }, "Choose a profile picture");
#else
        Debug.LogWarning("Photo picking needs the NativeGallery plugin. Install it and add the scripting define USE_NATIVE_GALLERY.");
#endif
    }

    /// <summary>Centre-crops to a square, resizes and returns a base64 JPEG (~5-10 KB at 128px).</summary>
    public static string ToBase64(Texture2D src, int size = 128, int quality = 75)
    {
        int s = Mathf.Min(src.width, src.height);
        var scale = new Vector2(s / (float)src.width, s / (float)src.height);
        var offset = new Vector2((1f - scale.x) * 0.5f, (1f - scale.y) * 0.5f);

        var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(src, rt, scale, offset);

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var outTex = new Texture2D(size, size, TextureFormat.RGB24, false);
        outTex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        outTex.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);

        byte[] bytes = outTex.EncodeToJPG(quality);
        UnityEngine.Object.Destroy(outTex);
        return Convert.ToBase64String(bytes);
    }
}
