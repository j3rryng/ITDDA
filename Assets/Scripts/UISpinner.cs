using UnityEngine;

public class UISpinner : MonoBehaviour
{
    void Update() { transform.Rotate(0f, 0f, -360f * Time.unscaledDeltaTime); }
}