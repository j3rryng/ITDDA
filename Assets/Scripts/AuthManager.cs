using UnityEngine; 
using TMPro; 
using System.Collections.Generic; 
using Firebase;
using Firebase.Auth; 
using Firebase.Database; 
using Firebase.Extensions; 

public class AuthManager : MonoBehaviour // handles sign up, login and home data
{
    [SerializeField] private UIManager uiManager; // panel switcher
    [SerializeField] private string databaseUrl; // paste your Realtime Database URL here

    [Header("Login")] // inspector heading
    [SerializeField] private TMP_InputField loginEmail; // login email field
    [SerializeField] private TMP_InputField loginPassword; // login password field
    [SerializeField] private TMP_Text loginMessage; // login error text

    [Header("Sign Up")] // inspector heading
    [SerializeField] private TMP_InputField signUpUsername; // sign up username field
    [SerializeField] private TMP_InputField signUpEmail; // sign up email field
    [SerializeField] private TMP_InputField signUpPassword; // sign up password field
    [SerializeField] private TMP_Text signUpMessage; // sign up error text

    [Header("Home")] // inspector heading
    [SerializeField] private TMP_Text welcomeText; // "Hi, username"
    [SerializeField] private TMP_Text highscoreText; // "Your highscore: X"
    
    [Header("Leaderboard")] // inspector heading
    [SerializeField] private TMP_Text leaderboardText; // text that lists the top players

    private FirebaseAuth auth; // Firebase login system
    private DatabaseReference db; // root of the database

    private void Start() // runs once when the scene opens
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => // make sure Firebase is ready
        {
            if (task.Result != DependencyStatus.Available) // Firebase failed to start
            {
                print("Firebase error: " + task.Result); // log the problem
                return; // stop here
            }
            auth = FirebaseAuth.DefaultInstance; // get the login system
            db = FirebaseDatabase.GetInstance(databaseUrl).RootReference; // connect to the database
            print("Firebase ready"); // log for testing
            if (UIManager.loggedIn && auth.CurrentUser != null) LoadHomeData(); // returning from the game
        });
    }

    public void SignUp() // hooked to the Sign Up confirm button
    {
        string username = signUpUsername.text.Trim(); // read username
        string email = signUpEmail.text.Trim(); // read email
        string password = signUpPassword.text; // read password

        if (username == "") // no username typed
        {
            signUpMessage.text = "Enter a username"; // tell the player
            return; // stop here
        }

        signUpMessage.text = "Creating account..."; // show progress
        auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task => // create the account
        {
            if (task.IsFaulted || task.IsCanceled) // sign up failed
            {
                signUpMessage.text = "Sign up failed. Check your email, and use a password of 6+ characters."; // tell the player
                print(task.Exception); // log the real error
                return; // stop here
            }

            string uid = task.Result.User.UserId; // the new player's ID
            db.Child("users").Child(uid).Child("username").SetValueAsync(username); // save username
            db.Child("users").Child(uid).Child("highscore").SetValueAsync(0); // start highscore at 0
            signUpMessage.text = ""; // clear message
            uiManager.ShowHome(); // go to home page
            welcomeText.text = "Hi, " + username; // show username
            highscoreText.text = "Your highscore: 0"; // new player has 0
            print("Signed up: " + username); // log for testing
        });
    }

    public void Login() // hooked to the Login confirm button
    {
        string email = loginEmail.text.Trim(); // read email
        string password = loginPassword.text; // read password

        loginMessage.text = "Logging in..."; // show progress
        auth.SignInWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task => // try to log in
        {
            if (task.IsFaulted || task.IsCanceled) // login failed
            {
                loginMessage.text = "Wrong email or password"; // tell the player
                print(task.Exception); // log the real error
                return; // stop here
            }

            loginMessage.text = ""; // clear message
            uiManager.ShowHome(); // go to home page
            LoadHomeData(); // fetch username and highscore
            print("Logged in"); // log for testing
        });
    }

    private void LoadHomeData() // reads username and highscore from the database
    {
        string uid = auth.CurrentUser.UserId; // current player's ID
        db.Child("users").Child(uid).GetValueAsync().ContinueWithOnMainThread(task => // read their data
        {
            if (task.IsFaulted) // read failed
            {
                print("Could not load player data"); // log the problem
                return; // stop here
            }

            DataSnapshot data = task.Result; // the player's data
            string username = data.Child("username").Value?.ToString() ?? "Player"; // username or fallback
            string highscore = data.Child("highscore").Value?.ToString() ?? "0"; // highscore or fallback
            welcomeText.text = "Hi, " + username; // show username
            highscoreText.text = "Your highscore: " + highscore; // show highscore
        });
    }

    public void OpenLeaderboard() // hooked to the Leaderboard button on Home
    {
        uiManager.ShowLeaderboard(); // switch to the leaderboard panel
        leaderboardText.text = "Loading..."; // show progress

        db.Child("users").OrderByChild("highscore").LimitToLast(10).GetValueAsync().ContinueWithOnMainThread(task => // get top 10 by highscore
        {
            if (task.IsFaulted) // read failed
            {
                leaderboardText.text = "Couldn't load leaderboard"; // tell the player
                print(task.Exception); // log the real error
                return; // stop here
            }

            List<string> rows = new List<string>(); // one line per player
            foreach (DataSnapshot player in task.Result.Children) // go through each player (lowest to highest)
            {
                string username = player.Child("username").Value?.ToString() ?? "Player"; // username or fallback
                string highscore = player.Child("highscore").Value?.ToString() ?? "0"; // highscore or fallback
                rows.Add(username + "<pos=75%>" + highscore); // name on the left, score in a column on the right
            }
            rows.Reverse(); // flip so the highest score is first

            string board = ""; // full leaderboard text
            for (int i = 0; i < rows.Count; i++) // number each row
            {
                board += (i + 1) + ". " + rows[i] + "\n"; // e.g. "1. tester   60"
            }
            if (rows.Count == 0) board = "No scores yet"; // empty database
            leaderboardText.text = board; // show it
        });
    }
}