using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Quick test helper: adds "+100 points" and "Leaderboard" buttons at the bottom of the screen
/// so you can check the whole login -> score -> leaderboard flow. Delete it once your real game
/// calls FirebaseManager.Instance.SubmitScore(score) itself.
/// Put it in the same scene as a LeaderboardScreen (with openOnStart OFF) and drag that into the slot.
/// </summary>
public class ScoreTester : MonoBehaviour
{
    public LeaderboardScreen leaderboard;

    long score;
    Text info;

    async void Start()
    {
        var canvas = UIKit.CreateCanvas("TesterCanvas", 10);
        canvas.transform.SetParent(transform, false);

        var bar = UIKit.NewRect("Bar", canvas.transform);
        bar.anchorMin = new Vector2(0, 0);
        bar.anchorMax = new Vector2(1, 0);
        bar.pivot = new Vector2(0.5f, 0);
        bar.offsetMin = new Vector2(40, 60);
        bar.offsetMax = new Vector2(-40, 440);
        var v = bar.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 16;
        v.childAlignment = TextAnchor.LowerCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;

        info = UIKit.MakeText(bar, "Loading...", 38, UIKit.TextMain, FontStyle.Bold, TextAnchor.MiddleCenter);
        UIKit.MakeButton(bar, "+100 points (test)", UIKit.Accent, Color.white, 110, AddAndSubmit);
        UIKit.MakeButton(bar, "Leaderboard", UIKit.CardLight, Color.white, 110, OpenLeaderboard);

        try
        {
            var fm = FirebaseManager.Instance;
            if (await fm.TryRestoreSession())
            {
                score = fm.Me.score;
                info.text = "Playing as " + fm.Me.username + "  |  Best: " + score;
            }
            else info.text = "Not logged in. Start from the login scene.";
        }
        catch (Exception e) { info.text = FirebaseManager.FriendlyError(e); }
    }

    async void AddAndSubmit()
    {
        try
        {
            score += 100;
            bool saved = await FirebaseManager.Instance.SubmitScore(score);
            info.text = "Score " + score + (saved ? "  (new best, saved!)" : "");
        }
        catch (Exception e) { info.text = FirebaseManager.FriendlyError(e); }
    }

    void OpenLeaderboard()
    {
        if (leaderboard != null) leaderboard.Open();
        else info.text = "Assign a LeaderboardScreen to this component.";
    }
}