using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drop on an empty GameObject in your AR scene. Builds a floating "Leaderboard" button
/// and a full-screen leaderboard (profile picture, username, score, your own rank pinned at the bottom).
/// Open it from your own button with LeaderboardScreen.Instance.Show().
/// </summary>
public class LeaderboardScreen : MonoBehaviour
{
    public static LeaderboardScreen Instance { get; private set; }

    [Header("Options")]
    public int topCount = 50;
    public bool showOpenButton = true;
    [Tooltip("Scene to load on Log out. Leave empty to just close the leaderboard.")]
    public string loginSceneName = "";

    Canvas canvas;
    GameObject panel;
    RectTransform content;
    AvatarView meAvatar;
    Text meName, meSub, meScore;
    bool refreshing;
    GameObject meCardObj, logoutObj;

    void Awake()
    {
        Instance = this;
        BuildUI();
        panel.SetActive(false);
    }

    public void Show() { panel.SetActive(true); Refresh(); }
    public void Hide() { panel.SetActive(false); }

    // ------------------------------------------------------------------ UI
    void BuildUI()
    {
        canvas = UIKit.CreateCanvas("LeaderboardCanvas", 100);
        canvas.transform.SetParent(transform, false);

        if (showOpenButton && GetComponent<AuthScreen>() == null)
        {
            var openSafe = UIKit.NewRect("OpenSafe", canvas.transform);
            UIKit.Stretch(openSafe); UIKit.ApplySafeArea(openSafe);
            var b = UIKit.MakeButton(openSafe, "Leaderboard", UIKit.Accent, Color.white, 92, Show, 34);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-30, -30);
            rt.sizeDelta = new Vector2(340, 92);
        }

        var root = UIKit.NewRect("Panel", canvas.transform);
        UIKit.Stretch(root);
        panel = root.gameObject;
        UIKit.MakeBackground(root);

        var safe = UIKit.NewRect("Safe", root);
        UIKit.Stretch(safe); UIKit.ApplySafeArea(safe);
        var v = safe.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(40, 40, 30, 30);
        v.spacing = 24;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;

        BuildHeader(safe);
        BuildList(safe);
        BuildMeCard(safe);
        BuildActions(safe);
    }

    void BuildHeader(Transform parent)
    {
        var row = UIKit.NewRect("Header", parent);
        UIKit.Le(row, h: 120);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        h.spacing = 20;

        var title = UIKit.MakeText(row, "Leaderboard", 74, UIKit.TextMain, FontStyle.Bold);
        UIKit.Le(title, flexW: 1);
        var close = UIKit.MakeButton(row, "Close", UIKit.CardLight, Color.white, 88, Hide, 36);
        UIKit.Le(close, w: 200, h: 88);
    }

    void BuildList(Transform parent)
    {
        var scrollRt = UIKit.NewRect("Scroll", parent);
        UIKit.Le(scrollRt, flexH: 1, flexW: 1);
        var sr = scrollRt.gameObject.AddComponent<ScrollRect>();

        var viewport = UIKit.NewRect("Viewport", scrollRt);
        UIKit.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);

        content = UIKit.NewRect("Content", viewport);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = content.offsetMax = Vector2.zero;
        var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 16;
        v.padding = new RectOffset(0, 0, 4, 20);
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = viewport; sr.content = content;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.scrollSensitivity = 40;
    }

    void BuildMeCard(Transform parent)
    {
        var card = UIKit.Box(parent, "MeCard", UIKit.WithAlpha(UIKit.Accent, 0.9f));
        UIKit.Le(card, h: 190);
        meCardObj = card.gameObject;
        var h = card.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(34, 40, 20, 20);
        h.spacing = 28;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        meAvatar = AvatarView.Create(card.transform, 130);
        meAvatar.OnClick(ChangePhoto);

        var mid = UIKit.NewRect("Mid", card.transform);
        UIKit.Le(mid, flexW: 1);
        var mv = mid.gameObject.AddComponent<VerticalLayoutGroup>();
        mv.childAlignment = TextAnchor.MiddleLeft;
        mv.childControlWidth = mv.childControlHeight = true;
        mv.childForceExpandWidth = true; mv.childForceExpandHeight = false;
        mv.spacing = 6;
        meName = UIKit.MakeText(mid, "-", 46, Color.white, FontStyle.Bold);
        meName.resizeTextForBestFit = true; meName.resizeTextMinSize = 26; meName.resizeTextMaxSize = 46;
        meSub = UIKit.MakeText(mid, "", 30, UIKit.WithAlpha(Color.white, 0.8f));

        meScore = UIKit.MakeText(card.transform, "0", 62, Color.white, FontStyle.Bold, TextAnchor.MiddleRight);
    }

    void BuildActions(Transform parent)
    {
        var row = UIKit.NewRect("Actions", parent);
        UIKit.Le(row, h: 100);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = true; h.childForceExpandHeight = true;
        UIKit.MakeButton(row, "Refresh", UIKit.CardLight, Color.white, 100, Refresh, 38);
        logoutObj = UIKit.MakeButton(row, "Log out", UIKit.CardLight, UIKit.Danger, 100, LogOut, 38).gameObject;
    }

    // ------------------------------------------------------------------ data
    async void Refresh()
    {
        if (refreshing) return;
        refreshing = true;
        ClearRows();
        AddInfo("Loading...");
        try
        {
            var fm = FirebaseManager.Instance;
            if (!fm.IsSignedIn) await fm.TryRestoreSession();
            bool signedIn = fm.IsSignedIn;
            meCardObj.SetActive(signedIn);
            logoutObj.SetActive(signedIn);

            if (signedIn) await fm.RefreshMe();
            var list = await fm.GetLeaderboard(topCount);
            var me = fm.Me;
            int myRank = 0;
            if (signedIn)
            {
                foreach (var p in list) if (p.uid == me.uid) { myRank = p.rank; break; }
                if (myRank == 0) myRank = await fm.GetMyRank();
            }

            if (this == null) return;
            ClearRows();
            if (list.Count == 0) AddInfo("No scores yet. Be the first!");
            foreach (var p in list) AddRow(p, signedIn && p.uid == me.uid);
            if (signedIn) UpdateMeCard(me, myRank);
        }
        catch (Exception e)
        {
            Debug.LogWarning(e);
            if (this != null) { ClearRows(); AddInfo(FirebaseManager.FriendlyError(e)); }
        }
        finally { refreshing = false; }
    }

    void UpdateMeCard(PlayerData me, int rank)
    {
        meAvatar.Set(me.username, me.photoBase64, Color.white);
        meName.text = me.username;
        meSub.text = "Rank #" + rank + "   -   tap photo to change";
        meScore.text = me.score.ToString("N0");
    }

    void ChangePhoto()
    {
        AvatarPicker.Pick(async tex =>
        {
            try
            {
                string b64 = AvatarPicker.ToBase64(tex);
                await FirebaseManager.Instance.SetPhoto(b64);
                if (this != null) Refresh();
            }
            catch (Exception e) { Debug.LogWarning(e); }
            finally { Destroy(tex); }
        });
    }

    void LogOut()
    {
        FirebaseManager.Instance.SignOut();
        if (!string.IsNullOrEmpty(loginSceneName)) SceneManager.LoadScene(loginSceneName);
        else Hide();
    }

    // ------------------------------------------------------------------ rows
    void ClearRows()
    {
        foreach (Transform c in content) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
    }

    void AddInfo(string msg)
    {
        var t = UIKit.MakeText(content, msg, 38, UIKit.TextMuted, FontStyle.Normal, TextAnchor.MiddleCenter);
        UIKit.Le(t, h: 200);
    }

    void AddRow(PlayerData p, bool mine)
    {
        var row = UIKit.Box(content, "Row", mine ? UIKit.WithAlpha(UIKit.Accent, 0.45f) : UIKit.Card);
        UIKit.Le(row, h: 140);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(28, 36, 16, 16);
        h.spacing = 24;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        bool podium = p.rank >= 1 && p.rank <= 3;
        Color medal = p.rank == 1 ? UIKit.Gold : p.rank == 2 ? UIKit.Silver : p.rank == 3 ? UIKit.Bronze : UIKit.CardLight;

        var badge = UIKit.Disc(row.transform, "Rank", medal);
        UIKit.Le(badge, w: 78, h: 78);
        var rl = UIKit.MakeText(badge.transform, p.rank.ToString(), p.rank > 99 ? 28 : 36,
            podium ? UIKit.Dark : UIKit.TextMuted, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.Stretch(rl.rectTransform);

        var av = AvatarView.Create(row.transform, 100);
        av.Set(p.username, p.photoBase64, podium ? medal : (Color?)null);

        var name = UIKit.MakeText(row.transform, p.username, 40, UIKit.TextMain, FontStyle.Bold);
        name.resizeTextForBestFit = true; name.resizeTextMinSize = 24; name.resizeTextMaxSize = 40;
        UIKit.Le(name, flexW: 1);

        var score = UIKit.MakeText(row.transform, p.score.ToString("N0"), 44, UIKit.Accent2, FontStyle.Bold, TextAnchor.MiddleRight);
        score.horizontalOverflow = HorizontalWrapMode.Overflow;
        UIKit.Le(score, minH: 0);
    }
}