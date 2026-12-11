// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

/// <summary>
/// Lobby VR del simulador: sala clínica estilizada, selección directa de niveles
/// con el rayo derecho y página de controles. La geometría se mantiene ligera
/// para Quest y no depende de los modelos del quirófano.
/// </summary>
public sealed class MenuProfesionalVR : MonoBehaviour
{
    sealed class TarjetaNivel
    {
        public Collider collider;
        public Transform visual;
        public Material material;
        public Color acento;
        public string escena;
    }

    const int CapaInteractiva = 2;
    const float DistanciaRayo = 12f;
    static readonly Color Cian = new Color(.24f, .92f, .87f);
    static readonly Color Fondo = new Color(.018f, .038f, .058f);
    static readonly Color Tarjeta = new Color(.035f, .075f, .105f);

    readonly List<InputDevice> dispositivos = new List<InputDevice>(2);
    readonly List<TarjetaNivel> tarjetas = new List<TarjetaNivel>(5);
    readonly Dictionary<Collider, int> acciones = new Dictionary<Collider, int>();

    Camera camara;
    Transform raizMenu;
    LineRenderer rayo;
    GameObject puntoRayo;
    Transform paginaControles;
    Collider botonControles;
    Collider botonVolver;
    Collider botonSalir;
    int nivelEnFoco = -1;
    int nivelAnterior = -2;
    bool controlesAbiertos;
    bool gatilloAnterior;
    Material materialRayo;

    // Inicializa el componente y prepara sus referencias y estado inicial. (Start).
void Start()
    {
        camara = Camera.main;
        if (!camara)
        {
            Debug.LogError("MenuProfesionalVR necesita una cámara con tag MainCamera.");
            enabled = false;
            return;
        }

        CrearSala();
        CrearInterfaz();
        CrearRayo();
    }

    // Actualiza la lógica del componente en cada frame. (Update).
void Update()
    {
        if (!rayo || !puntoRayo) return;
        if (!LeerRayo(out Ray lectura, out bool gatillo))
        {
            if (rayo) rayo.enabled = false;
            if (puntoRayo) puntoRayo.SetActive(false);
            gatilloAnterior = false;
            Enfocar(-1);
            return;
        }

        bool acierto = Physics.Raycast(lectura, out RaycastHit impacto, DistanciaRayo,
            1 << CapaInteractiva, QueryTriggerInteraction.Ignore);
        rayo.enabled = true;
        rayo.SetPosition(0, lectura.origin);
        rayo.SetPosition(1, acierto ? impacto.point : lectura.origin + lectura.direction * DistanciaRayo);
        puntoRayo.SetActive(acierto);
        if (acierto) puntoRayo.transform.position = impacto.point;

        int foco = -1;
        if (acierto && acciones.TryGetValue(impacto.collider, out int accion)) foco = accion;
        Enfocar(foco);


        if (((gatillo && !gatilloAnterior) || Input.GetMouseButtonDown(0)) &&
            acierto && acciones.TryGetValue(impacto.collider, out accion))
            EjecutarAccion(accion);
        gatilloAnterior = gatillo;
    }

    // Construye objetos o elementos de la escena. (CrearSala).
void CrearSala()
    {
        Vector3 adelante = Vector3.ProjectOnPlane(camara.transform.forward, Vector3.up).normalized;
        if (adelante.sqrMagnitude < .01f) adelante = Vector3.forward;
        Transform sala = new GameObject("Vestibulo_Medico_VR").transform;
        sala.SetPositionAndRotation(new Vector3(camara.transform.position.x, 0f, camara.transform.position.z),
            Quaternion.LookRotation(adelante, Vector3.up));

        Material piso = CrearMaterial(new Color(.025f, .055f, .075f), .24f, .72f);
        Material muro = CrearMaterial(new Color(.035f, .075f, .105f), .12f, .46f);
        Material muroLateral = CrearMaterial(new Color(.022f, .052f, .074f), .08f, .35f);
        Material metal = CrearMaterial(new Color(.075f, .15f, .18f), .48f, .7f);
        Material luzCian = CrearMaterial(Cian, 0f, .25f, Cian * 1.6f);
        Material luzAzul = CrearMaterial(new Color(.2f, .55f, .95f), 0f, .2f, new Color(.12f, .4f, 1f));

        Caja("Piso", sala, new Vector3(0, -.16f, 3.2f), new Vector3(14, .32f, 18), piso);
        Caja("Muro_fondo", sala, new Vector3(0, 3.2f, 9.1f), new Vector3(14, 6.6f, .32f), muro);
        // Cierra el extremo detrás del jugador, alineado con los laterales.
        Caja("Muro_posterior", sala, new Vector3(0, 3.2f, -2.7f), new Vector3(14, 6.6f, .32f), muro);
        Caja("Muro_izquierdo", sala, new Vector3(-7f, 3.2f, 3.3f), new Vector3(.32f, 6.6f, 12f), muroLateral);
        Caja("Muro_derecho", sala, new Vector3(7f, 3.2f, 3.3f), new Vector3(.32f, 6.6f, 12f), muroLateral);
        Caja("Techo", sala, new Vector3(0, 6.45f, 3.2f), new Vector3(14, .22f, 12f), muroLateral);

        // Costillas arquitectónicas y guías de luz dan profundidad sin llenar
        // el lobby de equipo quirúrgico ni sobrecargar el render de Quest.
        for (int lado = -1; lado <= 1; lado += 2)
        {
            float x = lado * 4.8f;
            Caja("Columna_escenica", sala, new Vector3(x, 2.4f, 5.3f), new Vector3(.34f, 4.8f, .42f), metal);
            Caja("Luz_vertical", sala, new Vector3(x - lado * .2f, 2.45f, 5.05f), new Vector3(.035f, 3.6f, .035f), lado < 0 ? luzCian : luzAzul);
            Caja("Panel_lateral", sala, new Vector3(lado * 6.72f, 2.55f, 2.4f), new Vector3(.12f, 3.8f, 2.1f), muro);
        }

        for (int i = -4; i <= 4; i++)
            Caja("Linea_guia_piso", sala, new Vector3(i * .72f, .006f, 3.2f), new Vector3(.012f, .012f, 12f),
                i == 0 ? luzCian : metal);
        Caja("Franja_piso", sala, new Vector3(0, .012f, 1.1f), new Vector3(5.8f, .018f, .035f), luzCian);

        GameObject luzPrincipal = new GameObject("Luz_ambiental_lobby");
        luzPrincipal.transform.SetParent(sala, false);
        luzPrincipal.transform.localRotation = Quaternion.Euler(48f, -28f, 0f);
        Light luz = luzPrincipal.AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.color = new Color(.72f, .86f, 1f);
        luz.intensity = 1.05f;
        luz.shadows = LightShadows.None;

        GameObject luzAcento = new GameObject("Luz_acento_cian");
        luzAcento.transform.SetParent(sala, false);
        luzAcento.transform.localPosition = new Vector3(-3.7f, 3.4f, 3.2f);
        Light puntual = luzAcento.AddComponent<Light>();
        puntual.type = LightType.Point;
        puntual.range = 6f;
        puntual.intensity = .8f;
        puntual.color = new Color(.12f, .78f, .82f);
        puntual.shadows = LightShadows.None;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.25f, .32f, .4f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.045f, .085f, .11f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 12f;
        RenderSettings.fogEndDistance = 32f;
    }

    // Construye objetos o elementos de la escena. (CrearInterfaz).
void CrearInterfaz()
    {
        Vector3 adelante = Vector3.ProjectOnPlane(camara.transform.forward, Vector3.up).normalized;
        if (adelante.sqrMagnitude < .01f) adelante = Vector3.forward;
        raizMenu = new GameObject("Interfaz_Menu_MedicosVR").transform;
        raizMenu.SetPositionAndRotation(camara.transform.position + adelante * 4.5f,
            Quaternion.LookRotation(-adelante, Vector3.up));

        Material placa = CrearMaterial(Fondo, .18f, .62f);
        Material filo = CrearMaterial(Cian, .08f, .35f, Cian * .9f);
        Cubo("Panel_principal", raizMenu, new Vector3(0, 0, -.13f), new Vector3(4.35f, 3.66f, .2f), placa);
        Cubo("Borde_superior", raizMenu, new Vector3(0, 1.79f, -.015f), new Vector3(4.35f, .035f, .04f), filo);
        Cubo("Borde_inferior", raizMenu, new Vector3(0, -1.79f, -.015f), new Vector3(4.35f, .018f, .04f), filo);
        Cubo("Marca_esquina", raizMenu, new Vector3(-2.04f, 1.55f, -.005f), new Vector3(.08f, .3f, .045f), filo);

        CrearTexto("Marca_superior", "CENTRO DE ENTRENAMIENTO CLÍNICO", 17, .075f,
            new Vector3(0, 1.52f, .025f), new Color(.57f, .77f, .82f));
        CrearTexto("Titulo", "MEDIVR", 78, .17f, new Vector3(0, 1.12f, .025f), Color.white);
        CrearTexto("Bajada", "SIMULACIÓN QUIRÚRGICA EN REALIDAD VIRTUAL", 16, .07f,
            new Vector3(0, .82f, .025f), new Color(.56f, .72f, .79f));
        CrearTexto("Instruccion_seleccion", "SELECCIONA UN NIVEL", 17, .075f,
            new Vector3(0, .52f, .025f), Cian);

        Vector2[] posiciones =
        {
            new Vector2(1.36f, -.02f), new Vector2(0f, -.02f), new Vector2(-1.36f, -.02f),
            new Vector2(.68f, -.85f), new Vector2(-.68f, -.85f)
        };
        string[] escenas =
        {
            "Nivel_1_Quirofano", "Nivel_2_Urgencias", "Nivel_3_Preparacion",
            "Nivel_4_Recuperacion", "Nivel_5_Estabilizacion"
        };
        string[] nombres = { "QUIRÓFANO", "URGENCIAS", "PREPARACIÓN", "RECUPERACIÓN", "ESTABILIZACIÓN" };
        string[] descripciones =
        {
            "Extirpación del tumor", "Atención de emergencia", "Preparación del paciente",
            "Cuidados postoperatorios", "Cirugía cervical"
        };
        Color[] acentos =
        {
            new Color(.2f, .88f, .78f), new Color(.24f, .62f, 1f), new Color(.62f, .55f, 1f),
            new Color(1f, .68f, .32f), new Color(1f, .4f, .62f)
        };

        for (int i = 0; i < posiciones.Length; i++)
            CrearTarjeta(i, posiciones[i], escenas[i], nombres[i], descripciones[i], acentos[i]);

        CrearTexto("Ayuda_rayo", "APUNTA CON EL RAYO AZUL  ·  PULSA EL GATILLO PARA ENTRAR", 14, .06f,
            new Vector3(0, -1.48f, .025f), new Color(.62f, .76f, .81f));
        botonControles = CrearBotonSimple("Controles", "CONTROLES", new Vector3(-1.35f, -1.67f, .01f),
            new Vector2(.95f, .22f), new Color(.055f, .15f, .19f), 10);
        botonSalir = CrearBotonSimple("Salir", "SALIR", new Vector3(1.35f, -1.67f, .01f),
            new Vector2(.75f, .22f), new Color(.19f, .085f, .12f), 11);

        CrearPaginaControles();
    }

    // Construye objetos o elementos de la escena. (CrearTarjeta).
void CrearTarjeta(int indice, Vector2 posicion, string escena, string titulo, string descripcion, Color acento)
    {
        Transform tarjeta = new GameObject("Tarjeta_Nivel_" + (indice + 1)).transform;
        tarjeta.SetParent(raizMenu, false);
        tarjeta.localPosition = new Vector3(posicion.x, posicion.y, 0f);
        tarjeta.localScale = Vector3.one;

        GameObject cara = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cara.name = "Seleccionar_Nivel_" + (indice + 1);
        cara.layer = CapaInteractiva;
        cara.transform.SetParent(tarjeta, false);
        cara.transform.localScale = new Vector3(1.22f, .7f, .1f);
        Material mat = CrearMaterial(Tarjeta, .12f, .56f);
        cara.GetComponent<Renderer>().sharedMaterial = mat;
        BoxCollider col = cara.GetComponent<BoxCollider>();
        col.size = new Vector3(1.22f, .7f, .42f);
        acciones[col] = indice;

        Cubo("Acento", tarjeta, new Vector3(.565f, 0f, .075f), new Vector3(.045f, .7f, .04f),
            CrearMaterial(acento, .05f, .4f, acento * .8f));
        CrearTexto("Numero_" + indice, (indice + 1).ToString("00"), 35, .11f,
            new Vector3(.38f, .19f, .085f), acento, tarjeta);
        CrearTexto("Nombre_" + indice, titulo, 20, .083f,
            new Vector3(-.04f, .09f, .085f), Color.white, tarjeta);
        CrearTexto("Descripcion_" + indice, descripcion, 14, .05f,
            new Vector3(-.04f, -.16f, .085f), new Color(.62f, .73f, .78f), tarjeta);

        tarjetas.Add(new TarjetaNivel { collider = col, visual = tarjeta, material = mat, acento = acento, escena = escena });
    }

    // Construye objetos o elementos de la escena. (CrearBotonSimple).
Collider CrearBotonSimple(string nombre, string texto, Vector3 posicion, Vector2 tamano, Color color, int accion)
    {
        GameObject boton = GameObject.CreatePrimitive(PrimitiveType.Cube);
        boton.name = "Boton_" + nombre;
        boton.layer = CapaInteractiva;
        boton.transform.SetParent(raizMenu, false);
        boton.transform.localPosition = posicion;
        boton.transform.localScale = new Vector3(tamano.x, tamano.y, .07f);
        Material mat = CrearMaterial(color, .08f, .45f);
        boton.GetComponent<Renderer>().sharedMaterial = mat;
        BoxCollider col = boton.GetComponent<BoxCollider>();
        col.size = new Vector3(1f, 1.8f, 2f);
        acciones[col] = accion;
        CrearTexto("Texto_" + nombre, texto, 13, .055f,
            posicion + new Vector3(0f, 0f, .055f), Color.white);
        return col;
    }

    // Construye objetos o elementos de la escena. (CrearPaginaControles).
void CrearPaginaControles()
    {
        paginaControles = new GameObject("Pagina_Controles").transform;
        paginaControles.SetParent(raizMenu, false);
        paginaControles.localPosition = new Vector3(0, -.08f, .14f);
        Cubo("Tarjeta_ayuda", paginaControles, Vector3.zero, new Vector3(3.25f, 1.95f, .09f),
            CrearMaterial(new Color(.025f, .06f, .085f), .14f, .5f));
        Cubo("Acento_ayuda", paginaControles, new Vector3(-1.58f, 0f, .07f), new Vector3(.045f, 1.95f, .035f),
            CrearMaterial(Cian, 0f, .3f, Cian));
        CrearTexto("Titulo_controles", "CONTROLES", 40, .12f, new Vector3(0, .58f, .09f), Cian, paginaControles);
        CrearTexto("Texto_controles", "Apunta con el mando derecho para elegir.\nPulsa el gatillo para abrir un nivel.\nEn PC, apunta con el ratón y haz clic.",
            22, .085f, new Vector3(0, .02f, .09f), Color.white, paginaControles);
        botonVolver = CrearBotonSimpleEn("Volver", "VOLVER", new Vector3(0, -.62f, .12f),
            new Vector2(1f, .25f), new Color(.055f, .22f, .25f), 10, paginaControles);
        paginaControles.gameObject.SetActive(false);
    }

    // Construye objetos o elementos de la escena. (CrearBotonSimpleEn).
Collider CrearBotonSimpleEn(string nombre, string texto, Vector3 posicion, Vector2 tamano, Color color, int accion, Transform padre)
    {
        GameObject boton = GameObject.CreatePrimitive(PrimitiveType.Cube);
        boton.name = "Boton_" + nombre;
        boton.layer = CapaInteractiva;
        boton.transform.SetParent(padre, false);
        boton.transform.localPosition = posicion;
        boton.transform.localScale = new Vector3(tamano.x, tamano.y, .07f);
        boton.GetComponent<Renderer>().sharedMaterial = CrearMaterial(color, .08f, .45f);
        BoxCollider col = boton.GetComponent<BoxCollider>();
        col.size = new Vector3(1f, 1.8f, 2f);
        acciones[col] = accion;
        CrearTexto("Texto_" + nombre, texto, 15, .06f, posicion + new Vector3(0, 0, .055f), Color.white, padre);
        return col;
    }

    // Construye objetos o elementos de la escena. (CrearRayo).
void CrearRayo()
    {
        GameObject objeto = new GameObject("Rayo_Azul_Menu");
        rayo = objeto.AddComponent<LineRenderer>();
        materialRayo = CrearMaterial(Cian, 0f, .2f, Cian * 1.8f);
        rayo.sharedMaterial = materialRayo;
        rayo.positionCount = 2;
        rayo.useWorldSpace = true;
        rayo.alignment = LineAlignment.View;
        rayo.startWidth = .012f;
        rayo.endWidth = .006f;
        rayo.numCapVertices = 6;
        rayo.enabled = false;

        puntoRayo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        puntoRayo.name = "Punto_Rayo_Menu";
        puntoRayo.transform.localScale = Vector3.one * .035f;
        puntoRayo.GetComponent<Renderer>().sharedMaterial = materialRayo;
        Destroy(puntoRayo.GetComponent<Collider>());
        puntoRayo.SetActive(false);
    }

    // Lee datos o entradas del sistema. (LeerRayo).
bool LeerRayo(out Ray lectura, out bool gatillo)
    {
        lectura = default;
        gatillo = false;
        bool poseValida = false;
        dispositivos.Clear();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
        foreach (InputDevice dispositivo in dispositivos)
        {
            if (!dispositivo.isValid) continue;
            if (dispositivo.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 posicion) &&
                dispositivo.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotacion))
            {
                Transform origenXR = camara.transform.parent;
                Vector3 punto = origenXR ? origenXR.TransformPoint(posicion) : transform.TransformPoint(posicion);
                Quaternion giro = origenXR ? origenXR.rotation * rotacion : rotacion;
                if (Vector3.Distance(punto, camara.transform.position) < .3f)
                    punto = camara.transform.position + camara.transform.right * .22f - camara.transform.up * .16f;
                Vector3 direccion = giro * Vector3.forward;
                if (direccion.sqrMagnitude > .1f)
                {
                    lectura = new Ray(punto, direccion.normalized);
                    poseValida = true;
                }
            }
            dispositivo.TryGetFeatureValue(CommonUsages.triggerButton, out bool boton);
            dispositivo.TryGetFeatureValue(CommonUsages.trigger, out float eje);
            gatillo |= boton || eje > .72f;
        }

        OVRInput.Controller derecha = OVRInput.Controller.RTouch;
        if ((OVRInput.GetConnectedControllers() & derecha) != 0)
        {
            bool posicionValida = OVRInput.GetControllerPositionTracked(derecha);
            bool rotacionValida = OVRInput.GetControllerOrientationTracked(derecha);
            if (posicionValida && rotacionValida)
            {
                Vector3 posicion = OVRInput.GetLocalControllerPosition(derecha);
                Quaternion rotacion = OVRInput.GetLocalControllerRotation(derecha);
                Transform origenXR = camara.transform.parent;
                Vector3 punto = origenXR ? origenXR.TransformPoint(posicion) : transform.TransformPoint(posicion);
                Quaternion giro = origenXR ? origenXR.rotation * rotacion : rotacion;
                if (Vector3.Distance(punto, camara.transform.position) < .3f)
                    punto = camara.transform.position + camara.transform.right * .22f - camara.transform.up * .16f;
                lectura = new Ray(punto, (giro * Vector3.forward).normalized);
                poseValida = true;
            }
            gatillo |= OVRInput.Get(OVRInput.RawButton.RIndexTrigger) ||
                       OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger) > .72f;
        }

        if (Input.GetMouseButton(0) || !poseValida)
        {
            lectura = camara.ScreenPointToRay(Input.mousePosition,
                camara.stereoEnabled ? Camera.MonoOrStereoscopicEye.Left : Camera.MonoOrStereoscopicEye.Mono);
            poseValida = true;
        }
        gatillo |= Input.GetMouseButton(0);
        return poseValida;
    }

    // Implementa la operación EjecutarAccion de este componente.
void EjecutarAccion(int accion)
    {
        if (accion >= 0 && accion < tarjetas.Count)
        {
            string escena = tarjetas[accion].escena;
            if (!Application.CanStreamedLevelBeLoaded(escena))
            {
                Debug.LogError("La escena no está habilitada en Build Settings: " + escena);
                return;
            }
            SceneManager.LoadScene(escena);
            return;
        }

        if (accion == 10)
        {
            controlesAbiertos = !controlesAbiertos;
            paginaControles.gameObject.SetActive(controlesAbiertos);
            foreach (TarjetaNivel tarjeta in tarjetas) tarjeta.visual.gameObject.SetActive(!controlesAbiertos);
            if (botonControles) botonControles.gameObject.SetActive(!controlesAbiertos);
            if (botonSalir) botonSalir.gameObject.SetActive(!controlesAbiertos);
            if (botonVolver) botonVolver.gameObject.SetActive(controlesAbiertos);
        }
        // Implementa la operación if de este componente.
else if (accion == 11)
        {
            Application.Quit();
        }
    }

    // Orienta la vista hacia el objetivo. (Enfocar).
void Enfocar(int foco)
    {
        if (foco == nivelAnterior) return;
        nivelAnterior = foco;
        nivelEnFoco = foco >= 0 && foco < tarjetas.Count ? foco : -1;
        for (int i = 0; i < tarjetas.Count; i++)
        {
            TarjetaNivel tarjeta = tarjetas[i];
            bool activa = i == nivelEnFoco;
            Color baseColor = Tarjeta;
            Color color = activa ? Color.Lerp(baseColor, tarjeta.acento, .3f) : baseColor;
            SetColor(tarjeta.material, color, tarjeta.acento * (activa ? .48f : .08f));
            tarjeta.visual.localScale = Vector3.one * (activa ? 1.035f : 1f);
        }

        if (materialRayo)
        {
            Color color = nivelEnFoco >= 0 ? tarjetas[nivelEnFoco].acento : Cian;
            SetColor(materialRayo, color, color * 1.6f);
        }
    }

    // Construye objetos o elementos de la escena. (CrearTexto).
void CrearTexto(string nombre, string contenido, int fuente, float tamaño, Vector3 posicion, Color color, Transform padre = null)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre ? padre : raizMenu, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        TextMesh texto = objeto.AddComponent<TextMesh>();
        texto.text = contenido;
        texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.fontSize = fuente;
        texto.characterSize = nombre.StartsWith("Nombre_") ? .045f :
            nombre.StartsWith("Descripcion_") ? .048f :
            nombre.StartsWith("Numero_") ? .039f :
            nombre == "Titulo" ? .035f : .043f;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.richText = false;
        texto.color = color;
        texto.lineSpacing = 1.1f;
        texto.tabSize = 4;
    }

    // Implementa la operación Cubo de este componente.
void Cubo(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        Collider col = objeto.GetComponent<Collider>();
        if (col) Destroy(col);
    }

    // Implementa la operación Caja de este componente.
void Caja(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        objeto.transform.localPosition = posicion;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
    }

    // Construye objetos o elementos de la escena. (CrearMaterial).
Material CrearMaterial(Color color, float metalness, float suavidad, Color? emision = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        SetColor(material, color, emision ?? Color.black);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metalness);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", suavidad);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", suavidad);
        return material;
    }

    // Implementa la operación SetColor de este componente.
void SetColor(Material material, Color color, Color emision)
    {
        if (!material) return;
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (emision.maxColorComponent > .01f)
        {
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emision);
        }
    }
}
