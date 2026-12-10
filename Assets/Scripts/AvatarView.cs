using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Circular profile picture. Shows the photo if there is one, otherwise a coloured circle with the initial.</summary>
public class AvatarView : MonoBehaviour
{
    Image ring, fill;
    Text initial;
    RawImage photo;
    Texture2D tex;

    public static AvatarView Create(Transform parent, float size)
    {
        var ring = UIKit.Disc(parent, "Avatar", UIKit.WithAlpha(Color.white, 0.18f));
        UIKit.Center(ring.rectTransform, size, size);
        UIKit.Le(ring, w: size, h: size);
        var view = ring.gameObject.AddComponent<AvatarView>();
        view.ring = ring;

        float inset = Mathf.Max(3f, size * 0.045f);

        view.fill = UIKit.Disc(ring.transform, "Fill", UIKit.Accent);
        view.fill.raycastTarget = false;
        UIKit.Stretch(view.fill.rectTransform, inset, inset, inset, inset);

        view.initial = UIKit.MakeText(view.fill.transform, "?", Mathf.RoundToInt(size * 0.42f),
            Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.Stretch(view.initial.rectTransform);

        var mask = UIKit.Disc(ring.transform, "PhotoMask", Color.white);
        mask.raycastTarget = false;
        UIKit.Stretch(mask.rectTransform, inset, inset, inset, inset);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

        var rawRt = UIKit.NewRect("Photo", mask.transform);
        UIKit.Stretch(rawRt);
        view.photo = rawRt.gameObject.AddComponent<RawImage>();
        view.photo.raycastTarget = false;
        view.photo.enabled = false;
        return view;
    }

    public void Set(string username, string photoBase64, Color? ringColor = null)
    {
        fill.color = ColorFromName(username);
        initial.text = string.IsNullOrEmpty(username) ? "?" : username.Substring(0, 1).ToUpperInvariant();
        ring.color = ringColor ?? UIKit.WithAlpha(Color.white, 0.18f);
        ClearTexture();

        if (!string.IsNullOrEmpty(photoBase64))
        {
            try
            {
                var t = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (t.LoadImage(Convert.FromBase64String(photoBase64)))
                {
                    tex = t; photo.texture = t; photo.enabled = true;
                    return;
                }
                Destroy(t);
            }
            catch (Exception e) { Debug.LogWarning("Bad avatar data: " + e.Message); }
        }
        photo.enabled = false;
    }

    public void OnClick(UnityAction action)
    {
        var b = gameObject.GetComponent<Button>();
        if (b == null) b = gameObject.AddComponent<Button>();
        b.onClick.AddListener(action);
    }

    void ClearTexture() { if (tex != null) { Destroy(tex); tex = null; } }
    void OnDestroy() { ClearTexture(); }

    static Color ColorFromName(string n)
    {
        int h = 17;
        if (!string.IsNullOrEmpty(n)) foreach (char c in n) h = h * 31 + c;
        return Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.55f, 0.82f);
    }
}