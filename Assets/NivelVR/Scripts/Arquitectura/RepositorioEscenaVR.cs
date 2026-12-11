// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;

public interface IRepositorioEscenaVR
{
    Transform BuscarTransform(string nombre);
    T BuscarComponente<T>(string nombre) where T : Component;
    T BuscarEnPadres<T>(GameObject objeto) where T : Component;
}

/// <summary>
/// Abstracción de acceso a objetos de la escena. Los controladores de nivel no
/// necesitan conocer cómo se localizan los objetos, lo que reduce su acoplamiento.
/// </summary>
public sealed class RepositorioEscenaVR : IRepositorioEscenaVR
{
    // Localiza un objeto o componente. (BuscarTransform).
public Transform BuscarTransform(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return null;
        var objeto = GameObject.Find(nombre);
        return objeto ? objeto.transform : null;
    }

    public T BuscarComponente<T>(string nombre) where T : Component
    {
        var transform = BuscarTransform(nombre);
        return transform ? transform.GetComponent<T>() : null;
    }

    public T BuscarEnPadres<T>(GameObject objeto) where T : Component
    {
        return objeto ? objeto.GetComponentInParent<T>() : null;
    }
}
