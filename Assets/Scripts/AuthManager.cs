using UnityEngine; 
using TMPro; 
using Firebase; 
using Firebase.Auth; 
using Firebase.Database; 
using Firebase.Extensions; 
using System.Collections.Generic; 

public class AuthManager : MonoBehaviour 
{
    [SerializeField] private UIManager uiManager; // panel switcher
    [SerializeField] private string databaseUrl = "https://itdda-jerah-default-rtdb.asia-southeast1.firebasedatabase.app/"; // Realtime Database URL

    [Header("Landing")] // inspector heading
    [SerializeField] private TMP_Text landingMessage; // guest error text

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

        if (username == "") { signUpMessage.text = "Enter a username"; return; } // username empty
        if (email == "" || password == "") { signUpMessage.text = "Enter your email and password"; return; } // fields empty

        signUpMessage.text = "Creating account..."; // show progress
        auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task => // create the account
        {
            if (task.IsFaulted || task.IsCanceled) // sign up failed
            {
                signUpMessage.text = GetAuthErrorMessage(task.Exception); // show a specific error
                print(task.Exception); // log the real error
                return; // stop here
            }

            string uid = task.Result.User.UserId; // the new player's ID
            db.Child("users").Child(uid).Child("username").SetValueAsync(username); // save username
            db.Child("users").Child(uid).Child("highscore").SetValueAsync(0); // start highscore at 0
            UIManager.isGuest = false; // real account, not a guest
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

        if (email == "" || password == "") { loginMessage.text = "Enter your email and password"; return; } // fields empty

        loginMessage.text = "Logging in..."; // show progress
        auth.SignInWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task => // try to log in
        {
            if (task.IsFaulted || task.IsCanceled) // login failed
            {
                loginMessage.text = GetAuthErrorMessage(task.Exception); // show a specific error
                print(task.Exception); // log the real error
                return; // stop here
            }

            UIManager.isGuest = false; // real account, not a guest
            loginMessage.text = ""; // clear message
            uiManager.ShowHome(); // go to home page
            LoadHomeData(); // fetch username and highscore
            print("Logged in"); // log for testing
        });
    }

    public void PlayAsGuest() // hooked to the Play as Guest button
    {
        landingMessage.text = "Starting guest session..."; // show progress
        auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(task => // sign in without an account
        {
            if (task.IsFaulted || task.IsCanceled) // guest sign in failed
            {
                landingMessage.text = GetAuthErrorMessage(task.Exception); // show a specific error
                print(task.Exception); // log the real error
                return; // stop here
            }

            UIManager.isGuest = true; // remember this is a guest
            landingMessage.text = ""; // clear message
            uiManager.ShowHome(); // go to home page
            LoadHomeData(); // show guest home text
            print("Playing as guest"); // log for testing
        });
    }

    public void Logout() // hooked to the Log Out button on Home
    {
        auth.SignOut(); // end the Firebase session
        UIManager.loggedIn = false; // forget the login
        UIManager.isGuest = false; // forget guest mode
        uiManager.ShowLanding(); // back to the landing page
        print("Logged out"); // log for testing
    }

    private void LoadHomeData() // shows username and highscore on home
    {
        if (UIManager.isGuest) // guests have no saved data
        {
            welcomeText.text = "Hi, Guest"; // guest greeting
            highscoreText.text = "Sign up to save your highscore"; // nudge to sign up
            return; // stop here
        }

        string uid = auth.CurrentUser.UserId; // current player's ID
        db.Child("users").Child(uid).GetValueAsync().ContinueWithOnMainThread(task => // read their data
        {
            if (task.IsFaulted) // read failed
            {
                highscoreText.text = "Couldn't load your highscore"; // tell the player
                print(task.Exception); // log the real error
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
                rows.Add(username + "<pos=75%>" + highscore); // name left, score in a column on the right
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

    private string GetAuthErrorMessage(System.AggregateException exception) // turns a Firebase error into a friendly message
    {
        FirebaseException firebaseError = exception?.GetBaseException() as FirebaseException; // get the Firebase error inside
        if (firebaseError == null) return "Something went wrong. Try again."; // not a Firebase error

        AuthError code = (AuthError)firebaseError.ErrorCode; // which error it was
        switch (code) // pick a message for each error
        {
            case AuthError.EmailAlreadyInUse: return "This email already has an account. Try logging in."; // email taken
            case AuthError.InvalidEmail: return "That email doesn't look right."; // bad email format
            case AuthError.WeakPassword: return "Password needs at least 6 characters."; // password too short
            case AuthError.MissingEmail: return "Enter your email."; // email empty
            case AuthError.MissingPassword: return "Enter your password."; // password empty
            case AuthError.WrongPassword: return "Wrong email or password."; // wrong password
            case AuthError.UserNotFound: return "Wrong email or password."; // no such account
            case AuthError.NetworkRequestFailed: return "No connection. Check your internet and try again."; // offline
            default: return "Something went wrong. Try again."; // anything else
        }
    }
}