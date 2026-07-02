using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

/// <summary>
/// Singleton que gestiona la preparación de tragos.
/// Recibe ingredientes del barman, los compara con el pedido activo
/// y devuelve un resultado al intentar servir.
/// </summary>
public class MixingSystem : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────────────────
    public static MixingSystem Instance { get; private set; }

    [Header("Configuración")]
    [Tooltip("Máximo de ingredientes que se pueden acumular antes de servir.")]
    [SerializeField] private int maxIngredients = 4;

    [Header("Eventos")]
    public UnityEvent<IngredientData>  onIngredientAdded;    // se añadió un ingrediente
    public UnityEvent                  onIngredientsCleared; // se limpió la mezcla
    public UnityEvent<DrinkResult>     onDrinkServed;        // resultado al servir

    // ── Estado interno ───────────────────────────────────────────────────────
    private List<IngredientData> currentIngredients = new List<IngredientData>();
    private DrinkData            activeDrink;                // pedido del cliente activo

    // ── Resultado posible al servir ──────────────────────────────────────────
    public enum DrinkResult
    {   
        CorrectAngry,
        Correct,        // ingredientes correctos en orden correcto
        WrongOrder,     // ingredientes correctos pero en orden incorrecto
        WrongIngredient,// al menos un ingrediente incorrecto
        Incomplete,     // faltan ingredientes
        NoDrinkSet      // no había pedido activo
    }

    // ── Unity lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // ── API pública ──────────────────────────────────────────────────────────

    /// <summary>
    /// Establece el trago que debe prepararse (llamado por el CustomerManager).
    /// </summary>
    public void SetActiveDrink(DrinkData drink)
    {
        // Solo limpiamos si el pedido activo cambia
        if (activeDrink != drink)
        {
            activeDrink = drink;
            ClearIngredients();
        }
        Debug.Log($"[MixingSystem] Pedido activo: {drink?.loreTitle}");
    }

    /// <summary>
    /// Añade un ingrediente a la mezcla actual (llamado por IngredientStation).
    /// </summary>
    public void AddIngredient(IngredientData ingredient)
    {
        if (ingredient == null) return;

        if (currentIngredients.Count >= maxIngredients)
        {
            Debug.LogWarning("[MixingSystem] Mezcla llena — sirve o limpia antes de añadir más.");
            return;
        }

        currentIngredients.Add(ingredient);
        onIngredientAdded.Invoke(ingredient);
        Debug.Log($"[MixingSystem] Añadido: {ingredient.ingredientName} ({currentIngredients.Count}/{maxIngredients})");
    }

    /// <summary>
    /// Intenta servir el trago comparando la mezcla actual con el pedido activo.
    /// </summary>
    public DrinkResult TryServe()
    {
        if (activeDrink == null)
        {
            Debug.LogWarning("[MixingSystem] No hay pedido activo.");
            onDrinkServed.Invoke(DrinkResult.NoDrinkSet);
            return DrinkResult.NoDrinkSet;
        }

        DrinkResult result = EvaluateMix();
        onDrinkServed.Invoke(result);

        Debug.Log($"[MixingSystem] Resultado: {result}");

        // Limpiamos la mezcla solo si el resultado es correcto
        // Si es incorrecto el barman puede corregir
        if (result == DrinkResult.Correct)
            ClearIngredients();

        return result;
    }

    /// <summary>
    /// Limpia la mezcla actual sin servir.
    /// </summary>
    public void ClearIngredients()
    {
        currentIngredients.Clear();
        onIngredientsCleared.Invoke();
        Debug.Log("[MixingSystem] Mezcla limpiada.");
    }

    /// <summary>
    /// Devuelve una copia de los ingredientes actuales (para la UI).
    /// </summary>
    public List<IngredientData> GetCurrentIngredients()
    {
        return new List<IngredientData>(currentIngredients);
    }

    public DrinkData GetActiveDrink() => activeDrink;

    // ── Lógica de evaluación ─────────────────────────────────────────────────
    private DrinkResult EvaluateMix()
    {
        List<IngredientData> recipe = activeDrink.ingredients;

        // Faltan ingredientes
        if (currentIngredients.Count < recipe.Count)
            return DrinkResult.Incomplete;

        // Comparamos orden exacto
        bool correctOrder = true;
        for (int i = 0; i < recipe.Count; i++)
        {
            if (currentIngredients[i] != recipe[i])
            {
                correctOrder = false;
                break;
            }
        }

        if (correctOrder) return DrinkResult.Correct;

        // Verificamos si tiene los ingredientes correctos pero en orden incorrecto
        List<IngredientData> recipeCopy  = new List<IngredientData>(recipe);
        List<IngredientData> currentCopy = new List<IngredientData>(currentIngredients);

        foreach (IngredientData ing in recipeCopy)
            currentCopy.Remove(ing);

        // Si después de eliminar los correctos no queda nada, son los mismos ingredientes
        return currentCopy.Count == 0 ? DrinkResult.WrongOrder : DrinkResult.WrongIngredient;
    }
}