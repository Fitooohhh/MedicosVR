// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;

/// <summary>
/// Servicio de dominio para las interacciones físicas del jugador. La clase
/// conoce el contrato IInteractuableVR, no una implementación concreta del
/// objeto, y por ello puede reutilizarse en todos los niveles.
/// </summary>
public sealed class ServicioInteraccionVR
{
    // Adjunta un objeto a la mano para permitir manipularlo. (Tomar).
public bool Tomar(Transform objeto, Rigidbody mano)
    {
        if (!objeto || !mano || !mano.gameObject.activeInHierarchy) return false;
        foreach (var componente in objeto.GetComponentsInParent<MonoBehaviour>(true))
        {
            if (!(componente is IInteractuableVR interactuable)) continue;
            return interactuable.EstaDisponible && interactuable.Agarrar(mano, mano.position);
        }
        return false;
    }

    // Adjunta un objeto a la mano para permitir manipularlo. (Tomar).
public bool Tomar(IInteractuableVR interactuable, Rigidbody mano)
    {
        if (interactuable == null || !mano) return false;
        return interactuable.EstaDisponible && interactuable.Agarrar(mano, mano.position);
    }

    // Libera el objeto manipulado y restaura su comportamiento físico. (Soltar).
public void Soltar(IInteractuableVR interactuable)
    {
        if (interactuable != null) interactuable.Soltar();
    }
}
