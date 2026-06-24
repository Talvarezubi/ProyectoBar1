using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Controla el movimiento lateral del barman en un entorno 3D con sprites (2.5D).
/// Usa el New Input System y Rigidbody 3D bloqueando Y y Z.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float minX = -8f;
    [SerializeField] private float maxX =  8f;

    [Header("Proximidad")]
    [SerializeField] private float interactRadius = 1.2f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Eventos")]
    public UnityEvent<IInteractable> onEnterRange;
    public UnityEvent<IInteractable> onExitRange;
    public UnityEvent<IInteractable> onInteract;

    // ── Referencias ──────────────────────────────────────────────────────────
    private Rigidbody rb;
    private Animator animator;
    private IInteractable currentTarget;

    // ── Input System ─────────────────────────────────────────────────────────
    private PlayerInputActions inputActions;
    private float horizontalInput;
    private bool  isMoving;
    private bool  isFrozen;

    // ── Unity lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        rb       = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

        rb.useGravity  = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY
                       | RigidbodyConstraints.FreezePositionZ
                       | RigidbodyConstraints.FreezeRotation;

        // Inicializar Input Actions
        inputActions = new PlayerInputActions();
    }

    private void OnEnable()
    {
        inputActions.Player.Enable();
        inputActions.Player.Interact.performed += OnInteractPerformed;
    }

    private void OnDisable()
    {
        inputActions.Player.Interact.performed -= OnInteractPerformed;
        inputActions.Player.Disable();
    }

    private void Update()
    {
        if (isFrozen) return;

        ReadInput();
        ScanProximity();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        if (isFrozen) return;
        Move();
    }

    // ── Input ────────────────────────────────────────────────────────────────
    private void ReadInput()
    {
        // Leemos el Vector2 del action Move y usamos solo el eje X
        Vector2 input = inputActions.Player.Move.ReadValue<Vector2>();
        horizontalInput = input.x;
        isMoving = Mathf.Abs(horizontalInput) > 0.01f;
    }

    // Callback del New Input System — se llama al presionar E o Space
    private void OnInteractPerformed(InputAction.CallbackContext context)
    {
        if (isFrozen) return;
        if (currentTarget != null)
            Interact(currentTarget);
    }

    // ── Movimiento ───────────────────────────────────────────────────────────
    private void Move()
    {
        float targetX = rb.position.x + horizontalInput * moveSpeed * Time.fixedDeltaTime;
        targetX = Mathf.Clamp(targetX, minX, maxX);
        rb.MovePosition(new Vector3(targetX, rb.position.y, rb.position.z));
    }

    // ── Proximidad ───────────────────────────────────────────────────────────
    private void ScanProximity()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, interactRadius, interactableLayer, QueryTriggerInteraction.Collide);
       

        IInteractable closest     = null;
        float         closestDist = float.MaxValue;

        foreach (Collider hit in hits)
        {
            IInteractable interactable = hit.GetComponent<IInteractable>();
            if (interactable == null) continue;

            float dist = Vector3.Distance(transform.position, hit.transform.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                closest     = interactable;
            }
        }

        if (closest != currentTarget)
        {
            if (currentTarget != null)
            {
                currentTarget.OnExitRange();
                onExitRange.Invoke(currentTarget);
            }

            currentTarget = closest;

            if (currentTarget != null)
            {
                currentTarget.OnEnterRange();
                onEnterRange.Invoke(currentTarget);
            }
        }
    }

    private void Interact(IInteractable target)
    {
        target.OnInteract(this);
        onInteract.Invoke(target);
    }

    // ── Animaciones ──────────────────────────────────────────────────────────
    private void UpdateAnimator()
    {
        if (animator == null) return;

        animator.SetBool("IsMoving", isMoving);
        animator.SetFloat("Direction", horizontalInput);
    }

    // ── API pública ──────────────────────────────────────────────────────────
    public void SetFrozen(bool frozen) => isFrozen = frozen;
    public IInteractable GetCurrentTarget() => currentTarget;
    public bool IsMoving => isMoving;

    // ── Gizmos ───────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = currentTarget != null ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(minX, -10f, 0f), new Vector3(minX, 10f, 0f));
        Gizmos.DrawLine(new Vector3(maxX, -10f, 0f), new Vector3(maxX, 10f, 0f));
    }
}