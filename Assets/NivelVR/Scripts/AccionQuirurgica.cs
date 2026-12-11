// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.Serialization;

// Este componente solo etiqueta el objeto; el controlador del nivel interpreta el tipo.
//Etiqueta física que identifica una acción
public sealed class AccionQuirurgica : MonoBehaviour
{
    // Ejemplos: "bisturi", "gasa", "oxigeno" o "desfibrilador".
    [FormerlySerializedAs("tipo")]
    [SerializeField] string identificador;

    // encapsulado y serializado de forma segura para las escenas existentes.
    public string tipo
    {
        get => identificador;
        set => identificador = value;
    }

    public string Tipo => identificador;
}
