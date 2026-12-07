using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
static class PruebaNivel4
{
    const string Escena = "Nivel_4_Recuperacion";
    const string Pendiente = "MedicosVR.PruebaNivel4.Batch";
    const BindingFlags Privado = BindingFlags.NonPublic | BindingFlags.Instance;

    static PruebaNivel4()
    {
        if (SessionState.GetBool(Pendiente, false))
            EditorApplication.update += EjecutarEnBatch;
    }

    public static void Batch()
    {
        SessionState.SetBool(Pendiente, true);
        EditorSceneManager.OpenScene("Assets/NivelVR/Escenas/" + Escena + ".unity");
        EditorApplication.update -= EjecutarEnBatch;
        EditorApplication.update += EjecutarEnBatch;
        EditorApplication.EnterPlaymode();
    }

    static void EjecutarEnBatch()
    {
        if (!EditorApplication.isPlaying || Time.frameCount < 5) return;
        EditorApplication.update -= EjecutarEnBatch;
        SessionState.EraseBool(Pendiente);
        try
        {
            Ejecutar();
            EditorApplication.update += VerificarSalida;
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static void VerificarSalida()
    {
        if (SceneManager.GetActiveScene().name == Escena && Time.frameCount < 120) return;
        EditorApplication.update -= VerificarSalida;
        bool correcto = SceneManager.GetActiveScene().name == "Nivel_5_Estabilizacion";
        if (!correcto) Debug.LogError("Nivel 4: Continuar no cargó el nivel 5.");
        else Debug.Log("Nivel 4: Continuar cargó el nivel 5.");
        EditorApplication.Exit(correcto ? 0 : 1);
    }

    [MenuItem("Medicos VR/Probar Nivel 4 completo")]
    static void Ejecutar()
    {
        var nivel = Object.FindObjectOfType<ControlRecuperacionNivel4>();
        if (!EditorApplication.isPlaying || !nivel)
            throw new InvalidOperationException("Abre Nivel_4_Recuperacion en Play.");
        var fuentes = Leer<Collider[]>(nivel, "fuentes");
        var destinos = Leer<Collider[]>(nivel, "destinos");
        var mirar = Camera.main.transform.position;
        var sala = Leer<Transform>(nivel, "sala");
        int triangulos = 0;
        foreach (var filtro in sala.GetComponentsInChildren<MeshFilter>())
        {
            if (!filtro.sharedMesh) continue;
            for (int i = 0; i < filtro.sharedMesh.subMeshCount; i++)
                triangulos += (int)filtro.sharedMesh.GetIndexCount(i) / 3;
        }
        var paciente = Leer<Transform>(nivel, "pacienteCompartido");
        var mesa = Leer<Transform>(nivel, "mesaCompartida");
        var cabecera = Leer<Transform>(nivel, "cabecera");
        var colchon = Array.Find(cabecera.GetComponentsInChildren<Renderer>(), r => r.name == "Colchon_segmentado");
        var cabeza = Array.Find(paciente.GetComponentsInChildren<Renderer>(), r => r.name == "Cabeza");
        float alturaInicial = cabeza.bounds.center.y;
        float alturaPaciente = float.PositiveInfinity;
        foreach (var pieza in paciente.GetComponentsInChildren<Renderer>())
            if (pieza.enabled) alturaPaciente = Mathf.Min(alturaPaciente, pieza.bounds.min.y);
        if (!mesa.gameObject.activeInHierarchy || Mathf.Abs(alturaPaciente - colchon.bounds.max.y) > .02f)
            throw new InvalidOperationException("El paciente compartido debe estar apoyado sobre el colchón.");
        for (int i = 0; i < destinos.Length; i++)
        {
            Physics.SyncTransforms();
            if (fuentes[i])
            {
                if (i == 7)
                {
                    var ambar = Leer<Collider>(nivel, "medicamentoAmbar");
                    if ((bool)Llamar(nivel, "Tomar", Hacia(mirar, ambar)) || Leer<int>(nivel, "errores") != 2)
                        throw new InvalidOperationException("El medicamento incorrecto no se rechazó.");
                }
                if (!(bool)Llamar(nivel, "Tomar", Hacia(mirar, fuentes[i])))
                    throw new InvalidOperationException($"No se pudo tomar el objeto de la fase {i + 1}.");
                if (i == 3)
                {
                    Llamar(nivel, "Soltar", new Ray(mirar, Vector3.up));
                    if (Leer<int>(nivel, "fase") != i || !fuentes[i].enabled ||
                        !(bool)Llamar(nivel, "Tomar", Hacia(mirar, fuentes[i])))
                        throw new InvalidOperationException("La mascarilla no regresó tras soltar fuera.");
                }
                Llamar(nivel, "Soltar", Hacia(mirar, destinos[i]));
            }
            else
            {
                var ray = Hacia(mirar, destinos[i]);
                Llamar(nivel, "Activar", ray);
                if (i == 4)
                {
                    if (Leer<int>(nivel, "fase") != i)
                        throw new InvalidOperationException("El flujo avanzó en el primer ajuste.");
                    Llamar(nivel, "Activar", ray);
                }
            }
            if (Leer<int>(nivel, "fase") != i + 1)
                throw new InvalidOperationException($"La fase {i + 1} no avanzó. " +
                    $"Impacto hacia {destinos[i].name}: {Impacto(mirar, destinos[i])}.");
            if (i == 2 && cabeza.bounds.center.y <= alturaInicial + .08f)
                throw new InvalidOperationException("La cabecera no levantó la cabeza del paciente.");
        }
        string informe = Leer<TextMesh>(nivel, "texto").text;
        if (!informe.Contains("10/10") || !informe.Contains("corregir: 2"))
            throw new InvalidOperationException("El informe no refleja el recorrido.");
        Debug.Log($"Nivel 4: 10/10 fases, dos errores recuperables e informe final. Mallas de sala: {triangulos} triángulos.");
        Physics.SyncTransforms();
        Llamar(nivel, "Activar", Hacia(mirar, Leer<Collider>(nivel, "continuar")));
    }

    static Ray Hacia(Vector3 origen, Collider collider) => new Ray(origen, collider.bounds.center - origen);
    static string Impacto(Vector3 origen, Collider destino) =>
        Physics.Raycast(Hacia(origen, destino), out RaycastHit hit, 5f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide) ? hit.collider.name : "sin impacto";
    static T Leer<T>(ControlRecuperacionNivel4 nivel, string campo) =>
        (T)nivel.GetType().GetField(campo, Privado).GetValue(nivel);
    static object Llamar(ControlRecuperacionNivel4 nivel, string metodo, Ray ray) =>
        nivel.GetType().GetMethod(metodo, Privado).Invoke(nivel, new object[] { ray });
}
