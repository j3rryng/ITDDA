using UnityEngine; // core Unity classes
using UnityEngine.InputSystem; // new Input System for touch and mouse
using UnityEngine.EventSystems; // lets us ignore taps on UI buttons
using UnityEngine.XR.ARFoundation; // to read the tracked image's direction

public class IngredientDrag : MonoBehaviour // drag ingredients from trays into the bowl
{
    [SerializeField] private Camera arCamera; // the camera under XR Origin
    [SerializeField] private GameManager gameManager; // to add toppings and check if playing
    [SerializeField] private float liftHeight = 0.05f; // how high above the poster the piece slides (5 cm)
    [SerializeField] private float dropRadius = 0.05f; // how close to the bowl centre counts as a drop (5 cm)

    private IngredientTray heldTray; // tray we are dragging from
    private GameObject heldPiece; // piece following the finger
    private Vector3 pieceStartPos; // piece's original local position on the tray
    private Transform bowl; // the Bowl object inside the station
    private Vector3 surfaceUp; // the poster's up direction

    private void Update() // runs every frame
    {
        if (Pointer.current == null) return; // stop if no touch or mouse
        Vector2 screenPos = Pointer.current.position.ReadValue(); // where the finger is

        if (Pointer.current.press.wasPressedThisFrame && heldTray == null) TryGrab(screenPos); // finger just went down
        else if (heldTray != null && Pointer.current.press.isPressed) MovePiece(screenPos); // finger is held down
        else if (heldTray != null && Pointer.current.press.wasReleasedThisFrame) Drop(); // finger let go
    }

    private void TryGrab(Vector2 screenPos) // checks if the finger pressed a tray
    {
        if (!gameManager.IsPlaying) { print("Drag blocked: round not started"); return; } // only drag during the round
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) { print("Drag blocked: pressed on UI"); return; } // ignore presses on UI

        Ray ray = arCamera.ScreenPointToRay(screenPos); // ray from the finger into the scene
        if (!Physics.Raycast(ray, out RaycastHit hit)) { print("Drag blocked: ray hit nothing"); return; } // nothing hit
        if (!hit.collider.CompareTag("Ingredient")) { print("Drag blocked: not tagged Ingredient"); return; } // only trays

        IngredientTray tray = hit.collider.GetComponentInParent<IngredientTray>(); // get the tray's info
        if (tray == null || tray.DragPiece == null) { print("Drag blocked: tray not set up"); return; } // tray not set up

        GameObject bowlObject = GameObject.FindWithTag("Bowl"); // look for the bowl by tag
        if (bowlObject == null) { print("Drag blocked: no object tagged Bowl"); return; } // no bowl
        bowl = bowlObject.transform; // remember it

        ARTrackedImage image = tray.GetComponentInParent<ARTrackedImage>(); // the tracked poster this tray sits on
        surfaceUp = image != null ? image.transform.up : Vector3.up; // use the poster's up direction

        heldTray = tray; // remember which tray
        heldPiece = tray.DragPiece; // remember its drag piece
        pieceStartPos = heldPiece.transform.localPosition; // remember where it started
        heldPiece.SetActive(true); // show the drag piece
        MovePiece(screenPos); // place it under the finger straight away
        print("Grabbed ingredient " + tray.IngredientIndex); // log for testing
    }

    private void MovePiece(Vector2 screenPos) // moves the piece under the finger
    {
        Plane dragPlane = new Plane(surfaceUp, bowl.position + surfaceUp * liftHeight); // flat surface just above the poster
        Ray ray = arCamera.ScreenPointToRay(screenPos); // ray from the finger into the scene
        if (dragPlane.Raycast(ray, out float distance)) // where the ray hits the flat surface
        {
            heldPiece.transform.position = ray.GetPoint(distance); // move the piece there
        }
        else // ray didn't hit the surface
        {
            print("Drag plane missed"); // log for testing
        }
    }

    private void Drop() // called when the finger lets go
    {
        Vector3 offset = heldPiece.transform.position - bowl.position; // distance from bowl to piece
        Vector3 flatOffset = Vector3.ProjectOnPlane(offset, surfaceUp); // ignore height, only sideways distance
        if (flatOffset.magnitude <= dropRadius) // close enough to the bowl
        {
            gameManager.AddIngredient(heldTray.IngredientIndex); // add the topping
            print("Dropped in bowl"); // log for testing
        }
        else // missed the bowl
        {
            print("Missed the bowl, distance: " + flatOffset.magnitude); // log how far it was
        }

        heldPiece.transform.localPosition = pieceStartPos; // put the piece back on the tray
        heldPiece.SetActive(false); // hide it again
        heldTray = null; // no longer holding a tray
        heldPiece = null; // no longer holding a piece
    }
}