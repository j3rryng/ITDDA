using UnityEngine; 

public class IngredientTray : MonoBehaviour 
{
    [SerializeField] private int ingredientIndex; // same number as the topping order in Bowl (0-5)
    [SerializeField] private GameObject dragPiece; // piece that follows the finger, starts turned off

    public int IngredientIndex => ingredientIndex; // lets other scripts read the index
    public GameObject DragPiece => dragPiece; // lets other scripts read the drag piece
}