using System.Collections.Generic;
using UnityEngine;

public sealed partial class ControlRecuperacionNivel4
{
    readonly Collider[] destinos = new Collider[10];
    readonly Collider[] fuentes = new Collider[10];
    readonly Transform[] colocaciones = new Transform[10];
    readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();
    Collider continuar, medicamentoAmbar;
    Transform cabecera, sala, selector;
    GameObject alarma, indicador;
    TextMesh texto, marca, lectura;
    Material oscuro, verde, cian, blanco;

    void CrearSala()
    {
        var escenario = jugador.parent;
        foreach (Transform objeto in escenario)
        {
            string nombre = objeto.name;
            if (objeto == jugador || nombre == "Piso" || nombre == "Techo" ||
                nombre.StartsWith("Pared_") || nombre.StartsWith("Franja_") ||
                nombre.StartsWith("Luz_") && nombre != "Luz_de_alerta" ||
                nombre == "Lampara_de_techo" || nombre.Contains("_de_salida")) continue;
            objeto.gameObject.SetActive(false);
        }
        foreach (GameObject raiz in gameObject.scene.GetRootGameObjects())
        {
            if (raiz != escenario.gameObject && raiz != gameObject && raiz != rayo.gameObject)
                raiz.SetActive(false);
        }
        sala = Punto("Sala_de_recuperacion", escenario, Vector3.zero);
        oscuro = MaterialDe("Petroleo", new Color(.035f, .092f, .116f));
        verde = MaterialDe("Verde clinico", new Color(.10f, .66f, .52f));
        cian = MaterialDe("Azul clinico", new Color(.12f, .48f, .70f));
        blanco = MaterialDe("Marfil", new Color(.83f, .89f, .89f));
        MaterialDe("Acero", new Color(.38f, .52f, .58f));
        MaterialDe("Goma", new Color(.025f, .037f, .044f));
        MaterialDe("Piel", new Color(.67f, .37f, .26f));
        MaterialDe("Ambar", new Color(.91f, .43f, .10f));
        MaterialDe("Coral", new Color(.90f, .16f, .18f));

        var cama = Modelo("Camilla_Base", sala, new Vector3(0, 0, .45f));
        // Los FBX de cabecera y piernas comparten el eje longitudinal y la bisagra.
        var prueba = Modelo("Camilla_Cabecera", cama, new Vector3(0, .78f, .12f));
        bool invertido = prueba.InverseTransformPoint(prueba.GetComponentInChildren<Renderer>().bounds.center).z < 0;
        if (invertido) cama.localRotation = Quaternion.Euler(0, 180, 0);
        cabecera = Punto("Bisagra", sala, new Vector3(0, .78f, .57f));
        prueba.SetParent(cabecera, false);
        prueba.localPosition = Vector3.zero;
        prueba.localRotation = Orientacion(invertido);
        Modelo("Paciente_Torso", cabecera, Vector3.zero, invertido);
        Modelo("Paciente_Piernas", sala, cabecera.position, invertido);
        Caja("Colision_camilla", sala, new Vector3(0, .36f, .45f),
            new Vector3(.73f, .72f, 1.98f), null);

        Modelo("Carro_Auxiliar", sala, new Vector3(-1.06f, 0, .72f));
        Modelo("Monitor", sala, new Vector3(-1.06f, .86f, .72f), invertido);
        lectura = Etiqueta("ALERTA", sala, new Vector3(-1.06f, 1.08f, .617f), .034f);
        lectura.color = new Color(.42f, 1f, .74f);
        alarma = Modelo("Alarma", sala, new Vector3(-1.06f, 1.28f, .72f), invertido).gameObject;
        Etiqueta("ALARMA", alarma.transform, new Vector3(0, .084f, -.075f), .023f);
        Caja("Pulsioximetro", sala, new Vector3(-.88f, .885f, .45f),
            new Vector3(.084f, .043f, .062f), cian).GetComponent<Collider>().enabled = false;
        Caja("Mando_de_cabecera", sala, new Vector3(.37f, .76f, .45f),
            new Vector3(.095f, .12f, .10f), verde).GetComponent<Collider>().enabled = false;

        Modelo("Carro_Auxiliar", sala, new Vector3(1.05f, 0, .15f));
        Modelo("Bandeja", sala, new Vector3(1.05f, .857f, .02f));
        Modelo("Tanque", sala, new Vector3(-.96f, 0, -.15f), invertido);
        selector = Caja("Selector_de_flujo", sala, new Vector3(-.96f, .73f, -.24f),
            new Vector3(.018f, .07f, .022f), verde).transform;
        selector.GetComponent<Collider>().enabled = false;
        Modelo("Soporte_Suero", sala, new Vector3(1.53f, 0, .68f));
        var mascara = Modelo("Mascarilla", sala, new Vector3(.86f, .875f, .31f));
        var electrodos = Modelo("Electrodos", sala, new Vector3(-1.14f, .87f, .48f), invertido);
        var bolsa = Modelo("Bolsa_Suero", sala, new Vector3(1.19f, 1.35f, .45f), invertido);
        var azul = Modelo("Medicamento_Azul", sala, new Vector3(.95f, .878f, 0));
        var ambar = Modelo("Medicamento_Ambar", sala, new Vector3(1.13f, .878f, 0));
        medicamentoAmbar = Area(ambar, Vector3.up * .053f, new Vector3(.085f, .113f, .065f));

        fuentes[3] = Area(mascara, Vector3.up * .023f, new Vector3(.17f, .09f, .14f));
        fuentes[5] = Area(electrodos, Vector3.up * .02f, new Vector3(.22f, .10f, .28f));
        fuentes[6] = Area(bolsa, Vector3.down * .13f, new Vector3(.18f, .26f, .10f));
        fuentes[7] = Area(azul, Vector3.up * .05f, new Vector3(.080f, .13f, .079f));
        colocaciones[3] = Punto("Ajuste_mascarilla", cabecera, new Vector3(0, .335f, .578f));
        colocaciones[5] = Punto("Ajuste_electrodos", cabecera, new Vector3(0, .26f, .26f));
        colocaciones[6] = Punto("Gancho_del_suero", sala, new Vector3(1.35f, 1.83f, .68f));
        colocaciones[7] = Punto("Puerto_de_practica", sala, new Vector3(.48f, .92f, .35f));
        Caja("Puerto_IV", sala, colocaciones[7].position - Vector3.up * .025f,
            new Vector3(.09f, .05f, .08f), cian).GetComponent<Collider>().enabled = false;

        destinos[0] = Objetivo("Alarma_del_monitor", sala, new Vector3(-1.06f, 1.22f, .627f),
            new Vector3(.46f, .31f, .15f));
        destinos[1] = Objetivo("Signos_vitales", sala, new Vector3(-.88f, .897f, .45f),
            new Vector3(.14f, .092f, .12f));
        destinos[2] = Objetivo("Control_de_camilla", sala, new Vector3(.39f, .76f, .45f),
            new Vector3(.14f, .17f, .16f));
        destinos[3] = Area(colocaciones[3], Vector3.zero, new Vector3(.20f, .16f, .16f));
        destinos[4] = Objetivo("Flujo_simulado", sala, new Vector3(-.96f, .73f, -.20f),
            new Vector3(.20f, .17f, .17f));
        destinos[5] = Area(colocaciones[5], Vector3.zero, new Vector3(.24f, .14f, .20f));
        destinos[6] = Area(colocaciones[6], Vector3.zero, new Vector3(.23f, .18f, .19f));
        destinos[7] = Area(colocaciones[7], Vector3.up * .02f, new Vector3(.16f, .14f, .14f));
        destinos[8] = Objetivo("Confirmar_estabilidad", sala, new Vector3(-1.06f, 1.08f, .63f),
            new Vector3(.43f, .30f, .19f));

        Caja("Panel_de_recuperacion", sala, new Vector3(0, 2.10f, 2.19f),
            new Vector3(3.68f, .85f, .075f), oscuro);
        texto = Etiqueta("", sala, new Vector3(0, 2.14f, 2.142f), .064f);
        destinos[9] = BotonSala("VER EVALUACIÓN", new Vector3(0, 1.51f, 2.12f));
        continuar = BotonSala("CONTINUAR", new Vector3(0, 1.51f, 2.12f));
        continuar.gameObject.SetActive(false);

        foreach (var destino in destinos) destino.enabled = false;
        foreach (var fuente in fuentes) if (fuente) fuente.enabled = false;
        destinos[0].enabled = true;
        indicador = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        indicador.name = "Indicador_del_objetivo";
        indicador.transform.SetParent(sala, false);
        indicador.transform.localScale = Vector3.one * .049f;
        indicador.GetComponent<Collider>().enabled = false;
        indicador.GetComponent<Renderer>().sharedMaterial = MaterialDe("Objetivo", new Color(1f, .68f, .13f));
        marca = Etiqueta("", sala, Vector3.zero, .042f);
        ActualizarIndicador();

        rayo.gameObject.SetActive(true);
        rayo.useWorldSpace = true;
        rayo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rayo.positionCount = 2;
        rayo.startWidth = .007f;
        rayo.endWidth = .003f;
        rayo.sharedMaterial = cian;
    }

    void ActualizarIndicador()
    {
        bool traslado = EsTraslado();
        destinos[9].gameObject.SetActive(fase == 9);
        Physics.SyncTransforms();
        Collider objetivo = fase == Fases.Length ? continuar : traslado && !tomado ? fuentes[fase] : destinos[fase];
        Vector3 ubicacion = objetivo.bounds.center + Vector3.up * (objetivo.bounds.extents.y + .045f);
        indicador.transform.position = ubicacion;
        marca.transform.position = ubicacion + Vector3.up * .073f;
        marca.text = traslado ? tomado ? "COLOCA AQUÍ" : "TOMA AQUÍ" : "";
        medicamentoAmbar.enabled = fase == 7 && !tomado;
        if (tomado) MostrarFase();
    }

    void DibujarCable(Vector3 origen, Vector3 destino, Material material)
    {
        var cable = new GameObject("Conexion_simulada").AddComponent<LineRenderer>();
        cable.transform.SetParent(sala, false);
        cable.sharedMaterial = material;
        cable.startWidth = cable.endWidth = .013f;
        cable.positionCount = 3;
        cable.SetPositions(new[] { origen, (origen + destino) * .5f + Vector3.down * .19f, destino });
    }

    Material MaterialDe(string nombre, Color color)
    {
        if (materiales.TryGetValue(nombre, out Material existente)) return existente;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre, color = color };
        materiales.Add(nombre, material);
        return material;
    }

    void OnDestroy()
    {
        foreach (var material in materiales.Values) Destroy(material);
    }

    static Quaternion Orientacion(bool invertir) => Quaternion.Euler(0, invertir ? 180f : 0f, 0);

    Transform Modelo(string nombre, Transform padre, Vector3 posicion, bool invertir = false)
    {
        var asset = Resources.Load<GameObject>("Nivel4/" + nombre);
        var instancia = Instantiate(asset, padre).transform;
        instancia.name = nombre;
        instancia.localPosition = posicion;
        instancia.localRotation = Orientacion(invertir);
        foreach (var renderer in instancia.GetComponentsInChildren<Renderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
                slots[i] = slots[i] && materiales.TryGetValue(slots[i].name, out Material material) ? material : blanco;
            renderer.sharedMaterials = slots;
        }
        return instancia;
    }

    static Transform Punto(string nombre, Transform padre, Vector3 posicion)
    {
        var punto = new GameObject(nombre).transform;
        punto.SetParent(padre, false);
        punto.localPosition = posicion;
        return punto;
    }

    static Collider Area(Transform raiz, Vector3 centro, Vector3 tamano)
    {
        var col = raiz.gameObject.AddComponent<BoxCollider>();
        col.center = centro;
        col.size = tamano;
        col.isTrigger = true;
        return col;
    }

    static Collider Objetivo(string nombre, Transform raiz, Vector3 posicion, Vector3 tamano) =>
        Area(Punto(nombre, raiz, posicion), Vector3.zero, tamano);

    static GameObject Caja(string nombre, Transform padre, Vector3 posicion, Vector3 tamano, Material material)
    {
        var objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = tamano;
        var renderer = objeto.GetComponent<Renderer>();
        if (material) renderer.sharedMaterial = material;
        else renderer.enabled = false;
        return objeto;
    }

    static TextMesh Etiqueta(string contenido, Transform padre, Vector3 posicion, float tamano)
    {
        var texto = Punto("Texto", padre, posicion).gameObject.AddComponent<TextMesh>();
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.fontSize = 64;
        texto.characterSize = tamano * .155f;
        texto.color = Color.white;
        texto.text = contenido;
        var renderer = texto.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return texto;
    }

    Collider BotonSala(string contenido, Vector3 posicion)
    {
        var boton = Caja(contenido, sala, posicion, new Vector3(1.42f, .24f, .08f), verde);
        Etiqueta(contenido, sala, posicion + Vector3.back * .045f, .065f).transform.SetParent(boton.transform, true);
        if (contenido == "VER EVALUACIÓN") boton.SetActive(false);
        return boton.GetComponent<Collider>();
    }
}
