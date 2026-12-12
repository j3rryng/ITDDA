using UnityEngine;
using UnityEngine.UI;

/// <summary>Round profile circle: a coloured disc with the first letter of the username. Drawn on the phone, nothing is stored in Firebase.</summary>
public class AvatarView : MonoBehaviour
{
    Image ring, fill;
    Text initial;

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
        return view;
    }

    public void Set(string username, Color? ringColor = null)
    {
        fill.color = ColorFromName(username);
        initial.text = string.IsNullOrEmpty(username) ? "?" : username.Substring(0, 1).ToUpperInvariant();
        ring.color = ringColor ?? UIKit.WithAlpha(Color.white, 0.18f);
    }

    // Same name always gives the same colour
    static Color ColorFromName(string n)
    {
        int h = 17;
        if (!string.IsNullOrEmpty(n)) foreach (char c in n) h = h * 31 + c;
        return Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.55f, 0.82f);
    }
}