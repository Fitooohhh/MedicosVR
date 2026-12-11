// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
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
    Vector3 salidaOxigeno, salidaMonitor;
    float giroCabecera;
    GameObject alarma, indicador;
    TextMesh texto, marca, lectura;
    Material oscuro, verde, cian, blanco;

    // Construye objetos o elementos de la escena. (CrearSala).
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
            if (raiz != escenario.gameObject && raiz != gameObject && raiz != rayo.gameObject &&
                raiz.transform != mesaCompartida && raiz.transform != pacienteCompartido &&
                raiz.transform != monitorCompartido && raiz.transform != tanqueCompartido)
                raiz.SetActive(false);
        }
        sala = Punto("Sala_de_recuperacion", escenario, Vector3.zero);
        oscuro = MaterialDe("Petroleo", new Color(.035f, .092f, .116f));
        verde = MaterialDe("Verde clinico", new Color(.10f, .66f, .52f));
        cian = MaterialDe("Azul clinico", new Color(.12f, .48f, .70f));
        blanco = MaterialDe("Marfil", new Color(.83f, .89f, .89f));
        AlinearModelos();
        foreach (var modelo in new[] { mesaCompartida, pacienteCompartido, monitorCompartido, tanqueCompartido })
        {
            modelo.SetParent(sala, true);
            foreach (var collider in modelo.GetComponentsInChildren<Collider>()) collider.enabled = false;
        }
        PrepararCamillaCompartida();
        var pantalla = Pieza(monitorCompartido, "Pantalla_de_signos_vitales").bounds;
        salidaMonitor = pantalla.center;
        var frentePantalla = new Vector3(pantalla.center.x, pantalla.center.y,
            Limites(monitorCompartido).min.z - .015f);
        lectura = Etiqueta("ALERTA", sala, frentePantalla - Vector3.up * pantalla.extents.y * .56f, .032f);
        lectura.color = new Color(.42f, 1f, .74f);
        alarma = Prop(alarmaCompartida, "Alarma", frentePantalla + Vector3.up * (pantalla.extents.y + .075f),
            new Vector3(.16f, .09f, .07f), Vector3.zero).gameObject;
        Prop(carritoCompartido, "Carro_izquierdo", new Vector3(-.92f, .425f, .54f),
            new Vector3(.56f, .85f, .42f), Vector3.zero);
        Prop(pulsioximetroCompartido, "Pulsioximetro", new Vector3(-.83f, .885f, .40f),
            new Vector3(.084f, .043f, .062f), Vector3.zero);
        Prop(carritoCompartido, "Carro_derecho", new Vector3(1.05f, .425f, .15f),
            new Vector3(.61f, .85f, .46f), Vector3.zero);
        Prop(bandejaCompartida, "Bandeja", new Vector3(1.05f, .869f, .02f),
            new Vector3(.36f, .04f, .26f), Vector3.zero);
        var regulador = Pieza(tanqueCompartido, "Regulador").bounds;
        salidaOxigeno = regulador.center;
        selector = Pieza(tanqueCompartido, "Aguja_manometro").transform;
        Prop(soporteCompartido, "Soporte_Suero", new Vector3(1.53f, .925f, .68f),
            new Vector3(.55f, 1.85f, .55f), Vector3.zero);
        var mascara = Prop(mascaraCompartida, "Mascarilla", new Vector3(.86f, .875f, .31f),
            new Vector3(.125f, .06f, .11f), Vector3.up * .026f);
        var electrodos = Prop(electrodosCompartidos, "Electrodos", new Vector3(-1.04f, .87f, .48f),
            new Vector3(.17f, .035f, .16f), Vector3.up * .018f);
        var bolsa = Prop(bolsaCompartida, "Bolsa_Suero", new Vector3(1.23f, 1.09f, .27f),
            new Vector3(.15f, .24f, .055f), Vector3.down * .12f);
        var azul = Prop(vialCompartido, "Medicamento_Azul", new Vector3(.95f, .89f, 0),
            new Vector3(.053f, .105f, .053f), Vector3.up * .053f);
        var ambar = Prop(jeringaCompartida, "Medicamento_Alternativo", new Vector3(1.13f, .89f, 0),
            new Vector3(.045f, .028f, .125f), Vector3.up * .018f, true);
        Etiqueta("VIAL AZUL", sala, new Vector3(.95f, .94f, -.14f), .035f);
        medicamentoAmbar = Area(ambar, Vector3.up * .018f, new Vector3(.085f, .07f, .14f));

        fuentes[3] = Area(mascara, Vector3.up * .023f, new Vector3(.17f, .09f, .14f));
        fuentes[5] = Area(electrodos, Vector3.up * .02f, new Vector3(.22f, .10f, .28f));
        fuentes[6] = Area(bolsa, Vector3.down * .13f, new Vector3(.18f, .26f, .10f));
        fuentes[7] = Area(azul, Vector3.up * .05f, new Vector3(.080f, .13f, .079f));
        colocaciones[6] = Punto("Gancho_del_suero", sala, new Vector3(1.35f, 1.83f, .68f));
        Caja("Brazo_del_soporte", sala, new Vector3(1.44f, 1.832f, .68f),
            new Vector3(.20f, .019f, .019f), MaterialDe("Acero_soporte", new Color(.48f, .57f, .62f)))
            .GetComponent<Collider>().enabled = false;
        colocaciones[7] = Punto("Puerto_de_practica", sala, new Vector3(.48f, .92f, .35f));
        Caja("Puerto_IV", sala, colocaciones[7].position - Vector3.up * .025f,
            new Vector3(.09f, .05f, .08f), cian).GetComponent<Collider>().enabled = false;

        destinos[0] = Objetivo("Alarma_del_monitor", sala, frentePantalla + Vector3.up * .05f,
            new Vector3(pantalla.size.x, pantalla.size.y + .18f, .15f));
        destinos[1] = Objetivo("Signos_vitales", sala, new Vector3(-.83f, .897f, .40f),
            new Vector3(.14f, .092f, .12f));
        destinos[3] = Area(colocaciones[3], Vector3.zero, new Vector3(.20f, .16f, .16f));
        destinos[4] = Objetivo("Flujo_simulado", sala, regulador.center,
            new Vector3(.20f, .17f, .17f));
        destinos[5] = Area(colocaciones[5], Vector3.zero, new Vector3(.24f, .14f, .20f));
        destinos[6] = Area(colocaciones[6], Vector3.zero, new Vector3(.23f, .18f, .19f));
        destinos[7] = Area(colocaciones[7], Vector3.up * .02f, new Vector3(.16f, .14f, .14f));
        destinos[8] = Objetivo("Confirmar_estabilidad", sala, frentePantalla,
            new Vector3(pantalla.size.x, pantalla.size.y, .19f));

        Caja("Panel_de_recuperacion", sala, new Vector3(0, 2.10f, 2.19f),
            new Vector3(3.68f, .85f, .075f), oscuro);
        texto = Etiqueta("", sala, new Vector3(0, 2.14f, 2.142f), .097f);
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

    // Refresca el estado o la representación en pantalla. (ActualizarIndicador).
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

    // Actualiza la representación visual de la interacción. (DibujarCable).
void DibujarCable(Vector3 origen, Vector3 destino, Material material)
    {
        var cable = new GameObject("Conexion_simulada").AddComponent<LineRenderer>();
        cable.transform.SetParent(sala, false);
        cable.sharedMaterial = material;
        cable.startWidth = cable.endWidth = .013f;
        cable.positionCount = 3;
        cable.SetPositions(new[] { origen, (origen + destino) * .5f + Vector3.down * .19f, destino });
    }

    // Implementa la operación MaterialDe de este componente.
Material MaterialDe(string nombre, Color color)
    {
        if (materiales.TryGetValue(nombre, out Material existente)) return existente;
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre, color = color };
        materiales.Add(nombre, material);
        return material;
    }

    // Implementa la operación OnDestroy de este componente.
void OnDestroy()
    {
        foreach (var material in materiales.Values) Destroy(material);
    }

    // Implementa la operación Punto de este componente.
static Transform Punto(string nombre, Transform padre, Vector3 posicion)
    {
        var punto = new GameObject(nombre).transform;
        punto.SetParent(padre, false);
        punto.localPosition = posicion;
        return punto;
    }

    // Implementa la operación Area de este componente.
static Collider Area(Transform raiz, Vector3 centro, Vector3 tamano)
    {
        var col = raiz.gameObject.AddComponent<BoxCollider>();
        col.center = centro;
        col.size = tamano;
        col.isTrigger = true;
        return col;
    }

    // Implementa la operación Objetivo de este componente.
static Collider Objetivo(string nombre, Transform raiz, Vector3 posicion, Vector3 tamano) =>
        Area(Punto(nombre, raiz, posicion), Vector3.zero, tamano);

    // Implementa la operación Caja de este componente.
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

    // Implementa la operación Etiqueta de este componente.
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

    // Implementa la operación BotonSala de este componente.
Collider BotonSala(string contenido, Vector3 posicion)
    {
        var boton = Caja(contenido, sala, posicion, new Vector3(1.42f, .24f, .08f), verde);
        Etiqueta(contenido, sala, posicion + Vector3.back * .045f, .065f).transform.SetParent(boton.transform, true);
        if (contenido == "VER EVALUACIÓN") boton.SetActive(false);
        return boton.GetComponent<Collider>();
    }
}
