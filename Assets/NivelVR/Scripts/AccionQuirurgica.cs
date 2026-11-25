using UnityEngine;

// Este componente solo etiqueta el objeto; el controlador del nivel interpreta el tipo.
//Etiqueta física que identifica una acción
public sealed class AccionQuirurgica : MonoBehaviour
{
    // Ejemplos: "bisturi", "gasa", "oxigeno" o "desfibrilador".
    public string tipo;
}
