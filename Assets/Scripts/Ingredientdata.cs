using UnityEngine;

[CreateAssetMenu(fileName = "New Ingredient", menuName = "OnTheRocks/Ingredient Data")]
public class IngredientData : ScriptableObject
{
    [Header("Identidad")]
    public string ingredientName = "Ingrediente";
    public Sprite sprite;

    [Header("Descripción (opcional — para v2 narrativa)")]
    [TextArea] public string description;
}