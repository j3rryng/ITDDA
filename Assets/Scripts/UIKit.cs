using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Builds UI from code (canvas, buttons, cards, inputs) in the Mei Heong Yuen colours. Used by LeaderboardView and GuestNamePrompt.</summary>
public static class UIKit
{
    // ---------- Palette (taken from the Mei Heong Yuen logo) ----------
    public static readonly Color Maroon     = Hex("#8B1E15");   // logo red-brown
    public static readonly Color MaroonDark = Hex("#5E120C");
    public static readonly Color Cream      = Hex("#F8E0B8");   // logo cream
    public static readonly Color CreamLight = Hex("#FDF1DC");

    public static readonly Color Card      = CreamLight;       // cards / pop-ups
    public static readonly Color Field     = Hex("#FFFAF0");   // input boxes
    public static readonly Color Accent    = Maroon;           // main buttons
    public static readonly Color Accent2   = Hex("#B8501F");   // warm highlight
    public static readonly Color TextMain  = MaroonDark;       // text on cream
    public static readonly Color TextMuted = Hex("#9A6A55");
    public static readonly Color Danger    = Hex("#D6341F");
    public static readonly Color Gold      = Hex("#E7A93B");
    public static readonly Color Silver    = Hex("#C9CDD3");
    public static readonly Color Bronze    = Hex("#C9824A");
    public static readonly Color Dark      = Hex("#3E0D09");

    public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
    public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    public static T FindOne<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindAnyObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }

    // ---------- Font ----------
    static Font _font;
    public static Font Font
    {
        get
        {
            if (_font == null)
            {
#if UNITY_2022_2_OR_NEWER
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            }
            return _font;
        }
    }

    // ---------- Generated sprites ----------
    static Sprite _rounded, _circle;
    public static Sprite Rounded { get { if (_rounded == null) _rounded = MakeRounded(128, 48, true);  return _rounded; } }
    public static Sprite Circle  { get { if (_circle  == null) _circle  = MakeRounded(128, 64, false); return _circle; } }

    static Sprite MakeRounded(int size, int r, bool sliced)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(r - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px); t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
            SpriteMeshType.FullRect, sliced ? new Vector4(r, r, r, r) : Vector4.zero);
    }

    // ---------- Canvas ----------
    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        return canvas;
    }

    static void EnsureEventSystem()
    {
        if (FindOne<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    public static void ApplySafeArea(RectTransform rt)
    {
        var sa = Screen.safeArea;
        rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // ---------- Basic building blocks ----------
    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    public static void Center(RectTransform rt, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = Vector2.zero;
    }

    public static LayoutElement Le(Component c, float w = -1, float h = -1, float minH = -1, float flexW = -1, float flexH = -1)
    {
        var le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
        if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
        if (minH >= 0) le.minHeight = minH;
        if (flexW >= 0) le.flexibleWidth = flexW;
        if (flexH >= 0) le.flexibleHeight = flexH;
        return le;
    }

    public static Image Plain(Transform parent, string name, Color c)
    {
        var img = NewRect(name, parent).gameObject.AddComponent<Image>();
        img.color = c;
        return img;
    }

    public static Image Box(Transform parent, string name, Color c)
    {
        var img = Plain(parent, name, c);
        img.sprite = Rounded; img.type = Image.Type.Sliced;
        return img;
    }

    public static Image Disc(Transform parent, string name, Color c)
    {
        var img = Plain(parent, name, c);
        img.sprite = Circle;
        return img;
    }

    public static Text MakeText(Transform parent, string text, int size, Color color,
        FontStyle style = FontStyle.Normal, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        var t = NewRect("Text", parent).gameObject.AddComponent<Text>();
        t.font = Font; t.text = text; t.fontSize = size; t.color = color;
        t.fontStyle = style; t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        return t;
    }

    public static Button MakeButton(Transform parent, string label, Color bg, Color fg, float height,
        UnityAction onClick, int fontSize = 42)
    {
        var img = Box(parent, label + " Button", bg);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = cb.highlightedColor = cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.disabledColor = new Color(1f, 1f, 1f, 0.4f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        if (onClick != null) btn.onClick.AddListener(onClick);
        ButtonSound.Instance.Hook(btn);   // click sound
        var t = MakeText(img.transform, label, fontSize, fg, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        Le(img, h: height);
        return btn;
    }

    public static InputField MakeInput(Transform parent, string placeholder,
        InputField.ContentType type = InputField.ContentType.Standard, int charLimit = 0, float height = 118)
    {
        var bg = Box(parent, "Input", Field);
        var input = bg.gameObject.AddComponent<InputField>();
        var text = MakeText(bg.transform, "", 40, TextMain);
        Stretch(text.rectTransform, 36, 8, 36, 8);
        text.supportRichText = false;
        var ph = MakeText(bg.transform, placeholder, 40, TextMuted, FontStyle.Italic);
        Stretch(ph.rectTransform, 36, 8, 36, 8);
        input.targetGraphic = bg;
        input.textComponent = text;
        input.placeholder = ph;
        input.contentType = type;
        input.lineType = InputField.LineType.SingleLine;
        input.characterLimit = charLimit;
        input.customCaretColor = true;
        input.caretColor = Accent2;
        input.caretWidth = 4;
        input.selectionColor = WithAlpha(Accent, 0.45f);
        Le(bg, h: height);
        return input;
    }

    public static Text MakeErrorLabel(Transform parent)
    {
        var t = MakeText(parent, "", 34, Danger, FontStyle.Normal, TextAnchor.MiddleCenter);
        Le(t, minH: 44);
        return t;
    }
}