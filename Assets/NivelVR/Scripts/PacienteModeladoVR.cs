using UnityEngine;

// Identifica el modelo importado y sus piezas separables en la escena.
public sealed class PacienteModeladoVR : MonoBehaviour
{
    public Transform cubierta;
    public Transform objetivoCuello;
    [HideInInspector] public int revisionImportacion;
}
