// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.Serialization;

// Identifica el modelo importado y sus piezas separables en la escena.
public sealed class PacienteModeladoVR : MonoBehaviour
{
    [FormerlySerializedAs("cubierta")]
    [SerializeField] Transform cubiertaSerializada;
    [FormerlySerializedAs("objetivoCuello")]
    [SerializeField] Transform objetivoCuelloSerializado;
    [FormerlySerializedAs("revisionImportacion")]
    [SerializeField, HideInInspector] int revisionImportacionSerializada;

    public Transform cubierta
    {
        get => cubiertaSerializada;
        set => cubiertaSerializada = value;
    }

    public Transform objetivoCuello
    {
        get => objetivoCuelloSerializado;
        set => objetivoCuelloSerializado = value;
    }

    public int revisionImportacion
    {
        get => revisionImportacionSerializada;
        set => revisionImportacionSerializada = value;
    }

    public Transform Cubierta => cubiertaSerializada;
    public Transform ObjetivoCuello => objetivoCuelloSerializado;
    public int RevisionImportacion => revisionImportacionSerializada;
}
