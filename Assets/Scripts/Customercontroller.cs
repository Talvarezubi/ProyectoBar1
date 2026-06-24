using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Controla un cliente individual — su pedido, barra de paciencia
/// y la interacción con el barman para recibir el trago.
/// </summary>
public class CustomerController : MonoBehaviour, IInteractable
{
    [Header("Pedido")]
    [SerializeField] private DrinkData assignedDrink;

    [Header("Paciencia")]
    [SerializeField] private float maxPatience   = 30f;  // segundos antes de irse
    [SerializeField] private bool  timerActive   = false; // actívalo cuando quieras probar

    [Header("Eventos")]
    public UnityEvent<CustomerController> onServedCorrectly;
    public UnityEvent<CustomerController> onServedWrong;
    public UnityEvent<CustomerController> onPatientceExpired;

    // ── Estado ───────────────────────────────────────────────────────────────
    private float currentPatience;
    private bool  isServed   = false;
    private bool  isInRange  = false;

    // ── Unity lifecycle ──────────────────────────────────────────────────────
    private void Start()
    {
        currentPatience = maxPatience;

        if (assignedDrink != null)
            Debug.Log($"[{gameObject.name}] Pide: {assignedDrink.loreTitle} " +
                      $"({assignedDrink.ingredients.Count} ingredientes)");
    }

    private void Update()
    {
        if (isServed || !timerActive) return;

        currentPatience -= Time.deltaTime;

        if (currentPatience <= 0f)
        {
            currentPatience = 0f;
            OnPatienceExpired();
        }
    }

    // ── IInteractable ────────────────────────────────────────────────────────
    public void OnEnterRange()
    {
        isInRange = true;
        if (assignedDrink != null)
            MixingSystem.Instance.SetActiveDrink(assignedDrink);
        Debug.Log($"[{gameObject.name}] Barman en rango — pulsa E para servir " +
                  $"'{assignedDrink?.loreTitle}'");
    }

    public void OnExitRange()
    {
        isInRange = false;
    }

    public void OnInteract(PlayerController player)
    {
        if (isServed)
        {
            Debug.Log($"[{gameObject.name}] Este cliente ya fue atendido.");
            return;
        }

        if (assignedDrink == null)
        {
            Debug.LogWarning($"[{gameObject.name}] Sin DrinkData asignado.");
            return;
        }

        // Pedimos al MixingSystem que evalúe la mezcla actual
        MixingSystem.DrinkResult result = MixingSystem.Instance.TryServe();
        HandleResult(result);
    }

    // ── Lógica de resultado ──────────────────────────────────────────────────
    private void HandleResult(MixingSystem.DrinkResult result)
    {
        switch (result)
        {
            case MixingSystem.DrinkResult.Correct:
                isServed = true;
                Debug.Log($"[{gameObject.name}] ✓ Trago correcto. " +
                          $"+{assignedDrink.basePrice + assignedDrink.tipAmount} monedas");
                onServedCorrectly.Invoke(this);
                break;

            case MixingSystem.DrinkResult.WrongOrder:
                Debug.Log($"[{gameObject.name}] ✗ Ingredientes correctos pero en orden incorrecto.");
                onServedWrong.Invoke(this);
                break;

            case MixingSystem.DrinkResult.WrongIngredient:
                Debug.Log($"[{gameObject.name}] ✗ Ingrediente incorrecto. Limpia y vuelve a intentarlo.");
                MixingSystem.Instance.ClearIngredients();
                onServedWrong.Invoke(this);
                break;

            case MixingSystem.DrinkResult.Incomplete:
                Debug.Log($"[{gameObject.name}] ✗ Faltan ingredientes — " +
                          $"llevas {MixingSystem.Instance.GetCurrentIngredients().Count}/" +
                          $"{assignedDrink.ingredients.Count}");
                break;

            case MixingSystem.DrinkResult.NoDrinkSet:
                Debug.LogWarning("[MixingSystem] No hay pedido activo en el MixingSystem.");
                break;
        }
    }

    private void OnPatienceExpired()
    {
        Debug.Log($"[{gameObject.name}] Se fue sin que lo atendieran.");
        onPatientceExpired.Invoke(this);
        gameObject.SetActive(false);
    }

    // ── API pública ──────────────────────────────────────────────────────────
    public DrinkData   GetAssignedDrink()    => assignedDrink;
    public float       GetPatienceRatio()    => currentPatience / maxPatience; // 0-1 para la UI
    public bool        IsServed()            => isServed;
    public void        SetDrink(DrinkData d) => assignedDrink = d;

    public void ActivateTimer() 
    { 
        timerActive = true; 
        Debug.Log($"[{gameObject.name}] Timer activado — {maxPatience}s");
    }

    // ── Gizmos ───────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.8f);
    }
}
// Nota: añade esto al método OnEnterRange() del CustomerController
// reemplazando el Debug.Log existente:
//
//   public void OnEnterRange()
//   {
//       isInRange = true;
//       if (assignedDrink != null)
//           MixingSystem.Instance.SetActiveDrink(assignedDrink);
//       Debug.Log($"Pedido activo: {assignedDrink?.loreTitle}");
//   }