using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

// Nivel 3: limpieza, clasificacion y verificacion del campo quirurgico.
public class NivelContaminacionVR : MonoBehaviour
{
    public Transform jugador, camara, manoDerecha;
    public LineRenderer rayo;
    public TextMesh estado;
    public string escenaSiguiente = "Nivel_4_Recuperacion";

    readonly List<InputDevice> dispositivos = new List<InputDevice>();
    readonly List<Transform> contaminados = new List<Transform>();
    int fase;
    int retirados;
    int depositados, tramo, orden;
    bool pulsoAnterior;
    Transform panelAlerta, piezaTomada;
    readonly HashSet<Transform> identificados = new HashSet<Transform>();
    readonly Transform[] reservas = new Transform[3];
    readonly Transform[] soportes = new Transform[3];
    float tiempo;
    Transform marcador, luzAlerta, contenedor, pano, bandeja;
    Material rojo, naranja, amarillo, verde, acero, telaLimpia;
    LineRenderer lineaCorte;

    static readonly string[] Fases = {
        "Revisa el panel de alerta",
        "Identifica los objetos contaminados",
        "Retira los instrumentos contaminados",
        "Sepáralos en el contenedor de usados",
        "Cambia el paño quirúrgico",
        "Limpia y prepara nuevamente la bandeja",
        "Coloca los instrumentos limpios en orden",
        "Comprueba que no quede contaminación",
        "Coloca las etiquetas correspondientes",
        "Confirma que el campo quirúrgico está seguro"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void IniciarNivelAutomaticamente()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (escena.name == "Nivel_3_Preparacion" && !FindObjectOfType<NivelContaminacionVR>())
            new GameObject("Control_contaminacion_Nivel_3").AddComponent<NivelContaminacionVR>();
    }

    void Start()
    {
        CrearMateriales();
        PrepararEscena();
        CrearPanel();
        MostrarFase();
    }

    void Update()
    {
        tiempo += Time.deltaTime;
        if (luzAlerta) luzAlerta.localScale = Vector3.one * (.18f + Mathf.PingPong(tiempo * 2.5f, .06f));
        ActualizarMano();
        if (rayo && manoDerecha) {
            rayo.SetPosition(0, manoDerecha.position);
            rayo.SetPosition(1, manoDerecha.position + manoDerecha.forward * 5f);
        }
        bool gatillo = LeerGatillo();
        bool pulsado = gatillo || Input.GetMouseButton(0);
        if (camara && manoDerecha)
        {
            Ray puntero = gatillo
                ? new Ray(manoDerecha.position, manoDerecha.forward)
                : camara.GetComponent<Camera>().ScreenPointToRay(Input.mousePosition);
            if (fase == 4 || fase == 5) RecorrerGuia(puntero, pulsado);
            else if (pulsado && !pulsoAnterior) Interactuar(puntero);
        }
        pulsoAnterior = pulsado;
        if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        MoverJugador();
        ActualizarMarcador();
    }

    void CrearMateriales()
    {
        rojo = MaterialColor("Contaminacion_roja", new Color(.9f,.035f,.02f));
        naranja = MaterialColor("Contaminacion_naranja", new Color(1f,.25f,.015f));
        amarillo = MaterialColor("Marcador_amarillo", new Color(1f,.72f,.04f));
        verde = MaterialColor("Campo_seguro", new Color(.08f,.82f,.43f));
        acero = MaterialColor("Acero_limpio", new Color(.62f,.72f,.74f));
        telaLimpia = MaterialColor("Pano_limpio", new Color(.05f,.58f,.62f));
    }

    Material MaterialColor(string nombre, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = nombre, color = color };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        return material;
    }

    void PrepararEscena()
    {
        var controlViejo = FindObjectOfType<ControlNivelVR>();
        if (controlViejo) {
            jugador = controlViejo.jugador; camara = controlViejo.camara; manoDerecha = controlViejo.manoDerecha; rayo = controlViejo.rayo;
            controlViejo.enabled = false;
        }
        if (!camara && Camera.main) camara = Camera.main.transform;
        Transform raiz = new GameObject("Mecanica_contaminacion_Nivel_3").transform;
        bandeja = CrearCaja("Bandeja_organizadora", raiz, new Vector3(0,1.02f,.55f), new Vector3(2.25f,.08f,.82f), acero).transform;
        pano = CrearCaja("Pano_quirurgico_contaminado", raiz, new Vector3(0,1.075f,.55f), new Vector3(2.05f,.025f,.68f), naranja).transform;
        lineaCorte = new GameObject("Marca_del_corte").AddComponent<LineRenderer>();
        lineaCorte.transform.SetParent(raiz);
        lineaCorte.sharedMaterial = rojo;
        lineaCorte.widthMultiplier = .025f;
        lineaCorte.positionCount = 0;
        contenedor = CrearCaja("Contenedor_instrumentos_usados", raiz, new Vector3(2.35f,.72f,.55f), new Vector3(.8f,.72f,.8f), rojo).transform;
        CrearTexto("Rotulo_contenedor", contenedor, new Vector3(0,.58f,-.42f), "USADOS", .008f, Color.white);
        CrearInstrumento("Bisturi_contaminado", raiz, new Vector3(-.72f,1.15f,.45f), new Vector3(.48f,.055f,.06f), true);
        CrearInstrumento("Tijeras_limpias", raiz, new Vector3(0,1.15f,.45f), new Vector3(.42f,.075f,.08f), false);
        CrearInstrumento("Pinza_contaminada", raiz, new Vector3(.72f,1.15f,.45f), new Vector3(.5f,.045f,.055f), true);
        CrearCaja("Recipiente_de_muestras", raiz, new Vector3(-2.25f,1.02f,.7f), new Vector3(.48f,.24f,.48f), acero);
        luzAlerta = CrearEsfera("Luz_alerta_contaminacion", raiz, new Vector3(3.25f,2.55f,3.55f), .2f, rojo).transform;
        var luz = luzAlerta.gameObject.AddComponent<Light>(); luz.color = Color.red; luz.range = 4; luz.intensity = 1.5f;
        marcador = CrearEsfera("Marcador_objetivo_Nivel_3", raiz, Vector3.zero, .12f, amarillo).transform;
        marcador.GetComponent<Collider>().enabled = false;
        Transform mesa = new GameObject("Reserva_limpia").transform;
        mesa.SetParent(raiz);
        for (int i = 0; i < reservas.Length; i++)
        {
            reservas[i] = CrearCaja("Repuesto_" + i, mesa, new Vector3(-.65f+i*.65f, .98f, -.25f),
                new Vector3(.32f,.06f,.1f), acero).transform;
            reservas[i].gameObject.SetActive(false);
            soportes[i] = CrearCaja("Soporte_" + i, raiz, new Vector3(-.65f+i*.65f, 1.12f, .48f),
                new Vector3(.43f,.04f,.2f), telaLimpia).transform;
            soportes[i].gameObject.SetActive(false);
        }
    }

    void CrearInstrumento(string nombre, Transform raiz, Vector3 posicion, Vector3 escala, bool contaminado)
    {
        GameObject g = CrearCaja(nombre, raiz, posicion, escala, contaminado ? rojo : acero);
        g.AddComponent<ObjetoContaminacion>().contaminado = contaminado;
        if (contaminado) contaminados.Add(g.transform);
    }

    void CrearPanel()
    {
        Transform panel = GameObject.Find("Panel_de_titulo") ? GameObject.Find("Panel_de_titulo").transform : null;
        if (!panel) panel = CrearCaja("Panel_estado_contaminacion", null, new Vector3(0,2.7f,3.72f), new Vector3(3.6f,1.15f,.08f), MaterialColor("Panel_oscuro",new Color(.015f,.09f,.12f))).transform;
        panelAlerta = panel;
        foreach (var t in panel.GetComponentsInChildren<TextMesh>()) t.gameObject.SetActive(false);
        CrearTexto("Titulo_Nivel_3", panel, new Vector3(0,.31f,-.56f), "NIVEL 3 · CONTROL DE CONTAMINACIÓN", .009f, Color.white);
        CrearTexto("Lista_fases_Nivel_3", panel, new Vector3(-.76f,.15f,-.56f), "1  Revisar alerta\n2  Identificar contaminación\n3  Retirar instrumentos\n4  Separar usados\n5  Cambiar paño", .0062f, Color.white);
        CrearTexto("Lista_fases_Nivel_3_B", panel, new Vector3(.76f,.15f,-.56f), "6  Limpiar bandeja\n7  Ordenar instrumental\n8  Verificar el campo\n9  Colocar etiquetas\n10 Confirmar seguridad", .0062f, Color.white);
        estado = CrearTexto("Estado_Nivel_3", panel, new Vector3(0,-.34f,-.56f), "", .0072f, new Color(1f,.72f,.04f));
    }

    static bool Apunta(Ray rayo, Transform objetivo)
    {
        var colision = objetivo.GetComponent<Collider>();
        return colision && colision.Raycast(rayo, out _, 7f);
    }

    void Interactuar(Ray puntero)
    {
        switch (fase)
        {
            case 0: case 9: case 10:
                if (!Apunta(puntero, panelAlerta)) return;
                if (fase == 10) SceneManager.LoadScene(escenaSiguiente);
                else if (fase == 9)
                {
                    ConfirmarSeguro();
                    fase++;
                    Estado("CAMPO SEGURO · selecciona el panel para continuar");
                }
                else Avanzar();
                break;
            case 1:
                foreach (var objeto in contaminados)
                {
                    if (!Apunta(puntero, objeto) || !identificados.Add(objeto)) continue;
                    objeto.GetComponent<Renderer>().material = naranja;
                    if (identificados.Count == contaminados.Count) Avanzar();
                    else Estado("Identificados " + identificados.Count + "/" + contaminados.Count);
                    return;
                }
                Estado("Busca los instrumentos marcados en rojo");
                break;
            case 2:
                var instrumento = contaminados[retirados];
                if (!Apunta(puntero, instrumento)) return;
                instrumento.position = new Vector3(1.35f, 1.08f, .1f + retirados * .35f);
                if (++retirados == contaminados.Count) Avanzar();
                break;
            case 3:
                if (piezaTomada && Apunta(puntero, contenedor))
                {
                    piezaTomada.gameObject.SetActive(false);
                    piezaTomada = null;
                    if (++depositados == contaminados.Count) Avanzar();
                }
                else if (Apunta(puntero, contaminados[depositados]))
                {
                    piezaTomada = contaminados[depositados];
                    Estado("Instrumento seleccionado · apunta al contenedor");
                }
                break;
            case 6:
                if (!piezaTomada)
                {
                    if (Apunta(puntero, reservas[orden]))
                    {
                        piezaTomada = reservas[orden];
                        Estado("Repuesto seleccionado · apunta a su soporte");
                    }
                }
                else if (Apunta(puntero, soportes[orden]))
                {
                    piezaTomada.position = soportes[orden].position + Vector3.up * .07f;
                    piezaTomada = null;
                    if (++orden == reservas.Length) { orden = 0; Avanzar(); }
                }
                break;
            case 7:
                if (Apunta(puntero, bandeja) && depositados == contaminados.Count) Avanzar();
                break;
            case 8:
                if (!Apunta(puntero, reservas[orden])) return;
                string rotulo = new[] { "BISTURÍ", "TIJERAS", "PINZA" }[orden];
                CrearTexto("Etiqueta_" + orden, null, soportes[orden].position + new Vector3(0,.16f,-.15f),
                    rotulo, .0035f, Color.white);
                if (++orden == reservas.Length) Avanzar();
                break;
        }
    }

    Vector3 PuntoGuia(int indice)
    {
        float x = -.8f + indice * .32f;
        float z = fase == 4 ? .52f : (indice % 2 == 0 ? .32f : .74f);
        return new Vector3(x, 1.12f, z);
    }

    void RecorrerGuia(Ray puntero, bool pulsado)
    {
        if (!pulsado)
        {
            if (tramo > 0)
            {
                tramo = 0;
                lineaCorte.positionCount = 0;
                MostrarFase();
            }
            return;
        }
        var zona = new Bounds(PuntoGuia(tramo), new Vector3(.22f,.12f,.22f));
        if (!zona.IntersectRay(puntero, out float distancia) || distancia > 7f) return;
        if (fase == 4)
        {
            lineaCorte.positionCount = tramo + 1;
            Vector3 punto = PuntoGuia(tramo);
            punto.y = 1.09f;
            lineaCorte.SetPosition(tramo, punto);
        }
        tramo++;
        if (tramo < 6)
        {
            Estado((fase == 4 ? "Corte del paño " : "Limpieza ") + tramo + "/6 · sigue sin soltar");
            return;
        }

        tramo = 0;
        if (fase == 4)
        {
            lineaCorte.positionCount = 0;
            pano.gameObject.SetActive(false);
        }
        else
        {
            bandeja.GetComponent<Renderer>().material = verde;
            pano.GetComponent<Renderer>().material = telaLimpia;
            pano.gameObject.SetActive(true);
            foreach (var reserva in reservas) reserva.gameObject.SetActive(true);
            foreach (var soporte in soportes) soporte.gameObject.SetActive(true);
        }
        Avanzar();
    }

    void Avanzar() { fase++; MostrarFase(); }

    void MostrarFase()
    {
        string instruccion = Fases[fase];
        if (fase == 4) instruccion = "Mantén pulsado y corta el paño viejo\nSiguiendo el marcador amarillo";
        if (fase == 5) instruccion = "Mantén pulsado y limpia en zigzag\nSiguiendo el marcador amarillo";
        Estado("FASE " + (fase+1) + "/10 · " + instruccion);
    }

    void Estado(string mensaje)
    {
        if (estado) estado.text = mensaje.Length > 55 ? mensaje.Replace(" · ", "\n") : mensaje;
    }

    void ConfirmarSeguro()
    {
        bandeja.GetComponent<Renderer>().material = verde; pano.GetComponent<Renderer>().material = telaLimpia;
        if (luzAlerta) { luzAlerta.GetComponent<Renderer>().material = verde; var l=luzAlerta.GetComponent<Light>(); if(l)l.color=Color.green; }
    }

    void ActualizarMarcador()
    {
        Transform objetivo = null;
        switch (fase)
        {
            case 0: case 9: case 10: objetivo = panelAlerta; break;
            case 2: objetivo = contaminados[retirados]; break;
            case 3: objetivo = piezaTomada ? contenedor : contaminados[depositados]; break;
            case 6: objetivo = piezaTomada ? soportes[orden] : reservas[orden]; break;
            case 7: objetivo = bandeja; break;
            case 8: objetivo = reservas[orden]; break;
        }
        bool guia = fase == 4 || fase == 5;
        marcador.gameObject.SetActive(guia || objetivo);
        if (guia) marcador.position = PuntoGuia(tramo);
        else if (objetivo)
            marcador.position = objetivo == panelAlerta
                ? objetivo.position + Vector3.back * .2f
                : objetivo.position + Vector3.up * .15f;
    }

    bool LeerGatillo()
    {
        dispositivos.Clear(); InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
        bool valor=false; foreach(var d in dispositivos) { bool v; if(d.TryGetFeatureValue(CommonUsages.triggerButton,out v))valor|=v; }
        return valor;
    }

    void ActualizarMano()
    {
        if (!manoDerecha || !camara) return;
        dispositivos.Clear(); InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
        if (dispositivos.Count==0) { manoDerecha.position=camara.position+camara.forward*.55f+camara.right*.18f-camara.up*.14f; manoDerecha.rotation=camara.rotation; return; }
        Vector3 p; Quaternion q; foreach(var d in dispositivos) { if(d.TryGetFeatureValue(CommonUsages.devicePosition,out p))manoDerecha.localPosition=p; if(d.TryGetFeatureValue(CommonUsages.deviceRotation,out q))manoDerecha.localRotation=q; }
    }

    void MoverJugador()
    {
        if (!jugador || !camara) return; Vector3 eje = new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
        if(eje.sqrMagnitude>.01f){Vector3 f=Vector3.ProjectOnPlane(camara.forward,Vector3.up).normalized;Vector3 d=Vector3.ProjectOnPlane(camara.right,Vector3.up).normalized;jugador.position+=(f*eje.z+d*eje.x)*Time.deltaTime*1.2f;}
    }

    GameObject CrearCaja(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=nombre;if(padre)g.transform.SetParent(padre);g.transform.localPosition=posicion;g.transform.localScale=escala;g.GetComponent<Renderer>().material=material;return g;
    }
    GameObject CrearEsfera(string nombre, Transform padre, Vector3 posicion, float escala, Material material)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=nombre;if(padre)g.transform.SetParent(padre);g.transform.localPosition=posicion;g.transform.localScale=Vector3.one*escala;g.GetComponent<Renderer>().material=material;return g;
    }
    TextMesh CrearTexto(string nombre, Transform padre, Vector3 posicion, string contenido, float tamano, Color color)
    {
        var g=new GameObject(nombre);if(padre)g.transform.SetParent(padre);g.transform.localPosition=posicion;g.transform.localRotation=Quaternion.identity;var t=g.AddComponent<TextMesh>();t.text=contenido;t.fontSize=64;t.characterSize=tamano;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=color;return t;
    }
}

public class ObjetoContaminacion : MonoBehaviour { public bool contaminado; }
