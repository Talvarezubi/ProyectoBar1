using UnityEngine;

/// <summary>
/// Objeto físico en la barra que representa un ingrediente.
/// Al interactuar notifica al MixingSystem.
/// </summary>
public class IngredientStation : MonoBehaviour, IInteractable
{
    [Header("Datos")]
    [SerializeField] private IngredientData ingredientData;

    [Header("Feedback visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color normalColor    = Color.white;
    [SerializeField] private Color highlightColor = Color.yellow;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null && ingredientData?.sprite != null)
            spriteRenderer.sprite = ingredientData.sprite;
    }

    public void OnEnterRange()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = highlightColor;
    }

    public void OnExitRange()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = normalColor;
    }

    public void OnInteract(PlayerController player)
    {
        if (ingredientData == null)
        {
            Debug.LogWarning($"[IngredientStation] Sin IngredientData asignado en {gameObject.name}");
            return;
        }

        MixingSystem.Instance.AddIngredient(ingredientData);
    }

    public IngredientData GetIngredientData() => ingredientData;
}