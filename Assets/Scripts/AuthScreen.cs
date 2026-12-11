using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drop this on an empty GameObject in your login scene. It builds the whole UI by itself:
/// Welcome -> Log in / Sign up / Continue as guest.
/// </summary>
public class AuthScreen : MonoBehaviour
{
    [Header("Branding")]
    public string appTitle = "ITDDA AR";
    public string tagline = "Compete. Climb. Conquer.";

    [Header("Flow")]
    [Tooltip("Scene to load after login (must be in Build Settings). Leave empty to just hide this screen.")]
    public string nextSceneName = "";
    [Tooltip("Skip the screen if the phone is still logged in from last time.")]
    public bool autoLogin = true;
    public UnityEvent onLoggedIn;

    enum Page { Welcome, Login, SignUp, Guest }
    readonly Dictionary<Page, GameObject> pages = new Dictionary<Page, GameObject>();

    Canvas canvas;
    RectTransform safe;
    GameObject busy;
    Text busyLabel;

    InputField loginEmail, loginPass, signName, signEmail, signPass, guestName;
    Text welcomeErr, loginErr, signErr, guestErr;
    AvatarView signAvatar;
    string pickedPhoto = "";

    // ------------------------------------------------------------------ lifecycle
    void Awake() { BuildUI(); Show(Page.Welcome); }

    async void Start()
    {
        if (!autoLogin) return;
        SetBusy(true, "Checking your account...");
        try
        {
            if (await FirebaseManager.Instance.TryRestoreSession()) { Finish(); return; }
        }
        catch (Exception e) { welcomeErr.text = FirebaseManager.FriendlyError(e); }
        SetBusy(false);
    }

    void Finish()
    {
        onLoggedIn.Invoke();
        if (!string.IsNullOrEmpty(nextSceneName)) SceneManager.LoadScene(nextSceneName);
        else canvas.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ UI building
    void BuildUI()
    {
        canvas = UIKit.CreateCanvas("AuthCanvas", 50);
        canvas.transform.SetParent(transform, false);
        UIKit.MakeBackground(canvas.transform);

        safe = UIKit.NewRect("SafeArea", canvas.transform);
        UIKit.ApplySafeArea(safe);

        BuildWelcome();
        BuildLogin();
        BuildSignUp();
        BuildGuest();

        busy = UIKit.MakeBusyOverlay(canvas.transform, out busyLabel);
    }

    RectTransform MakePage(Page p)
    {
        var rt = UIKit.NewRect(p.ToString(), safe);
        UIKit.Stretch(rt);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(70, 70, 50, 50);
        v.spacing = 28;
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        pages[p] = rt.gameObject;
        return rt;
    }

    Transform MakeCard(Transform page)
    {
        // bright frame behind the dark card so it pops off the background
        var frame = UIKit.Box(page, "CardFrame", UIKit.WithAlpha(Color.white, 0.9f));
        var fv = frame.gameObject.AddComponent<VerticalLayoutGroup>();
        fv.padding = new RectOffset(5, 5, 5, 5);
        fv.childControlWidth = fv.childControlHeight = true;
        fv.childForceExpandWidth = true; fv.childForceExpandHeight = false;

        var card = UIKit.Box(frame.transform, "Card", UIKit.Card);
        var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(56, 56, 60, 50);
        v.spacing = 24;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        return card.transform;
    }

    void BuildWelcome()
    {
        var page = MakePage(Page.Welcome);

        var logoHolder = UIKit.NewRect("Logo", page);
        UIKit.Le(logoHolder, h: 320);
        var halo = UIKit.Disc(logoHolder, "Halo", UIKit.WithAlpha(UIKit.Accent, 0.28f));
        UIKit.Center(halo.rectTransform, 320, 320);
        var badge = UIKit.Disc(logoHolder, "Badge", UIKit.Accent);
        UIKit.Center(badge.rectTransform, 230, 230);
        var ar = UIKit.MakeText(badge.transform, "AR", 96, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.Stretch(ar.rectTransform);

        UIKit.MakeText(page, appTitle, 96, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.MakeText(page, tagline, 40, UIKit.WithAlpha(Color.white, 0.8f), FontStyle.Normal, TextAnchor.MiddleCenter);
        UIKit.Le(UIKit.NewRect("Spacer", page), h: 50);

        var card = MakeCard(page);
        UIKit.MakeButton(card, "Log In", UIKit.Accent, Color.white, 130, () => Show(Page.Login));
        UIKit.MakeButton(card, "Create Account", UIKit.CardLight, Color.white, 130, () => Show(Page.SignUp));
        UIKit.MakeButton(card, "Continue as Guest", Color.clear, UIKit.Accent2, 100, () => Show(Page.Guest));
        UIKit.MakeButton(card, "View Leaderboard", UIKit.Gold, UIKit.Dark, 120, OpenLeaderboard);
        welcomeErr = UIKit.MakeErrorLabel(page);
    }

    void BuildLogin()
    {
        var page = MakePage(Page.Login);
        var card = MakeCard(page);
        UIKit.MakeText(card, "Welcome back", 66, UIKit.TextMain, FontStyle.Bold);
        UIKit.MakeText(card, "Log in to see where you rank.", 36, UIKit.TextMuted);
        loginEmail = UIKit.MakeInput(card, "Email", InputField.ContentType.EmailAddress);
        loginPass  = UIKit.MakeInput(card, "Password", InputField.ContentType.Password);
        loginErr = UIKit.MakeErrorLabel(card);
        UIKit.MakeButton(card, "Log In", UIKit.Accent, Color.white, 130, () => DoLogin());
        UIKit.MakeButton(card, "Back", Color.clear, UIKit.TextMuted, 90, () => Show(Page.Welcome), 38);
    }

    void BuildSignUp()
    {
        var page = MakePage(Page.SignUp);
        var card = MakeCard(page);
        UIKit.MakeText(card, "Create account", 66, UIKit.TextMain, FontStyle.Bold);

        var holder = UIKit.NewRect("AvatarHolder", card);
        UIKit.Le(holder, h: 200);
        signAvatar = AvatarView.Create(holder, 190);
        signAvatar.Set("", "");
        signAvatar.OnClick(PickPhoto);
        UIKit.MakeText(card, "Tap the circle to add a profile photo (optional)", 30, UIKit.TextMuted,
            FontStyle.Normal, TextAnchor.MiddleCenter);

        signName  = UIKit.MakeInput(card, "Username", InputField.ContentType.Standard, 16, 112);
        signEmail = UIKit.MakeInput(card, "Email", InputField.ContentType.EmailAddress, 0, 112);
        signPass  = UIKit.MakeInput(card, "Password (6+ characters)", InputField.ContentType.Password, 0, 112);
        signName.onValueChanged.AddListener(n => signAvatar.Set(n, pickedPhoto));

        signErr = UIKit.MakeErrorLabel(card);
        UIKit.MakeButton(card, "Create Account", UIKit.Accent, Color.white, 125, () => DoSignUp());
        UIKit.MakeButton(card, "Back", Color.clear, UIKit.TextMuted, 80, () => Show(Page.Welcome), 38);
    }

    void BuildGuest()
    {
        var page = MakePage(Page.Guest);
        var card = MakeCard(page);
        UIKit.MakeText(card, "Play as guest", 66, UIKit.TextMain, FontStyle.Bold);
        UIKit.MakeText(card, "Pick a name. It's what everyone will see on the leaderboard.", 36, UIKit.TextMuted);
        guestName = UIKit.MakeInput(card, "Your name", InputField.ContentType.Standard, 16);
        guestErr = UIKit.MakeErrorLabel(card);
        UIKit.MakeButton(card, "Let's Go", UIKit.Accent, Color.white, 130, () => DoGuest());
        UIKit.MakeButton(card, "Back", Color.clear, UIKit.TextMuted, 90, () => Show(Page.Welcome), 38);
    }

    // ------------------------------------------------------------------ navigation / state
    void Show(Page p)
    {
        foreach (var kv in pages) kv.Value.SetActive(kv.Key == p);
        if (loginErr != null) loginErr.text = "";
        if (signErr != null) signErr.text = "";
        if (guestErr != null) guestErr.text = "";
    }

    void SetBusy(bool on, string msg = "Please wait...")
    {
        busyLabel.text = msg;
        busy.SetActive(on);
    }

    // ------------------------------------------------------------------ actions
    void OpenLeaderboard()
    {
        var lb = GetComponent<LeaderboardScreen>();
        if (lb == null) lb = gameObject.AddComponent<LeaderboardScreen>();
        lb.Show();
    }

    void PickPhoto()
    {
        AvatarPicker.Pick(tex =>
        {
            try
            {
                pickedPhoto = AvatarPicker.ToBase64(tex);
                signAvatar.Set(signName.text, pickedPhoto);
            }
            finally { Destroy(tex); }
        });
    }

    async void DoLogin()
    {
        string email = loginEmail.text.Trim();
        if (!email.Contains("@")) { loginErr.text = "Please enter a valid email address."; return; }
        if (loginPass.text.Length < 6) { loginErr.text = "Password must be at least 6 characters."; return; }
        await Run(loginErr, "Logging in...", () => FirebaseManager.Instance.LogIn(email, loginPass.text));
    }

    async void DoSignUp()
    {
        string name = signName.text.Trim(), email = signEmail.text.Trim();
        if (name.Length < 3) { signErr.text = "Username needs at least 3 characters."; return; }
        if (!email.Contains("@")) { signErr.text = "Please enter a valid email address."; return; }
        if (signPass.text.Length < 6) { signErr.text = "Password must be at least 6 characters."; return; }
        await Run(signErr, "Creating your account...",
            () => FirebaseManager.Instance.SignUp(email, signPass.text, name, pickedPhoto));
    }

    async void DoGuest()
    {
        string name = guestName.text.Trim();
        if (name.Length < 3) { guestErr.text = "Please enter a name (at least 3 characters)."; return; }
        await Run(guestErr, "Getting you in...", () => FirebaseManager.Instance.ContinueAsGuest(name));
    }

    async Task Run(Text errorLabel, string busyMsg, Func<Task> action)
    {
        errorLabel.text = "";
        SetBusy(true, busyMsg);
        try { await action(); Finish(); }
        catch (Exception e)
        {
            Debug.LogWarning(e);
            errorLabel.text = FirebaseManager.FriendlyError(e);
            SetBusy(false);
        }
    }
}