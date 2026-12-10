using UnityEngine;

/// <summary>Spins the loading ring. Added automatically by UIKit.MakeBusyOverlay.</summary>
public class UISpinner : MonoBehaviour
{
    public float degreesPerSecond = 360f;

    void Update()
    {
        // unscaled so it still spins if the game is paused (timeScale = 0)
        transform.Rotate(0f, 0f, -degreesPerSecond * Time.unscaledDeltaTime);
    }
}