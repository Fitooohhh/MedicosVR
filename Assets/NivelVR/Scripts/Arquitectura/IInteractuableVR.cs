// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;

/// <summary>
/// Contrato común para cualquier objeto que pueda ser manipulado por una mano VR.
/// La interacción se expresa mediante comportamiento, no mediante comprobaciones
/// directas de la implementación concreta del objeto.
/// </summary>
public interface IInteractuableVR
{
    string Identificador { get; }
    bool EstaDisponible { get; }
    bool Agarrar(Rigidbody mano, Vector3 puntoDeAgarre);
    void Soltar();
}
