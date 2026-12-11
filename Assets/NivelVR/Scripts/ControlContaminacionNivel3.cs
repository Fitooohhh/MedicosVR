// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR.Features.Interactions;

// Mecánica completa del Nivel 3. Se instala automáticamente al abrir la escena,
// por lo que también funciona en clones donde la escena todavía era la versión inicial.
public sealed class ControlContaminacionNivel3 : NivelVRBase
{
    static readonly string[] Fases = {
        "Revisa el panel de alerta",
        "Identifica las tres marcas rojas",
        "Revisa el contenedor de usados",
        "Lleva los usados al contenedor",
        "Lleva el paño naranja al contenedor",
        "Mantén el gatillo en cada zona",
        "Del carrito al soporte correcto",
        "Revisa el paño limpio",
        "Coloca la etiqueta en la bandeja",
        "Confirma el campo en el panel"
    };

    readonly List<GameObject> contaminados = new List<GameObject>();
    readonly List<GameObject> marcadores = new List<GameObject>();
    readonly List<InputDevice> dispositivos = new List<InputDevice>();
    TextMesh estado, ayuda;
    Camera camaraVista;
    Transform camara, jugador, bandeja, contenedor, pano, panoLimpio, carrito;
    LineRenderer linea, contorno;
    GameObject botonContinuar;
    GameObject selectorReto;
    TextMesh textoReto;
    bool retoNivelTres;
    Transform puntoRayo;
    Transform marcaObjetivo, panelAlerta;
    Transform origenXR;
    XRInputSubsystem subsistemaXR;
    readonly List<XRInputSubsystem> subsistemasXR = new List<XRInputSubsystem>();
    const float AlturaOjos = 1.62f;
    CharacterController cuerpoJugador;
    Transform estacion;
    GameObject[] modelos;
    GameObject etiqueta, enMano;
    Vector3 origenAgarre;
    Quaternion rotacionAgarre;
    bool agarreAnterior;
    bool agarreConMouse;
    bool agarrePorPulsacion;
    Vector3 ultimoMouse;
    bool punteriaMouse;
    float distanciaAgarre;
    float alturaEstante;
    const float SegundosPorZona = .45f;
    readonly float[] limpieza = new float[3];
    readonly Transform[] zonasLimpieza = new Transform[3];
    static readonly string[] Modelos = { "Bisturi", "Tijeras_Quirurgicas", "Pinza_Hemostatica" };
    static readonly string[] ModelosSoportes = { "SoporteBisturi", "SoporteTijeras", "SoportePinza" };
    GameObject luzAlerta;
    int fase, identificados, separados, ordenCorrecto;
    bool gatilloAnterior, botonAAnterior, botonBAnterior, panoCambiado, bandejaLimpia, verificado;
    float mensajeHasta;
    Material limpio, contaminado, amarillo, verde, oscuro, tela, plastico, papel;
    Material gomaRuedas, metalCarrito, cuerpoContenedor, tapaContenedor, bocaContenedor;
    Material guiaBandeja, baseSoporte, tramaLimpia, panoUsado, tramaUsada;
    Material[] coloresSoportes;
    Material[] acero;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    // Registra el componente o evento para su uso posterior. (Registrar).
static void Registrar()
    {
        SceneManager.sceneLoaded -= Instalar;
        SceneManager.sceneLoaded += Instalar;
    }

    // Añade o conecta la lógica requerida por la escena. (Instalar).
static void Instalar(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != "Nivel_3_Preparacion") return;
        var anterior = FindObjectOfType<ControlNivelVR>();
        if (anterior) anterior.enabled = false;
        if (!FindObjectOfType<ControlContaminacionNivel3>())
            new GameObject("Control_contaminacion_nivel_3").AddComponent<ControlContaminacionNivel3>();
    }

    // Inicializa el componente y prepara sus referencias y estado inicial. (Start).
void Start()
    {
        var objetoCamara = BuscarObjetoEscena("Camara_VR")?.gameObject;
        var principal = Camera.main;
        camaraVista = objetoCamara ? objetoCamara.GetComponent<Camera>() : principal;
        camara = camaraVista ? camaraVista.transform : null;
        jugador = camara ? camara.parent : null;
        if (jugador)
        {
            origenXR = new GameObject("Origen_de_seguimiento_XR").transform;
            origenXR.SetParent(jugador, false);
            camara.SetParent(origenXR, false);
            cuerpoJugador = jugador.GetComponent<CharacterController>();
            if (!cuerpoJugador) cuerpoJugador = jugador.gameObject.AddComponent<CharacterController>();
            cuerpoJugador.height = 1.65f;
            cuerpoJugador.radius = .23f;
            cuerpoJugador.center = Vector3.up * .825f;
        }
        CrearMateriales();
        PrepararEscenario();
        MostrarFase();
    }

    // Actualiza la lógica del componente en cada frame. (Update).
void Update()
    {
        if (!camara || !linea) return;
        bool botonA=OVRInput.Get(OVRInput.RawButton.A),botonB=OVRInput.Get(OVRInput.RawButton.B);
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var dispositivo in dispositivos)if(dispositivo.isValid)
        {
            dispositivo.TryGetFeatureValue(CommonUsages.primaryButton,out bool a);
            dispositivo.TryGetFeatureValue(CommonUsages.secondaryButton,out bool b);
            botonA|=a;botonB|=b;break;
        }
        if(jugador&&botonA&&!botonAAnterior)jugador.position+=Vector3.up*.22f;
        if(jugador&&botonB&&!botonBAnterior)jugador.position-=Vector3.up*.22f;
        botonAAnterior=botonA;botonBAnterior=botonB;
        AjustarAlturaXR();
        GirarCamaraConJoystick(Time.deltaTime);
        bool clic = Input.GetMouseButtonDown(0);
        bool teclaAccion = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.T);
        Vector3 mouse = Input.mousePosition;
        if (Application.isEditor && (mouse != ultimoMouse || clic || teclaAccion || Input.GetMouseButton(1)))
            punteriaMouse = true;
        ultimoMouse = mouse;
        var ojo = camaraVista.stereoEnabled ? Camera.MonoOrStereoscopicEye.Left : Camera.MonoOrStereoscopicEye.Mono;
        var rayoMouse = camaraVista.ScreenPointToRay(Input.mousePosition, ojo);
        var ray = rayoMouse;
        dispositivos.Clear();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
        bool gatillo = false;
        Ray rayoXR = ray;
        bool agarrePC = Input.GetMouseButton(1);
        bool agarre = agarrePC;
        Ray rayoAgarre = ray;
        Quaternion rotacion = camara.rotation;
        bool hayMando = false;
        foreach (var d in dispositivos)
        {
            if (!jugador || !d.isValid ||
                (d.TryGetFeatureValue(CommonUsages.isTracked, out bool rastreado) && !rastreado) ||
                !d.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 p)
                || !d.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion q)
                || p.sqrMagnitude < .0025f) continue;
            hayMando = true;
            d.TryGetFeatureValue(CommonUsages.gripButton, out bool grip);
            d.TryGetFeatureValue(CommonUsages.grip, out float fuerza);
            if (!agarreConMouse) agarre |= grip || fuerza > .65f;
            var rayoMando = RayoDeMando(p, q);
            rayoXR = rayoMando;
            if (!agarrePC && !agarreConMouse)
            {
                rayoAgarre = rayoMando;
                rotacion = origenXR.rotation * q;
            }
            d.TryGetFeatureValue(CommonUsages.triggerButton, out gatillo);
            if (!gatillo && d.TryGetFeatureValue(CommonUsages.trigger, out float presion))
                gatillo = presion > .65f;
            if (!clic && !teclaAccion && gatillo && !gatilloAnterior)
            {
                ray = rayoMando;
                punteriaMouse = false;
            }
            break;
        }
        if (!hayMando && jugador &&
            OVRInput.GetControllerPositionTracked(OVRInput.Controller.RTouch) &&
            OVRInput.GetControllerOrientationTracked(OVRInput.Controller.RTouch))
        {
            var p = OVRInput.GetLocalControllerPosition(OVRInput.Controller.RTouch);
            var q = OVRInput.GetLocalControllerRotation(OVRInput.Controller.RTouch);
            if (p.sqrMagnitude >= .0025f)
            {
                hayMando = true;
                rayoXR = RayoDeMando(p, q);
                rayoAgarre = rayoXR;
                rotacion = origenXR.rotation * q;
                agarre |= OVRInput.Get(OVRInput.RawButton.RHandTrigger);
                gatillo = OVRInput.Get(OVRInput.RawButton.RIndexTrigger);
                if (!clic && !teclaAccion && gatillo && !gatilloAnterior)
                { ray = rayoXR; punteriaMouse = false; }
            }
        }
        if (hayMando)
        {
            gatillo |= OVRInput.Get(OVRInput.RawButton.RIndexTrigger) ||
                OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger) > .35f;
            if (!agarreConMouse) agarre |= OVRInput.Get(OVRInput.RawButton.RHandTrigger) ||
                OVRInput.Get(OVRInput.RawAxis1D.RHandTrigger) > .35f;
            if (!clic && !teclaAccion && gatillo && !gatilloAnterior)
            { ray = rayoXR; punteriaMouse = false; }
        }
        bool usarMouse = !hayMando || punteriaMouse || agarreConMouse;
        var rayoMovimiento = usarMouse ? rayoMouse : rayoXR;
        bool activarMovimiento = usarMouse ? Input.GetMouseButton(0) : gatillo;
        bool apuntaAlPiso = BuscarImpactoRayo(rayoMovimiento, out RaycastHit piso) && EsPisoDeMovimiento(piso);
        bool caminarPorPiso = activarMovimiento && apuntaAlPiso;
        linea.enabled = !usarMouse;
        MostrarPunteria(usarMouse ? rayoMouse : rayoXR, !usarMouse);
        Vector3 antes = jugador ? jugador.position : Vector3.zero;
        MoverJugador(LeerDireccionMovimiento(), caminarPorPiso ? (Vector3?)piso.point : null, Time.deltaTime);
        Vector3 desplazamiento = jugador ? jugador.position - antes : Vector3.zero;
        ray.origin += desplazamiento;
        rayoAgarre.origin += desplazamiento;
        rayoXR.origin += desplazamiento;
        rayoMouse.origin += desplazamiento;
        ActualizarMarcaObjetivo();
        bool pulsacion = !caminarPorPiso && (clic || teclaAccion || gatillo && !gatilloAnterior) && EsFaseDeAgarre();
        if (pulsacion && !agarre)
        {
            if (agarrePorPulsacion)
            {
                Soltar(ray, !clic && !teclaAccion);
                agarrePorPulsacion = false;
                agarreConMouse = false;
            }
            // Implementa la operación if de este componente.
else if (!enMano)
            {
                Agarrar(ray);
                agarrePorPulsacion = enMano != null;
                agarreConMouse = clic || teclaAccion;
            }
        }
        if (agarre && !agarreAnterior && !enMano)
        {
            Agarrar(rayoAgarre);
            agarreConMouse = enMano && agarrePC;
        }
        if (enMano && (agarre || agarrePorPulsacion))
        {
            var transporte = agarrePorPulsacion ? (agarreConMouse ? ray : rayoXR) : rayoAgarre;
            enMano.transform.SetPositionAndRotation(transporte.GetPoint(distanciaAgarre), rotacion);
        }
        if (enMano && !agarrePorPulsacion && !agarre && agarreAnterior)
        {
            Soltar(rayoAgarre, hayMando && !agarreConMouse);
            agarreConMouse = false;
        }
        agarreAnterior = agarre;
        if (fase == 5)
        {
            bool limpiarPC = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
            LimpiarBandeja(limpiarPC ? rayoMouse : rayoXR, limpiarPC || gatillo, Time.deltaTime);
        }
        else if (!caminarPorPiso && !pulsacion && fase <= 10 && (clic || teclaAccion
            || (gatillo && !gatilloAnterior))) Interactuar(ray);
        gatilloAnterior = gatillo;
        if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        if (mensajeHasta > 0 && Time.time > mensajeHasta) { mensajeHasta = 0; MostrarFase(); }
    }

    // Presenta información o activa la visualización indicada. (MostrarPunteria).
void MostrarPunteria(Ray ray, bool mostrarLinea)
    {
        bool impacto = BuscarImpactoRayo(ray, out RaycastHit golpe);
        if (mostrarLinea)
        {
            linea.SetPosition(0, ray.origin);
            linea.SetPosition(1, impacto ? golpe.point : ray.GetPoint(4f));
        }
        puntoRayo.gameObject.SetActive(impacto);
        GameObject objetivo = impacto ? ObjetoDeMarca(golpe.collider.gameObject) : null;
        bool valido = objetivo && EsObjetivoActual(objetivo);
        bool destinoDeMovimiento = impacto && EsPisoDeMovimiento(golpe);
        var destino = enMano ? DestinoDeColocacion() : valido ? objetivo.transform :
            fase == 6 ? estacion.Find(NombreOrden(ordenCorrecto)) : null;
        bool puedeSoltar = enMano && destino && Sobre(ray, destino, mostrarLinea);
        DibujarContorno(destino, puedeSoltar || (!enMano && valido));
        if (!impacto) return;
        puntoRayo.position = golpe.point + golpe.normal * .004f;
        puntoRayo.rotation = Quaternion.FromToRotation(Vector3.up, golpe.normal);
        puntoRayo.GetComponent<Renderer>().sharedMaterial = valido || puedeSoltar || destinoDeMovimiento ? verde : amarillo;
    }

    // Devuelve si el objeto o estado satisface la condición indicada. (EsFaseDeAgarre).
bool EsFaseDeAgarre() => fase == 3 || fase == 4 || fase == 6 || fase == 8;

    // Corrige los valores para alcanzar el resultado deseado. (AjustarAlturaXR).
void AjustarAlturaXR()
    {
        if (!origenXR) return;
        if (subsistemaXR == null || !subsistemaXR.running)
        {
            SubsystemManager.GetSubsystems(subsistemasXR);
            subsistemaXR = subsistemasXR.Find(s => s.running);
            if (subsistemaXR != null &&
                (subsistemaXR.GetSupportedTrackingOriginModes() & TrackingOriginModeFlags.Floor) != 0)
                subsistemaXR.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }

        // En modo Device el visor mide desde los ojos. En Floor ya incluye la altura real.
        float ajuste = subsistemaXR != null && subsistemaXR.running &&
            subsistemaXR.GetTrackingOriginMode() == TrackingOriginModeFlags.Device ? AlturaOjos : 0f;
        origenXR.localPosition = Vector3.up * ajuste;
    }

    // Rota la cámara, jugador u objeto. (GirarCamaraConJoystick).
void GirarCamaraConJoystick(float segundos)
    {
        if (!origenXR) return;
        Vector2 eje = OVRInput.Get(OVRInput.RawAxis2D.RThumbstick);
        if (eje.sqrMagnitude < .01f)
        {
            dispositivos.Clear();
            InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
            foreach (var mando in dispositivos)
                if (mando.isValid && mando.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 xr))
                { eje = xr; break; }
        }
        if (Application.isEditor && eje.sqrMagnitude < .01f)
            eje.x = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        if (Mathf.Abs(eje.x) < .12f) eje.x = 0f;
        float angulo = eje.x * 55f * segundos;
        if (Mathf.Abs(angulo) < .0001f || !jugador) return;
        Quaternion giro = Quaternion.AngleAxis(angulo, Vector3.up);
        Vector3 pivote = camara.position;
        Vector3 compensacion = pivote + giro * (jugador.position - pivote) - jugador.position;
        jugador.rotation = giro * jugador.rotation;
        if (cuerpoJugador && compensacion.sqrMagnitude > .000001f) cuerpoJugador.Move(compensacion);
    }

    // Refresca el estado o la representación en pantalla. (ActualizarMarcaObjetivo).
void ActualizarMarcaObjetivo()
    {
        Transform destino = null;
        switch (fase)
        {
            case 0:
            case 9: destino = panelAlerta; break;
            case 1:
                destino = SiguienteContaminado(g => !g.name.Contains("Identificado"));
                break;
            case 2: destino = contenedor; break;
            case 10: destino = botonContinuar.transform; break;
            case 3:
                destino = enMano ? contenedor : SiguienteContaminado(g => g.activeInHierarchy);
                break;
            case 4: destino = enMano ? contenedor : pano; break;
            case 5:
                for (int i = 0; i < zonasLimpieza.Length; i++)
                    if (limpieza[i] < SegundosPorZona) { destino = zonasLimpieza[i]; break; }
                break;
            case 6:
                destino = estacion.Find(enMano ? "Soporte_" + Modelos[ordenCorrecto] : NombreOrden(ordenCorrecto));
                break;
            case 7: destino = pano; break;
            case 8: destino = enMano ? pano : etiqueta.transform; break;
        }
        marcaObjetivo.gameObject.SetActive(destino != null);
        if (!destino) return;
        var col = destino.GetComponent<Collider>();
        var caja = col && col.enabled ? col.bounds : destino.GetComponent<Renderer>().bounds;
        bool panel = destino == panelAlerta || destino == botonContinuar.transform;
        marcaObjetivo.position = panel
            ? new Vector3(caja.min.x + .12f, caja.center.y, caja.min.z - .006f)
            : new Vector3(caja.center.x, caja.max.y + .005f, caja.center.z);
        marcaObjetivo.rotation = panel ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
    }

    // Implementa la operación SiguienteContaminado de este componente.
Transform SiguienteContaminado(System.Predicate<GameObject> criterio)
    {
        var objetivo = contaminados.Find(criterio);
        return objetivo ? objetivo.transform : null;
    }

    // Implementa la operación RayoDeMando de este componente.
Ray RayoDeMando(Vector3 posicion, Quaternion rotacion)
    {
        Vector3 direccion = origenXR.rotation * rotacion * Vector3.forward;
        return new Ray(origenXR.TransformPoint(posicion) + direccion * .07f, direccion);
    }

    // Localiza un objeto o componente. (BuscarImpactoRayo).
bool BuscarImpactoRayo(Ray rayo, out RaycastHit impacto)
    {
        impacto = default(RaycastHit);
        var golpes = Physics.RaycastAll(rayo, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(golpes, (a, b) => a.distance.CompareTo(b.distance));
        bool hayImpacto = false;
        foreach (var golpe in golpes)
        {
            if (jugador && golpe.collider.transform.IsChildOf(jugador)) continue;
            if (enMano && golpe.collider.transform.IsChildOf(enMano.transform)) continue;
            if (!hayImpacto) { impacto = golpe; hayImpacto = true; }
            if (EsObjetivoActual(ObjetoDeMarca(golpe.collider.gameObject)))
            { impacto = golpe; return true; }
        }
        return hayImpacto;
    }

    // Devuelve si el objeto o estado satisface la condición indicada. (EsObjetivoActual).
bool EsObjetivoActual(GameObject objeto)
    {
        switch (fase)
        {
            case 0:
            case 9: return objeto.name == "Panel_alerta_contaminacion";
            case 1: return EsContaminado(objeto) && !objeto.name.Contains("Identificado");
            case 2: return objeto == contenedor.gameObject;
            case 3: return enMano ? objeto == contenedor.gameObject : EsContaminado(objeto);
            case 4: return objeto == (enMano ? contenedor.gameObject : pano.gameObject);
            case 5: return objeto == bandeja.gameObject;
            case 6: return objeto.name == (enMano ? "Soporte_" + Modelos[ordenCorrecto] : NombreOrden(ordenCorrecto));
            case 7: return objeto == bandeja.gameObject || objeto == pano.gameObject || objeto == luzAlerta;
            case 8: return enMano ? objeto == bandeja.gameObject || objeto == pano.gameObject : objeto == etiqueta;
            case 10: return objeto == botonContinuar;
            default: return false;
        }
    }

    // Construye objetos o elementos de la escena. (CrearMateriales).
void CrearMateriales()
    {
        limpio = NuevoMaterial("Instrumental limpio", new Color(.58f, .7f, .74f));
        contaminado = NuevoMaterial("Contaminación", new Color(1f, .12f, .03f));
        amarillo = NuevoMaterial("Marcador", new Color(1f, .72f, .04f));
        verde = NuevoMaterial("Seguro", new Color(.08f, .85f, .38f));
        oscuro = NuevoMaterial("Panel", new Color(.015f, .08f, .1f));
        tela = NuevoMaterial("Paño", new Color(.02f, .48f, .38f));
        plastico = NuevoMaterial("Plástico azul mate", new Color(.035f, .21f, .32f));
        papel = NuevoMaterial("Papel de etiqueta", new Color(.98f, .86f, .52f));
        acero = new[]
        {
            NuevoMaterial("Acero satinado", new Color(.78f, .82f, .87f)),
            NuevoMaterial("Acero pulido", new Color(.65f, .72f, .77f)),
            NuevoMaterial("Acero cepillado", new Color(.49f, .57f, .62f))
        };
        tela.SetFloat("_Smoothness", .06f);
        plastico.SetFloat("_Smoothness", .24f);
        papel.SetFloat("_Smoothness", .04f);
        gomaRuedas = Acabado("Goma de las ruedas", .055f, .065f, .075f, .12f);
        metalCarrito = Acabado("Metal del carrito", .61f, .67f, .72f, .42f, .5f);
        cuerpoContenedor = Acabado("Cuerpo del contenedor", .34f, .13f, .12f, .24f);
        tapaContenedor = Acabado("Tapa naranja", .92f, .32f, .15f, .32f);
        bocaContenedor = Acabado("Boca del contenedor", .11f, .055f, .04f, .14f);
        guiaBandeja = Acabado("Guías de bandeja", .25f, .37f, .45f, .4f, .45f);
        baseSoporte = Acabado("Base de soporte", .12f, .18f, .23f, .24f);
        tramaLimpia = Acabado("Trama limpia", .18f, .61f, .48f, .06f);
        panoUsado = Acabado("Paño naranja", .84f, .22f, .13f, .06f);
        tramaUsada = Acabado("Trama naranja", .98f, .43f, .31f, .06f);
        coloresSoportes = new[]
        {
            Acabado("Bisturí · azul", .24f, .52f, .64f, .32f),
            Acabado("Tijeras · verde", .22f, .49f, .34f, .32f),
            Acabado("Pinza · morado", .49f, .32f, .55f, .32f)
        };
        foreach (var metal in acero)
        {
            metal.SetFloat("_Metallic", .65f);
            metal.SetFloat("_Smoothness", .48f);
        }
    }

    // Implementa la operación Acabado de este componente.
Material Acabado(string nombre, float r, float g, float b, float brillo, float metal = 0f)
    {
        var material = NuevoMaterial(nombre, new Color(r, g, b));
        material.SetFloat("_Smoothness", brillo);
        material.SetFloat("_Metallic", metal);
        return material;
    }

    // Implementa la operación NuevoMaterial de este componente.
Material NuevoMaterial(string nombre, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit"); if (!shader) shader = Shader.Find("Standard");
        var material = new Material(shader); material.name = nombre; material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color); return material;
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararEscenario).
void PrepararEscenario()
    {
        CompletarParedDeEntrada();
        modelos = new GameObject[Modelos.Length];
        for (int i = 0; i < modelos.Length; i++) modelos[i] = GameObject.Find(Modelos[i]);
        foreach (var objeto in FindObjectsOfType<Transform>())
        {
            string nombre = objeto.name;
            if (nombre.StartsWith("Indicador_") || nombre.StartsWith("Etiqueta_objetivo_")
                || nombre == "Panel_de_titulo" || nombre == "Titulo_del_nivel"
                || nombre == "Estado_del_nivel" || nombre == "Instrucciones"
                || nombre == "Luz_de_alerta" || nombre == "Panel_para_continuar"
                || nombre == "Texto_de_salida" || nombre == "Monitor_Signos_Vitales"
                || nombre == "Pantalla_activa" || nombre == "Trazo_ECG"
                || nombre == "Cuerpo_del_paciente" || nombre == "Cabeza_del_paciente"
                || nombre == "Cobija" || nombre == "Bisturi" || nombre == "Tijeras_Quirurgicas"
                || nombre == "Pinza_Hemostatica" || nombre == "Bandeja_de_acero")
                objeto.gameObject.SetActive(false);
        }
        var objetoRayo = GameObject.Find("Rayo_de_interaccion");
        if (objetoRayo) objetoRayo.SetActive(false);
        linea = gameObject.AddComponent<LineRenderer>();
        linea.useWorldSpace = true;
        linea.positionCount = 2;
        linea.startWidth = .012f;
        linea.endWidth = .004f;
        var shaderRayo = Shader.Find("Sprites/Default");
        if (!shaderRayo) shaderRayo = Shader.Find("Universal Render Pipeline/Unlit");
        linea.material = new Material(shaderRayo) { color = new Color(.12f, .9f, 1f, .9f) };
        linea.enabled = false;
        contorno = new GameObject("Contorno_interactivo").AddComponent<LineRenderer>();
        contorno.transform.SetParent(transform);
        contorno.positionCount = 4;
        contorno.useWorldSpace = true;
        contorno.loop = true;
        contorno.widthMultiplier = .008f;
        contorno.sharedMaterial = amarillo;
        contorno.enabled = false;
        foreach (string nombre in new[] { "Mano_izquierda", "Mano_derecha" })
        {
            var mano = GameObject.Find(nombre);
            if (mano)
                foreach (var render in mano.GetComponentsInChildren<Renderer>(true))
                    render.enabled = false;
        }
        var punto = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        punto.name = "Punto_de_interaccion";
        punto.transform.SetParent(transform);
        punto.transform.localScale = new Vector3(.027f, .0015f, .027f);
        punto.GetComponent<Collider>().enabled = false;
        punto.GetComponent<Renderer>().sharedMaterial = amarillo;
        puntoRayo = punto.transform;
        punto.SetActive(false);
        var marca = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marca.name = "Punto_rojo_objetivo";
        marca.transform.SetParent(transform);
        marca.transform.localScale = new Vector3(.075f, .004f, .075f);
        marca.GetComponent<Collider>().enabled = false;
        var rojoVisible = NuevoMaterial("Objetivo rojo", new Color(1f, .055f, .025f));
        rojoVisible.EnableKeyword("_EMISSION");
        rojoVisible.SetColor("_EmissionColor", new Color(.8f, .015f, .005f));
        marca.GetComponent<Renderer>().sharedMaterial = rojoVisible;
        marcaObjetivo = marca.transform;
        marca.SetActive(false);
        Transform raiz = new GameObject("Elementos_control_contaminacion").transform;
        estacion = raiz;
        PrepararCamilla();
        // Coloca al jugador frente a la mesa, a una distancia cómoda para alcanzar el instrumental.
        if (jugador) jugador.position = new Vector3(-.55f, 0, -1.45f);
        CrearCaja("Mesa_de_trabajo", raiz, new Vector3(-.55f, .8f, -.36f), new Vector3(2.05f, .12f, .95f), oscuro);
        foreach (float x in new[] { -1.47f, .37f })
            foreach (float z in new[] { -.72f, 0f })
                CrearCaja("Pata_de_mesa", raiz, new Vector3(x, .39f, z), new Vector3(.09f, .78f, .09f), limpio);
        bandeja = CrearAccesorio("Bandeja", "Bandeja_organizadora", raiz, new Vector3(-.55f, .90f, -.36f), new Vector3(1.93f, .08f, .83f), acero[0]).transform;
        pano = CrearAccesorio("Pano", "Pano_quirurgico", raiz, new Vector3(-.55f, .944f, -.36f), new Vector3(1.76f, .008f, .71f), tela).transform;
        panoLimpio = Instantiate(pano, raiz);
        panoLimpio.name = "Pano_quirurgico_limpio";
        panoLimpio.gameObject.SetActive(false);
        contenedor = CrearAccesorio("Contenedor", "Contenedor_instrumentos_usados", raiz, new Vector3(.86f, .525f, -.6f), new Vector3(.65f, 1.05f, .78f), cuerpoContenedor).transform;
        carrito = CrearAccesorio("Carrito", "Carrito_instrumental_auxiliar", raiz, new Vector3(-2.01f, .59f, -.86f), new Vector3(.83f, 1.18f, .73f), plastico).transform;
        PrepararEstante();
        Rotulo("INSTRUMENTOS LIMPIOS", carrito.position + new Vector3(0, .15f, -.395f));
        Rotulo("INSTRUMENTOS USADOS", contenedor.position + new Vector3(0, .18f, -.395f));

        CrearInstrumento("Bisturi_contaminado", new Vector3(-1.13f, 1.03f, -.38f), new Vector3(.55f, .06f, .11f));
        CrearInstrumento("Tijeras_contaminadas", new Vector3(-.55f, 1.03f, -.38f), new Vector3(.5f, .06f, .16f));
        CrearInstrumento("Pinza_contaminada", new Vector3(.03f, 1.03f, -.38f), new Vector3(.58f, .06f, .1f));

        var panel = CrearCaja("Panel_alerta_contaminacion", raiz, new Vector3(-.67f, 1.75f, .68f), new Vector3(2.28f, .72f, .1f), oscuro);
        panelAlerta = panel.transform;
        CrearCaja("Pedestal_del_panel", raiz, new Vector3(-.67f, .70f, .73f),
            new Vector3(.12f, 1.40f, .12f), acero[0]);
        CrearTexto("NIVEL 3 · CONTROL DE CONTAMINACIÓN", panel.transform.position + new Vector3(0, .24f, -.08f), .020f, Color.white, TextAnchor.MiddleCenter);
        estado = CrearTexto("", panel.transform.position + new Vector3(0, .02f, -.08f), .024f, new Color(1f, .72f, .08f), TextAnchor.MiddleCenter);
        selectorReto = CrearCaja("Selector_reto_nivel_3", raiz,
            panel.transform.position + new Vector3(.77f, -.43f, -.015f), new Vector3(.71f, .13f, .08f), plastico);
        textoReto = CrearTexto("PRÁCTICA · CAMBIAR", selectorReto.transform.position + Vector3.back * .044f,
            .012f, Color.white, TextAnchor.MiddleCenter);
        textoReto.transform.SetParent(selectorReto.transform, true);
        ayuda = CrearTexto("VR: stick izquierdo para moverte · lateral para agarrar\nPC: WASD · clic o Espacio para interactuar", panel.transform.position + new Vector3(0, -.25f, -.08f), .014f, Color.white, TextAnchor.MiddleCenter);
        luzAlerta = CrearCaja("Luz_alerta_contaminacion", raiz,
            panel.transform.position + new Vector3(1.04f, .24f, -.055f),
            new Vector3(.08f, .035f, .012f), contaminado);
        botonContinuar = CrearCaja("Boton_continuar_nivel_3", raiz,
            panel.transform.position + new Vector3(0, -.22f, -.08f), new Vector3(.68f, .17f, .055f), verde);
        var textoBoton = CrearTexto("CONTINUAR", botonContinuar.transform.position - Vector3.forward * .04f,
            .014f, Color.white, TextAnchor.MiddleCenter);
        textoBoton.transform.SetParent(botonContinuar.transform, true);
        botonContinuar.SetActive(false);
    }

    // Marca la operación indicada como completada. (CompletarParedDeEntrada).
void CompletarParedDeEntrada()
    {
        var pared = GameObject.Find("Pared_de_entrada")?.GetComponent<Renderer>();
        var piso = GameObject.Find("Piso")?.GetComponent<Renderer>();
        if (!pared || !piso || GameObject.Find("Pared_entrada_lateral_izquierda")) return;
        Bounds muro = pared.bounds;
        Bounds sala = piso.bounds;
        CrearTramoPared("Pared_entrada_lateral_izquierda", sala.min.x, muro.min.x, muro, pared);
        CrearTramoPared("Pared_entrada_lateral_derecha", muro.max.x, sala.max.x, muro, pared);
    }

    // Construye objetos o elementos de la escena. (CrearTramoPared).
void CrearTramoPared(string nombre, float bordeIzquierdo, float bordeDerecho, Bounds muro, Renderer referencia)
    {
        float ancho = bordeDerecho - bordeIzquierdo;
        if (ancho <= .01f) return;
        var tramo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tramo.name = nombre;
        tramo.transform.SetParent(referencia.transform.parent, true);
        tramo.transform.position = new Vector3((bordeIzquierdo + bordeDerecho) * .5f, muro.center.y, muro.center.z);
        tramo.transform.localScale = new Vector3(ancho + .04f, muro.size.y, muro.size.z);
        tramo.GetComponent<Renderer>().sharedMaterial = referencia.sharedMaterial;
    }

    // Implementa la operación Rotulo de este componente.
void Rotulo(string texto, Vector3 posicion)
    {
        var placa = CrearCaja("Placa_" + texto, estacion, posicion, new Vector3(.60f, .10f, .014f), oscuro);
        placa.GetComponent<Collider>().enabled = false;
        CrearTexto(texto, posicion - Vector3.forward * .009f, .011f, Color.white, TextAnchor.MiddleCenter);
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararEstante).
void PrepararEstante()
    {
        var estante = carrito.GetComponentsInChildren<MeshRenderer>()
            .Where(malla => malla.name.StartsWith("Estante"))
            .OrderByDescending(malla => malla.bounds.max.y).FirstOrDefault();
        alturaEstante = estante ? estante.bounds.max.y : Tope(carrito);
        // Deja apuntar a los instrumentos aunque el reborde del carrito sea más alto.
        var caja = carrito.GetComponent<BoxCollider>();
        float alto = carrito.InverseTransformPoint(new Vector3(carrito.position.x, alturaEstante, carrito.position.z)).y + .5f;
        caja.size = new Vector3(1f, alto, 1f);
        caja.center = new Vector3(0f, (alto - 1f) * .5f, 0f);
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararCamilla).
void PrepararCamilla()
    {
        var camilla = GameObject.Find("Camilla_del_nivel_3");
        var paciente = GameObject.Find("Modelo_paciente_integrado");
        if (!camilla || !paciente) return;

        var colchon = camilla.GetComponentsInChildren<MeshRenderer>()
            .FirstOrDefault(malla => malla.name == "Colchon_segmentado");
        if (!colchon) return;
        var mesaAnterior = GameObject.Find("Mesa_Instrumental");
        if (mesaAnterior) mesaAnterior.SetActive(false);

        // Centra el cuerpo sobre el colchón y lo apoya según la geometría visible.
        camilla.transform.localScale *= .79f;
        camilla.transform.position -= Vector3.up * LimitesVisibles(camilla).min.y;
        float largoPaciente = LimitesVisibles(paciente).size.z;
        if (largoPaciente > 0f)
            paciente.transform.localScale *= Mathf.Min(1f, (colchon.bounds.size.z - .04f) / largoPaciente);
        var giro = Quaternion.Euler(0f, -32f, 0f);
        paciente.transform.rotation = giro * paciente.transform.rotation;
        camilla.transform.rotation = giro * camilla.transform.rotation;
        Bounds superficie = colchon.bounds;
        Bounds cuerpo = LimitesVisibles(paciente);
        paciente.transform.position += new Vector3(
            superficie.center.x - cuerpo.center.x,
            superficie.max.y - cuerpo.min.y - .006f,
            superficie.center.z - cuerpo.center.z);

        var limite = CrearCaja("Limite_camilla", estacion,
            new Vector3(superficie.center.x, superficie.max.y * .5f, superficie.center.z),
            new Vector3(1.18f, superficie.max.y, 1.9f), oscuro);
        limite.transform.rotation = camilla.transform.rotation;
        limite.GetComponent<Renderer>().enabled = false;
    }

    // Implementa la operación LimitesVisibles de este componente.
static Bounds LimitesVisibles(GameObject objeto)
    {
        var partes = objeto.GetComponentsInChildren<Renderer>();
        var limites = new Bounds(objeto.transform.position, Vector3.zero);
        bool primera = true;
        foreach (var parte in partes)
        {
            if (!parte.enabled) continue;
            if (primera) limites = parte.bounds;
            else limites.Encapsulate(parte.bounds);
            primera = false;
        }
        return limites;
    }

    // Construye objetos o elementos de la escena. (CrearInstrumento).
void CrearInstrumento(string nombre, Vector3 posicion, Vector3 escala)
    {
        var g = CrearModelo(nombre, contaminados.Count, posicion, escala, acero[contaminados.Count]);
        Apoyar(g, posicion, Tope(pano));
        contaminados.Add(g);
        var marca = CrearCaja("Marcador_" + nombre, estacion,
            new Vector3(posicion.x, Tope(pano) + .009f, posicion.z - .225f),
            new Vector3(.31f, .006f, .085f), contaminado);
        marcadores.Add(marca);
    }

    // Procesa la acción del jugador sobre los objetivos. (Interactuar).
void Interactuar(Ray rayo)
    {
        GameObject objetivo = LanzarRayo(rayo);
        if (fase == 0)
        {
            if (objetivo == selectorReto)
            {
                retoNivelTres = !retoNivelTres;
                textoReto.text = retoNivelTres ? "RETO · CAMBIAR" : "PRÁCTICA · CAMBIAR";
                return;
            }
            if (objetivo && (objetivo.name.Contains("Panel_alerta") || objetivo == luzAlerta))
            {
                if (retoNivelTres) RedistribuirContaminados();
                selectorReto.SetActive(false);
                Avanzar();
            }
            else Mensaje("Revisa primero el panel rojo de alerta");
            return;
        }
        if (fase == 1) { if (EsContaminado(objetivo) && !objetivo.name.Contains("Identificado")) { objetivo.name += "_Identificado"; identificados++; ConfirmarMarca(objetivo); Mensaje("Contaminación identificada: " + identificados + "/3"); if (identificados == 3) Avanzar(); } else Mensaje("Selecciona un instrumento con marca roja"); return; }
        if (fase == 2)
        {
            if (objetivo == contenedor.gameObject) Avanzar();
            else Mensaje("Apunta al contenedor naranja");
            return;
        }
        if (fase == 10)
        {
            if (objetivo == botonContinuar) IrSiguienteNivel();
            return;
        }
        if (EsFaseDeAgarre())
        {
            Mensaje("Mantén el agarre lateral o el clic derecho");
            return;
        }
        if (fase == 7) { if (objetivo == bandeja.gameObject || objetivo == pano.gameObject || objetivo == luzAlerta) { verificado = separados == 3 && panoCambiado && bandejaLimpia; if (verificado) Avanzar(); else Mensaje("Todavía hay una fuente de contaminación"); } else Mensaje("Revisa la bandeja y la luz de alerta"); return; }
        if (fase == 9) { if (objetivo && objetivo.name.Contains("Panel_alerta")) Completar(); else Mensaje("Confirma el estado en el panel"); }
    }

    // Lee datos o entradas del sistema. (LeerDireccionMovimiento).
Vector2 LeerDireccionMovimiento()
    {
        var entrada = Vector2.zero;
        if (Input.GetKey(KeyCode.W)) entrada.y++;
        if (Input.GetKey(KeyCode.S)) entrada.y--;
        if (Input.GetKey(KeyCode.D)) entrada.x++;
        if (Input.GetKey(KeyCode.A)) entrada.x--;
        if (entrada != Vector2.zero) return Vector2.ClampMagnitude(entrada, 1f);

        dispositivos.Clear();
        InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, dispositivos);
        foreach (var mando in dispositivos)
            if (mando.isValid && mando.TryGetFeatureValue(CommonUsages.primary2DAxis, out var eje) && eje.sqrMagnitude > .0225f)
                return Vector2.ClampMagnitude(eje, 1f);
        return Vector2.zero;
    }

    // Desplaza el jugador u objeto según la entrada recibida. (MoverJugador).
void MoverJugador(Vector2 entrada, Vector3? puntoPiso, float segundos)
    {
        if (!jugador) return;
        if (entrada.sqrMagnitude > 0f)
        {
            var frente = Vector3.ProjectOnPlane(camara.forward, Vector3.up).normalized;
            var derecha = Vector3.Cross(Vector3.up, frente);
            MoverHacia(jugador.position + (frente * entrada.y + derecha * entrada.x) * (segundos * 1.5f), segundos);
            return;
        }
        if (puntoPiso.HasValue) MoverHacia(puntoPiso.Value, segundos);
    }

    // Devuelve si el objeto o estado satisface la condición indicada. (EsPisoDeMovimiento).
bool EsPisoDeMovimiento(RaycastHit golpe) => jugador
        && golpe.collider.name == "Piso" && golpe.normal.y >= .72f;

    // Desplaza el jugador u objeto según la entrada recibida. (MoverHacia).
void MoverHacia(Vector3 destino, float segundos)
    {
        destino.x = Mathf.Clamp(destino.x, -3.3f, 3.3f);
        destino.z = Mathf.Clamp(destino.z, -3.55f, 3.35f);
        Vector3 desplazamiento = destino - jugador.position;
        desplazamiento.y = 0f;
        desplazamiento = Vector3.ClampMagnitude(desplazamiento, segundos * 2.4f);
        if (cuerpoJugador && cuerpoJugador.enabled) cuerpoJugador.Move(desplazamiento);
        else jugador.position += desplazamiento;
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararZonasLimpieza).
void PrepararZonasLimpieza()
    {
        Bounds superficie = bandeja.GetComponent<Collider>().bounds;
        for (int i = 0; i < zonasLimpieza.Length; i++)
        {
            var posicion = new Vector3(
                Mathf.Lerp(superficie.min.x, superficie.max.x, (i + .5f) / zonasLimpieza.Length),
                superficie.max.y + .002f, superficie.center.z);
            var zona = CrearCaja("Zona_limpieza_" + (i + 1), estacion, posicion,
                new Vector3(.48f, .004f, .42f), panoUsado);
            zona.GetComponent<Collider>().enabled = false;
            zonasLimpieza[i] = zona.transform;
        }
        MostrarLimpieza(0);
    }

    // Retira o reinicia los datos temporales. (LimpiarBandeja).
void LimpiarBandeja(Ray ray, bool pulsado, float segundos)
    {
        var superficie = bandeja.GetComponent<Collider>();
        if (!pulsado || !superficie.Raycast(ray, out RaycastHit golpe, 8f) || golpe.normal.y < .7f) return;

        var limites = superficie.bounds;
        float fraccion = Mathf.InverseLerp(limites.min.x, limites.max.x, golpe.point.x);
        int zona = Mathf.Min(limpieza.Length - 1, (int)(fraccion * limpieza.Length));
        if (limpieza[zona] >= SegundosPorZona) return;
        limpieza[zona] = Mathf.Min(SegundosPorZona, limpieza[zona] + segundos);
        var mancha = zonasLimpieza[zona];
        float restante = 1f - limpieza[zona] / SegundosPorZona;
        mancha.localScale = new Vector3(.10f + .38f * restante, .004f, .055f + .365f * restante);
        if (restante <= 0f) mancha.GetComponent<Renderer>().sharedMaterial = verde;

        int completas = limpieza.Count(tiempo => tiempo >= SegundosPorZona);
        MostrarLimpieza(completas);
        if (completas < limpieza.Length) return;

        foreach (var marca in zonasLimpieza) marca.gameObject.SetActive(false);
        pano = panoLimpio;
        pano.gameObject.SetActive(true);
        bandejaLimpia = true;
        CrearInstrumentosLimpios();
        Avanzar();
    }

    // Presenta información o activa la visualización indicada. (MostrarLimpieza).
void MostrarLimpieza(int completas)
    {
        int porcentaje = Mathf.RoundToInt(limpieza.Sum() * 100f / (limpieza.Length * SegundosPorZona));
        estado.text = $"FASE 6/10 · LIMPIEZA\nMantén el gatillo · {completas}/{limpieza.Length} · {porcentaje}%";
    }

    // Adjunta un objeto a la mano para permitir manipularlo. (Agarrar).
void Agarrar(Ray ray)
    {
        var objeto = LanzarRayo(ray);
        if (fase == 6 && !SePuedeAgarrar(objeto) &&
            Physics.SphereCast(ray, .06f, out RaycastHit golpe, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            SePuedeAgarrar(golpe.collider.gameObject))
            objeto = golpe.collider.gameObject;
        if (!SePuedeAgarrar(objeto))
        {
            float mejor = .22f;
            objeto = null;
            foreach (var col in Physics.OverlapSphere(ray.origin, mejor, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
            {
                float distancia = Vector3.Distance(ray.origin, col.ClosestPoint(ray.origin));
                if (distancia > mejor || !SePuedeAgarrar(col.gameObject)) continue;
                mejor = distancia;
                objeto = col.gameObject;
            }
        }
        if (!objeto)
        {
            Mensaje("Acerca el mando o apunta al objeto indicado");
            return;
        }
        enMano = objeto;
        origenAgarre = objeto.transform.position;
        rotacionAgarre = objeto.transform.rotation;
        distanciaAgarre = Mathf.Clamp(Vector3.Dot(origenAgarre - ray.origin, ray.direction), .18f, 6f);
        objeto.GetComponent<Collider>().enabled = false;
    }

    // Implementa la operación SePuedeAgarrar de este componente.
bool SePuedeAgarrar(GameObject objeto) => objeto && (
        fase == 3 && EsContaminado(objeto)
        || fase == 4 && objeto == pano.gameObject
        || fase == 6 && objeto.name == NombreOrden(ordenCorrecto)
        || fase == 8 && objeto == etiqueta);

    // Implementa la operación Sobre de este componente.
bool Sobre(Ray ray, Transform destino, bool vr)
    {
        if (destino.GetComponent<Collider>().Raycast(ray, out _, 8f)) return true;
        if (!vr) return false;
        var zona = destino.GetComponent<Collider>().bounds;
        zona.Expand(new Vector3(.3f, .65f, .3f));
        return zona.Contains(enMano.transform.position);
    }

    // Implementa la operación DestinoDeColocacion de este componente.
Transform DestinoDeColocacion()
    {
        switch (fase)
        {
            case 3:
            case 4: return contenedor;
            case 6: return estacion.Find("Soporte_" + Modelos[ordenCorrecto]);
            case 8: return pano;
            default: return null;
        }
    }

    // Actualiza la representación visual de la interacción. (DibujarContorno).
void DibujarContorno(Transform destino, bool listo)
    {
        contorno.enabled = destino != null;
        if (!destino) return;
        var caja = destino.GetComponent<Collider>().bounds;
        caja.Expand(.026f);
        var min = caja.min;
        var max = caja.max;
        var color = listo ? verde : amarillo;
        contorno.sharedMaterial = color;
        bool vertical = destino == panelAlerta || destino == botonContinuar.transform;
        float y = vertical ? min.y : max.y;
        float z = vertical ? min.z : max.z;
        contorno.SetPosition(0, new Vector3(min.x, y, min.z));
        contorno.SetPosition(1, new Vector3(max.x, y, min.z));
        contorno.SetPosition(2, new Vector3(max.x, max.y, z));
        contorno.SetPosition(3, new Vector3(min.x, max.y, z));
    }

    // Libera el objeto manipulado y restaura su comportamiento físico. (Soltar).
void Soltar(Ray ray, bool vr)
    {
        var objeto = enMano;
        bool colocado = false;
        switch (fase)
        {
            case 3:
                if (Sobre(ray, contenedor, vr))
                {
                    objeto.SetActive(false);
                    colocado = true;
                    marcadores[contaminados.IndexOf(objeto)].SetActive(false);
                    if (++separados == 3) Avanzar();
                }
                break;
            case 4:
                if (Sobre(ray, contenedor, vr))
                {
                    objeto.SetActive(false);
                    panoCambiado = true;
                    colocado = true;
                    Avanzar();
                }
                break;
            case 6:
                var soporte = estacion.Find("Soporte_" + Modelos[ordenCorrecto]);
                if (Sobre(ray, soporte, vr))
                {
                    objeto.transform.rotation = soporte.rotation;
                    Apoyar(objeto, Puesto(ordenCorrecto), Tope(soporte));
                    colocado = true;
                    if (++ordenCorrecto == 3) Avanzar();
                    else MostrarFase();
                }
                break;
            case 8:
                if (Sobre(ray, bandeja, vr) || Sobre(ray, pano, vr))
                {
                    objeto.transform.rotation = rotacionAgarre;
                    Apoyar(objeto, bandeja.position + new Vector3(.63f, 0, -.25f), Tope(pano));
                    colocado = true;
                    Avanzar();
                }
                break;
        }
        if (!colocado)
        {
            objeto.transform.position = origenAgarre;
            Mensaje(fase == 3 || fase == 4 ? "Suelta sobre el contenedor"
                : fase == 6 ? "Suelta sobre el soporte marcado" : "Suelta sobre la bandeja");
        }
        if (!colocado) objeto.transform.rotation = rotacionAgarre;
        objeto.GetComponent<Collider>().enabled = true;
        enMano = null;
    }

    // Ejecuta la acción o consulta indicada. (LanzarRayo).
GameObject LanzarRayo(Ray rayo)
    {
        return BuscarImpactoRayo(rayo, out RaycastHit golpe) ? ObjetoDeMarca(golpe.collider.gameObject) : null;
    }

    // Implementa la operación ObjetoDeMarca de este componente.
GameObject ObjetoDeMarca(GameObject objeto)
    {
        if (fase != 1 && fase != 3) return objeto;
        int indice = marcadores.IndexOf(objeto);
        return indice >= 0 ? contaminados[indice] : objeto;
    }

    // Construye objetos o elementos de la escena. (CrearModelo).
GameObject CrearModelo(string nombre, int indice, Vector3 posicion, Vector3 escala, Material material)
    {
        escala *= .58f;
        if (!modelos[indice] || modelos[indice].GetComponentsInChildren<MeshRenderer>(true).Length == 0)
            return CrearCaja(nombre, estacion, posicion, escala, material);
        var objetivo = new GameObject(nombre);
        objetivo.transform.SetParent(estacion);
        objetivo.transform.position = posicion;
        var copia = Instantiate(modelos[indice], objetivo.transform);
        copia.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        copia.transform.localScale = Vector3.one;
        copia.SetActive(true);
        foreach (var col in copia.GetComponentsInChildren<Collider>()) col.enabled = false;
        var renders = copia.GetComponentsInChildren<MeshRenderer>();
        var limites = renders[0].bounds;
        foreach (var render in renders)
        {
            limites.Encapsulate(render.bounds);
            var materiales = render.sharedMaterials;
            for (int i = 0; i < materiales.Length; i++) materiales[i] = material;
            render.sharedMaterials = materiales;
        }
        float largo = Mathf.Max(limites.size.x, limites.size.y, limites.size.z);
        float factor = escala.x / Mathf.Max(.001f, largo);
        copia.transform.localScale *= factor;
        copia.transform.position -= (limites.center - posicion) * factor;
        objetivo.AddComponent<BoxCollider>().size = Vector3.Max(limites.size * factor, new Vector3(.24f, .07f, .12f));
        return objetivo;
    }

    // Implementa la operación Puesto de este componente.
Vector3 Puesto(int i) => new Vector3(-1.13f + i * .58f, 1.04f, -.44f);

    // Implementa la operación Tope de este componente.
static float Tope(Transform superficie) => superficie.position.y + superficie.lossyScale.y * .5f;

    // Implementa la operación Apoyar de este componente.
static void Apoyar(GameObject objeto, Vector3 posicion, float altura)
    {
        objeto.transform.position = posicion;
        float baseVisible = float.PositiveInfinity;
        foreach (var render in objeto.GetComponentsInChildren<Renderer>())
            baseVisible = Mathf.Min(baseVisible, render.bounds.min.y);
        if (!float.IsPositiveInfinity(baseVisible))
            objeto.transform.position += Vector3.up * (altura - baseVisible);
    }

    // Construye objetos o elementos de la escena. (CrearInstrumentosLimpios).
void CrearInstrumentosLimpios()
    {
        for (int i = 0; i < 3; i++)
        {
            var soporte = Puesto(i);
            soporte.y = Tope(pano) + .015f;
            CrearAccesorio(ModelosSoportes[i], "Soporte_" + Modelos[i], estacion, soporte, new Vector3(.5f, .03f, .27f), coloresSoportes[i]);
            CrearTexto((i + 1) + ". " + new[] { "Bisturí", "Tijeras", "Pinza" }[i],
                Puesto(i) + new Vector3(0, -.1f, -.23f), .012f, Color.white, TextAnchor.MiddleCenter);
            var posicion = carrito.position + new Vector3(-.265f + .265f * i, 0, -.12f);
            var instrumento = CrearModelo(NombreOrden(i), i, posicion, new Vector3(.44f, .08f, .15f), acero[i]);
            instrumento.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            Apoyar(instrumento, posicion, alturaEstante);
        }
        var posicionEtiqueta = new Vector3(carrito.position.x, alturaEstante + .01f, carrito.position.z - .2f);
        etiqueta = CrearAccesorio("Etiqueta", "Etiquetas_correspondientes", estacion,
            posicionEtiqueta, new Vector3(.38f, .02f, .28f), papel);
        etiqueta.SetActive(false);
    }

    // Devuelve el nombre descriptivo del elemento. (NombreOrden).
string NombreOrden(int i) { return i == 0 ? "Bisturi_limpio" : i == 1 ? "Tijeras_limpias" : "Pinza_limpia"; }
    // Devuelve si el objeto o estado satisface la condición indicada. (EsContaminado).
bool EsContaminado(GameObject g) { return g && contaminados.Contains(g); }
    // Confirma la acción indicada. (ConfirmarMarca).
void ConfirmarMarca(GameObject g)
    {
        var marca = marcadores[contaminados.IndexOf(g)];
        marca.GetComponent<Renderer>().sharedMaterial = amarillo;
    }
    // Implementa la operación Avanzar de este componente.
void Avanzar()
    {
        fase++;
        mensajeHasta = 0;
        RegistrarEstado(fase, fase < Fases.Length ? Fases[fase] : "nivel completado");
        if (fase == 4)
        {
            // Al retirar el instrumental el paño queda recogido en el centro de la bandeja.
            pano.localScale = new Vector3(.49f, .012f, .33f);
            pano.position = new Vector3(bandeja.position.x, Tope(bandeja) + .006f, bandeja.position.z);
            PintarAccesorio(pano, "Pano", panoUsado);
            ActualizarMarcaObjetivo();
        }
        if (fase == 8) etiqueta.SetActive(true);
        if (fase == 5) PrepararZonasLimpieza();
        else MostrarFase();
    }
    // Presenta información o activa la visualización indicada. (MostrarFase).
void MostrarFase()
    {
        if (!estado || fase >= Fases.Length) return;
        RegistrarEstado(fase, Fases[fase]);
        if (fase == 5) MostrarLimpieza(limpieza.Count(tiempo => tiempo >= SegundosPorZona));
        else
        {
            string objetivo = fase == 6 ? $"Instrumentos colocados · {ordenCorrecto}/3" : Fases[fase];
            estado.text = "FASE " + (fase + 1) + "/10\n" + objetivo;
        }
    }

    // Implementa la operación RedistribuirContaminados de este componente.
void RedistribuirContaminados()
    {
        // Cambia las posiciones antes de mostrar las marcas del reto.
        int desplazamiento = Random.Range(1, contaminados.Count);
        var posiciones = contaminados.Select(objeto => objeto.transform.position).ToArray();
        for (int i = 0; i < contaminados.Count; i++)
        {
            Vector3 destino = posiciones[(i + desplazamiento) % posiciones.Length];
            marcadores[i].transform.position += destino - posiciones[i];
            contaminados[i].transform.position = destino;
        }
        Physics.SyncTransforms();
    }
    // Implementa la operación Mensaje de este componente.
void Mensaje(string texto) { if (estado) estado.text = texto; mensajeHasta = Time.time + 1.4f; }
    // Marca la operación indicada como completada. (Completar).
void Completar()
    {
        fase = 10;
        mensajeHasta = 0;
        estado.text = "CAMPO SEGURO\n10/10 fases completadas";
        estado.color = verde.color;
        ayuda.gameObject.SetActive(false);
        luzAlerta.GetComponent<Renderer>().sharedMaterial = verde;
        botonContinuar.SetActive(true);
    }
    // Implementa la operación IrSiguienteNivel de este componente.
void IrSiguienteNivel() { SceneManager.LoadScene("Nivel_4_Recuperacion"); }

    // Construye objetos o elementos de la escena. (CrearAccesorio).
GameObject CrearAccesorio(string recurso, string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        var objeto = CrearCaja(nombre, padre, posicion, escala, material);
        var modelo = Resources.Load<GameObject>("Nivel3/" + recurso);
        if (!modelo) return objeto;

        var visual = Instantiate(modelo, objeto.transform);
        visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        visual.transform.localScale = Vector3.one;
        var mallas = visual.GetComponentsInChildren<MeshFilter>();
        if (mallas.Length == 0)
        {
            visual.SetActive(false);
            return objeto;
        }

        var limites = new Bounds();
        bool primerPunto = true;
        foreach (var malla in mallas)
        {
            if (!malla.sharedMesh) continue;
            var local = malla.sharedMesh.bounds;
            var aCaja = objeto.transform.worldToLocalMatrix * malla.transform.localToWorldMatrix;
            for (int esquina = 0; esquina < 8; esquina++)
            {
                var punto = new Vector3(
                    (esquina & 1) == 0 ? local.min.x : local.max.x,
                    (esquina & 2) == 0 ? local.min.y : local.max.y,
                    (esquina & 4) == 0 ? local.min.z : local.max.z);
                punto = aCaja.MultiplyPoint3x4(punto);
                if (primerPunto) { limites = new Bounds(punto, Vector3.zero); primerPunto = false; }
                else limites.Encapsulate(punto);
            }
        }
        if (primerPunto)
        {
            visual.SetActive(false);
            return objeto;
        }

        var tamano = limites.size;
        var ajuste = new Vector3(1f / Mathf.Max(.001f, tamano.x),
            1f / Mathf.Max(.001f, tamano.y), 1f / Mathf.Max(.001f, tamano.z));
        visual.transform.localScale = ajuste;
        visual.transform.localPosition = -Vector3.Scale(limites.center, ajuste);
        foreach (var col in visual.GetComponentsInChildren<Collider>()) col.enabled = false;
        objeto.GetComponent<Renderer>().enabled = false;
        PintarAccesorio(objeto.transform, recurso, material);
        return objeto;
    }

    // Implementa la operación PintarAccesorio de este componente.
void PintarAccesorio(Transform accesorio, string recurso, Material material)
    {
        foreach (var render in accesorio.GetComponentsInChildren<Renderer>())
        {
            string pieza = render.name.Split('.')[0];
            Material acabado = material;
            if (recurso == "Carrito")
            {
                if (pieza == "Rueda") acabado = gomaRuedas;
                else if (pieza == "Columna" || pieza == "Tirador" || pieza == "Estante") acabado = metalCarrito;
            }
            // Implementa la operación if de este componente.
else if (recurso == "Contenedor")
            {
                if (pieza == "Tapa") acabado = tapaContenedor;
                else if (pieza == "Boca") acabado = bocaContenedor;
            }
            else if (recurso == "Bandeja" && pieza == "Guia") acabado = guiaBandeja;
            else if (recurso.StartsWith("Soporte") && pieza == "Base") acabado = baseSoporte;
            else if (recurso == "Pano" && pieza == "Trama")
                acabado = material == panoUsado ? tramaUsada : tramaLimpia;

            var materiales = render.sharedMaterials;
            for (int i = 0; i < materiales.Length; i++) materiales[i] = acabado;
            render.sharedMaterials = materiales;
        }
    }

    // Construye objetos o elementos de la escena. (CrearCaja).
GameObject CrearCaja(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = nombre; if (padre) g.transform.SetParent(padre); g.transform.position = posicion; g.transform.localScale = escala; g.GetComponent<Renderer>().material = material; return g;
    }

    // Construye objetos o elementos de la escena. (CrearTexto).
TextMesh CrearTexto(string contenido, Vector3 posicion, float tamano, Color color, TextAnchor ancla)
    {
        var g = new GameObject("Texto_" + contenido.Replace(' ', '_')); g.transform.position = posicion; g.transform.rotation = Quaternion.identity;
        var t = g.AddComponent<TextMesh>(); t.text = contenido; t.fontSize = 48; t.characterSize = tamano; t.anchor = ancla; t.alignment = TextAlignment.Center; t.color = color; t.fontStyle = FontStyle.Bold; return t;
    }
}
