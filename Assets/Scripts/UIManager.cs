using System.Collections; 
using UnityEngine; 
using UnityEngine.SceneManagement; 
using UnityEngine.UI; 
using TMPro; 

public class UIManager : MonoBehaviour 
{
    [SerializeField] private GameObject landingPanel; // first page with Login / Sign Up buttons
    [SerializeField] private GameObject loginPanel; // login form page
    [SerializeField] private GameObject signUpPanel; // sign up form page
    [SerializeField] private GameObject homePanel; // home page with Play Now
    [SerializeField] private TMP_Text highscoreText; // "Your highscore" text on home page
    [SerializeField] private string arSceneName = "ARScene"; // name of the AR scene to load
    [SerializeField] private GameObject leaderboardPanel; // old leaderboard panel (new one builds itself)
    [SerializeField] private GameObject instructionsPanel; // 
    [SerializeField] private float fadeTime = 0.25f; // how long a panel takes to fade in
    [SerializeField] private bool solidBackground = true; // paint every page one solid colour
    [SerializeField] private Color pageColor = new Color(0.973f, 0.878f, 0.722f, 1f); // beige F8E0B8

    public static bool loggedIn = false; // remembers login 
    public static bool isGuest = false; // remembers if the player is a guest
    public static string guestName = "Guest"; // name a guest typed (only used for the greeting, never saved)
    
    private void Awake() // runs before Start
    {
        if (!solidBackground) return; // option turned off
        PaintBackdrop(); // solid colour behind everything
        foreach (GameObject panel in new[] { landingPanel, loginPanel, signUpPanel, homePanel, leaderboardPanel, instructionsPanel }) // every page
        {
            if (panel == null) continue; // skip empty slots
            Image img = panel.GetComponent<Image>(); // the page's own background, if it has one
            if (img != null) { img.sprite = null; img.color = pageColor; } // make it plain beige
        }
    }

    private void PaintBackdrop() // adds a full-screen beige image at the very back of the canvas
    {
        Canvas canvas = homePanel.GetComponentInParent<Canvas>(); // the canvas the pages live on
        if (canvas == null) return; // nothing to paint
        GameObject backdrop = new GameObject("SolidBackdrop", typeof(RectTransform), typeof(Image)); // new full-screen image
        backdrop.transform.SetParent(canvas.transform, false); // put it on the canvas
        backdrop.transform.SetAsFirstSibling(); // behind every panel
        RectTransform rt = (RectTransform)backdrop.transform; // stretch to the whole screen
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; 
        Image img = backdrop.GetComponent<Image>(); 
        img.color = pageColor; // beige
        img.raycastTarget = false; // don't block button taps
    }

    private void Start() // runs once when the scene opens
    {
        if (loggedIn) ShowHome(); // already logged in, so go straight to home
        else ShowLanding(); // not logged in, so start at landing
    }

    private void HideAll() // turns off every panel
    {
        landingPanel.SetActive(false); 
        loginPanel.SetActive(false); 
        signUpPanel.SetActive(false); 
        homePanel.SetActive(false); 
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false); 
        instructionsPanel.SetActive(false);  
    }

    private void ShowPanel(GameObject panel) // switches to one panel with a soft fade + pop
    {
        HideAll(); // clear the screen
        panel.SetActive(true); // show the panel
        StopAllCoroutines(); // cancel any fade still running
        StartCoroutine(FadeIn(panel)); // animate it in
    }

    private IEnumerator FadeIn(GameObject panel) // fades the panel in and scales it up slightly
    {
        CanvasGroup group = panel.GetComponent<CanvasGroup>(); // fade needs a CanvasGroup
        if (group == null) group = panel.AddComponent<CanvasGroup>(); // add one if missing
        Vector3 fullScale = Vector3.one; // normal size
        float t = 0f; // time passed
        while (t < fadeTime) // run for fadeTime seconds
        {
            t += Time.unscaledDeltaTime; // count time
            float k = Mathf.SmoothStep(0f, 1f, t / fadeTime); // ease 0 to 1
            group.alpha = k; // fade in
            panel.transform.localScale = Vector3.Lerp(fullScale * 0.94f, fullScale, k); // grow to normal size
            yield return null; // wait a frame
        }
        group.alpha = 1f; // fully visible
        panel.transform.localScale = fullScale; // exact size
    }

    public void ShowLanding() // called by Back buttons
    {
        ShowPanel(landingPanel); // show landing
        print("Showing landing panel"); // log for testing
    }

    public void ShowLogin() // called by the Login button on landing
    {
        ShowPanel(loginPanel); // show login
        print("Showing login panel"); // log for testing
    }

    public void ShowSignUp() // called by the Sign Up button on landing
    {
        ShowPanel(signUpPanel); // show sign up
        print("Showing sign up panel"); // log for testing
    }

    public void ShowHome() // call this after login or sign up succeeds
    {
        loggedIn = true; // remember the player is logged in
        ShowPanel(homePanel); // show home
        print("Showing home panel"); // log for testing
    }

    public void ShowLeaderboard() // old leaderboard panel, kept so nothing breaks
    {
        ShowPanel(leaderboardPanel); // show leaderboard
        print("Showing leaderboard panel"); // log for testing
    }

    public void ShowInstructions() 
    {
        ShowPanel(instructionsPanel); // show instructions
        print("Showing instructions panel"); // log for testing
    }

    public void PlayNow()
    {
        print("Loading AR scene"); // log for testing
        SceneManager.LoadScene(arSceneName); // switch to the AR scene
    }
}