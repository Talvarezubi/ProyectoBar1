using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject que define un trago: su nombre, descripción,
/// sprite y la lista ordenada de ingredientes necesarios para prepararlo.
/// Créalo desde: Assets → Create → OnTheRocks → Drink Data
/// </summary>
[CreateAssetMenu(fileName = "New Drink", menuName = "OnTheRocks/Drink Data")]
public class DrinkData : ScriptableObject
{
    [Header("Identidad")]
    public string drinkName        = "Trago";
    public string loreTitle        = "";        // ej: "Último Suspiro"
    [TextArea]
    public string description      = "";        // descripción melancólica del trago
    public Sprite sprite;

    [Header("Receta")]
    [Tooltip("Ingredientes en el orden exacto en que deben recogerse.")]
    public List<IngredientData> ingredients = new List<IngredientData>();

    [Header("Economía")]
    public int basePrice           = 10;        // monedas base al servir correctamente
    public int tipAmount           = 5;         // propina si se sirve con tiempo de sobra

    [Header("Desbloqueo")]
    public bool availableFromStart = false;     // true solo para El Olvido, Agua del Leteo y Bilis Amarga
}