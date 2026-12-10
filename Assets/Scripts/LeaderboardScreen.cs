using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drop this on an empty GameObject. It builds the whole leaderboard UI by itself:
/// your profile card (tap the photo to change it), the top players, your rank even if you are
/// outside the list, refresh and log out.
///
/// Use as a standalone scene (openOnStart = true) or as a pop-up inside your game
/// (openOnStart = false, call Open() from a button, showCloseButton = true).
/// </summary>
public class LeaderboardScreen : MonoBehaviour
{
    [Header("Flow")]
    public bool openOnStart = true;
    [Tooltip("Show a Close button (use this when the leaderboard is a pop-up inside your game).")]
    public bool showCloseButton = false;
    [Tooltip("Scene to load after logging out (must be in Build Settings). Empty = just close the screen.")]
    public string loginSceneName = "";
    [Range(10, 100)] public int maxEntries = 50;
    public UnityEvent onClosed;

    Canvas canvas;
    RectTransform listContent;
    AvatarView meAvatar;
    Text meName, meScore, meRank, errLabel;
    GameObject confirm;
    bool loading;

    // ------------------------------------------------------------------ lifecycle
    void Awake()
    {
        BuildUI();
        canvas.gameObject.SetActive(false);
    }

    void Start() { if (openOnStart) Open(); }

    public void Open()
    {
        canvas.gameObject.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        canvas.gameObject.SetActive(false);
        onClosed.Invoke();
    }

    // ------------------------------------------------------------------ UI
    void BuildUI()
    {
        canvas = UIKit.CreateCanvas("LeaderboardCanvas", 40);
        canvas.transform.SetParent(transform, false);
        UIKit.MakeBackground(canvas.transform);

        var safe = UIKit.NewRect("SafeArea", canvas.transform);
        UIKit.ApplySafeArea(safe);

        var page = UIKit.NewRect("Page", safe);
        UIKit.Stretch(page);
        var pv = page.gameObject.AddComponent<VerticalLayoutGroup>();
        pv.padding = new RectOffset(50, 50, 40, 40);
        pv.spacing = 22;
        pv.childAlignment = TextAnchor.UpperCenter;
        pv.childControlWidth = pv.childControlHeight = true;
        pv.childForceExpandWidth = true; pv.childForceExpandHeight = false;

        BuildHeader(page);
        BuildProfileCard(page);
        errLabel = UIKit.MakeErrorLabel(page);
        BuildList(page);
        UIKit.MakeButton(page, "Log Out", Color.clear, UIKit.Danger, 90, OnLogOutClicked, 38);

        BuildConfirm();
    }

    void BuildHeader(Transform page)
    {
        var header = UIKit.NewRect("Header", page);
        UIKit.Le(header, h: 110);
        var h = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 20;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;

        var title = UIKit.MakeText(header, "Leaderboard", 66, UIKit.TextMain, FontStyle.Bold);
        UIKit.Le(title, flexW: 1);

        var refresh = UIKit.MakeButton(header, "Refresh", UIKit.CardLight, Color.white, 100, Refresh, 32);
        UIKit.Le(refresh, w: 200);

        if (showCloseButton)
        {
            var close = UIKit.MakeButton(header, "Close", UIKit.CardLight, Color.white, 100, Close, 32);
            UIKit.Le(close, w: 170);
        }
    }

    void BuildProfileCard(Transform page)
    {
        var card = UIKit.Box(page, "MeCard", UIKit.Card);
        UIKit.Le(card, h: 230);
        var h = card.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(36, 36, 24, 24);
        h.spacing = 30;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;

        meAvatar = AvatarView.Create(card.transform, 170);
        meAvatar.Set("", "");
        meAvatar.OnClick(ChangePhoto);

        var info = UIKit.NewRect("Info", card.transform);
        var iv = info.gameObject.AddComponent<VerticalLayoutGroup>();
        iv.spacing = 6;
        iv.childAlignment = TextAnchor.MiddleLeft;
        iv.childControlWidth = iv.childControlHeight = true;
        iv.childForceExpandWidth = true; iv.childForceExpandHeight = false;
        UIKit.Le(info, flexW: 1);
        meName = UIKit.MakeText(info, "", 48, UIKit.TextMain, FontStyle.Bold);
        meScore = UIKit.MakeText(info, "", 34, UIKit.TextMuted);
        UIKit.MakeText(info, "Tap photo to change", 26, UIKit.TextMuted, FontStyle.Italic);

        var rk = UIKit.NewRect("Rank", card.transform);
        var rv = rk.gameObject.AddComponent<VerticalLayoutGroup>();
        rv.childAlignment = TextAnchor.MiddleCenter;
        rv.childControlWidth = rv.childControlHeight = true;
        rv.childForceExpandWidth = true; rv.childForceExpandHeight = false;
        UIKit.Le(rk, w: 190);
        UIKit.MakeText(rk, "RANK", 28, UIKit.TextMuted, FontStyle.Bold, TextAnchor.MiddleCenter);
        meRank = UIKit.MakeText(rk, "-", 76, UIKit.Accent2, FontStyle.Bold, TextAnchor.MiddleCenter);
    }

    void BuildList(Transform page)
    {
        var scrollRt = UIKit.NewRect("Scroll", page);
        UIKit.Le(scrollRt, minH: 300, flexH: 1);
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();

        var viewport = UIKit.NewRect("Viewport", scrollRt);
        UIKit.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>();   // invisible, lets the list be dragged anywhere
        hit.color = new Color(0, 0, 0, 0);

        listContent = UIKit.NewRect("Content", viewport);
        listContent.anchorMin = new Vector2(0, 1);
        listContent.anchorMax = new Vector2(1, 1);
        listContent.pivot = new Vector2(0.5f, 1);
        listContent.sizeDelta = Vector2.zero;
        listContent.anchoredPosition = Vector2.zero;
        var lv = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        lv.spacing = 14;
        lv.padding = new RectOffset(0, 0, 4, 20);
        lv.childAlignment = TextAnchor.UpperCenter;
        lv.childControlWidth = lv.childControlHeight = true;
        lv.childForceExpandWidth = true; lv.childForceExpandHeight = false;
        listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = listContent;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40;
    }

    void BuildConfirm()
    {
        var dim = UIKit.Plain(canvas.transform, "Confirm", new Color(0.03f, 0.04f, 0.1f, 0.9f));
        UIKit.Stretch(dim.rectTransform);

        var card = UIKit.Box(dim.transform, "Card", UIKit.Card);
        var rt = card.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(880, 0);
        var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(56, 56, 56, 50);
        v.spacing = 24;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        UIKit.MakeText(card.transform, "Log out as guest?", 56, UIKit.TextMain, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.MakeText(card.transform,
            "Guest accounts can't be recovered. If you log out, your guest name and score are lost for good.",
            36, UIKit.TextMuted, FontStyle.Normal, TextAnchor.MiddleCenter);
        UIKit.MakeButton(card.transform, "Log Out", UIKit.Danger, Color.white, 110, DoLogOut);
        UIKit.MakeButton(card.transform, "Cancel", UIKit.CardLight, Color.white, 110, () => confirm.SetActive(false));

        confirm = dim.gameObject;
        confirm.SetActive(false);
    }

    // ------------------------------------------------------------------ list rows
    void ClearList()
    {
        for (int i = listContent.childCount - 1; i >= 0; i--)
        {
            var c = listContent.GetChild(i).gameObject;
            c.SetActive(false);          // so layout ignores it immediately
            Destroy(c);
        }
    }

    Text AddMessage(string msg, Color? color = null)
    {
        var t = UIKit.MakeText(listContent, msg, 38, color ?? UIKit.TextMuted, FontStyle.Normal, TextAnchor.MiddleCenter);
        UIKit.Le(t, minH: 220);
        return t;
    }

    static string Fmt(long n) { return n.ToString("N0", CultureInfo.InvariantCulture); }

    void MakeRow(PlayerData p, bool isMe)
    {
        bool medal = p.score > 0 && p.rank >= 1 && p.rank <= 3;
        Color medalCol = p.rank == 1 ? UIKit.Gold : p.rank == 2 ? UIKit.Silver : UIKit.Bronze;

        Color bg = isMe ? UIKit.WithAlpha(UIKit.Accent, 0.55f) : (medal ? UIKit.CardLight : UIKit.Card);
        var row = UIKit.Box(listContent, "Row", bg);
        UIKit.Le(row, h: 132);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(24, 30, 12, 12);
        h.spacing = 22;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;

        // rank badge
        var holder = UIKit.NewRect("Rank", row.transform);
        UIKit.Le(holder, w: 84, h: 84);
        if (medal)
        {
            var disc = UIKit.Disc(holder, "Medal", medalCol);
            UIKit.Stretch(disc.rectTransform);
            var t = UIKit.MakeText(disc.transform, p.rank.ToString(), 42, UIKit.Dark, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
        }
        else
        {
            var t = UIKit.MakeText(holder, p.rank.ToString(), 38, UIKit.TextMuted, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
        }

        // avatar
        var av = AvatarView.Create(row.transform, 96);
        av.Set(p.username, p.photoBase64, medal ? (Color?)medalCol : null);

        // name (+ guest tag)
        var col = UIKit.NewRect("Name", row.transform);
        var cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
        cv.spacing = 2;
        cv.childAlignment = TextAnchor.MiddleLeft;
        cv.childControlWidth = cv.childControlHeight = true;
        cv.childForceExpandWidth = true; cv.childForceExpandHeight = false;
        UIKit.Le(col, flexW: 1);
        UIKit.MakeText(col, isMe ? p.username + " (you)" : p.username, 40, UIKit.TextMain, FontStyle.Bold);
        if (p.isGuest) UIKit.MakeText(col, "Guest", 26, UIKit.TextMuted);

        // score
        var s = UIKit.MakeText(row.transform, Fmt(p.score), 44, medal ? medalCol : UIKit.Accent2,
            FontStyle.Bold, TextAnchor.MiddleRight);
        s.resizeTextForBestFit = true;
        s.resizeTextMinSize = 24;
        s.resizeTextMaxSize = 44;
        UIKit.Le(s, w: 250);
    }

    // ------------------------------------------------------------------ data
    public async void Refresh()
    {
        if (loading) return;
        loading = true;
        errLabel.text = "";
        ClearList();
        AddMessage("Loading...");
        try
        {
            var fm = FirebaseManager.Instance;
            if (!fm.IsSignedIn && !await fm.TryRestoreSession())
            {
                if (this == null) return;
                if (!string.IsNullOrEmpty(loginSceneName)) { SceneManager.LoadScene(loginSceneName); return; }
                ClearList();
                AddMessage("You're not logged in.", UIKit.Danger);
                return;
            }

            await fm.RefreshMe();
            var list = await fm.GetLeaderboard(maxEntries);
            if (this == null) return;

            string myId = fm.Me.uid;
            int myRank = 0;
            foreach (var p in list) if (p.uid == myId) { myRank = p.rank; break; }
            if (myRank == 0) myRank = await fm.GetMyRank();
            if (this == null) return;
            fm.Me.rank = myRank;

            UpdateProfile();
            ClearList();

            if (list.Count == 0) AddMessage("No scores yet. Be the first on the board!");

            bool meShown = false;
            foreach (var p in list)
            {
                bool isMe = p.uid == myId;
                if (isMe) meShown = true;
                MakeRow(p, isMe);
            }

            if (!meShown)
            {
                var dots = UIKit.MakeText(listContent, "•  •  •", 34, UIKit.TextMuted, FontStyle.Normal, TextAnchor.MiddleCenter);
                UIKit.Le(dots, minH: 50);
                MakeRow(fm.Me, true);
            }
        }
        catch (Exception e)
        {
            if (this == null) return;
            Debug.LogWarning(e);
            ClearList();
            AddMessage(FirebaseManager.FriendlyError(e), UIKit.Danger);
            UIKit.MakeButton(listContent, "Try again", UIKit.Accent, Color.white, 110, Refresh, 40);
        }
        finally { loading = false; }
    }

    void UpdateProfile()
    {
        var me = FirebaseManager.Instance.Me;
        if (me == null) return;
        meAvatar.Set(me.username, me.photoBase64, UIKit.WithAlpha(UIKit.Accent2, 0.9f));
        meName.text = me.username;
        meScore.text = "Best score: " + Fmt(me.score);
        meRank.text = me.rank > 0 ? "#" + me.rank : "-";
    }

    // ------------------------------------------------------------------ actions
    void ChangePhoto()
    {
        AvatarPicker.Pick(async tex =>
        {
            try
            {
                string b64 = AvatarPicker.ToBase64(tex);
                await FirebaseManager.Instance.SetPhoto(b64);
                if (this == null) return;
                errLabel.text = "";
                UpdateProfile();
                Refresh();
            }
            catch (Exception e)
            {
                if (this != null) errLabel.text = FirebaseManager.FriendlyError(e);
            }
            finally { Destroy(tex); }
        });
    }

    void OnLogOutClicked()
    {
        var me = FirebaseManager.Instance.Me;
        if (me != null && me.isGuest) confirm.SetActive(true);   // guests lose their account for good
        else DoLogOut();
    }

    void DoLogOut()
    {
        confirm.SetActive(false);
        FirebaseManager.Instance.SignOut();
        if (!string.IsNullOrEmpty(loginSceneName)) SceneManager.LoadScene(loginSceneName);
        else Close();
    }
}