using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Controla el turno nocturno — duración, spawn de clientes y estado del turno.
/// </summary>
public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    [Header("Configuración del turno")]
    [SerializeField] private float turnDuration       = 120f; // segundos por turno
    [SerializeField] private float turnReductionPerNight = 5f; // segundos que se restan cada noche
    [SerializeField] private float minTurnDuration    = 45f;  // mínimo de tiempo por turno

    [Header("Spawn de clientes")]
    [SerializeField] private GameObject customerPrefab;
    [SerializeField] private Transform  spawnPoint;           // punto de entrada único
    [SerializeField] private Transform[] seatPoints;          // asientos disponibles
    [SerializeField] private int maxCustomersAtOnce   = 2;    // máximo de clientes simultáneos
    [SerializeField] private float spawnInterval      = 10f;  // segundos entre spawns
    [SerializeField] private List<DrinkData> availableDrinks; // tragos disponibles esta noche

    [Header("Eventos")]
    public UnityEvent         onTurnStarted;
    public UnityEvent         onTurnEnded;
    public UnityEvent<int>    onNightChanged;      // noche actual
    public UnityEvent<float>  onTimerUpdated;      // 0-1 para la UI
    public UnityEvent<int>    onCoinsEarned;       // monedas ganadas al servir

    // ── Estado ───────────────────────────────────────────────────────────────
    private int   currentNight    = 1;
    private float currentTime;
    private float currentTurnDuration;
    private bool  isTurnActive    = false;
    private int   totalCoins      = 0;
    private int   coinsThisTurn   = 0;

    private List<CustomerController> activeCustomers = new List<CustomerController>();
    private Coroutine spawnCoroutine;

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

    private void Update()
    {
        // Tecla temporal para probar — quitar antes de la build final
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.tKey.wasPressedThisFrame && !isTurnActive)
            StartTurn();

        if (!isTurnActive) return;

        currentTime -= Time.deltaTime;
        onTimerUpdated.Invoke(currentTime / currentTurnDuration); // 0-1

        if (currentTime <= 0f)
            EndTurn();
    }

    // ── API pública ──────────────────────────────────────────────────────────

    /// <summary>Inicia el turno nocturno.</summary>
    public void StartTurn()
    {
        if (isTurnActive) return;

        // Calcular duración de esta noche
        currentTurnDuration = Mathf.Max(
            minTurnDuration,
            turnDuration - (turnReductionPerNight * (currentNight - 1))
        );

        currentTime    = currentTurnDuration;
        coinsThisTurn  = 0;
        isTurnActive   = true;

        Debug.Log($"[TurnManager] Noche {currentNight} — Duración: {currentTurnDuration}s");

        onTurnStarted.Invoke();
        onNightChanged.Invoke(currentNight);

        spawnCoroutine = StartCoroutine(SpawnRoutine());
    }

    /// <summary>Termina el turno nocturno.</summary>
    public void EndTurn()
    {
        if (!isTurnActive) return;

        isTurnActive = false;

        if (spawnCoroutine != null)
            StopCoroutine(spawnCoroutine);

        // Desactivar clientes que quedaron sin atender
        foreach (CustomerController customer in activeCustomers)
        {
            if (customer != null && !customer.IsServed())
                customer.gameObject.SetActive(false);
        }
        activeCustomers.Clear();

        totalCoins += coinsThisTurn;

        Debug.Log($"[TurnManager] Turno terminado — Monedas esta noche: {coinsThisTurn} | Total: {totalCoins}");

        onTurnEnded.Invoke();
        currentNight++;
    }

    /// <summary>Registra monedas ganadas al servir un trago.</summary>
    public void AddCoins(int amount)
    {
        coinsThisTurn += amount;
        totalCoins    += amount;
        onCoinsEarned.Invoke(amount);
        Debug.Log($"[TurnManager] +{amount} monedas | Esta noche: {coinsThisTurn} | Total: {totalCoins}");
    }

    // ── Spawn ────────────────────────────────────────────────────────────────
    private IEnumerator SpawnRoutine()
    {
        // Primer cliente aparece inmediatamente
        TrySpawnCustomer();

        while (isTurnActive)
        {
            yield return new WaitForSeconds(spawnInterval);

            if (isTurnActive)
                TrySpawnCustomer();
        }
    }

    private void TrySpawnCustomer()
    {
        // Limpiar clientes inactivos de la lista
        activeCustomers.RemoveAll(c => c == null || !c.gameObject.activeSelf);

        if (activeCustomers.Count >= maxCustomersAtOnce)
        {
            Debug.Log("[TurnManager] Barra llena — esperando para spawnear.");
            return;
        }

        if (customerPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning("[TurnManager] Falta customerPrefab o spawnPoint.");
            return;
        }

        if (availableDrinks == null || availableDrinks.Count == 0)
        {
            Debug.LogWarning("[TurnManager] No hay tragos disponibles para asignar.");
            return;
        }

        // Buscar asiento libre
        Transform freeSeat = GetFreeSeat();
        if (freeSeat == null)
        {
            Debug.Log("[TurnManager] No hay asientos libres.");
            return;
        }

        // Spawnear cliente en el punto de entrada
        GameObject customerGO = Instantiate(customerPrefab, spawnPoint.position, Quaternion.identity);
        CustomerController customer = customerGO.GetComponent<CustomerController>();

        if (customer == null)
        {
            Debug.LogError("[TurnManager] El prefab no tiene CustomerController.");
            Destroy(customerGO);
            return;
        }

        // Asignar trago aleatorio y enviar al asiento
        DrinkData randomDrink = availableDrinks[Random.Range(0, availableDrinks.Count)];
        customer.SetDrink(randomDrink);
        customer.AssignSeatAndMove(freeSeat);

        // Suscribirse a los eventos del cliente
        customer.onServedCorrectly.AddListener(OnCustomerServed);
        customer.onPatientceExpired.AddListener(OnCustomerLeft);

        activeCustomers.Add(customer);

        Debug.Log($"[TurnManager] Cliente spawneado — Pide: {randomDrink.loreTitle} — Asiento: {freeSeat.name}");
    }

    private Transform GetFreeSeat()
    {
        // Buscar un asiento que no tenga cliente asignado
        foreach (Transform seat in seatPoints)
        {
            bool occupied = false;
            foreach (CustomerController c in activeCustomers)
            {
                if (c != null && Vector3.Distance(c.transform.position, seat.position) < 0.5f)
                {
                    occupied = true;
                    break;
                }
            }
            if (!occupied) return seat;
        }
        return null;
    }

    // ── Callbacks de clientes ────────────────────────────────────────────────
    private void OnCustomerServed(CustomerController customer)
    {
        DrinkData drink = customer.GetAssignedDrink();
        if (drink != null)
            AddCoins(drink.basePrice + drink.tipAmount);

        activeCustomers.Remove(customer);

        // Destruir el cliente después de un momento
        StartCoroutine(DestroyAfterDelay(customer.gameObject, 1f));
    }

    private void OnCustomerLeft(CustomerController customer)
    {
        activeCustomers.Remove(customer);
        Debug.Log("[TurnManager] Un alma se fue sin ser atendida.");
    }

    private IEnumerator DestroyAfterDelay(GameObject go, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (go != null) Destroy(go);
    }

    // ── Getters ──────────────────────────────────────────────────────────────
    public int   CurrentNight        => currentNight;
    public int   TotalCoins          => totalCoins;
    public int   CoinsThisTurn       => coinsThisTurn;
    public float TimeRatio           => currentTime / currentTurnDuration;
    public bool  IsTurnActive        => isTurnActive;
}