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
        VerificarCamilla("Camilla_del_nivel_3");
        var panel = Buscar("Panel_alerta_contaminacion");
        var sucios = new[] { Buscar("Bisturi_contaminado"), Buscar("Tijeras_contaminadas"), Buscar("Pinza_contaminada") };
        var contenedor = Buscar("Contenedor_instrumentos_usados");
        var pano = Buscar("Pano_quirurgico");
        var bandeja = Buscar("Bandeja_organizadora");
        var origenContaminado = sucios[0].transform.position;
        Pulsar(Buscar("Selector_reto_nivel_3"));
        Pulsar(panel); Fase(1); yield return null;
        if (Vector3.Distance(origenContaminado, sucios[0].transform.position) < .1f)
            throw new InvalidOperationException("El reto debe cambiar la posición del instrumental contaminado.");
        foreach (var objeto in sucios)
        {
            Llamar("Interactuar", Apuntar(objeto));
            yield return null;
        }
        Fase(2);
        Pulsar(contenedor);
        Fase(3);
        var posicionInicial = sucios[0].transform.position;
        Llamar("Agarrar", Apuntar(sucios[0]));
        Llamar("Soltar", Hacia(panel.transform.position), false);
        if (Leer<GameObject>("enMano") || !sucios[0].activeInHierarchy ||
            Vector3.Distance(sucios[0].transform.position, posicionInicial) > .001f)
            throw new InvalidOperationException("Soltar fuera del contenedor debe devolver el instrumento a su sitio.");
        foreach (var objeto in sucios) { Mover(objeto, contenedor); yield return null; }
        Fase(4);
        if (!pano.activeInHierarchy) throw new InvalidOperationException("El paño usado no está visible al iniciar la fase 5.");
        Mover(pano, contenedor); Fase(5); yield return null;
        var superficie = bandeja.GetComponent<Collider>().bounds;
        var centro = superficie.center;
        centro.y = superficie.max.y;
        Llamar("LimpiarBandeja", Hacia(centro), false, 1f);
        if (Array.Exists(Leer<float[]>("limpieza"), tiempo => tiempo > 0f))
            throw new InvalidOperationException("La bandeja avanza sin mantener pulsado.");
        for (int i = 0; i < 3; i++)
        {
            var punto = centro;
            punto.x = Mathf.Lerp(superficie.min.x, superficie.max.x, (i + .5f) / 3f);
            Llamar("LimpiarBandeja", Hacia(punto), true, .5f);
            if (i == 0) Llamar("LimpiarBandeja", Hacia(punto), true, 1f);
            if (i < 2 && Leer<int>("fase") != 5)
                throw new InvalidOperationException("La limpieza terminó antes de cubrir las tres zonas.");
            yield return null;
        }
        Fase(6);
        pano = Buscar("Pano_quirurgico_limpio");
        var limpios = new[] { "Bisturi_limpio", "Tijeras_limpias", "Pinza_limpia" };
        var soportes = new[] { "Soporte_Bisturi", "Soporte_Tijeras_Quirurgicas", "Soporte_Pinza_Hemostatica" };
        for (int i = 0; i < limpios.Length; i++)
        {
            var instrumento = Buscar(limpios[i]);
            var soporte = Buscar(soportes[i]);
            if (i == 0)
            {
                Vector3 origen = instrumento.transform.position;
                Llamar("Agarrar", Apuntar(instrumento));
                Llamar("Soltar", Hacia(panel.transform.position), false);
                if (Leer<GameObject>("enMano") || Vector3.Distance(instrumento.transform.position, origen) > .001f)
                    throw new InvalidOperationException("Un instrumento limpio fuera de su soporte debe volver al carrito.");
                Llamar("Agarrar", Apuntar(instrumento));
                var jugador = Leer<Transform>("jugador");
                Vector3 antes = jugador.position;
                Llamar("MoverJugador", Vector2.down, null, .16f);
                if (Vector3.Distance(antes, jugador.position) < .05f || Leer<GameObject>("enMano") != instrumento)
                    throw new InvalidOperationException("El jugador no puede caminar con el bisturí en la mano.");
                Debug.Log("[Prueba Nivel 3] Movimiento comprobado con el bisturí en mano.");
                Llamar("Soltar", Hacia(soporte.GetComponent<Collider>().bounds.center), false);
            }
            else Mover(instrumento, soporte);
            yield return null;
        }
        Fase(7); Pulsar(pano); Fase(8); yield return null;
        Mover(Buscar("Etiquetas_correspondientes"), pano); Fase(9); yield return null;
        Pulsar(panel); Fase(10);
        // Espera más que el antiguo avance automático para comprobar el cierre.
        for (int i = 0; i < 8; i++) yield return null;
        if (SceneManager.GetActiveScene().name != "Nivel_3_Preparacion")
            throw new InvalidOperationException("El Nivel 3 salió antes de pulsar Continuar.");
        Pulsar(Buscar("Boton_continuar_nivel_3"));
        for (int i = 0; i < 20 && SceneManager.GetActiveScene().name != "Nivel_4_Recuperacion"; i++)
            yield return null;
        if (SceneManager.GetActiveScene().name != "Nivel_4_Recuperacion")
            throw new InvalidOperationException("El Nivel 4 no cargó.");
        Debug.Log("[Prueba Nivel 3] 10/10 completadas. Nivel 4 cargado.");
    }

    static void VerificarCamilla(string nombre)
    {
        var paciente = Buscar("Modelo_paciente_integrado");
        var camilla = Buscar(nombre);
        var colchon = Array.Find(camilla.GetComponentsInChildren<MeshRenderer>(),
            render => render.name == "Colchon_segmentado");
        if (!colchon) throw new InvalidOperationException("Falta el colchón de la camilla.");

        float basePaciente = float.PositiveInfinity;
        foreach (var render in paciente.GetComponentsInChildren<Renderer>())
            if (render.enabled) basePaciente = Mathf.Min(basePaciente, render.bounds.min.y);
        float separacion = basePaciente - colchon.bounds.max.y;
        if (Mathf.Abs(separacion) > .02f)
            throw new InvalidOperationException($"El paciente no está apoyado. Separación: {separacion:F3} m.");
        Debug.Log($"[Prueba Nivel 3] Contacto del paciente con {nombre}: {separacion:F3} m.");
    }

    static GameObject Buscar(string nombre) => GameObject.Find(nombre)
        ?? throw new InvalidOperationException("Falta " + nombre);

    static Ray Hacia(Vector3 punto)
    {
        var origen = Camera.main.transform.position;
        return new Ray(origen, (punto - origen).normalized);
    }

    static Ray Apuntar(GameObject objeto, GameObject resultado = null)
    {
        Physics.SyncTransforms();
        var caja = objeto.GetComponent<Collider>().bounds;
        foreach (float x in new[] { 0f, -.75f, .75f })
        foreach (float y in new[] { 0f, .8f, -.8f })
        foreach (float z in new[] { 0f, -.8f, .8f })
        {
            var ray = Hacia(caja.center + Vector3.Scale(caja.extents, new Vector3(x, y, z)));
            if ((GameObject)Llamar("LanzarRayo", ray) == (resultado ? resultado : objeto)) return ray;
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
