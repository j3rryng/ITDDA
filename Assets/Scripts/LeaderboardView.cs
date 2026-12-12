using System;
using System.Collections.Generic;
using Firebase.Database;
using Firebase.Extensions;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen leaderboard for Realtime Database. Solid beige page, columns: Rank / Username / Score.
/// 1st = gold, 2nd = silver, 3rd = bronze, everyone else = maroon. Created in code by AuthManager.
/// </summary>
public class LeaderboardView : MonoBehaviour
{
    const int TopCount = 50;
    const float RankW = 78f, AvatarW = 100f;   // column widths shared by header and rows

    GameObject panel;
    RectTransform content;
    AvatarView meAvatar;
    Text meName, meSub, meScore;
    DatabaseReference db;
    string myUid;
    bool isGuest;
    GameObject meCardObj, guestCardObj;
    Action onSignUp, onLogIn;
    string guestName = "Guest";
    bool loading;

    class Entry
    {
        public string uid, name, photo;
        public long score;
        public bool guest;
        public int rank;
    }

    void Awake()
    {
        Build();
        panel.SetActive(false);
    }

    public void Show(DatabaseReference database, string uid, bool guest, string guestDisplayName, Action signUp, Action logIn)
    {
        db = database; myUid = uid; isGuest = guest; guestName = guestDisplayName;
        onSignUp = signUp; onLogIn = logIn;
        meCardObj.SetActive(true);       // everyone sees their name bar at the bottom
        guestCardObj.SetActive(guest);   // guests also get small Sign Up / Log In buttons
        panel.SetActive(true);
        LoadData();
    }

    public void Hide() { panel.SetActive(false); }

    // ------------------------------------------------------------------ UI
    void Build()
    {
        var canvas = UIKit.CreateCanvas("LeaderboardCanvas", 100);
        canvas.transform.SetParent(transform, false);

        var bg = UIKit.Plain(canvas.transform, "Panel", UIKit.Cream);   // solid beige
        UIKit.Stretch(bg.rectTransform);
        panel = bg.gameObject;

        var safe = UIKit.NewRect("Safe", bg.transform);
        UIKit.Stretch(safe); UIKit.ApplySafeArea(safe);
        var v = safe.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(40, 40, 30, 30);
        v.spacing = 20;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;

        // header: Back on the left, title centred
        var header = UIKit.NewRect("Header", safe);
        UIKit.Le(header, h: 120);
        var title = UIKit.MakeText(header, "Leaderboard", 74, UIKit.Maroon, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.Stretch(title.rectTransform);
        var back = UIKit.MakeButton(header, "Back", UIKit.Maroon, UIKit.Cream, 88, Hide, 36);
        var brt = (RectTransform)back.transform;
        brt.anchorMin = brt.anchorMax = new Vector2(0, 0.5f);
        brt.pivot = new Vector2(0, 0.5f);
        brt.sizeDelta = new Vector2(210, 88);
        brt.anchoredPosition = Vector2.zero;

        // column labels: Rank | Username | Score  (same padding/spacing as the rows so they line up)
        var labels = UIKit.NewRect("Labels", safe);
        UIKit.Le(labels, h: 56);
        var lh = labels.gameObject.AddComponent<HorizontalLayoutGroup>();
        lh.padding = new RectOffset(28, 36, 0, 0); lh.spacing = 24;
        lh.childAlignment = TextAnchor.MiddleLeft;
        lh.childControlWidth = lh.childControlHeight = true;
        lh.childForceExpandWidth = lh.childForceExpandHeight = false;
        var lr = UIKit.MakeText(labels, "Rank", 30, UIKit.Maroon, FontStyle.Bold, TextAnchor.MiddleCenter);
        lr.horizontalOverflow = HorizontalWrapMode.Overflow;
        UIKit.Le(lr, w: RankW);
        UIKit.Le(UIKit.NewRect("AvatarSpace", labels), w: AvatarW);
        var ln = UIKit.MakeText(labels, "Username", 30, UIKit.Maroon, FontStyle.Bold);
        UIKit.Le(ln, flexW: 1);
        var ls = UIKit.MakeText(labels, "Score", 30, UIKit.Maroon, FontStyle.Bold, TextAnchor.MiddleRight);
        ls.horizontalOverflow = HorizontalWrapMode.Overflow;

        // scroll list
        var scrollRt = UIKit.NewRect("Scroll", safe);
        UIKit.Le(scrollRt, flexH: 1, flexW: 1);
        var sr = scrollRt.gameObject.AddComponent<ScrollRect>();
        var viewport = UIKit.NewRect("Viewport", scrollRt);
        UIKit.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        content = UIKit.NewRect("Content", viewport);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = content.offsetMax = Vector2.zero;
        var cv = content.gameObject.AddComponent<VerticalLayoutGroup>();
        cv.spacing = 16; cv.padding = new RectOffset(0, 0, 4, 20);
        cv.childControlWidth = cv.childControlHeight = true;
        cv.childForceExpandWidth = true; cv.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.viewport = viewport; sr.content = content;
        sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 40;

        // my card (pinned at the bottom)
        var card = UIKit.Box(safe, "MeCard", UIKit.MaroonDark);
        UIKit.Le(card, h: 190);
        meCardObj = card.gameObject;
        var ch = card.gameObject.AddComponent<HorizontalLayoutGroup>();
        ch.padding = new RectOffset(34, 40, 20, 20); ch.spacing = 28;
        ch.childAlignment = TextAnchor.MiddleLeft;
        ch.childControlWidth = ch.childControlHeight = true;
        ch.childForceExpandWidth = ch.childForceExpandHeight = false;
        meAvatar = AvatarView.Create(card.transform, 130);
        var mid = UIKit.NewRect("Mid", card.transform);
        UIKit.Le(mid, flexW: 1);
        var mv = mid.gameObject.AddComponent<VerticalLayoutGroup>();
        mv.childAlignment = TextAnchor.MiddleLeft; mv.spacing = 6;
        mv.childControlWidth = mv.childControlHeight = true;
        mv.childForceExpandWidth = true; mv.childForceExpandHeight = false;
        meName = UIKit.MakeText(mid, "-", 46, UIKit.Cream, FontStyle.Bold);
        meName.resizeTextForBestFit = true; meName.resizeTextMinSize = 26; meName.resizeTextMaxSize = 46;
        meSub = UIKit.MakeText(mid, "", 32, UIKit.WithAlpha(UIKit.Cream, 0.85f));
        meScore = UIKit.MakeText(card.transform, "0", 62, UIKit.Gold, FontStyle.Bold, TextAnchor.MiddleRight);

        // guest buttons: a slim row under the name bar, inviting guests to make an account
        var grow = UIKit.NewRect("GuestButtons", safe);
        UIKit.Le(grow, h: 80);
        guestCardObj = grow.gameObject;
        var gh = grow.gameObject.AddComponent<HorizontalLayoutGroup>();
        gh.spacing = 20;
        gh.childAlignment = TextAnchor.MiddleCenter;
        gh.childControlWidth = gh.childControlHeight = true;
        gh.childForceExpandWidth = gh.childForceExpandHeight = false;
        var su = UIKit.MakeButton(grow, "Sign Up", UIKit.Maroon, UIKit.Cream, 76, () => { Hide(); if (onSignUp != null) onSignUp(); }, 32);
        UIKit.Le(su, w: 280);
        var li = UIKit.MakeButton(grow, "Log In", UIKit.Gold, UIKit.Dark, 76, () => { Hide(); if (onLogIn != null) onLogIn(); }, 32);
        UIKit.Le(li, w: 280);
        guestCardObj.SetActive(false);
    }

    // ------------------------------------------------------------------ data
    void LoadData()
    {
        if (loading) return;
        loading = true;
        ClearRows();
        AddInfo("Loading...");

        if (isGuest) // guests only look: nothing about them is read or saved
        {
            LoadTop(new Entry { uid = myUid, name = guestName, photo = "", guest = true });
            return;
        }

        db.Child("users").Child(myUid).GetValueAsync().ContinueWithOnMainThread(meTask =>
        {
            if (this == null) return;
            Entry me = (!meTask.IsFaulted && meTask.Result.Exists) ? Parse(meTask.Result)
                       : new Entry { uid = myUid, name = "Player", photo = "" };
            LoadTop(me);
        });
    }

    void LoadTop(Entry me)
    {
        {

            db.Child("users").OrderByChild("highscore").LimitToLast(TopCount).GetValueAsync().ContinueWithOnMainThread(topTask =>
            {
                loading = false;
                if (this == null) return;
                ClearRows();
                if (topTask.IsFaulted)
                {
                    Debug.LogWarning(topTask.Exception);
                    string why = topTask.Exception != null ? topTask.Exception.GetBaseException().Message : "";
                    if (why.Length > 140) why = why.Substring(0, 140);
                    AddInfo("Couldn't load the leaderboard.\n" + why);
                    return;
                }

                var list = new List<Entry>();
                foreach (DataSnapshot child in topTask.Result.Children)
                {
                    Entry entry = Parse(child);
                    if (entry.score > 0 && !entry.guest) list.Add(entry); // old guest data is never shown
                }
                list.Sort((a, b) => b.score.CompareTo(a.score));
                for (int i = 0; i < list.Count; i++)
                    list[i].rank = (i > 0 && list[i].score == list[i - 1].score) ? list[i - 1].rank : i + 1;

                if (list.Count == 0) AddInfo("No scores yet. Be the first!");
                int myRank = 0;
                foreach (Entry entry in list)
                {
                    AddRow(entry, entry.uid == myUid);
                    if (entry.uid == myUid) myRank = entry.rank;
                }
                UpdateMeCard(me, myRank);
            });
        }
    }

    static Entry Parse(DataSnapshot s)
    {
        object score = s.Child("highscore").Value;
        return new Entry
        {
            uid = s.Key,
            name = (s.Child("username").Value as string) ?? "Player",
            photo = (s.Child("photo").Value as string) ?? "",
            score = score == null ? 0 : Convert.ToInt64(score),
            guest = s.Child("isGuest").Value is bool && (bool)s.Child("isGuest").Value
        };
    }

    void UpdateMeCard(Entry me, int rank)
    {
        meAvatar.Set(me.name, me.photo, UIKit.Cream);
        meName.text = me.name;
        if (me.guest) // guests aren't ranked
        {
            meSub.text = "Guest - sign up to get ranked";
            meScore.text = "-";
            return;
        }
        meSub.text = rank > 0 ? "Your rank: #" + rank
                   : (me.score > 0 ? "Your rank: " + TopCount + "+" : "Play a round to get ranked");
        meScore.text = me.score.ToString("N0");
    }

    // ------------------------------------------------------------------ rows
    void ClearRows()
    {
        foreach (Transform c in content) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
    }

    void AddInfo(string msg)
    {
        var t = UIKit.MakeText(content, msg, 38, UIKit.Maroon, FontStyle.Normal, TextAnchor.MiddleCenter);
        UIKit.Le(t, h: 200);
    }

    void AddRow(Entry p, bool mine)
    {
        bool podium = p.rank >= 1 && p.rank <= 3;
        // 1st gold, 2nd silver, 3rd bronze, everyone else maroon
        Color rowColor = p.rank == 1 ? UIKit.Gold : p.rank == 2 ? UIKit.Silver : p.rank == 3 ? UIKit.Bronze : UIKit.Maroon;
        Color text = podium ? UIKit.Dark : UIKit.Cream;
        Color chip = podium ? UIKit.WithAlpha(UIKit.Dark, 0.12f) : new Color(1f, 1f, 1f, 0.15f);

        var row = UIKit.Box(content, "Row", rowColor);
        UIKit.Le(row, h: 140);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(28, 36, 16, 16); h.spacing = 24;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        var badge = UIKit.Disc(row.transform, "Rank", chip);
        UIKit.Le(badge, w: RankW, h: 78);
        var rl = UIKit.MakeText(badge.transform, p.rank.ToString(), p.rank > 99 ? 28 : 36, text, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.Stretch(rl.rectTransform);

        var av = AvatarView.Create(row.transform, AvatarW);
        av.Set(p.name, p.photo, UIKit.WithAlpha(text, 0.35f));

        var name = UIKit.MakeText(row.transform, p.name + (mine ? " (You)" : ""), 40, text, FontStyle.Bold);
        name.resizeTextForBestFit = true; name.resizeTextMinSize = 24; name.resizeTextMaxSize = 40;
        UIKit.Le(name, flexW: 1);

        var score = UIKit.MakeText(row.transform, p.score.ToString("N0"), 44, text, FontStyle.Bold, TextAnchor.MiddleRight);
        score.horizontalOverflow = HorizontalWrapMode.Overflow;
    }
}