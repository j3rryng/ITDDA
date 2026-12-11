using System.Collections.Generic; 
using UnityEngine; 
using TMPro; 
using Firebase; 
using Firebase.Auth; 
using Firebase.Database; 
using Firebase.Extensions; 

public class AuthManager : MonoBehaviour 
{
    [SerializeField] private UIManager uiManager; // panel switcher
    [SerializeField] private string databaseUrl = "https://itdda-jerah-default-rtdb.asia-southeast1.firebasedatabase.app/"; // Realtime Database URL
    [SerializeField] private bool autoLogin = true; // skip the landing page if the phone is still logged in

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
    [SerializeField] private TMP_Text leaderboardText; // old text leaderboard, no longer used (the new one builds itself)

    private FirebaseAuth auth; // Firebase login system
    private DatabaseReference db; // root of the database
    private GuestNamePrompt guestPrompt; // pop-up that asks guests for a name
    private LeaderboardView leaderboard; // the new leaderboard screen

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

            if (auth.CurrentUser != null && auth.CurrentUser.IsAnonymous && !UIManager.loggedIn) // guest left over from last time
            {
                auth.SignOut(); // guests don't get remembered, start fresh at landing
            }
            else if (auth.CurrentUser != null && (UIManager.loggedIn || autoLogin)) // a real account is already logged in
            {
                if (!UIManager.loggedIn) // fresh app launch, remembered from last time
                {
                    UIManager.isGuest = auth.CurrentUser.IsAnonymous; // guests are anonymous accounts
                    uiManager.ShowHome(); // skip the landing page
                }
                LoadHomeData(); // show username and highscore
            }
        });
    }

    public void SignUp() // hooked to the Sign Up confirm button
    {
        string username = signUpUsername.text.Trim(); // read username
        string email = signUpEmail.text.Trim(); // read email
        string password = signUpPassword.text; // read password

        if (username == "") { signUpMessage.text = "Enter a username"; return; } // username empty
        if (username.Length < 3) { signUpMessage.text = "Username needs at least 3 characters"; return; } // too short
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
            WriteProfile(uid, username, false, () => // save username, highscore 0
            {
                UIManager.isGuest = false; // real account, not a guest
                signUpMessage.text = ""; // clear message
                uiManager.ShowHome(); // go to home page
                welcomeText.text = "Hi, " + username; // show username
                highscoreText.text = "Your highscore: 0"; // new player has 0
                print("Signed up: " + username); // log for testing
            });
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
        landingMessage.text = ""; // clear old messages
        if (guestPrompt == null) guestPrompt = GuestNamePrompt.Create(); // build the name pop-up once
        guestPrompt.Open(StartGuestSession); // ask for a name, then continue
    }

    private void StartGuestSession(string guestName) // runs after the guest typed a name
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
            UIManager.guestName = guestName; // only kept in memory for the greeting, nothing is saved to the database
            landingMessage.text = ""; // clear message
            uiManager.ShowHome(); // go to home page
            LoadHomeData(); // show the guest greeting
            print("Playing as guest: " + guestName); // log for testing
        });
    }

    private void LeaveGuest(bool toSignUp) // guest chose Sign Up / Log In from the leaderboard
    {
        string typedName = UIManager.guestName; // the name they used as a guest
        auth.SignOut(); // end the guest session (nothing from it is kept)
        UIManager.loggedIn = false; // not logged in any more
        UIManager.isGuest = false; // no longer a guest
        UIManager.guestName = "Guest"; // forget the guest name
        if (leaderboard != null) leaderboard.Hide(); // close the leaderboard
        if (toSignUp)
        {
            if (typedName != "Guest") signUpUsername.text = typedName; // save them retyping their name
            uiManager.ShowSignUp(); // go straight to the sign up form
        }
        else uiManager.ShowLogin(); // or the login form
    }

    public void Logout() // hooked to the Log Out button on Home
    {
        auth.SignOut(); // end the Firebase session
        UIManager.loggedIn = false; // forget the login
        UIManager.isGuest = false; // forget guest mode
        UIManager.guestName = "Guest"; // forget the guest name
        if (leaderboard != null) leaderboard.Hide(); // close the leaderboard if open
        uiManager.ShowLanding(); // back to the landing page
        print("Logged out"); // log for testing
    }

    private void WriteProfile(string uid, string username, bool guest, System.Action done) // saves name, keeps any old highscore
    {
        DatabaseReference userRef = db.Child("users").Child(uid); // this player's entry
        userRef.GetValueAsync().ContinueWithOnMainThread(readTask => // check if they already have a highscore
        {
            Dictionary<string, object> data = new Dictionary<string, object>(); // fields to save
            data["username"] = username; // name shown on the leaderboard
            data["isGuest"] = guest; // guest or real account
            if (readTask.IsFaulted || readTask.Result.Child("highscore").Value == null) data["highscore"] = 0; // new player starts at 0
            userRef.UpdateChildrenAsync(data).ContinueWithOnMainThread(writeTask => // save without wiping the photo
            {
                if (writeTask.IsFaulted) print(writeTask.Exception); // log the real error
                done(); // carry on
            });
        });
    }

    private void LoadHomeData() // shows username and highscore on home
    {
        if (UIManager.isGuest) // guests have no saved data
        {
            welcomeText.text = "Hi, " + UIManager.guestName; // greet them by the name they typed
            highscoreText.text = "Sign up to save your highscore"; // nudge to sign up
            return; // nothing to load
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
        if (auth == null || auth.CurrentUser == null) return; // need to be logged in (or guest)
        if (leaderboard == null) leaderboard = new GameObject("LeaderboardView").AddComponent<LeaderboardView>(); // build it once
        leaderboard.Show(db, auth.CurrentUser.UserId, UIManager.isGuest, UIManager.guestName, () => LeaveGuest(true), () => LeaveGuest(false)); // open it (guests can look but aren't on it)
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
            case AuthError.OperationNotAllowed: return "Guest/email login isn't switched on in Firebase."; // provider disabled
            default: return "Something went wrong. Try again."; // anything else
        }
    }
}