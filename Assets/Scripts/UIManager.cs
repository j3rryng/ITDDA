using UnityEngine; 
using UnityEngine.SceneManagement; 
using TMPro; 

public class UIManager : MonoBehaviour 
{
    [SerializeField] private GameObject landingPanel; // first page with Login / Sign Up buttons
    [SerializeField] private GameObject loginPanel; // login form page
    [SerializeField] private GameObject signUpPanel; // sign up form page
    [SerializeField] private GameObject homePanel; // home page with Play Now
    [SerializeField] private TMP_Text highscoreText; // "Your highscore" text on home page
    [SerializeField] private string arSceneName = "ARScene"; // name of the AR scene to load
    [SerializeField] private GameObject leaderboardPanel; // 
    [SerializeField] private GameObject instructionsPanel; // 

    public static bool loggedIn = false; // remembers login 
    public static bool isGuest = false; // remembers if the player is a guest
    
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
        leaderboardPanel.SetActive(false); 
        instructionsPanel.SetActive(false);  
    }

    public void ShowLanding() // called by Back buttons
    {
        HideAll(); // clear the screen
        landingPanel.SetActive(true); // show landing
        print("Showing landing panel"); // log for testing
    }

    public void ShowLogin() // called by the Login button on landing
    {
        HideAll(); // clear the screen
        loginPanel.SetActive(true); // show login
        print("Showing login panel"); // log for testing
    }

    public void ShowSignUp() // called by the Sign Up button on landing
    {
        HideAll(); // clear the screen
        signUpPanel.SetActive(true); // show sign up
        print("Showing sign up panel"); // log for testing
    }

    public void ShowHome() // call this after login or sign up succeeds
    {
        loggedIn = true; // remember the player is logged in
        HideAll(); // clear the screen
        homePanel.SetActive(true); // show home
        print("Showing home panel"); // log for testing
    }

    public void ShowLeaderboard() // called by AuthManager when opening the leaderboard
    {
        HideAll(); // clear the screen
        leaderboardPanel.SetActive(true); // show leaderboard
        print("Showing leaderboard panel"); // log for testing
    }

    public void ShowInstructions() 
    {
        HideAll(); // clear the screen
        instructionsPanel.SetActive(true); // show instructions
        print("Showing instructions panel"); // log for testing
    }

    public void PlayNow()
    {
        print("Loading AR scene"); // log for testing
        SceneManager.LoadScene(arSceneName); // switch to the AR scene
    }
}