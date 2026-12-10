using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using UnityEngine;

[Serializable]
public class PlayerData
{
    public string uid;
    public string username;
    public string photoBase64;   // small JPEG, base64
    public long score;
    public bool isGuest;
    public int rank;
}

/// <summary>
/// Single place for everything Firebase: auth (email / guest), profile, score, leaderboard.
/// Lives across scenes. Needs Firebase Unity SDK 11+ (Auth + Firestore).
/// </summary>
public class FirebaseManager : MonoBehaviour
{
    const string Users = "users";

    static FirebaseManager _instance;
    public static FirebaseManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = UIKit.FindOne<FirebaseManager>();
                if (_instance == null) _instance = new GameObject("FirebaseManager").AddComponent<FirebaseManager>();
            }
            return _instance;
        }
    }

    FirebaseAuth auth;
    FirebaseFirestore db;
    Task initTask;

    public PlayerData Me { get; private set; }
    public bool IsSignedIn { get { return Me != null; } }

    void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ------------------------------------------------------------ init
    public Task EnsureInitialised()
    {
        if (initTask == null) initTask = InitInternal();
        return initTask;
    }

    async Task InitInternal()
    {
        try
        {
            var status = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (status != DependencyStatus.Available)
                throw new Exception("Firebase dependencies not available: " + status);
            auth = FirebaseAuth.DefaultInstance;
            db = FirebaseFirestore.DefaultInstance;
        }
        catch { initTask = null; throw; }   // allow retry
    }

    // ------------------------------------------------------------ auth
    /// <summary>If the phone still has a logged-in user (email or guest), load their profile.</summary>
    public async Task<bool> TryRestoreSession()
    {
        await EnsureInitialised();
        var user = auth.CurrentUser;
        if (user == null) return false;
        try { Me = await LoadOrCreateProfile(user, null); return true; }
        catch (Exception e) { Debug.LogWarning("Restore session failed: " + e.Message); return false; }
    }

    public async Task SignUp(string email, string password, string username, string photoBase64)
    {
        await EnsureInitialised();
        var result = await auth.CreateUserWithEmailAndPasswordAsync(email, password);
        var user = result.User;
        await user.UpdateUserProfileAsync(new UserProfile { DisplayName = username });

        var p = new PlayerData
        {
            uid = user.UserId, username = username, photoBase64 = photoBase64 ?? "",
            score = 0, isGuest = false
        };
        await db.Collection(Users).Document(user.UserId).SetAsync(ToDict(p));
        Me = p;
    }

    public async Task LogIn(string email, string password)
    {
        await EnsureInitialised();
        var result = await auth.SignInWithEmailAndPasswordAsync(email, password);
        Me = await LoadOrCreateProfile(result.User, null);
    }

    public async Task ContinueAsGuest(string name)
    {
        await EnsureInitialised();
        var result = await auth.SignInAnonymouslyAsync();
        Me = await LoadOrCreateProfile(result.User, name);
    }

    public void SignOut()
    {
        if (auth != null) auth.SignOut();
        Me = null;
    }

    async Task<PlayerData> LoadOrCreateProfile(FirebaseUser user, string nameIfNew)
    {
        var doc = db.Collection(Users).Document(user.UserId);
        var snap = await doc.GetSnapshotAsync();
        if (snap.Exists) return FromDict(user.UserId, snap.ToDictionary());

        string name = !string.IsNullOrWhiteSpace(nameIfNew) ? nameIfNew.Trim()
                    : !string.IsNullOrEmpty(user.DisplayName) ? user.DisplayName : "Player";
        var p = new PlayerData { uid = user.UserId, username = name, photoBase64 = "", score = 0, isGuest = user.IsAnonymous };
        await doc.SetAsync(ToDict(p));
        return p;
    }

    // ------------------------------------------------------------ profile
    public async Task SetPhoto(string photoBase64)
    {
        if (Me == null) return;
        await EnsureInitialised();
        await db.Collection(Users).Document(Me.uid).UpdateAsync("photo", photoBase64);
        Me.photoBase64 = photoBase64;
    }

    public async Task RefreshMe()
    {
        if (Me == null) return;
        await EnsureInitialised();
        var snap = await db.Collection(Users).Document(Me.uid).GetSnapshotAsync();
        if (snap.Exists) Me = FromDict(Me.uid, snap.ToDictionary());
    }

    // ------------------------------------------------------------ score
    /// <summary>Call this from your game. Returns true if a new personal best was saved.</summary>
    public async Task<bool> SubmitScore(long score, bool keepBestOnly = true)
    {
        if (Me == null && !await TryRestoreSession()) return false;
        if (keepBestOnly && score <= Me.score) return false;
        await EnsureInitialised();
        await db.Collection(Users).Document(Me.uid).UpdateAsync(new Dictionary<string, object>
        {
            { "score", score },
            { "updatedAt", FieldValue.ServerTimestamp }
        });
        Me.score = score;
        return true;
    }

    // ------------------------------------------------------------ leaderboard
    public async Task<List<PlayerData>> GetLeaderboard(int limit = 50)
    {
        await EnsureInitialised();
        var snap = await db.Collection(Users).OrderByDescending("score").Limit(limit).GetSnapshotAsync();
        var list = new List<PlayerData>();
        int index = 0;
        foreach (var d in snap.Documents)
        {
            var p = FromDict(d.Id, d.ToDictionary());
            // ties share a rank
            p.rank = (index > 0 && p.score == list[index - 1].score) ? list[index - 1].rank : index + 1;
            list.Add(p);
            index++;
        }
        return list;
    }

    /// <summary>Rank of the current player (1 = best), even if they are outside the top list.</summary>
    public async Task<int> GetMyRank()
    {
        if (Me == null) return 0;
        await EnsureInitialised();
        var agg = db.Collection(Users).WhereGreaterThan("score", Me.score).Count;
        var snap = await agg.GetSnapshotAsync(AggregateSource.Server);
        return (int)snap.Count + 1;
    }

    // ------------------------------------------------------------ helpers
    static Dictionary<string, object> ToDict(PlayerData p)
    {
        return new Dictionary<string, object>
        {
            { "username", p.username },
            { "score", p.score },
            { "photo", p.photoBase64 ?? "" },
            { "isGuest", p.isGuest },
            { "updatedAt", FieldValue.ServerTimestamp }
        };
    }

    static PlayerData FromDict(string uid, IDictionary<string, object> d)
    {
        object u, ph, s, g;
        d.TryGetValue("username", out u);
        d.TryGetValue("photo", out ph);
        d.TryGetValue("score", out s);
        d.TryGetValue("isGuest", out g);
        return new PlayerData
        {
            uid = uid,
            username = (u as string) ?? "Player",
            photoBase64 = (ph as string) ?? "",
            score = s != null ? Convert.ToInt64(s) : 0,
            isGuest = g is bool && (bool)g
        };
    }

    public static string FriendlyError(Exception e)
    {
        for (Exception ex = e; ex != null; ex = ex.InnerException)
        {
            var fs = ex as FirestoreException;
            if (fs != null)
            {
                if (fs.ErrorCode == FirestoreError.PermissionDenied)
                    return "Permission denied. Check your Firestore security rules.";
                return "Couldn't reach the server. Check your connection and try again.";
            }
            var fe = ex as FirebaseException;
            if (fe != null)
            {
                switch ((AuthError)fe.ErrorCode)
                {
                    case AuthError.EmailAlreadyInUse:    return "That email is already registered. Try logging in.";
                    case AuthError.InvalidEmail:
                    case AuthError.MissingEmail:         return "Please enter a valid email address.";
                    case AuthError.WrongPassword:
                    case AuthError.UserNotFound:         return "Incorrect email or password.";
                    case AuthError.WeakPassword:         return "Password is too weak (min 6 characters).";
                    case AuthError.MissingPassword:      return "Please enter your password.";
                    case AuthError.NetworkRequestFailed: return "No internet connection.";
                    case AuthError.TooManyRequests:      return "Too many attempts. Please wait a moment.";
                    case AuthError.UserDisabled:         return "This account has been disabled.";
                    case AuthError.OperationNotAllowed:  return "This sign-in method isn't enabled in the Firebase console.";
                }
            }
        }
        Debug.LogWarning(e);
        return "Something went wrong. Please check your details and try again.";
    }
}