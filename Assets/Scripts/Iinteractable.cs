/// <summary>
/// Interfaz que deben implementar todos los objetos con los que
/// el barman puede interactuar: ingredientes, clientes, estación de mezcla.
/// </summary>
public interface IInteractable
{
    /// <summary>El barman entró en el radio de interacción.</summary>
    void OnEnterRange();

    /// <summary>El barman salió del radio de interacción.</summary>
    void OnExitRange();

    /// <summary>El barman presionó el botón de interacción estando en rango.</summary>
    void OnInteract(PlayerController player);
}