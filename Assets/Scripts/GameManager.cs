using UnityEngine; 
using UnityEngine.SceneManagement; 
using UnityEngine.XR.ARFoundation; 
using UnityEngine.XR.ARSubsystems; 
using TMPro; 
using System.Collections; 
using System.Collections.Generic; 
using Firebase.Auth; 
using Firebase.Database; 
using Firebase.Extensions; 

public class GameManager : MonoBehaviour 
{
    [Header("AR")] 
    [SerializeField] private ARTrackedImageManager trackedImageManager; 

    [Header("Panels")] 
    [SerializeField] private GameObject scanHintPanel; // "point your camera" hint
    [SerializeField] private GameObject startPanel; // how-to and Start button
    [SerializeField] private GameObject topBar; // receipt, timer and score
    [SerializeField] private GameObject bottomBar; // ingredient, Clear and Serve buttons
    [SerializeField] private GameObject feedbackPopup; // correct / wrong popup
    [SerializeField] private GameObject endPanel; // time's up screen

    [Header("Texts")] 
    [SerializeField] private TMP_Text orderText; // receipt text
    [SerializeField] private TMP_Text timerText; // timer text
    [SerializeField] private TMP_Text scoreText; // score text
    [SerializeField] private TMP_Text feedbackText; // popup text
    [SerializeField] private TMP_Text finalScoreText; // score on end screen
    [SerializeField] private GameObject guestHint; // "Sign up to save your score!" on the end panel

    [Header("Game Settings")] 
    [SerializeField] private string[] ingredientNames = { "Mango", "Sago", "Pomelo", "Shaved Ice" }; // same order as Bowl children
    [SerializeField] private int orderSize = 3; // ingredients per order
    [SerializeField] private int pointsPerOrder = 10; // points for a correct order
    [SerializeField] private float roundTime = 60f; // round length in seconds
    [SerializeField] private float feedbackTime = 1f; // how long the popup stays
    [SerializeField] private string startSceneName = "StartScene"; // scene for the Home button
    [SerializeField] private string databaseUrl = "https://itdda-jerah-default-rtdb.asia-southeast1.firebasedatabase.app/"; // Realtime Database URL
    [SerializeField] private int mangoSyrupIndex = 4; // index of Mango Syrup (mangoIce)
    [SerializeField] private int strawberrySyrupIndex = 5; // index of Strawberry Syrup (strawbryIce)

    [Header("Countdown Sound")] 
    [SerializeField] private AudioClip countdownClip; // drag the countdown sound here (if empty it looks for Assets/Resources/CountdownMusic)
    [SerializeField] private float countdownStart = 30f; // seconds left when the sound begins
    [SerializeField] private float countdownFadeIn = 2f; // seconds to fade in
    [SerializeField] private float countdownFadeOut = 2f; // seconds to fade out before time is up
    [SerializeField, Range(0f, 1f)] private float countdownVolume = 0.8f; // loudest it gets

    private AudioSource countdownSource; // plays the countdown sound
    private List<int> currentOrder = new List<int>(); // ingredients the order wants
    private List<int> bowlContents = new List<int>(); // ingredients in the bowl
    private GameObject bowl; // the bowl inside the spawned prefab
    private int score = 0; // player's score
    private float timeLeft = 0f; // time left in the round
    private bool playing = false; // true while the round is running
    private bool gameOver = false; // true after time runs out
    private bool imageFound = false; // true while the picture is tracked
    private Vector3 scoreBaseScale = Vector3.one; // score text's normal size (for the pop animation)
    private Vector3 popupBaseScale = Vector3.one; // popup's normal size
    private Vector3 timerBaseScale = Vector3.one; // timer's normal size
    private Color timerBaseColor = Color.white; // timer's normal colour
    private int lastShownSecond = -1; // last whole second shown on the timer

    private void OnEnable() // runs when this object turns on
    {
        trackedImageManager.trackablesChanged.AddListener(OnImagesChanged); // listen for image found / lost
    }

    private void OnDisable() // runs when this object turns off
    {
        trackedImageManager.trackablesChanged.RemoveListener(OnImagesChanged); // stop listening
    }

    private void Start() // runs once when the scene opens
    {
        countdownSource = gameObject.AddComponent<AudioSource>(); // speaker for the countdown sound
        countdownSource.clip = countdownClip != null ? countdownClip : Resources.Load<AudioClip>("CountdownMusic"); // use the dragged clip, else look in Resources
        if (countdownSource.clip == null) Debug.LogWarning("GameManager: no countdown sound. Drag it into the 'Countdown Clip' slot."); // tell the developer
        countdownSource.playOnAwake = false; 
        countdownSource.loop = false; 
        countdownSource.spatialBlend = 0f; // plain 2D sound
        scoreBaseScale = scoreText.transform.localScale; // remember normal sizes and colours
        popupBaseScale = feedbackPopup.transform.localScale; 
        timerBaseColor = timerText.color; 
        timerBaseScale = timerText.transform.localScale; 
        scanHintPanel.SetActive(true); // show the scan hint first
        startPanel.SetActive(false); // hide start panel until image is found
        topBar.SetActive(false); // hide top bar
        bottomBar.SetActive(false); // hide bottom bar
        feedbackPopup.SetActive(false); // hide popup
        endPanel.SetActive(false); // hide end screen
    }

    private void OnImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args) // called when images change
    {
        foreach (ARTrackedImage image in args.added) CheckImage(image); // new image seen
        foreach (ARTrackedImage image in args.updated) CheckImage(image); // image moved or lost view
        if (args.removed.Count > 0) // image removed completely
        {
            imageFound = false; // no longer tracked
            UpdateScanUI(); // refresh the hint
        }
    }

    private void CheckImage(ARTrackedImage image) // checks if the image is being tracked
    {
        imageFound = image.trackingState == TrackingState.Tracking; // true only when fully tracked
        UpdateScanUI(); // refresh the hint
    }

    private void UpdateScanUI() // shows or hides the scan hint and start panel
    {
        scanHintPanel.SetActive(!imageFound); // hint only when image is not tracked
        if (!playing && !gameOver) startPanel.SetActive(imageFound); // start panel only before the round
    }

    private bool FindBowl() // finds the bowl after the image spawns it
    {
        if (bowl == null) bowl = GameObject.FindWithTag("Bowl"); // look for the bowl by tag
        if (bowl == null) print("Bowl not found, scan the image first"); // bowl not spawned yet
        return bowl != null; // true if we have the bowl
    }

    private void Update() // runs every frame
    {
        if (!playing) return; // only count down during the round
        timeLeft -= Time.deltaTime; // reduce the time
        int second = Mathf.CeilToInt(timeLeft); // whole seconds left
        if (second != lastShownSecond) // only when the second changes
        {
            lastShownSecond = second; // remember it
            timerText.text = second.ToString(); // show whole seconds
            if (second <= 10 && second > 0) // last 10 seconds
            {
                timerText.color = new Color(1f, 0.38f, 0.45f); // turn red
                StartCoroutine(Pop(timerText.transform, timerBaseScale, 0.3f)); // pulse every second
            }
        }
        UpdateCountdownSound(); // fade the last-seconds sound in and out
        if (timeLeft <= 0f) EndGame(); // end when time runs out
    }

    private void UpdateCountdownSound() // plays the sound in the last seconds, fading in and out
    {
        if (countdownSource == null || countdownSource.clip == null) return; // no sound file found
        if (timeLeft > countdownStart) return; // not the last seconds yet

        float startedAgo = Mathf.Min(countdownStart, roundTime) - timeLeft; // seconds since the sound began
        if (!countdownSource.isPlaying && startedAgo < countdownSource.clip.length - 0.1f) // not started yet
        {
            countdownSource.Play(); // start it once
            print("Countdown sound started"); // log for testing
        }

        float fadeIn = Mathf.Clamp01(startedAgo / Mathf.Max(0.01f, countdownFadeIn)); // 0 -> 1 at the start
        float fadeOut = Mathf.Clamp01(timeLeft / Mathf.Max(0.01f, countdownFadeOut)); // 1 -> 0 at the end
        countdownSource.volume = countdownVolume * Mathf.Min(fadeIn, fadeOut); // whichever is lower
    }

    private void StopCountdownSound() // stops the sound straight away
    {
        if (countdownSource != null) countdownSource.Stop(); 
    }

    private int OtherSyrup(int index) // returns the other syrup's index, or -1 if this isn't a syrup
    {
        if (index == mangoSyrupIndex) return strawberrySyrupIndex; // mango's opposite is strawberry
        if (index == strawberrySyrupIndex) return mangoSyrupIndex; // strawberry's opposite is mango
        return -1; // not a syrup
    }

    public bool IsPlaying => playing; // lets other scripts check if the round is running

    public void StartGame() // hooked to the Start button
    {
        StopCountdownSound(); // make sure nothing is left playing from the last round
        playing = true; // round is running
        gameOver = false; // not finished
        score = 0; // reset score
        timeLeft = roundTime; // reset timer
        scoreText.text = "Score: 0"; // show score
        timerText.color = timerBaseColor; // back to normal colour
        timerText.text = Mathf.CeilToInt(roundTime).ToString(); // show full time
        lastShownSecond = -1; // reset the timer tick
        startPanel.SetActive(false); // hide start panel
        topBar.SetActive(true); // show top bar
        bottomBar.SetActive(true); // show bottom bar
        ClearBowl(); // empty the bowl
        NewOrder(); // first order
        print("Game started"); // log for testing
    }

    private void NewOrder() // picks a random new order
    {
        currentOrder.Clear(); // empty the old order
        while (currentOrder.Count < orderSize) // keep picking until order is full
        {
            int pick = Random.Range(0, ingredientNames.Length); // random ingredient number
            if (currentOrder.Contains(pick)) continue; // skip if already in order
            if (currentOrder.Contains(OtherSyrup(pick))) continue; // skip if the other syrup is already in order
            currentOrder.Add(pick); // add it to the order
        }

        string receipt = "Order: "; // start receipt text
        for (int i = 0; i < currentOrder.Count; i++) // go through each ingredient
        {
            receipt += ingredientNames[currentOrder[i]]; // add the name
            if (i < currentOrder.Count - 1) receipt += " + "; // plus between names
        }
        orderText.text = receipt; // show receipt
        print(receipt); // log for testing
    }

    public void AddIngredient(int index) // called by the drag script with the tray's number
    {
        if (!playing) return; // ignore outside the round
        if (!FindBowl()) return; // stop if no bowl yet
        if (bowlContents.Contains(index)) return; // ignore if already added

        int other = OtherSyrup(index); // the opposite syrup, if this is a syrup
        if (bowlContents.Contains(other)) // the other syrup is already in the bowl
        {
            bowlContents.Remove(other); // take it out of the list
            bowl.transform.GetChild(other).gameObject.SetActive(false); // hide its topping
            print("Swapped syrup"); // log for testing
        }

        bowlContents.Add(index); // remember it's in the bowl
        bowl.transform.GetChild(index).gameObject.SetActive(true); // show that topping
        print("Added " + ingredientNames[index]); // log for testing
    }

    public void ClearBowl() // hooked to the Clear button
    {
        bowlContents.Clear(); // empty the bowl list
        if (!FindBowl()) return; // stop if no bowl
        foreach (Transform topping in bowl.transform) topping.gameObject.SetActive(false); // hide every topping
    }

    public void Serve() // hooked to the Serve button
    {
        if (!playing) return; // ignore outside the round
        bool correct = bowlContents.Count == currentOrder.Count; // same number of ingredients?
        foreach (int item in currentOrder) // check each wanted ingredient
        {
            if (!bowlContents.Contains(item)) correct = false; // missing one means wrong
        }

        if (correct) // order matched
        {
            score += pointsPerOrder; // add points
            scoreText.text = "Score: " + score; // update score
            StartCoroutine(Pop(scoreText.transform, scoreBaseScale, 0.35f)); // score bounces
            ShowFeedback("Correct! +" + pointsPerOrder, true); // show success popup
        }
        else // order didn't match
        {
            ShowFeedback("Wrong order", false); // show fail popup
        }

        ClearBowl(); // empty bowl
        NewOrder(); // next order
    }

    private IEnumerator Pop(Transform target, Vector3 baseScale, float strength) // quick bounce animation
    {
        float t = 0f; // time passed
        float duration = 0.22f; // bounce length
        while (t < duration) // run the bounce
        {
            t += Time.unscaledDeltaTime; // count time
            float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI); // 0 -> 1 -> 0
            target.localScale = baseScale * (1f + strength * k); // grow then shrink
            yield return null; // wait a frame
        }
        target.localScale = baseScale; // back to normal
    }

    private void ShowFeedback(string message, bool good) // shows the popup for a moment
    {
        feedbackText.text = message; // set popup text
        feedbackText.color = good ? new Color(0.35f, 0.95f, 0.55f) : new Color(1f, 0.42f, 0.5f); // green or red
        StartCoroutine(Pop(feedbackPopup.transform, popupBaseScale, 0.2f)); // pop in
        feedbackPopup.SetActive(true); // show popup
        CancelInvoke(nameof(HideFeedback)); // reset any running hide timer
        Invoke(nameof(HideFeedback), feedbackTime); // hide after a delay
    }

    private void HideFeedback() // hides the popup
    {
        feedbackPopup.SetActive(false); // hide popup
    }

    private void EndGame() // called when time runs out
    {
        playing = false; // stop the round
        StopCountdownSound(); // sound ends with the round
        gameOver = true; // round finished
        timerText.text = "0"; // show zero
        topBar.SetActive(false); // hide top bar
        bottomBar.SetActive(false); // hide bottom bar
        HideFeedback(); // hide popup
        endPanel.SetActive(true); // show end screen
        guestHint.SetActive(UIManager.isGuest); // only show the sign up hint to guests
        finalScoreText.text = score + " pts"; // show final score
        SaveHighscore(); // save score to Firebase
    }

    public void PlayAgain() // hooked to the Play Again button
    {
        endPanel.SetActive(false); // hide end screen
        StartGame(); // start a new round
    }

    public void GoHome() // hooked to the Home button
    {
        SceneManager.LoadScene(startSceneName); // back to StartScene, opens on Home
    }

    private void SaveHighscore() // saves the score if it beats the old highscore
    {   
        if (UIManager.isGuest) // guests don't save scores
        {
            print("Guest, score not saved"); // log for testing
            return; // stop here
        }
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser; // the logged in player
        if (user == null) // nobody logged in, e.g. testing ARScene directly
        {
            print("Not logged in, score not saved"); // log for testing
            return; // stop here
        }

        DatabaseReference scoreRef = FirebaseDatabase.GetInstance(databaseUrl).RootReference.Child("users").Child(user.UserId).Child("highscore"); // path to their highscore
        scoreRef.GetValueAsync().ContinueWithOnMainThread(task => // read the old highscore
        {
            if (task.IsFaulted) // read failed
            {
                Debug.LogWarning("Highscore read failed: " + task.Exception); // shows e.g. Permission denied
                return; // stop if read failed
            }
            int oldBest = task.Result.Value == null ? 0 : System.Convert.ToInt32(task.Result.Value); // old highscore or 0
            print("Round score " + score + ", old best " + oldBest); // log for testing
            if (score > oldBest) // new score is better
            {
                scoreRef.SetValueAsync(score).ContinueWithOnMainThread(saveTask => // save the new highscore
                {
                    if (saveTask.IsFaulted) Debug.LogWarning("Highscore save FAILED: " + saveTask.Exception); // shows e.g. Permission denied
                    else print("New highscore saved: " + score); // log for testing
                });
                finalScoreText.text = score + " pts\nNew highscore!"; // tell the player
            }
        });
    }
}