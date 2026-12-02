using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reproduce las acciones con rayos físicos sin cambiar el estado del nivel directamente.
static class PruebaNivel3
{
    static ControlContaminacionNivel3 nivel;
    static IEnumerator acciones;
    static double siguiente;

    [MenuItem("Medicos VR/Probar Nivel 3 completo %#F8")]
    static void Iniciar()
    {
        nivel = UnityEngine.Object.FindObjectOfType<ControlContaminacionNivel3>();
        if (!EditorApplication.isPlaying || !nivel)
        {
            Debug.LogError("Abre el Nivel 3 en Play antes de iniciar la prueba.");
            return;
        }
        acciones = Recorrido();
        siguiente = 0;
        EditorApplication.update -= Actualizar;
        EditorApplication.update += Actualizar;
    }

    static void Actualizar()
    {
        if (EditorApplication.timeSinceStartup < siguiente) return;
        try
        {
            if (EditorApplication.isPlaying && acciones.MoveNext())
            {
                siguiente = EditorApplication.timeSinceStartup + .35;
                return;
            }
        }
        catch (Exception error)
        {
            Debug.LogError("[Prueba Nivel 3] " + error.GetBaseException().Message);
        }
        EditorApplication.update -= Actualizar;
    }

    static IEnumerator Recorrido()
    {
        var panel = Buscar("Panel_alerta_contaminacion");
        var sucios = new[] { Buscar("Bisturi_contaminado"), Buscar("Tijeras_contaminadas"), Buscar("Pinza_contaminada") };
        var carrito = Buscar("Carrito_instrumental_auxiliar");
        var contenedor = Buscar("Contenedor_instrumentos_usados");
        var pano = Buscar("Pano_quirurgico");
        var bandeja = Buscar("Bandeja_organizadora");
        Pulsar(panel); Fase(1); yield return null;
        foreach (var objeto in sucios) { Pulsar(objeto); yield return null; }
        Fase(2);
        foreach (var objeto in sucios) { Mover(objeto, carrito); yield return null; }
        Fase(3);
        foreach (var objeto in sucios) { Mover(objeto, contenedor); yield return null; }
        Fase(4);
        if (!pano.activeInHierarchy) throw new InvalidOperationException("El paño usado no está visible al iniciar la fase 5.");
        Mover(pano, contenedor); Fase(5); yield return null;
        var superficie = bandeja.GetComponent<Collider>().bounds;
        for (int i = 0; i <= 16; i++)
        {
            var punto = superficie.center;
            punto.x = Mathf.Lerp(superficie.min.x + .05f, superficie.max.x - .05f, i / 16f);
            punto.y = superficie.max.y - .001f;
            Llamar("LimpiarBandeja", Hacia(punto), true);
            if (Leer<int>("fase") == 6) break;
            yield return null;
        }
        Fase(6);
        pano = Buscar("Pano_quirurgico_limpio");
        var limpios = new[] { "Bisturi_limpio", "Tijeras_limpias", "Pinza_limpia" };
        var soportes = new[] { "Soporte_Bisturi", "Soporte_Tijeras_Quirurgicas", "Soporte_Pinza_Hemostatica" };
        for (int i = 0; i < limpios.Length; i++) { Mover(Buscar(limpios[i]), Buscar(soportes[i])); yield return null; }
        Fase(7); Pulsar(pano); Fase(8); yield return null;
        Mover(Buscar("Etiquetas_correspondientes"), pano); Fase(9); yield return null;
        Pulsar(panel); Fase(10);
        for (int i = 0; i < 20 && SceneManager.GetActiveScene().name != "Nivel_4_Recuperacion"; i++)
            yield return null;
        if (SceneManager.GetActiveScene().name != "Nivel_4_Recuperacion")
            throw new InvalidOperationException("El Nivel 4 no cargó.");
        Debug.Log("[Prueba Nivel 3] 10/10 completadas. Nivel 4 cargado.");
    }

    static GameObject Buscar(string nombre) => GameObject.Find(nombre)
        ?? throw new InvalidOperationException("Falta " + nombre);

    static Ray Hacia(Vector3 punto)
    {
        var origen = Camera.main.transform.position;
        return new Ray(origen, (punto - origen).normalized);
    }

    static Ray Apuntar(GameObject objeto)
    {
        Physics.SyncTransforms();
        var caja = objeto.GetComponent<Collider>().bounds;
        foreach (float x in new[] { 0f, -.75f, .75f })
        foreach (float y in new[] { 0f, .8f, -.8f })
        foreach (float z in new[] { 0f, -.8f, .8f })
        {
            var ray = Hacia(caja.center + Vector3.Scale(caja.extents, new Vector3(x, y, z)));
            if ((GameObject)Llamar("LanzarRayo", ray) == objeto) return ray;
        }
        throw new InvalidOperationException("La fase " + (Leer<int>("fase") + 1) + " no puede alcanzar " + objeto.name);
    }

    static void Pulsar(GameObject objeto) => Llamar("Interactuar", Apuntar(objeto));

    static void Mover(GameObject objeto, GameObject destino)
    {
        Llamar("Agarrar", Apuntar(objeto));
        if (Leer<GameObject>("enMano") != objeto) throw new InvalidOperationException("No se pudo agarrar " + objeto.name);
        Llamar("Soltar", Hacia(destino.GetComponent<Collider>().bounds.center), false);
    }

    static void Fase(int esperada)
    {
        if (Leer<int>("fase") != esperada) throw new InvalidOperationException("No avanzó a " + (esperada + 1));
        Debug.Log("[Prueba Nivel 3] Fases completadas: " + esperada);
    }

    const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Leer<T>(string campo) => (T)typeof(ControlContaminacionNivel3).GetField(campo, Privado).GetValue(nivel);
    static object Llamar(string metodo, params object[] args) =>
        typeof(ControlContaminacionNivel3).GetMethod(metodo, Privado).Invoke(nivel, args);
}
