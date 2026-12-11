// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;

/// <summary>
/// Abstracción común para los niveles del juego. Unity sigue gestionando el ciclo
/// de vida mediante MonoBehaviour, mientras que los servicios del nivel se
/// encapsulan y se exponen a las clases derivadas mediante composición.
/// </summary>
public abstract class NivelVRBase : MonoBehaviour
{
    protected IRepositorioEscenaVR Escena { get; private set; }
    protected MaquinaEstadosNivelVR Estados { get; private set; }
    protected ServicioInteraccionVR Interacciones { get; private set; }

    // Crea o valida dependencias al activar el componente. (Awake).
protected virtual void Awake()
    {
        Escena = new RepositorioEscenaVR();
        Estados = new MaquinaEstadosNivelVR();
        Interacciones = new ServicioInteraccionVR();
    }

    // Localiza un objeto o componente. (BuscarObjetoEscena).
protected Transform BuscarObjetoEscena(string nombre)
    {
        return Escena.BuscarTransform(nombre);
    }

    protected T BuscarComponenteEscena<T>(string nombre) where T : Component
    {
        return Escena.BuscarComponente<T>(nombre);
    }

    // Registra el componente o evento para su uso posterior. (RegistrarEstado).
protected void RegistrarEstado(int numero, string descripcion)
    {
        Estados.Cambiar(numero, descripcion);
    }
}
