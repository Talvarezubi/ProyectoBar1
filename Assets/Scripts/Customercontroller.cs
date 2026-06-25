using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Controla un cliente individual — movimiento hacia su asiento,
/// barra de paciencia e interacción con el barman.
/// </summary>
public class CustomerController : MonoBehaviour, IInteractable
{
    [Header("Pedido")]
    [SerializeField] private DrinkData assignedDrink;

    [Header("Movimiento")]
    [SerializeField] private float moveSpeed     = 2f;
    [SerializeField] private float arrivalThreshold = 0.1f; // distancia para considerar que llegó

    [Header("Paciencia")]
    [SerializeField] private float maxPatience   = 30f;

    [Header("Eventos")]
    public UnityEvent<CustomerController> onServedCorrectly;
    public UnityEvent<CustomerController> onServedWrong;
    public UnityEvent<CustomerController> onPatientceExpired;
    public UnityEvent<CustomerController> onArrivedAtSeat;

    // ── Estado ───────────────────────────────────────────────────────────────
    private Transform seatTarget;
    private float     currentPatience;
    private bool      isServed      = false;
    private bool      isMoving      = false;
    private bool      isSeated      = false;
    private bool      timerActive   = false;

    // ── Unity lifecycle ──────────────────────────────────────────────────────
    private void Start()
    {
        currentPatience = maxPatience;
    }

    private void Update()
    {
        if (isMoving)
            MoveToSeat();

        if (timerActive && !isServed)
            UpdatePatience();
    }

    // ── Movimiento ───────────────────────────────────────────────────────────
    private void MoveToSeat()
    {
        if (seatTarget == null)
        {
            isMoving = false;
            return;
        }

        Vector3 target   = new Vector3(seatTarget.position.x, transform.position.y, transform.position.z);
        Vector3 direction = target - transform.position;
        float   distance  = direction.magnitude;

        if (distance <= arrivalThreshold)
        {
            // Llegó al asiento
            transform.position = target;
            isMoving  = false;
            isSeated  = true;
            timerActive = true;

            Debug.Log($"[{gameObject.name}] Llegó a su asiento — Pide: {assignedDrink?.loreTitle}");
            onArrivedAtSeat.Invoke(this);
        }
        else
        {
            transform.position += direction.normalized * moveSpeed * Time.deltaTime;
        }
    }

    // ── Paciencia ────────────────────────────────────────────────────────────
    private void UpdatePatience()
    {
        currentPatience -= Time.deltaTime;

        if (currentPatience <= 0f)
        {
            currentPatience = 0f;
            OnPatienceExpired();
        }
    }

    private void OnPatienceExpired()
    {
        timerActive = false;
        Debug.Log($"[{gameObject.name}] Se fue sin ser atendido.");
        onPatientceExpired.Invoke(this);
        gameObject.SetActive(false);
    }

    // ── IInteractable ────────────────────────────────────────────────────────
    public void OnEnterRange()
    {
        if (!isSeated) return;

        if (assignedDrink != null)
            MixingSystem.Instance.SetActiveDrink(assignedDrink);

        Debug.Log($"[{gameObject.name}] Pulsa E para servir '{assignedDrink?.loreTitle}'");
    }

    public void OnExitRange()
    {
        // no hacemos nada al salir
    }

    public void OnInteract(PlayerController player)
    {
        if (!isSeated)
        {
            Debug.Log($"[{gameObject.name}] El cliente aún no llegó a su asiento.");
            return;
        }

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

        MixingSystem.DrinkResult result = MixingSystem.Instance.TryServe();
        HandleResult(result);
    }

    // ── Resultado ────────────────────────────────────────────────────────────
    private void HandleResult(MixingSystem.DrinkResult result)
    {
        switch (result)
        {
            case MixingSystem.DrinkResult.Correct:
                isServed    = true;
                timerActive = false;
                Debug.Log($"[{gameObject.name}] ✓ Trago correcto — +{assignedDrink.basePrice + assignedDrink.tipAmount} monedas");
                onServedCorrectly.Invoke(this);
                break;

            case MixingSystem.DrinkResult.WrongOrder:
                Debug.Log($"[{gameObject.name}] ✗ Orden incorrecto.");
                MixingSystem.Instance.ClearIngredients();
                onServedWrong.Invoke(this);
                break;

            case MixingSystem.DrinkResult.WrongIngredient:
                Debug.Log($"[{gameObject.name}] ✗ Ingrediente incorrecto.");
                MixingSystem.Instance.ClearIngredients();
                onServedWrong.Invoke(this);
                break;

            case MixingSystem.DrinkResult.Incomplete:
                Debug.Log($"[{gameObject.name}] ✗ Faltan ingredientes — " +
                          $"{MixingSystem.Instance.GetCurrentIngredients().Count}/{assignedDrink.ingredients.Count}");
                break;

            case MixingSystem.DrinkResult.NoDrinkSet:
                Debug.LogWarning("[MixingSystem] No hay pedido activo.");
                break;
        }
    }

    // ── API pública ──────────────────────────────────────────────────────────

    /// <summary>Asigna el asiento e inicia el movimiento — llamado por TurnManager.</summary>
    public void AssignSeatAndMove(Transform seat)
    {
        seatTarget = seat;
        isMoving   = true;
    }

    public void SetDrink(DrinkData d)       => assignedDrink = d;
    public void ActivateTimer()             => timerActive = true;
    public DrinkData GetAssignedDrink()     => assignedDrink;
    public float     GetPatienceRatio()     => currentPatience / maxPatience;
    public bool      IsServed()             => isServed;
    public bool      IsSeated()             => isSeated;
}