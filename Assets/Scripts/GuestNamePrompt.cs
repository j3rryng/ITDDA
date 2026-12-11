using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pop-up that asks a guest for a name. Built entirely in code, nothing to set up in the scene.</summary>
public class GuestNamePrompt : MonoBehaviour
{
    GameObject root;
    InputField input;
    Text error;
    Action<string> onConfirm;

    public static GuestNamePrompt Create()
    {
        return new GameObject("GuestNamePrompt").AddComponent<GuestNamePrompt>();
    }

    void Awake()
    {
        var canvas = UIKit.CreateCanvas("GuestPromptCanvas", 200);
        canvas.transform.SetParent(transform, false);

        var dim = UIKit.Plain(canvas.transform, "Dim", UIKit.Cream);
        UIKit.Stretch(dim.rectTransform);
        root = dim.gameObject;

        // white frame + dark card so it pops
        var frame = UIKit.Box(dim.transform, "Frame", UIKit.Accent);
        var fr = frame.rectTransform;
        fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(0.5f, 0.5f);
        fr.sizeDelta = new Vector2(920, 0);
        fr.anchoredPosition = new Vector2(0, 160);   // a bit high so the phone keyboard doesn't cover it
        var fv = frame.gameObject.AddComponent<VerticalLayoutGroup>();
        fv.padding = new RectOffset(5, 5, 5, 5);
        fv.childControlWidth = fv.childControlHeight = true;
        fv.childForceExpandWidth = true; fv.childForceExpandHeight = false;
        frame.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var card = UIKit.Box(frame.transform, "Card", UIKit.Card);
        var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(56, 56, 60, 44);
        v.spacing = 24;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;

        UIKit.MakeText(card.transform, "Pick a name", 64, UIKit.TextMain, FontStyle.Bold);
        UIKit.MakeText(card.transform, "Guests can play and view the leaderboard, but scores aren't saved.", 34, UIKit.TextMuted);
        input = UIKit.MakeInput(card.transform, "Your name", InputField.ContentType.Standard, 16);
        error = UIKit.MakeErrorLabel(card.transform);
        UIKit.MakeButton(card.transform, "Let's Go", UIKit.Accent, Color.white, 125, Confirm);
        UIKit.MakeButton(card.transform, "Cancel", Color.clear, UIKit.TextMuted, 90, () => root.SetActive(false), 38);

        root.SetActive(false);
    }

    public void Open(Action<string> confirm)
    {
        onConfirm = confirm;
        input.text = "";
        error.text = "";
        root.SetActive(true);
    }

    void Confirm()
    {
        string n = input.text.Trim();
        if (n.Length < 3) { error.text = "Please enter a name (at least 3 characters)."; return; }
        root.SetActive(false);
        if (onConfirm != null) onConfirm(n);
    }
}