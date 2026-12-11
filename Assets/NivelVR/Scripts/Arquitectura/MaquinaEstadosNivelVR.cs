// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
/// <summary>
/// Estado inmutable que representa la fase actual de un nivel.
/// </summary>
public sealed class EstadoNivelVR
{
    public int Numero { get; }
    public string Descripcion { get; }

    // Devuelve si el objeto o estado satisface la condición indicada. (EstadoNivelVR).
public EstadoNivelVR(int numero, string descripcion)
    {
        Numero = numero;
        Descripcion = descripcion ?? string.Empty;
    }
}

/// <summary>
/// Máquina de estados sencilla para centralizar la transición de fases.
/// La lógica específica de cada nivel permanece en su controlador, mientras que
/// el estado deja de estar representado únicamente por enteros dispersos.
/// </summary>
public sealed class MaquinaEstadosNivelVR
{
    public EstadoNivelVR Actual { get; private set; }

    // Sustituye el valor o estado actual. (Cambiar).
public void Cambiar(int numero, string descripcion)
    {
        Actual = new EstadoNivelVR(numero, descripcion);
    }
}
