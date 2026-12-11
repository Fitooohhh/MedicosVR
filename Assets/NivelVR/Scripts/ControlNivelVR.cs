// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using System.Collections.Generic;

//Recorrido, interacciones por rayo y secuencia de objetivos para los niveles
public partial class ControlNivelVR : NivelVRBase
{
    // Control de urgencias preparado para teclado, mando y Meta XR Simulator.
    // Referencias principales del jugador, cámara, manos y elementos de la escena.
    [SerializeField] public Transform jugador, camara, manoIzquierda, manoDerecha;
    // Elementos visuales y textos que se actualizan durante el rescate.
    [SerializeField] public Transform pechoPaciente, trazoMonitor, lampara, luzAlerta;
    [SerializeField] public TextMesh instrucciones, estado;
    [SerializeField] public LineRenderer rayo;
    [SerializeField] public string[] secuencia;
    [SerializeField] public string escenaSiguiente;
    [SerializeField] public bool nivelFinal;

    // Lista reutilizable de dispositivos XR detectados por Unity.
    readonly List<InputDevice> dispositivos=new List<InputDevice>();
    readonly List<XRNodeState> estadosNodosXR=new List<XRNodeState>();
    // Estado de la fase y de las acciones repetidas de cada objetivo.
    int paso;
    int accionesEtapa;
    bool gatilloAnterior, gatilloMantenido, agarreDerecho, agarreAnterior, giroAnterior, botonAAnterior, botonBAnterior, esUrgencias, esNivelCinco;
    float tiempo, pausaGiro, tiempoRescate=135f, cargaDescarga, tiempoCartel;
    // Valores originales para animar al paciente y el monitor sin perder su pose inicial.
    Vector3 escalaPaciente, posicionTrazo;
    // Objetos interactivos y zonas donde deben colocarse.
    Transform tanqueOxigeno, desfibrilador, zonaOxigeno, zonaFlujo, zonaElectrodos, zonaDescarga, zonaRitmo, zonaPulso, puntoReinicio, puntoCamilla, objetoAgarrado, marcadorObjetivo;
    TextMesh textoMarcador;
    CharacterController controladorJugador;
    Vector3 posicionMandoDerecho;
    Vector3 posicionMandoIzquierdo;
    Quaternion rotacionMandoDerecho=Quaternion.identity, rotacionMandoIzquierdo=Quaternion.identity;
    bool manoIzquierdaRastreada, manoDerechaRastreada;
    bool modoPC, agarreIzquierdoCuello, siguiendoCorteCuello;
    bool esNivelDos;
    Vector2 ejeNivelDos;
    Vector3 velocidadNivelDos;
    float cargaNivelDos;
    float pisoNivelDos;
    Renderer pantallaNivelDos, colchonNivelDos, torsoNivelDos, barandalNivelDos;
    Transform monitorNivelDos;
    Transform cabezaAccesoria, guiaIncisionCuello, zonaEstabilizacionCuello, zonaCierreCuello, bandejaCuello, bisturiCuello, pinzaCuello, separadorCuello, gasaCuello, vendajeCuello, mesaHerramientasCuello;
    Transform[] zonasAdherenciaCuello=new Transform[3];
    bool bisturiTomadoCuello, pinzaTomadaCuello, separadorTomadoCuello, gasaTomadaCuello, cabezaLiberadaCuello, cabezaSujetaPinzaCuello, estabilizandoCuello;
    int adherenciaActual;
    float estabilidadCuello=100f, progresoTraccionCuello, progresoCorteCuello, tiempoEstabilizacionCuello, tiempoCierreCuello;
    Vector3 cabezaPosicionInicialCuello, ultimaPuntaCorteCuello, inicioAgarreCabezaCuello;
    // Progreso único de la incisión completa de cuello.
    int tramoCorteCuello;
    // La segunda cabeza se resiste mientras la cortan
    float tiempoSiguienteEspasmoCuello=4.5f, sacudidaCuello;
    bool guiaDesplazadaCuello;
    Vector3 posicionBaseGuiaCuello;
    Vector3[] posicionBaseTramosCuello=new Vector3[3];
    // Altura real de la tapa del carrito: las herramientas se apoyan en ella.
    float alturaSuperficieCuello=.95f;
    // Fondo de la burbuja de instrucciones: se recalcula con la malla del texto.
    Transform fondoBurbujaCuello;
    Transform etiquetaObjetivoCuello;
    TextMesh textoObjetivoCuello;
    bool orientacionVisualMandoConfigurada, orientacionVisualMandoPC;
    TextMesh estadoPanelCuello;
    Transform[] tramosGuiaCuello=new Transform[3];

    // En Android los shaders que no están referenciados por materiales del build
    // pueden ser eliminados. Siempre elegir uno disponible antes de crear Material.
    // Implementa la operación ObtenerShaderSeguro de este componente.
Shader ObtenerShaderSeguro(bool sinIluminacion=false)
    {
        string[] candidatos=sinIluminacion
            ?new[]{"Universal Render Pipeline/Unlit","Sprites/Default","Unlit/Color","Universal Render Pipeline/Lit","Standard"}
            :new[]{"Universal Render Pipeline/Lit","Standard","Universal Render Pipeline/Unlit","Sprites/Default","Unlit/Color"};
        foreach(string nombre in candidatos){var shader=Shader.Find(nombre);if(shader)return shader;}
        return null;
    }
    // Construye objetos o elementos de la escena. (CrearMaterialSeguro).
Material CrearMaterialSeguro(Color color,bool sinIluminacion=false)
    {
        var shader=ObtenerShaderSeguro(sinIluminacion);if(!shader)return null;
        return new Material(shader){color=color};
    }

    // Inicializa el nivel, detecta si la escena es de urgencias y prepara la presentación.
    // Inicializa el componente y prepara sus referencias y estado inicial. (Start).
void Start()
    {
        if(pechoPaciente) escalaPaciente=pechoPaciente.localScale;
        if(trazoMonitor) posicionTrazo=trazoMonitor.localPosition;
        esNivelDos = gameObject.scene.name == "Nivel_2_Urgencias";
        esUrgencias=secuencia!=null&&secuencia.Length>=8&&secuencia[0]=="monitor"&&secuencia[1]=="oxigeno";
        esNivelCinco=SceneManager.GetActiveScene().name=="Nivel_5_Estabilizacion";
        if(esUrgencias)PrepararUrgencias();
        if(esNivelDos&&!FindObjectOfType<EstiloVisualQuest>())gameObject.AddComponent<EstiloVisualQuest>();
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);bool derechaRastreada=dispositivos.Count>0;dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.LeftHand,dispositivos);bool izquierdaRastreada=dispositivos.Count>0;modoPC=Application.isEditor||!derechaRastreada&&!izquierdaRastreada;
        ConfigurarPresentacion();
        if(esNivelCinco)PrepararNivelCinco();
        if (esNivelDos)
        {
            MontarPanelesNivelDos();
            PrepararMecanicasNivelDos();
            EstabilizarMaterialesCamillaNivelDos();
        }
        if(esUrgencias){ActualizarEstado(esNivelDos ? "FASE 1/11 · Revisa el monitor" : "FASE 1/9 · Revisa el monitor");ActualizarMarcador();}
        else if(!esNivelCinco)ActualizarEstado("Objetivo 1: "+NombrePasoActual());
    }
    // Bucle principal: animaciones, entrada, movimiento, interacción y marcador.
    // Actualiza la lógica del componente en cada frame. (Update).
void Update()
    {
        tiempo+=Time.deltaTime;
        if(pechoPaciente && !esNivelDos) pechoPaciente.localScale=escalaPaciente+new Vector3(0,0,Mathf.Sin(tiempo*1.15f)*.025f);
        if(trazoMonitor) trazoMonitor.localPosition=posicionTrazo+new Vector3(Mathf.PingPong(tiempo*.85f,.24f)-.12f,0,0);
        if(lampara) lampara.localRotation=Quaternion.Euler(0,0,Mathf.Sin(tiempo*.28f)*.7f);
        if(luzAlerta && !esNivelDos) luzAlerta.localScale=Vector3.one*(.38f+Mathf.PingPong(tiempo*1.8f,.08f));
        if(esUrgencias)ActualizarRetoUrgencias();
        ActualizarMano(XRNode.LeftHand,manoIzquierda);ActualizarMano(XRNode.RightHand,manoDerecha);
        // El simulador XR puede entregar mandos después de iniciar la escena.
        if (esNivelDos) modoPC = !manoDerecha || !manoDerecha.gameObject.activeSelf;
        if(esNivelCinco)modoPC=Application.platform!=RuntimePlatform.Android&&!manoIzquierdaRastreada&&!manoDerechaRastreada;
        if(esNivelCinco)AjustarOrientacionVisualMandos();
        if(modoPC)ActualizarManosPC();
        if(esNivelCinco&&modoPC&&rayo&&camara)
        {
            rayo.SetPosition(0,camara.position+camara.forward*.08f);
            rayo.SetPosition(1,camara.position+camara.forward*4.5f);
        }
        // Implementa la operación if de este componente.
else if (!esNivelDos && rayo && manoDerecha)
        {
            rayo.SetPosition(0, manoDerecha.position);
            rayo.SetPosition(1, manoDerecha.position + manoDerecha.forward * 4f);
        }
        ejeNivelDos = Vector2.zero;
        giroNivelDos = 0f;
        LeerControlesVisor();
        if((esUrgencias||esNivelCinco)&&modoPC)LeerControlesPC();
        if(esNivelCinco)ActualizarProcedimientoCuello();
        if (esNivelDos)
        {
            if (modoPC) ejeNivelDos = new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
                (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            if (modoPC) giroNivelDos = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            Vector3 manoLocal = jugador.InverseTransformPoint(posicionMandoDerecho);
            Quaternion rotacionLocal = Quaternion.Inverse(jugador.rotation) * rotacionMandoDerecho;
            GirarNivelDos(giroNivelDos, Time.deltaTime);
            Mover(ejeNivelDos);
            posicionMandoDerecho = jugador.TransformPoint(manoLocal);
            rotacionMandoDerecho = jugador.rotation * rotacionLocal;
            bool accionPulsada = gatilloMantenido || modoPC && (Input.GetMouseButton(0) ||
                Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.T) || Input.GetKey(KeyCode.M));
            ActualizarCargaNivelDos(accionPulsada, Time.deltaTime);
            ActualizarGestosNivelDos(accionPulsada || agarreDerecho, Time.deltaTime);
            DibujarRayoNivelDos();
        }
        else
        {
            if(Input.GetMouseButtonDown(0))Interactuar(false);
            if(Input.GetKeyDown(KeyCode.Space))Interactuar(false);
            if(Input.GetKey(KeyCode.W)) Mover(Vector2.up); if(Input.GetKey(KeyCode.S)) Mover(Vector2.down);
            if(Input.GetKey(KeyCode.A)) Mover(Vector2.left); if(Input.GetKey(KeyCode.D)) Mover(Vector2.right);
        }
        if (!esNivelDos)
        {
            if(Input.GetKeyDown(KeyCode.LeftArrow)) jugador.Rotate(0,-30,0);
            if(Input.GetKeyDown(KeyCode.RightArrow)) jugador.Rotate(0,30,0);
        }
        ActualizarMarcador();
    }

    // Coloca manos visuales delante de la cámara cuando se prueba con teclado y mouse.
    // Refresca el estado o la representación en pantalla. (ActualizarManosPC).
void ActualizarManosPC()
    {
        if(!camara)return;Vector3 derecha=camara.right*.18f-camara.up*.14f;
        posicionMandoDerecho=camara.position+camara.forward*.55f+derecha;rotacionMandoDerecho=camara.rotation;
        posicionMandoIzquierdo=camara.position+camara.forward*.55f-derecha;rotacionMandoIzquierdo=camara.rotation;
        if(manoDerecha)manoDerecha.gameObject.SetActive(true);if(manoIzquierda){if(esNivelCinco)manoIzquierda.gameObject.SetActive(true);else{manoIzquierda.SetPositionAndRotation(posicionMandoIzquierdo,rotacionMandoIzquierdo);manoIzquierda.gameObject.SetActive(true);}}
    }

    // Ajusta textos, paneles, rayo, mandos visuales y colisión del jugador.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarPresentacion).
void ConfigurarPresentacion()
    {
        if(instrucciones){instrucciones.gameObject.SetActive(false);}
        if(estado){estado.characterSize=.007f;estado.fontSize=esNivelCinco?60:62;estado.fontStyle=FontStyle.Bold;estado.color=new Color(.35f,1f,.78f);if(esNivelCinco&&camara)estado.transform.rotation=Quaternion.LookRotation(camara.position-estado.transform.position,Vector3.up);else estado.transform.rotation=Quaternion.identity;}
        if(esUrgencias)ConfigurarPanelUrgencias();
        var salida=GameObject.Find("Texto_de_salida");if(salida){var t=salida.GetComponent<TextMesh>();if(t){t.text="SIGUIENTE NIVEL";t.characterSize=.011f;t.fontSize=68;t.fontStyle=FontStyle.Bold;t.color=new Color(.35f,1f,.78f);salida.transform.rotation=Quaternion.identity;salida.transform.position=new Vector3(0,1.96f,3.62f);}}
        var panelSalida=GameObject.Find("Panel_para_continuar");if(panelSalida){panelSalida.transform.position=new Vector3(0,1.96f,3.69f);panelSalida.transform.localScale=new Vector3(1.6f,.34f,.07f);}
        if(esNivelCinco){if(salida)salida.SetActive(false);if(panelSalida)panelSalida.SetActive(false);}
        if(rayo){rayo.startWidth=.012f;rayo.endWidth=.004f;var material=CrearMaterialSeguro(new Color(.15f,.9f,1f,.85f),true);if(material)rayo.material=material;}
        foreach(var viejo in GameObject.FindObjectsOfType<Transform>())
        {
            if(viejo.name.StartsWith("Indicador_")||viejo.name.StartsWith("Etiqueta_objetivo_"))
            {foreach(var r in viejo.GetComponentsInChildren<Renderer>(true))r.enabled=false;foreach(var c in viejo.GetComponentsInChildren<Collider>(true))c.enabled=false;}
        }
        PrepararMandosVisuales();
        CompletarParedesEntrada();
        if(jugador){controladorJugador=jugador.GetComponent<CharacterController>();if(!controladorJugador)controladorJugador=jugador.gameObject.AddComponent<CharacterController>();controladorJugador.radius=.28f;controladorJugador.height=1.75f;controladorJugador.center=new Vector3(0,.875f,0);controladorJugador.skinWidth=.035f;controladorJugador.stepOffset=.18f;}
    }

    // Divide el panel en dos columnas y muestra las fases del Nivel 2.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarPanelUrgencias).
void ConfigurarPanelUrgencias()
    {
        var panel=GameObject.Find("Panel_de_instrucciones");
        if(!panel)panel=GameObject.Find("Panel_de_titulo");
        if(!panel)return;
        Transform p=panel.transform;
        if (esNivelDos) p.position -= Vector3.up * .25f;
        CrearTextoPanelUrgencias("Titulo_fases_urgencias",p,new Vector3(0,.35f,-.56f),"NIVEL 2 · Papi",.015f,72,TextAnchor.MiddleCenter,Color.white);
        CrearTextoPanelUrgencias("Fases_urgencias_1_a_6",p,new Vector3(-.255f,.16f,-.56f),"FASE 1  Revisar los signos del papi\nFASE 2  Conectar el oxígeno\nFASE 3  Ajustar el flujo\nFASE 4  Colocar los electrodos\nFASE 5  Aplicar el desfibrilador\nFASE 6  Confirmar el ritmo",.011f,62,TextAnchor.UpperCenter,Color.white);
        CrearTextoPanelUrgencias("Fases_urgencias_7_a_11",p,new Vector3(.255f,.16f,-.56f),"FASE 7  Revisar pulso y respiración\nFASE 8  Comprobar la respuesta\nFASE 9  Revisar el monitor final\nFASE 10  Verificar el oxígeno\nFASE 11  Asegurar la camilla",.011f,62,TextAnchor.UpperCenter,Color.white);
        if(estado)estado.gameObject.SetActive(false);
        estado=CrearTextoPanelUrgencias("Estado_urgencias",p,new Vector3(0,-.34f,-.56f),"FASE ACTUAL: 1/11 · Revisa el monitor",.0095f,62,TextAnchor.MiddleCenter,new Color(.2f,1f,.95f));
    }
    // Crea un TextMesh orientado correctamente dentro del panel de instrucciones.
    // Construye objetos o elementos de la escena. (CrearTextoPanelUrgencias).
TextMesh CrearTextoPanelUrgencias(string nombre,Transform panel,Vector3 posicion,string contenido,float tamano,int fuente,TextAnchor ancla,Color color)
    {
        var objeto=new GameObject(nombre);Vector3 mundo=panel.TransformPoint(posicion);
        Vector3 frente=camara?Vector3.ProjectOnPlane(panel.position-camara.position,Vector3.up):panel.forward;
        objeto.transform.SetPositionAndRotation(mundo,frente.sqrMagnitude>.001f?Quaternion.LookRotation(frente,Vector3.up):panel.rotation);
        var texto=objeto.AddComponent<TextMesh>();texto.text=contenido;texto.characterSize=tamano;texto.fontSize=fuente;texto.fontStyle=FontStyle.Bold;texto.anchor=ancla;texto.alignment=TextAlignment.Center;texto.lineSpacing=1.18f;texto.color=color;
        var render=objeto.GetComponent<MeshRenderer>();if(render){render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;}
        return texto;
    }

    // Completa las paredes laterales que faltan en la entrada del quirófano.
    // Marca la operación indicada como completada. (CompletarParedesEntrada).
void CompletarParedesEntrada()
    {
        var entrada=GameObject.Find("Pared_de_entrada");var raiz=entrada?entrada.transform.parent:null;
        if(!raiz||GameObject.Find("Pared_entrada_lateral_izquierda"))return;
        CrearPared("Pared_entrada_lateral_izquierda",raiz,new Vector3(-2.65f,1.6f,-4f),new Vector3(2.7f,3.2f,.16f));
        CrearPared("Pared_entrada_lateral_derecha",raiz,new Vector3(2.65f,1.6f,-4f),new Vector3(2.7f,3.2f,.16f));
    }
    // Crea una pared visual y física usando un cubo.
    // Construye objetos o elementos de la escena. (CrearPared).
void CrearPared(string nombre,Transform raiz,Vector3 posicion,Vector3 escala)
    {
        var p=GameObject.CreatePrimitive(PrimitiveType.Cube);p.name=nombre;p.transform.SetParent(raiz);p.transform.position=posicion;p.transform.localScale=escala;var r=p.GetComponent<Renderer>();r.material=new Material(Shader.Find("Universal Render Pipeline/Lit"));r.material.color=new Color(.42f,.52f,.58f);
    }

    // Oculta prototipos incorrectos y prepara la representación de los mandos.
    // Configura los objetos antes de iniciar la mecánica. (PrepararMandosVisuales).
void PrepararMandosVisuales()
    {
        foreach(var nombre in new[]{"Mano_izquierda","Mano_derecha"})
        {
            var mano=GameObject.Find(nombre);if(!mano)continue;
            // El simulador ya dibuja los Touch Controllers, igual que en el nivel 1.
            // Las esferas del prototipo solo sirven como puntos físicos y no deben verse.
            mano.transform.localScale=Vector3.one;
            foreach(var render in mano.GetComponentsInChildren<Renderer>(true))render.enabled=false;
            if (!esNivelDos&&!esNivelCinco) CrearMandoVisual(mano.transform);
        }
    }

    // Construye la forma visual simplificada del mando para pruebas en PC.
    // Construye objetos o elementos de la escena. (CrearMandoVisual).
void CrearMandoVisual(Transform mano)
    {
        var visual=new GameObject("Mando_visual_nivel_5").transform;visual.SetParent(mano,false);
        visual.localScale=Vector3.one*.62f;
        var disco=GameObject.CreatePrimitive(PrimitiveType.Cylinder);disco.name="Control_visual_nivel_1";disco.transform.SetParent(visual,false);disco.transform.localPosition=new Vector3(0,.015f,0);disco.transform.localRotation=Quaternion.Euler(90,0,0);disco.transform.localScale=new Vector3(.12f,.025f,.12f);AplicarColor(disco,new Color(.72f,.8f,.88f));
        var mango=GameObject.CreatePrimitive(PrimitiveType.Capsule);mango.name="Mango_control_visual";mango.transform.SetParent(visual,false);mango.transform.localPosition=new Vector3(0,-.075f,0);mango.transform.localScale=new Vector3(.045f,.09f,.045f);AplicarColor(mango,new Color(.025f,.035f,.045f));
        var boton=GameObject.CreatePrimitive(PrimitiveType.Cube);boton.name="Boton_rojo_control_visual";boton.transform.SetParent(visual,false);boton.transform.localPosition=new Vector3(0,.02f,-.04f);boton.transform.localScale=new Vector3(.035f,.018f,.03f);AplicarColor(boton,new Color(.75f,.025f,.025f));
        foreach(var c in mano.GetComponentsInChildren<Collider>(true))if(c.gameObject!=mano.gameObject)Destroy(c);
    }
    // Compensa el roll invertido del modelo de mando que entrega el runtime XR.
    // Solo gira la malla; la pose y el rayo del mando siguen la orientación rastreada.
    // Corrige los valores para alcanzar el resultado deseado. (AjustarOrientacionVisualMandos).
void AjustarOrientacionVisualMandos()
    {
        if(orientacionVisualMandoConfigurada&&orientacionVisualMandoPC==modoPC)return;
        foreach(var nombre in new[]{"Mano_izquierda","Mano_derecha"})
        {
            var mano=GameObject.Find(nombre);var visual=mano?mano.transform.Find("Mando_visual_nivel_5"):null;
            if(visual)visual.localRotation=modoPC?Quaternion.identity:Quaternion.Euler(0,0,180f);
        }
        orientacionVisualMandoPC=modoPC;orientacionVisualMandoConfigurada=true;
    }
    // Aplica un material simple al modelo visual del mando.
    // Aplica los valores calculados al objeto o sistema. (AplicarColor).
void AplicarColor(GameObject objeto,Color color){var r=objeto.GetComponent<Renderer>();if(r){var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Universal Render Pipeline/Lit");r.material=new Material(shader);r.material.color=color;}}

    // Lee las teclas configuradas para las pruebas de escritorio.
    // Lee datos o entradas del sistema. (LeerControlesPC).
void LeerControlesPC()
    {
        if (esNivelDos && Input.GetKeyDown(KeyCode.P)) AlternarModoNivelDos();
        if (esNivelDos && Input.GetKeyDown(KeyCode.G)) AlternarGiroNivelDos();
        if(esNivelCinco){LeerControlesNivelCincoPC();return;}
        if(Input.GetKeyDown(KeyCode.T)||Input.GetKeyDown(KeyCode.Space))InteraccionDirecta();
        if(Input.GetKeyDown(KeyCode.R))SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if(Input.GetKeyDown(KeyCode.U) && (!esNivelDos || !tiempoAgotadoNivelDos))
        {
            if (objetoAgarrado)
            {
                // En Nivel 2, U funciona como acción contextual: si el equipo
                // ya está sobre la zona amarilla, lo conecta; si todavía está
                // lejos, conserva el comportamiento anterior de soltarlo.
                IntentarColocarEquipoDirectoNivelDos();
            }
            else IntentarTomarEquipoDirecto();
        }
        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.M) ||
            (esNivelDos && Input.GetMouseButtonDown(0))) InteraccionDirecta();
    }
    // Lee datos o entradas del sistema. (LeerControlesNivelCincoPC).
void LeerControlesNivelCincoPC()
    {
        gatilloMantenido=Input.GetMouseButton(0);
    }

    // Ejecuta la progresión del nivel cuando se interactúa con teclado o mouse.
    // Implementa la operación InteraccionDirecta de este componente.
void InteraccionDirecta()
    {
        if (esNivelDos) { InteractuarNivelDos(RayoNivelDos()); return; }
        if(paso==99){SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);return;}
        if(paso>=secuencia.Length){if(!string.IsNullOrEmpty(escenaSiguiente))SceneManager.LoadScene(escenaSiguiente);return;}
        if(paso==0){paso=1;if(zonaOxigeno)zonaOxigeno.gameObject.SetActive(true);ActualizarEstado("FASE 2/8 · Conecta el oxígeno");return;}
        if(paso==1&&objetoAgarrado==tanqueOxigeno){tanqueOxigeno.position=zonaOxigeno.position;tanqueOxigeno.rotation=Quaternion.identity;GuardarEquipo(tanqueOxigeno);objetoAgarrado=null;paso=2;if(zonaFlujo)zonaFlujo.gameObject.SetActive(true);ActualizarEstado("FASE 3/8 · Ajusta el flujo de oxígeno");return;}
        if(paso==2){accionesEtapa++;if(accionesEtapa<3){ActualizarEstado("FASE 3/9 · Ajusta el flujo · confirmación "+accionesEtapa+"/3");return;}accionesEtapa=0;paso=3;if(zonaElectrodos)zonaElectrodos.gameObject.SetActive(true);ActualizarEstado("FASE 4/9 · Coloca el primer electrodo");return;}
        if(paso==3){accionesEtapa++;if(accionesEtapa<2){ActualizarEstado("FASE 4/9 · Coloca el segundo electrodo · "+accionesEtapa+"/2");return;}accionesEtapa=0;paso=4;ActualizarEstado("FASE 5/9 · Toma el desfibrilador");return;}
        if(paso==4&&objetoAgarrado==desfibrilador){desfibrilador.position=zonaDescarga.position;desfibrilador.rotation=Quaternion.identity;GuardarEquipo(desfibrilador);objetoAgarrado=null;paso=5;if(zonaRitmo)zonaRitmo.gameObject.SetActive(true);ActualizarEstado("FASE 6/8 · Confirma el ritmo cardíaco");return;}
        if(paso==5){paso=6;if(zonaPulso)zonaPulso.gameObject.SetActive(true);ActualizarEstado("FASE 7/9 · Acerca la mano al pecho y pulsa T para revisar pulso y respiración");return;}
        if(paso==6){paso=7;ActualizarEstado("FASE 8/9 · Comprueba la respuesta del paciente pulsando T");return;}
        if(paso==7){paso=8;ActualizarEstado("FASE 9/11 · Revisa nuevamente el monitor");return;}
        if(paso==8){paso=9;ActualizarEstado("FASE 10/11 · Verifica que el oxígeno siga conectado");return;}
        if(paso==9){paso=10;ActualizarEstado("FASE 11/11 · Asegura la camilla");return;}
        if(paso==10){
            paso=secuencia.Length;
            ActualizarEstado("Rescate completo · cargando siguiente nivel");
            if(!string.IsNullOrEmpty(escenaSiguiente))SceneManager.LoadScene(escenaSiguiente);
            return;
        }
    }

    // Refresca el estado o la representación en pantalla. (ActualizarCargaNivelDos).
void ActualizarCargaNivelDos(bool pulsado, float segundos)
    {
        if ((paso != 1 && paso != 4) || !objetoAgarrado)
        {
            ActualizarDestinoEquipoNivelDos(false);
            cargaNivelDos = 0f;
            return;
        }
        Vector3 punto = paso == 1 ? new Vector3(-1.22f, pisoNivelDos + .7f, .82f) : PuntoPaletaNivelDos();
        Vector3 posicionEquipo = objetoAgarrado.GetComponent<Rigidbody>().position;
        Vector3 distancia = posicionEquipo - punto;
        if (paso == 1) distancia.y = 0f;
        float alcance = paso == 1 ? .52f : (paletasNivelDos.Count > 0 ? .29f : .82f);
        bool alAlcance = distancia.sqrMagnitude <= alcance * alcance;
        ActualizarDestinoEquipoNivelDos(alAlcance);
        if (!pulsado || !alAlcance)
        {
            cargaNivelDos = 0f;
            return;
        }
        cargaNivelDos += segundos;
        float requerida = paso == 1 || paletasColocadasNivelDos == 0 && paletasNivelDos.Count > 1 ? .35f : 1.15f;
        if (cargaNivelDos < requerida)
        {
            ActualizarEstado((paso == 1 ? "Conectando · " : "Cargando · ") + Mathf.FloorToInt(cargaNivelDos / requerida * 100f) + "%");
            return;
        }
        if (paso == 4 && paletasNivelDos.Count > 0)
        {
            LiberarTransporteNivelDos();
            var nodo = objetoAgarrado.GetComponent<NodoFisicoVR>();
            nodo.ActualizarPosicionSegura(punto, Quaternion.identity);
            paletasColocadasNivelDos++;
        }
        else GuardarEquipo(objetoAgarrado);
        objetoAgarrado = null;
        cargaNivelDos = 0f;
        if (paso == 4 && paletasColocadasNivelDos < paletasNivelDos.Count)
        {
            ActualizarEstado("Paleta colocada · toma la segunda del desfibrilador");
            return;
        }
        AvanzarNivelDos();
    }

    // Selecciona directamente el equipo que corresponde a la fase actual.
    // Comprueba y ejecuta una acción si se cumplen sus condiciones. (IntentarTomarEquipoDirecto).
void IntentarTomarEquipoDirecto()
    {
        if (paso == 1 && tanqueOxigeno) { TomarEquipoDirecto(tanqueOxigeno); return; }
        if (paso == 4 && desfibrilador) { TomarEquipoDirecto(esNivelDos ? EquipoDescargaNivelDos() : desfibrilador); return; }
        ActualizarEstado("Ahora no necesitas agarrar un equipo");
    }

    // Coloca el equipo desde teclado cuando ya está dentro de la zona objetivo.
    // Devuelve true únicamente cuando la colocación se completó.
    // Comprueba y ejecuta una acción si se cumplen sus condiciones. (IntentarColocarEquipoDirectoNivelDos).
bool IntentarColocarEquipoDirectoNivelDos()
    {
        if (!esNivelDos || !objetoAgarrado || (paso != 1 && paso != 4)) return false;
        var equipo = objetoAgarrado;
        var cuerpo = equipo.GetComponent<Rigidbody>();
        if (!cuerpo) return false;

        Vector3 punto = paso == 1
            ? new Vector3(-1.22f, pisoNivelDos + .7f, .82f)
            : PuntoPaletaNivelDos();
        Vector3 distancia = cuerpo.position - punto;
        if (paso == 1) distancia.y = 0f;
        float alcance = paso == 1 ? .52f : .55f;
        int indiceElectrodo = Mathf.Clamp(paletasColocadasNivelDos, 0, destinosElectrodosNivelDos.Length - 1);
        Transform destinoElectrodo = destinosElectrodosNivelDos[indiceElectrodo];
        bool apuntaAlPecho = paso == 4 &&
            ((destinoElectrodo && ApuntaNivelDos(RayoNivelDos(), destinoElectrodo, 3.5f, .20f)) ||
             (torsoNivelDos && ApuntaNivelDos(RayoNivelDos(), torsoNivelDos.transform, 3.5f, .12f)));
        if (distancia.sqrMagnitude > alcance * alcance && !apuntaAlPecho)
        {
            ActualizarEstado(paso == 4 ? "Apunta la paleta al electrodo del pecho y pulsa el gatillo" :
                "Acércalo a la esfera amarilla y vuelve a pulsar el gatillo");
            return false;
        }

        if (paso == 4) cuerpo.position = punto;
        ActualizarCargaNivelDos(true, 1.2f);
        return objetoAgarrado != equipo;
    }
    // Comprueba la distancia y une el equipo a la mano derecha.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarEquipoDirecto).
void TomarEquipoDirecto(Transform equipo)
    {
        if(!equipo || Vector3.Distance(equipo.position,camara.position)>3f){ActualizarEstado("Acércate al equipo");return;}
        var nodo=equipo.GetComponent<NodoFisicoVR>();var rb=manoDerecha?manoDerecha.GetComponent<Rigidbody>():null;
        if(nodo&&rb&&AgarrarEquipo(nodo,rb)){objetoAgarrado=equipo;ActualizarEstado("Equipo tomado · llévalo a la esfera amarilla");}
    }

    // Mueve la esfera amarilla hacia el objetivo correspondiente a la fase actual.
    // Refresca el estado o la representación en pantalla. (ActualizarMarcador).
void ActualizarMarcador()
    {
        if(esNivelCinco){ActualizarMarcadorCuello();return;}
        if(!esUrgencias)return;
        if (esNivelDos)
        {
            Transform objetivoNivelDos = ObjetivoNivelDos();
            if (objetivoNivelDos) MostrarGuiaNivelDos(objetivoNivelDos, monitorNivelDos);
            else if (marcadorObjetivo) marcadorObjetivo.gameObject.SetActive(false);
            return;
        }
        Transform monitor=BuscarObjetivo("monitor");
        Transform objetivo=paso==0?monitor:paso==1?(objetoAgarrado==tanqueOxigeno?zonaOxigeno:tanqueOxigeno):paso==2?zonaFlujo:paso==3?zonaElectrodos:paso==4?(objetoAgarrado==desfibrilador?zonaDescarga:desfibrilador):paso==5?monitor:paso==6?pechoPaciente:paso==7?pechoPaciente:paso==8?monitor:paso==9?zonaOxigeno:paso==10?puntoCamilla:null;
        if(!objetivo){if(marcadorObjetivo)marcadorObjetivo.gameObject.SetActive(false);return;}
        if(!marcadorObjetivo){var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Marcador_luminoso_objetivo_urgencias";var c=g.GetComponent<Collider>();if(c)Destroy(c);var r=g.GetComponent<Renderer>();r.material=new Material(Shader.Find("Universal Render Pipeline/Lit"));r.material.color=new Color(1f,.72f,.08f);marcadorObjetivo=g.transform;}
        Bounds limites=new Bounds(objetivo.position,Vector3.zero);bool encontro=false;foreach(var render in objetivo.GetComponentsInChildren<Renderer>(true)){if(!render.enabled)continue;if(!encontro){limites=render.bounds;encontro=true;}else limites.Encapsulate(render.bounds);}Vector3 encima=encontro?limites.center+Vector3.up*(limites.extents.y+.16f):objetivo.position+Vector3.up*.5f;
        // En las dos fases del tanque el marcador debe quedar sobre el tanque,
        // no dentro de la zona de interacción ni dentro de su collider.
        if(paso==2||paso==9){
            Transform tanque=tanqueOxigeno?tanqueOxigeno:objetivo;
            Bounds tanqueBounds=new Bounds(tanque.position,Vector3.zero);bool encontroTanque=false;
            foreach(var render in tanque.GetComponentsInChildren<Renderer>(true)){if(!render.enabled)continue;if(!encontroTanque){tanqueBounds=render.bounds;encontroTanque=true;}else tanqueBounds.Encapsulate(render.bounds);}
            encima=encontroTanque?tanqueBounds.center+Vector3.up*(tanqueBounds.extents.y+.42f):tanque.position+Vector3.up*.9f;
        }
        marcadorObjetivo.gameObject.SetActive(true);marcadorObjetivo.position=encima;marcadorObjetivo.localScale=Vector3.one*(.09f+Mathf.PingPong(Time.time*3f,.025f));
    }

    // Prepara el procedimiento no gráfico de extirpación cervical del nivel final.
    // Configura los objetos antes de iniciar la mecánica. (PrepararNivelCinco).
void PrepararNivelCinco()
    {
        EliminarEtiquetasHerramientasCuello();
        var paciente=FindObjectOfType<PacienteModeladoVR>();
        cabezaAccesoria=paciente?paciente.ObjetivoCuello:null;
        if(!cabezaAccesoria){var obj=GameObject.Find("Cabeza_objetivo_extirpacion");if(obj)cabezaAccesoria=obj.transform;}
        if(!cabezaAccesoria)
        {
            Vector3 centro=new Vector3(1.55f,0f,.2f), frenteRespaldo=camara?-camara.forward:Vector3.back;
            CrearMesaHerramientasCuello(centro,frenteRespaldo);
            Vector3 tapa=centro+Vector3.up*(alturaSuperficieCuello+.005f);
            var bisturiFallback=CrearHerramientaCuello("Bisturi_de_precision",tapa+Vector3.left*.32f,"bisturi_cuello",new Color(.76f,.87f,.9f));bisturiCuello=bisturiFallback?bisturiFallback.transform:null;
            var pinzaFallback=CrearHerramientaCuello("Pinza_de_extraccion_nivel_1",tapa,"pinza_cuello",new Color(.65f,.79f,.82f));pinzaCuello=pinzaFallback?pinzaFallback.transform:null;
            var gasaFallback=CrearHerramientaCuello("Apósito_estéril",tapa+Vector3.right*.32f,"gasa_cuello",new Color(.78f,.92f,.88f));gasaCuello=gasaFallback?gasaFallback.transform:null;
            var separadorFallback=CrearHerramientaCuello("Separador_abdominal_nivel_1",tapa+Vector3.left*.52f,"separador_cuello",new Color(.65f,.79f,.82f));separadorCuello=separadorFallback?separadorFallback.transform:null;
            estadoPanelCuello=GameObject.Find("Estado_fase_actual")?.GetComponent<TextMesh>();
            if(estado)estado.gameObject.SetActive(false);
            ActualizarEstado("FASE 1/10 · Preparando instrumental · revisa alarma y monitor");
            return;
        }
        cabezaPosicionInicialCuello=cabezaAccesoria.position;
        var cabezaAccion=cabezaAccesoria.GetComponent<AccionQuirurgica>();if(!cabezaAccion)cabezaAccion=cabezaAccesoria.gameObject.AddComponent<AccionQuirurgica>();cabezaAccion.tipo="cabeza_objetivo";
        if(!cabezaAccesoria.GetComponent<Rigidbody>()){var body=cabezaAccesoria.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;}
        if(!cabezaAccesoria.GetComponent<NodoFisicoVR>()){var nodo=cabezaAccesoria.gameObject.AddComponent<NodoFisicoVR>();nodo.DesactivarCollidersAutomaticos();}
        PrepararMano(manoIzquierda);PrepararMano(manoDerecha);
        var collider=cabezaAccesoria.GetComponent<Collider>();Bounds limites=collider?collider.bounds:new Bounds(cabezaAccesoria.position,new Vector3(.18f,.18f,.18f));
        Vector3 frente=camara?(camara.position-limites.center).normalized:-Vector3.forward;
        // La guía se divide en tres tramos encadenados: cortarlos en orden y sin
        // salirse de la línea es lo que hace difícil la extirpación.
        Vector3 pGuia=limites.center+Vector3.down*(limites.extents.y*.72f)+frente*(limites.extents.z+.035f);
        guiaIncisionCuello=CrearObjetivoCuello("Guia_de_incision_cuello",pGuia,new Vector3(.3f,.012f,.012f),"guia_incision_cuello",new Color(1f,.14f,.14f));
        guiaIncisionCuello.rotation=Quaternion.LookRotation(frente,Vector3.up);
        for(int i=0;i<3;i++)
        {
            // i=0 queda a la izquierda vista del jugador, para cortar de izquierda a derecha.
            float x=(1-i)*.0667f;
            var tramo=CrearObjetivoCuello("Tramo_de_guia_"+(i+1),pGuia+guiaIncisionCuello.right*x,new Vector3(.06f,.05f,.03f),"tramo_guia_"+i,new Color(.55f,.25f,.06f));
            tramo.rotation=guiaIncisionCuello.rotation;tramosGuiaCuello[i]=tramo;
            // El corte se mide con la punta del bisturí, no con rayos: sin colisión
            // los tramos no pueden interceptar los apuntados de las otras fases.
            var tramoCol=tramo.GetComponent<Collider>();if(tramoCol)tramoCol.enabled=false;
        }
        var guiaCol=guiaIncisionCuello.GetComponent<Collider>();if(guiaCol)guiaCol.enabled=false;
        // La línea de incisión se ve (y queda un poco delante de los tramos) para marcar el recorrido.
        guiaIncisionCuello.position=pGuia+frente*.024f;
        // Posiciones de reposo de la línea: así los espasmos pueden sacudirla y
        // devolverla a su sitio sin acumular desviaciones.
        posicionBaseGuiaCuello=guiaIncisionCuello.position;
        for(int i=0;i<tramosGuiaCuello.Length;i++)posicionBaseTramosCuello[i]=tramosGuiaCuello[i].position;
        zonaEstabilizacionCuello=CrearObjetivoCuello("Zona_de_estabilizacion_cuello",limites.center+Vector3.up*(limites.extents.y+.04f)+frente*(limites.extents.z+.04f),new Vector3(.1f,.06f,.045f),"zona_estabilizacion_cuello",new Color(.18f,.65f,.76f));
        for(int i=0;i<3;i++)
        {
            // Mismo eje y mismo orden que los tramos: la unión 1 queda a la izquierda
            // del jugador. Con el separación anterior (±0.041 con cajas de 0.065) las
            // tres se solapaban y el orden de corte quedaba al revés.
            float x=(1-i)*.0667f;
            zonasAdherenciaCuello[i]=CrearObjetivoCuello("Union_de_tejido_"+(i+1),pGuia+guiaIncisionCuello.right*x, new Vector3(.058f,.06f,.033f),"union_cuello_"+i,new Color(.96f,.68f,.18f));
            // Las uniones tapaban los tramos: solo aparecen en la fase 6.
            zonasAdherenciaCuello[i].gameObject.SetActive(false);
        }
        // A la derecha del paciente: con el carrito escalado (1,15 m de ancho) el
        // borde izquierdo invadía la cama, así que se separa 0,15 m de su cuerpo.
        Vector3 mesa=limites.center+Vector3.right*1.55f-frente*.25f;mesa.y=0f;
        CrearMesaHerramientasCuello(mesa,frente);
        // La tapa está a la altura real del carrito (0,95 m tras escalarlo): ahí se
        // apoyan las herramientas, no en el aire.
        Vector3 superficie=mesa+Vector3.up*(alturaSuperficieCuello+.005f);
        var bisturiObjeto=CrearHerramientaCuello("Bisturi_de_precision",superficie+Vector3.left*.32f,"bisturi_cuello",new Color(.76f,.87f,.9f));bisturiCuello=bisturiObjeto?bisturiObjeto.transform:null;
        var pinzaObjeto=CrearHerramientaCuello("Pinza_de_extraccion_nivel_1",superficie,"pinza_cuello",new Color(.65f,.79f,.82f));pinzaCuello=pinzaObjeto?pinzaObjeto.transform:null;
        var separadorObjeto=CrearHerramientaCuello("Separador_abdominal_nivel_1",superficie+Vector3.left*.52f,"separador_cuello",new Color(.65f,.79f,.82f));separadorCuello=separadorObjeto?separadorObjeto.transform:null;
        var gasaObjeto=CrearHerramientaCuello("Apósito_estéril",superficie+Vector3.right*.32f,"gasa_cuello",new Color(.78f,.92f,.88f));gasaCuello=gasaObjeto?gasaObjeto.transform:null;
        bandejaCuello=CrearObjetivoCuello("Bandeja_de_retiro",mesa+Vector3.right*.82f+Vector3.up*(alturaSuperficieCuello+.025f),new Vector3(.4f,.06f,.28f),"bandeja_cuello",new Color(.12f,.46f,.49f));
        PrepararBandejaCuello();
        // La zona de cierre y el vendaje iban a 0,67 m del cuello (sobre el abdomen,
        // lejos de donde se cortó): se anclan a la guía de incisión, que es el punto
        // real donde hay que vendar tras extraer la cabeza.
        // Área amplia para que aplicar el apósito no requiera apuntar a un punto mínimo.
        zonaCierreCuello=CrearObjetivoCuello("Zona_de_cierre_cuello",pGuia+frente*.03f,new Vector3(.34f,.13f,.14f),"zona_vendaje",new Color(.2f,.72f,.63f));zonaCierreCuello.rotation=Quaternion.LookRotation(frente,Vector3.up);
        vendajeCuello=CrearObjetivoCuello("Vendaje_de_cuello",pGuia+frente*.05f+Vector3.down*.03f,new Vector3(.23f,.055f,.12f),"vendaje_cuello",new Color(.5f,.88f,.83f));vendajeCuello.gameObject.SetActive(false);
        guiaIncisionCuello.gameObject.SetActive(false);
        if(separadorCuello)separadorCuello.gameObject.SetActive(false);
        foreach(var tramo in tramosGuiaCuello)if(tramo)tramo.gameObject.SetActive(false);
        zonaEstabilizacionCuello.gameObject.SetActive(false);
        zonaCierreCuello.gameObject.SetActive(false);
        var alarmaSobrante=GameObject.Find("Alarma_de_emergencia");if(alarmaSobrante)alarmaSobrante.SetActive(false);
        Transform alerta=GameObject.Find("Luz_de_alerta")?.transform;
        if(!alerta)alerta=luzAlerta;
        if(alerta){var accionAlerta=alerta.GetComponent<AccionQuirurgica>();if(!accionAlerta)accionAlerta=alerta.gameObject.AddComponent<AccionQuirurgica>();accionAlerta.tipo="alarma";}
        var monitor=BuscarObjetivo("monitor");
        if(!monitor){var pantalla=GameObject.Find("Pantalla_activa");if(pantalla){pantalla.AddComponent<AccionQuirurgica>().tipo="monitor";}}
        if(estado)estado.gameObject.SetActive(false);
        ConfigurarPanelFasesCuello();
        ActualizarEstado("FASE 1/10 · Apunta a la alarma y pulsa "+ControlGatilloCuello());
    }
    // Construye el panel dividido con las diez fases de la extirpación cervical.
    // Las coordenadas locales se multiplican por la escala del panel (3.75,1.18,.09),
    // por eso se usa z=-.56 para que el texto quede delante de la cara del panel.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarPanelFasesCuello).
void ConfigurarPanelFasesCuello()
    {
        var textosViejos=GameObject.Find("Fases_extirpacion_1");if(textosViejos)Destroy(textosViejos);
        textosViejos=GameObject.Find("Fases_extirpacion_2");if(textosViejos)Destroy(textosViejos);
        textosViejos=GameObject.Find("Estado_fase_actual");if(textosViejos)Destroy(textosViejos);
        var panel=GameObject.Find("Panel_de_titulo");if(!panel)return;
        panel.transform.SetParent(null,true);
        // La cámara está en z negativo y mira hacia +Z. El frente de un TextMesh
        // mira a +Z: orientamos el panel hacia el jugador y ponemos el texto en
        // esa misma cara (ya no se invierte cada objeto por separado).
        panel.transform.SetPositionAndRotation(new Vector3(0,2.42f,3.68f),Quaternion.identity);
        panel.transform.localScale=new Vector3(3.55f,1.18f,.09f);
        var titulo=GameObject.Find("Titulo_del_nivel");
        if(titulo)
        {
            titulo.transform.SetParent(panel.transform,false);
            titulo.transform.localRotation=Quaternion.identity;
            titulo.transform.localPosition=new Vector3(0,.35f,-.56f);
            var textoTitulo=titulo.GetComponent<TextMesh>();
            if(textoTitulo){textoTitulo.text="NIVEL 5 · EXTIRPACIÓN CERVICAL";textoTitulo.characterSize=.0065f;textoTitulo.fontSize=56;textoTitulo.fontStyle=FontStyle.Bold;textoTitulo.color=Color.white;textoTitulo.anchor=TextAnchor.MiddleCenter;textoTitulo.alignment=TextAlignment.Center;titulo.transform.localScale=new Vector3(1f/panel.transform.localScale.x,1f/panel.transform.localScale.y,1f);}
        }
        // Textos del panel más grandes que al principio (.0105/.009): a 6 m de los
        // ojos apenas se llegaba a leer. Las columnas se separan para que el texto
        // mayor no cruce el divisor.
        CrearTextoPanelNivelCinco("Fases_extirpacion_1",panel.transform,new Vector3(-.255f,.16f,-.56f),
            "1 Alarma y monitor\n2 Estabilizar cabeza\n3 Tomar bisturí\n4 Cortar la línea\n5 Tomar pinza",.007f,56,TextAnchor.UpperCenter,Color.white);
        CrearTextoPanelNivelCinco("Fases_extirpacion_2",panel.transform,new Vector3(.255f,.16f,-.56f),
            "6 Separador: liberar uniones\n7 Extraer cabeza con pinza\n8 Depositar en bandeja\n9 Colocar apósito\n10 Revisar monitor",.007f,56,TextAnchor.UpperCenter,Color.white);
        estadoPanelCuello=CrearTextoPanelNivelCinco("Estado_fase_actual",panel.transform,new Vector3(0,-.34f,-.56f),
            "FASE ACTUAL: 1/10 · Revisar alarma",.0065f,56,TextAnchor.MiddleCenter,new Color(.2f,1f,.95f));
        CrearDivisorPanelCuello(panel.transform);
    }
    // Construye objetos o elementos de la escena. (CrearTextoPanelNivelCinco).
TextMesh CrearTextoPanelNivelCinco(string nombre,Transform panel,Vector3 posicion,string contenido,float tamano,int fuente,TextAnchor ancla,Color color)
    {
        var go=new GameObject(nombre);go.transform.SetParent(panel,false);go.transform.localPosition=posicion;go.transform.localRotation=Quaternion.identity;
        var tm=go.AddComponent<TextMesh>();tm.text=contenido;tm.characterSize=tamano;tm.fontSize=fuente;tm.fontStyle=FontStyle.Bold;tm.anchor=ancla;tm.alignment=TextAlignment.Center;tm.lineSpacing=1.1f;tm.color=color;
        var mr=go.GetComponent<MeshRenderer>();if(mr){mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;}return tm;
    }
    // Crea la línea vertical que separa las fases izquierda y derecha.
    // Construye objetos o elementos de la escena. (CrearDivisorPanelCuello).
void CrearDivisorPanelCuello(Transform panel)
    {
        var viejo=GameObject.Find("Divisor_de_fases");if(viejo)Destroy(viejo);
        var divisor=GameObject.CreatePrimitive(PrimitiveType.Cube);divisor.name="Divisor_de_fases";
        divisor.transform.SetParent(panel,false);divisor.transform.localPosition=new Vector3(0,-.04f,-.56f);divisor.transform.localScale=new Vector3(.003f,.65f,.018f);
        var col=divisor.GetComponent<Collider>();if(col)Destroy(col);
        var render=divisor.GetComponent<Renderer>();var material=CrearMaterialSeguro(new Color(.72f,.8f,.84f,.8f),true);if(render&&material)render.sharedMaterial=material;
    }
    // Actualiza la línea de fase actual del panel, incluida la estabilidad.
    // Refresca el estado o la representación en pantalla. (ActualizarPanelFasesCuello).
void ActualizarPanelFasesCuello()
    {
        if(!estadoPanelCuello)return;
        string fase=paso>=11?"FASE COMPLETADA · procedimiento terminado":"FASE ACTUAL: "+NumeroFaseCuello()+"/10 · "+NombreFaseCuello();
        if(paso<11)fase+=" · estabilidad "+Mathf.RoundToInt(estabilidadCuello)+"%";
        estadoPanelCuello.text=fase;
        estadoPanelCuello.color=estabilidadCuello<50f?new Color(1f,.62f,.18f):new Color(.2f,1f,.95f);
    }
    // Construye objetos o elementos de la escena. (CrearBurbujaInstruccionesCuello).
TextMesh CrearBurbujaInstruccionesCuello()
    {
        if(!camara)return estado;
        var raiz=new GameObject("Burbuja_instrucciones_Nivel_5");raiz.transform.SetPositionAndRotation(new Vector3(0,1.49f,3.58f),Quaternion.identity);
        var fondo=GameObject.CreatePrimitive(PrimitiveType.Cube);fondo.name="Fondo_burbuja_fases";fondo.transform.SetParent(raiz.transform,false);fondo.transform.localPosition=Vector3.zero;fondo.transform.localScale=new Vector3(1.9f,.34f,.025f);Destroy(fondo.GetComponent<Collider>());var fr=fondo.GetComponent<Renderer>();var material=CrearMaterialSeguro(new Color(.015f,.09f,.12f,.92f),true);if(fr&&material)fr.material=material;fondoBurbujaCuello=fondo.transform;
        var go=new GameObject("Texto_burbuja_fases");go.transform.SetParent(raiz.transform,false);go.transform.localPosition=new Vector3(0,0,-.018f);go.transform.localRotation=Quaternion.identity;var tm=go.AddComponent<TextMesh>();
        // Texto grande: con .004/52 se leía mal en el visor. Ahora va como el de los
        // demás niveles (0,007) y el fondo se ajusta solo al tamaño real del texto.
        tm.characterSize=.006f;tm.fontSize=52;tm.fontStyle=FontStyle.Bold;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.lineSpacing=1.1f;tm.color=new Color(.45f,1f,.9f);tm.text="FASE 1/10 · Apunta a la alarma";return tm;
    }
    // Parte el texto de la burbuja en dos líneas si es demasiado largo para leerlo
    // de un vistazo: se corta por la palabra más cercana al centro.
    // Implementa la operación PartirTextoCuello de este componente.
string PartirTextoCuello(string s)
    {
        if(string.IsNullOrEmpty(s)||s.Length<=44)return s;
        int medio=s.Length/2,corte=-1;
        for(int i=medio;i>=0;i--)if(s[i]==' '){corte=i;break;}
        if(corte<=0)return s;
        return s.Substring(0,corte)+"\n"+s.Substring(corte+1);
    }
    // Ajusta el fondo de la burbuja al tamaño real del texto (una o dos líneas).
    // Corrige los valores para alcanzar el resultado deseado. (AjustarBurbujaCuello).
void AjustarBurbujaCuello()
    {
        if(!fondoBurbujaCuello||!estado)return;
        float ancho=0,alto=0;
        var mf=estado.GetComponent<MeshFilter>();var m=mf?mf.sharedMesh:null;
        if(m!=null&&m.bounds.size.x>=.01f){ancho=m.bounds.size.x;alto=m.bounds.size.y;}
        else
        {
            // La malla todavía no existe (se genera al pintar): se estima con la
            // fórmula medida en el proyecto:
            //   ancho ≈ caracteres × characterSize × fontSize × 0,0475
            //   alto  ≈ líneas    × characterSize × fontSize × 0,097
            string[] lineas=estado.text.Split('\n');int max=0;
            foreach(var l in lineas)max=Mathf.Max(max,l.Length);
            ancho=max*estado.characterSize*estado.fontSize*.0475f;
            alto=lineas.Length*estado.characterSize*estado.fontSize*.097f;
        }
        if(ancho<.05f||alto<.01f)return;
        fondoBurbujaCuello.localScale=new Vector3(ancho+.12f,alto+.07f,.025f);
    }
    // Construye objetos o elementos de la escena. (CrearMesaHerramientasCuello).
void CrearMesaHerramientasCuello(Vector3 centro,Vector3 frente)
    {
        if(mesaHerramientasCuello&&GameObject.Find("Superficie_mesa_esteril"))
        {
            alturaSuperficieCuello=.95f;
            return;
        }
        var existente=GameObject.Find("Carrito_instrumental_Nivel_5");
        if(existente)
        {
            mesaHerramientasCuello=existente.transform;
            Bounds eb=LimitesMallaCuello(mesaHerramientasCuello);
            mesaHerramientasCuello.position+=new Vector3(centro.x-mesaHerramientasCuello.position.x,centro.y-eb.min.y,centro.z-mesaHerramientasCuello.position.z);
            alturaSuperficieCuello=LimitesMallaCuello(mesaHerramientasCuello).max.y;
            return;
        }
        var mesa=new GameObject("Mesa_de_instrumental_Nivel_5");mesaHerramientasCuello=mesa.transform;
        var modeloMesa=Resources.Load<GameObject>("Nivel5/Carrito_instrumental");
        if(modeloMesa)
        {
            var carrito=Instantiate(modeloMesa,centro,Quaternion.identity);
            carrito.name="Carrito_instrumental_Nivel_5";
            var tr=carrito.transform;
            // El modelo viene diminuto (la tapa quedaba en y=0,20): con las
            // herramientas en y=0,95 flotaban 75 cm en el aire. Se escala hasta que
            // la tapa quede a 0,95 m y se asienta la base en el suelo.
            tr.localScale=Vector3.one;
            Bounds b=LimitesMallaCuello(tr);
            float escala=Mathf.Clamp(.95f/Mathf.Max(.05f,b.size.y),.5f,14f);
            tr.localScale=Vector3.one*escala;
            b=LimitesMallaCuello(tr);
            if(tr.GetComponentsInChildren<Renderer>(true).Length==0)
            {
                Destroy(carrito);
                modeloMesa=null;
            }
            if(modeloMesa)
            {
            float ajuste=centro.y-b.min.y;
            tr.position+=Vector3.up*ajuste;
            alturaSuperficieCuello=b.max.y+ajuste;
            mesaHerramientasCuello=tr;
            }
        }
        Vector3 lado=Vector3.Cross(Vector3.up,frente).normalized;if(lado.sqrMagnitude<.01f)lado=Vector3.right;
        if(!modeloMesa){GameObject pieza=GameObject.CreatePrimitive(PrimitiveType.Cube);pieza.name="Superficie_mesa_esteril";pieza.transform.SetParent(mesaHerramientasCuello);pieza.transform.position=centro+Vector3.up*.91f;pieza.transform.rotation=Quaternion.identity;pieza.transform.localScale=new Vector3(1.45f,.08f,.62f);pieza.GetComponent<Renderer>().material.color=new Color(.12f,.28f,.31f);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){var pata=GameObject.CreatePrimitive(PrimitiveType.Cube);pata.name="Pata_mesa";pata.transform.SetParent(mesaHerramientasCuello);pata.transform.position=centro+lado*(.62f*i)+frente*(.22f*j)+Vector3.up*.47f;pata.transform.localScale=new Vector3(.055f,.82f,.055f);pata.GetComponent<Renderer>().material.color=new Color(.32f,.42f,.44f);}
        alturaSuperficieCuello=.95f;
        }
    }
    // Límites en mundo de todas las mallas hijas: Renderer.bounds llega
    // desactualizado justo después de cambiar la escala, y esto no depende de ello.
    // Implementa la operación LimitesMallaCuello de este componente.
Bounds LimitesMallaCuello(Transform raiz)
    {
        bool hay=false;Bounds b=new Bounds();
        foreach(var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!mf.sharedMesh)continue;
            Bounds lb=mf.sharedMesh.bounds;
            for(int i=0;i<8;i++)
            {
                Vector3 c=lb.center+Vector3.Scale(lb.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                Vector3 w=mf.transform.TransformPoint(c);
                if(!hay){b=new Bounds(w,Vector3.zero);hay=true;}else b.Encapsulate(w);
            }
        }
        if(!hay)b=new Bounds(raiz.position,Vector3.zero);
        return b;
    }
    // Implementa la operación EliminarEtiquetasHerramientasCuello de este componente.
void EliminarEtiquetasHerramientasCuello()
    {
        foreach(var texto in FindObjectsOfType<TextMesh>(true))
            if(texto&&texto.gameObject.name.StartsWith("Etiqueta_instrumental_"))Destroy(texto.gameObject);
    }
    // Construye objetos o elementos de la escena. (CrearHerramientaCuello).
GameObject CrearHerramientaCuello(string nombre,Vector3 posicion,string tipo,Color color)
    {
        string ruta=tipo=="bisturi_cuello"?"Nivel5/Bisturi":tipo=="pinza_cuello"?"Nivel5/Pinza_cervical":tipo=="separador_cuello"?"Nivel5/Separador_Nivel1":"Nivel5/Gasa_cuello";
        var modelo=Resources.Load<GameObject>(ruta);GameObject herramienta=null;
        if(!modelo&&(tipo=="pinza_cuello"||tipo=="separador_cuello"))
        {Debug.LogError("Falta el modelo original del Nivel 1 en Resources/"+ruta+". No se sustituirá por una herramienta distinta.");return null;}
        if(modelo)
        {
            herramienta=Instantiate(modelo,posicion,Quaternion.identity);
            Bounds original=LimitesMallaCuello(herramienta.transform);
            bool mismoModeloNivelUno=tipo=="pinza_cuello"||tipo=="separador_cuello";
            float largo=tipo=="gasa_cuello"?.12f:tipo=="pinza_cuello"?.18f:tipo=="separador_cuello"?.32f:.22f;
            // La pinza del Nivel 1 vive bajo una raíz de escala 0.65.
            herramienta.transform.localScale=tipo=="pinza_cuello"?Vector3.one*.65f:mismoModeloNivelUno?Vector3.one:Vector3.one*Mathf.Clamp(largo/Mathf.Max(original.size.magnitude,.001f),.01f,20f);
            Bounds ajustado=LimitesMallaCuello(herramienta.transform);
            herramienta.transform.position+=posicion+Vector3.up*(ajustado.extents.y+.008f)-ajustado.center;
            if(herramienta.GetComponentsInChildren<Renderer>(true).Length==0||ajustado.size.magnitude<.04f)
            {Destroy(herramienta);herramienta=null;}
        }
        if(!herramienta)
        {
            herramienta=GameObject.CreatePrimitive(tipo=="gasa_cuello"?PrimitiveType.Cube:PrimitiveType.Capsule);
            herramienta.transform.localScale=tipo=="gasa_cuello"?new Vector3(.11f,.025f,.075f):new Vector3(.018f,tipo=="pinza_cuello"?.14f:.12f,.018f);
            herramienta.transform.position=posicion+Vector3.up*(herramienta.transform.localScale.y+.012f);
        }
        herramienta.name=nombre;
        if(modelo&&!herramienta.GetComponentInChildren<Collider>(true))
        {
            Bounds limites=LimitesMallaCuello(herramienta.transform);
            var alcance=herramienta.GetComponent<BoxCollider>();if(!alcance)alcance=herramienta.AddComponent<BoxCollider>();
            alcance.center=herramienta.transform.InverseTransformPoint(limites.center);
            Vector3 escala=herramienta.transform.lossyScale;
            alcance.size=new Vector3(Mathf.Max(limites.size.x,.08f)/Mathf.Max(Mathf.Abs(escala.x),.0001f),Mathf.Max(limites.size.y,.08f)/Mathf.Max(Mathf.Abs(escala.y),.0001f),Mathf.Max(limites.size.z,.08f)/Mathf.Max(Mathf.Abs(escala.z),.0001f));
        }
        var material=CrearMaterialSeguro(color);
        if(!modelo&&material)foreach(var rr in herramienta.GetComponentsInChildren<Renderer>(true))rr.sharedMaterial=material;
        var accion=herramienta.AddComponent<AccionQuirurgica>();accion.tipo=tipo;
        var cuerpo=herramienta.AddComponent<Rigidbody>();cuerpo.mass=.15f;cuerpo.isKinematic=false;cuerpo.useGravity=false;
        var nodo=herramienta.AddComponent<NodoFisicoVR>();nodo.RegresarAPosicionSegura();return herramienta;
    }
    // Construye objetos o elementos de la escena. (CrearObjetivoCuello).
Transform CrearObjetivoCuello(string nombre,Vector3 posicion,Vector3 escala,string tipo,Color color)
    {
        var objeto=GameObject.CreatePrimitive(PrimitiveType.Cube);objeto.name=nombre;objeto.transform.position=posicion;objeto.transform.localScale=escala;
        var render=objeto.GetComponent<Renderer>();var material=CrearMaterialSeguro(color,true);if(render&&material)render.material=material;
        var col=objeto.GetComponent<Collider>();col.isTrigger=true;objeto.AddComponent<AccionQuirurgica>().tipo=tipo;return objeto.transform;
    }
    // Refresca el estado o la representación en pantalla. (ActualizarMarcadorCuello).
void ActualizarMarcadorCuello()
    {
        if(!cabezaAccesoria)return;
        Transform objetivo=null;
        if(paso==0){objetivo=GameObject.Find("Luz_de_alerta")?.transform;if(!objetivo)objetivo=luzAlerta;}
        else if(paso==1||paso==10)objetivo=BuscarObjetivo("monitor");
        else if(paso==2)objetivo=zonaEstabilizacionCuello;
        else if(paso==3)objetivo=bisturiCuello;
        else if(paso==4)objetivo=guiaIncisionCuello;
        else if(paso==5)objetivo=pinzaCuello;
        else if(paso==6)objetivo=separadorTomadoCuello&&adherenciaActual<3?zonasAdherenciaCuello[adherenciaActual]:separadorCuello;
        else if(paso==7)objetivo=cabezaAccesoria;
        else if(paso==8)objetivo=bandejaCuello;
        else if(paso==9)objetivo=gasaTomadaCuello?zonaCierreCuello:gasaCuello;
        if(!objetivo){if(marcadorObjetivo)marcadorObjetivo.gameObject.SetActive(false);return;}
        if(!marcadorObjetivo){var esfera=GameObject.CreatePrimitive(PrimitiveType.Sphere);esfera.name="Marcador_objetivo_nivel_5";Destroy(esfera.GetComponent<Collider>());var r=esfera.GetComponent<Renderer>();var m=CrearMaterialSeguro(new Color(1f,.52f,.015f),true);if(r&&m){if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1f,.38f,.01f)*2.2f);}r.sharedMaterial=m;}marcadorObjetivo=esfera.transform;}
        Bounds bounds=new Bounds(objetivo.position,Vector3.zero);bool tieneBounds=false;foreach(var rr in objetivo.GetComponentsInChildren<Renderer>(true)){if(!rr.enabled)continue;if(!tieneBounds){bounds=rr.bounds;tieneBounds=true;}else bounds.Encapsulate(rr.bounds);}Vector3 centro=tieneBounds?bounds.center:objetivo.position;float altura=tieneBounds?bounds.extents.y:0;
        // La esfera se sube y además se acerca a los ojos del jugador: solo con el
        // desplazamiento hacia arriba se metía dentro de la cabeza y no se veía.
        Vector3 ojos=camara?camara.position:centro+Vector3.back;Vector3 hacia=(ojos-centro).normalized;
        marcadorObjetivo.gameObject.SetActive(true);
        marcadorObjetivo.position=centro+Vector3.up*(altura+.09f)+hacia*.045f;
        // Más grande que en los niveles 1-4 (0,09-0,115) para que se vea de un vistazo.
        marcadorObjetivo.localScale=Vector3.one*(.085f+Mathf.PingPong(Time.time*2.6f,.025f));
    }
    // Construye objetos o elementos de la escena. (CrearBurbujaObjetivoCuello).
void CrearBurbujaObjetivoCuello()
    {
        var fondo=GameObject.CreatePrimitive(PrimitiveType.Cube);fondo.name="Burbuja_objetivo_Nivel_5";Destroy(fondo.GetComponent<Collider>());fondo.transform.localScale=new Vector3(.52f,.105f,.018f);
        var r=fondo.GetComponent<Renderer>();var material=CrearMaterialSeguro(new Color(.025f,.12f,.14f,.96f),true);if(r&&material)r.material=material;etiquetaObjetivoCuello=fondo.transform;
        var go=new GameObject("Texto_objetivo_Nivel_5");go.transform.SetParent(etiquetaObjetivoCuello,false);go.transform.localPosition=new Vector3(0,0,-.56f);go.transform.localRotation=Quaternion.identity;go.transform.localScale=new Vector3(1f/.52f,1f/.105f,1f);
        textoObjetivoCuello=go.AddComponent<TextMesh>();textoObjetivoCuello.text="ALARMA";textoObjetivoCuello.characterSize=.006f;textoObjetivoCuello.fontSize=52;textoObjetivoCuello.fontStyle=FontStyle.Bold;textoObjetivoCuello.anchor=TextAnchor.MiddleCenter;textoObjetivoCuello.alignment=TextAlignment.Center;textoObjetivoCuello.color=new Color(1f,.88f,.34f);
    }
    // Implementa la operación EtiquetaObjetivoCuello de este componente.
string EtiquetaObjetivoCuello()
    {
        switch(paso)
        {
            case 0:return "ALARMA";case 1:case 10:return "MONITOR";case 2:return "ESTABILIZA";case 3:return "BISTURÍ";
            case 4:return "CORTA LA LÍNEA";case 5:return "PINZA DE EXTRACCIÓN";case 6:return "SEPARADOR · UNIÓN "+(adherenciaActual+1)+"/3";
            case 7:return "EXTRAE AQUÍ";case 8:return "BANDEJA";case 9:return gasaTomadaCuello?"COLOCA AQUÍ":"APÓSITO";default:return "COMPLETADO";
        }
    }
    // Implementa la operación AlternarHerramientaCuello de este componente.
void AlternarHerramientaCuello()
    {
        // En la fase de corte y en la de uniones se puede soltar y volver a tomar la
        // herramienta: sin eso, un descarte accidental dejaría el nivel bloqueado.
        Transform herramienta=paso==3||paso==4?bisturiCuello:paso==5||paso==7?pinzaCuello:paso==6?separadorCuello:paso==9?gasaCuello:null;
        if(!herramienta){ActualizarEstado("En esta fase no necesitas tomar una herramienta");return;}
        bool tomada=paso==3||paso==4?bisturiTomadoCuello:paso==5||paso==7?pinzaTomadaCuello:paso==6?separadorTomadoCuello:gasaTomadaCuello;
        if(tomada){herramienta.GetComponent<NodoFisicoVR>().RegresarAPosicionSegura();if(paso==3||paso==4)bisturiTomadoCuello=false;else if(paso==5||paso==7)pinzaTomadaCuello=false;else if(paso==6)separadorTomadoCuello=false;else gasaTomadaCuello=false;ActualizarEstado("Herramienta devuelta a la mesa");return;}
        Transform mano=paso==6?manoIzquierda:manoDerecha;var accion=BuscarAccionCuello(modoPC);
        if(!accion||accion.transform!=herramienta){ActualizarEstado("Apunta a la herramienta correcta y usa E o grip derecho");return;}
        var rb=mano?mano.GetComponent<Rigidbody>():null;var nodo=herramienta.GetComponent<NodoFisicoVR>();if(!rb||!nodo||!nodo.Agarrar(rb)){ActualizarEstado("Acércate a la mesa para tomar la herramienta");return;}
        // Tomar la herramienta es lo que abre la siguiente fase: sin este avance el
        // nivel se quedaba clavado en "toma el bisturí" y en "toma la pinza".
        if(paso==3){bisturiTomadoCuello=true;AvanzarNivelCinco("Bisturí tomado · mantén gatillo y recorre despacio la guía");}
        // Implementa la operación if de este componente.
else if(paso==4){bisturiTomadoCuello=true;ActualizarEstado("Bisturí tomado · mantén gatillo y recorre despacio la guía");}
        // Implementa la operación if de este componente.
else if(paso==5){pinzaTomadaCuello=true;AvanzarNivelCinco("Pinza tomada · apunta a cada unión y mantén el gatillo");}
        // Implementa la operación if de este componente.
else if(paso==6){separadorTomadoCuello=true;ActualizarEstado("Separador tomado · llévalo a la unión marcada");}
        else{gasaTomadaCuello=true;ActualizarEstado("Apósito tomado · mantén gatillo y apunta al cuello");}
    }
    // Localiza un objeto o componente. (BuscarAccionCuello).
AccionQuirurgica BuscarAccionCuello(bool usarMouse)
    {
        Transform origen=modoPC?camara:manoDerecha;Ray r;
        var cam=camara?camara.GetComponent<Camera>():null;
        if(modoPC&&cam)r=cam.ScreenPointToRay(Input.mousePosition);
        else if(origen)r=new Ray(origen.position,origen.forward);else return null;
        var hits=Physics.RaycastAll(r,4.5f,~0,QueryTriggerInteraction.Collide);System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var h in hits){var accion=h.collider.GetComponentInParent<AccionQuirurgica>();if(accion)return accion;}return null;
    }
    // Implementa la operación IniciarAgarreIzquierdoCuello de este componente.
void IniciarAgarreIzquierdoCuello()
    {
        agarreIzquierdoCuello=true;Transform mano=manoIzquierda;if(!mano)return;
        if(paso==2&&Vector3.Distance(mano.position,zonaEstabilizacionCuello.position)<.8f){estabilizandoCuello=true;tiempoEstabilizacionCuello=0;ActualizarEstado("Mantén el grip izquierdo quieto para estabilizar la cabeza");return;}
        ActualizarEstado("Acerca la mano izquierda al punto indicado y mantén el grip");
    }
    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarAgarreIzquierdoCuello).
void SoltarAgarreIzquierdoCuello()
    {
        agarreIzquierdoCuello=false;estabilizandoCuello=false;
        tiempoEstabilizacionCuello=0;
    }
    // Ubica el objeto en su destino válido. (ColocarCabezaEnBandeja).
void ColocarCabezaEnBandeja()
    {
        var nodo=cabezaAccesoria.GetComponent<NodoFisicoVR>();nodo.GuardarEnCampo();cabezaAccesoria.SetParent(null,true);cabezaSujetaPinzaCuello=false;cabezaAccesoria.position=bandejaCuello.position+Vector3.up*.12f;cabezaAccesoria.rotation=bandejaCuello.rotation;
    }
    // Implementa la operación AccionAsistidaCuelloPC de este componente.
void AccionAsistidaCuelloPC()
    {
        if(!modoPC)return;
        if(paso==4&&bisturiTomadoCuello)
        {
            if(!gatilloMantenido){ActualizarEstado("Apunta a la línea roja y mantén el botón derecho una vez para cortar");return;}
            progresoCorteCuello+=Time.deltaTime*1.2f;
            if(progresoCorteCuello>=1f)
            {
                progresoCorteCuello=1f;
                foreach(var tramo in tramosGuiaCuello)if(tramo){var r=tramo.GetComponent<Renderer>();if(r)r.material.color=new Color(.18f,.76f,.56f);}
                bisturiTomadoCuello=false;AvanzarNivelCinco("Incisión completa · toma la pinza con grip derecho");return;
            }
            ActualizarEstado("Cortando línea · "+Mathf.RoundToInt(progresoCorteCuello*100f)+"% · mantén una sola vez");
            return;
        }
        Interactuar(false);
    }
    // Implementa la operación ControlGatilloCuello de este componente.
string ControlGatilloCuello(){return modoPC?"botón izquierdo":"gatillo";}
    // Implementa la operación ControlAgarreDerechoCuello de este componente.
string ControlAgarreDerechoCuello(){return modoPC?"E":"grip derecho";}
    // Implementa la operación ControlAgarreIzquierdoCuello de este componente.
string ControlAgarreIzquierdoCuello(){return modoPC?"Q":"grip izquierdo";}
    // Implementa la operación InstruccionFaseCuello de este componente.
string InstruccionFaseCuello()
    {
        switch(paso)
        {
            case 0:return "Apunta a la alarma y pulsa "+ControlGatilloCuello();
            case 1:return "Apunta al monitor y pulsa "+ControlGatilloCuello();
            case 2:return "Mantén el gatillo sobre el punto azul para estabilizar";
            case 3:return "Apunta al bisturí y pulsa "+ControlGatilloCuello();
            case 4:return "Apunta a la línea roja y mantén el gatillo una sola vez";
            case 5:return "Apunta a la pinza de extracción y pulsa "+ControlGatilloCuello();
            case 6:return separadorTomadoCuello?"Lleva el separador a cada unión marcada":"Apunta al separador del Nivel 1 y pulsa "+ControlGatilloCuello();
            case 7:return "Mantén el gatillo sobre la cabeza para extraerla despacio";
            case 8:return "Apunta a la bandeja y pulsa "+ControlGatilloCuello();
            case 9:return "Toma el apósito y mantén el gatillo sobre el cuello";
            case 10:return "Apunta al monitor y pulsa "+ControlGatilloCuello();
            default:return "Procedimiento completado";
        }
    }
    // Procesa la acción del jugador sobre los objetivos. (InteractuarNivelCinco).
void InteractuarNivelCinco(bool visor)
    {
        if(!cabezaAccesoria)return;
        if(paso==4)return;
        Ray rayoObjetivo;if(!ObtenerRayoCuello(visor,out rayoObjetivo))return;
        var impactos=Physics.RaycastAll(rayoObjetivo,4.5f,~0,QueryTriggerInteraction.Collide);System.Array.Sort(impactos,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var impacto in impactos)
        {
            var accion=impacto.collider.GetComponentInParent<AccionQuirurgica>();if(!accion)continue;
            if(!AccionValidaFaseCuello(accion.tipo))continue;
            ProcesarAccionCuello(accion.tipo);return;
        }
        if(paso==7)ActualizarEstado("La cabeza se resiste · apunta a la base y aplica tracción lenta");
    }
    // Implementa la operación ObtenerRayoCuello de este componente.
bool ObtenerRayoCuello(bool visor,out Ray rayoObjetivo)
    {
        if(modoPC&&camara)
        {
            var cam=camara.GetComponent<Camera>();
            if(cam){rayoObjetivo=cam.ScreenPointToRay(new Vector3(Screen.width*.5f,Screen.height*.5f,0f));return true;}
        }
        Transform origen=visor&&manoDerecha?manoDerecha:camara;
        if(!origen){rayoObjetivo=default(Ray);return false;}
        rayoObjetivo=new Ray(origen.position+origen.forward*.06f,origen.forward);return true;
    }
    // Implementa la operación AccionValidaFaseCuello de este componente.
bool AccionValidaFaseCuello(string tipo)
    {
        switch(paso)
        {
            case 0:return tipo=="alarma";
            case 1:case 10:return tipo=="monitor";
            case 2:return tipo=="zona_estabilizacion_cuello";
            case 3:return tipo=="bisturi_cuello";
            case 4:return tipo.StartsWith("tramo_guia_");
            case 5:return tipo=="pinza_cuello";
            case 6:return tipo=="separador_cuello"||separadorTomadoCuello&&tipo.StartsWith("union_cuello_");
            case 7:return tipo=="cabeza_objetivo";
            case 8:return tipo=="bandeja_cuello";
            case 9:return gasaTomadaCuello?tipo=="zona_vendaje":tipo=="gasa_cuello";
            default:return false;
        }
    }
    // Implementa la operación ProcesarAccionCuello de este componente.
void ProcesarAccionCuello(string tipo)
    {
        if(paso>=11){ActualizarEstado("Procedimiento completado · práctica terminada");return;}
        if(paso==0&&tipo=="alarma"){AvanzarNivelCinco("Alarma atendida · revisa los signos vitales");return;}
        if(paso==1&&tipo=="monitor"){AvanzarNivelCinco("Monitor revisado · estabiliza la cabeza antes de trabajar");return;}
        if(paso==3&&tipo=="bisturi_cuello")
        {
            if(!TomarBisturiComoNivelUno()){ActualizarEstado("No se pudo sujetar el bisturí · apunta al mango e inténtalo otra vez");return;}
            bisturiTomadoCuello=true;AvanzarNivelCinco("Bisturí sujeto · mantén el gatillo y deslízalo por la guía roja");return;
        }
        if(paso==5&&tipo=="pinza_cuello")
        {
            if(!TomarPinzaComoNivelUno()){ActualizarEstado("No se pudo sujetar la pinza · apunta al mango e inténtalo otra vez");return;}
            pinzaTomadaCuello=true;AvanzarNivelCinco("Pinza de extracción tomada · usa el separador para liberar las uniones");return;
        }
        if(paso==6&&tipo=="separador_cuello"&&!separadorTomadoCuello)
        {
            if(!TomarSeparadorComoNivelUno()){ActualizarEstado("No se pudo tomar el separador · vuelve a apuntarlo con el rayo");return;}
            separadorTomadoCuello=true;ActualizarEstado("Separador tomado · llévalo hasta la unión marcada");return;
        }
        if(paso==6&&tipo=="separador_cuello"&&separadorTomadoCuello)
        {
            var nodo=separadorCuello?separadorCuello.GetComponent<NodoFisicoVR>():null;if(nodo)nodo.RegresarAPosicionSegura();
            separadorTomadoCuello=false;ActualizarEstado("Separador devuelto · puedes volver a tomarlo con el rayo");return;
        }
        if(paso==9&&tipo=="gasa_cuello"&&!gasaTomadaCuello)
        {
            if(!TomarHerramientaConRayoCuello(gasaCuello)){ActualizarEstado("No se pudo sujetar el apósito · apunta de nuevo con el rayo");return;}
            gasaTomadaCuello=true;ActualizarEstado("Apósito sujeto · apunta al cuello y mantén el gatillo para fijarlo");return;
        }
        if(paso==6&&tipo.StartsWith("union_cuello_"))
        {
            if(!separadorTomadoCuello){ActualizarEstado("Toma primero el separador del Nivel 1");return;}
            ActualizarEstado("Lleva la punta del separador hasta la unión marcada · "+(adherenciaActual+1)+"/3");
            return;
        }
        if(paso==7&&tipo=="cabeza_objetivo"&&pinzaTomadaCuello&&!cabezaSujetaPinzaCuello)
        {
            var nodoCabeza=cabezaAccesoria?cabezaAccesoria.GetComponent<NodoFisicoVR>():null;
            var rbPinza=pinzaCuello?pinzaCuello.GetComponent<Rigidbody>():null;
            if(!nodoCabeza||!rbPinza)
            {ActualizarEstado("No se pudo sujetar la cabeza · vuelve a apuntarla con el gatillo");return;}
            if(!nodoCabeza.Agarrar(rbPinza,cabezaAccesoria.position))
            {ActualizarEstado("No se pudo sujetar la cabeza con la pinza · inténtalo otra vez");return;}
            cabezaSujetaPinzaCuello=true;inicioAgarreCabezaCuello=cabezaAccesoria.position;progresoTraccionCuello=0f;
            ActualizarEstado("Cabeza sujeta entre las pinzas · levántala despacio");return;
        }
        if(paso==8&&tipo=="bandeja_cuello"&&cabezaLiberadaCuello){ColocarCabezaEnBandeja();AvanzarNivelCinco("Pieza asegurada · toma el apósito con el rayo");return;}
        if(paso==9&&tipo=="zona_vendaje"&&gasaTomadaCuello){ActualizarEstado("Mantén el gatillo sobre la zona para fijar el apósito");return;}
        // Al completar se refresca el panel en el mismo acto, igual que hace
        // AvanzarNivelCinco: si no, la línea se quedaría un frame en "10/10".
        if(paso==10&&tipo=="monitor"){paso=11;ActualizarPanelFasesCuello();ActualizarEstado("FASE 10/10 · Paciente estable · procedimiento completado");return;}
        if(tipo=="continuar"&&paso>=11)ActualizarEstado("Práctica del nivel 5 terminada");
        else AplicarResistenciaCuello("Esa acción aún no corresponde · fase " +NumeroFaseCuello()+"/10: "+NombreFaseCuello());
    }
    // Aplica los valores calculados al objeto o sistema. (AplicarResistenciaCuello).
void AplicarResistenciaCuello(string mensaje)
    {
        estabilidadCuello=Mathf.Max(25f,estabilidadCuello-8f);
        if(paso==7&&!cabezaLiberadaCuello&&!cabezaSujetaPinzaCuello&&cabezaAccesoria){progresoTraccionCuello=0f;cabezaAccesoria.position=cabezaPosicionInicialCuello;}
        ActualizarEstado(mensaje+" · estabilidad "+Mathf.RoundToInt(estabilidadCuello)+"%");
    }
    // Implementa la operación AvanzarNivelCinco de este componente.
void AvanzarNivelCinco(string mensaje)
    {
        paso++;adherenciaActual=0;progresoCorteCuello=0f;progresoTraccionCuello=0f;tiempoCierreCuello=0f;
        tramoCorteCuello=0;siguiendoCorteCuello=false;
        ActualizarColoresTramosCuello();
        ActualizarPanelFasesCuello();
        ActualizarEstado("FASE "+NumeroFaseCuello()+"/10 · "+InstruccionFaseCuello());
    }
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarHerramientaConRayoCuello).
bool TomarHerramientaConRayoCuello(Transform herramienta)
    {
        if(!herramienta||!manoDerecha)return false;
        var nodo=herramienta.GetComponent<NodoFisicoVR>();var rbMano=manoDerecha.GetComponent<Rigidbody>();
        if(!nodo||!rbMano)return false;
        Vector3 posicion=manoDerecha.position+manoDerecha.forward*.20f-manoDerecha.up*.035f;
        Quaternion rotacion=manoDerecha.rotation*Quaternion.Euler(0f,90f,0f);
        return nodo.AgarrarConPose(rbMano,posicion,rotacion);
    }
    // La pinza usa el servicio de agarre del Nivel 1, que deja a NodoFisicoVR
    // conservar la pose relativa a la mano mientras se mueve.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarPinzaComoNivelUno).
bool TomarPinzaComoNivelUno()
    {
        if(!pinzaCuello||!manoDerecha)return false;
        var rbMano=manoDerecha.GetComponent<Rigidbody>();
        return rbMano&&Interacciones.Tomar(pinzaCuello,rbMano);
    }
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarSeparadorComoNivelUno).
bool TomarSeparadorComoNivelUno()
    {
        if(!separadorCuello||!manoIzquierda)return false;
        var rbMano=manoIzquierda.GetComponent<Rigidbody>();
        return rbMano&&Interacciones.Tomar(separadorCuello,rbMano);
    }
    // Repite el agarre estable del bisturí del Nivel 1: alinea la hoja con el
    // rayo y fija una pose relativa a la mano mediante NodoFisicoVR.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarBisturiComoNivelUno).
bool TomarBisturiComoNivelUno()
    {
        if(!bisturiCuello||!manoDerecha)return false;
        var nodo=bisturiCuello.GetComponent<NodoFisicoVR>();var rbMano=manoDerecha.GetComponent<Rigidbody>();
        if(!nodo||!rbMano)return false;
        Vector3 direccion=manoDerecha.forward;
        Vector3 eje=EjeHerramientaCuello(bisturiCuello);
        // Mismo sentido que el Nivel 1: el eje longitudinal negativo de la malla
        // apunta hacia el rayo, dejando el mango en la mano y la hoja hacia delante.
        bisturiCuello.rotation=Quaternion.FromToRotation(-eje,direccion)*bisturiCuello.rotation;
        Bounds limites=LimitesMallaCuello(bisturiCuello);
        Vector3 centroRelativo=limites.center-bisturiCuello.position;
        Vector3 centroObjetivo=manoDerecha.position+direccion*.22f;
        Vector3 posicionObjetivo=centroObjetivo-centroRelativo;
        foreach(var col in bisturiCuello.GetComponentsInChildren<Collider>(true))col.enabled=false;
        var cuerpo=bisturiCuello.GetComponent<Rigidbody>();if(cuerpo){cuerpo.isKinematic=true;cuerpo.useGravity=false;cuerpo.detectCollisions=false;}
        return nodo.AgarrarConPose(rbMano,posicionObjetivo,bisturiCuello.rotation);
    }
    // Implementa la operación EjeHerramientaCuello de este componente.
Vector3 EjeHerramientaCuello(Transform herramienta)
    {
        Vector3 mejor=herramienta.forward;float maxLargo=0f;
        foreach(var filtro in herramienta.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filtro.sharedMesh)continue;Vector3 size=filtro.sharedMesh.bounds.size;
            Vector3[] ejes={filtro.transform.right,filtro.transform.up,filtro.transform.forward};
            float[] largos={size.x*Mathf.Abs(filtro.transform.lossyScale.x),size.y*Mathf.Abs(filtro.transform.lossyScale.y),size.z*Mathf.Abs(filtro.transform.lossyScale.z)};
            for(int i=0;i<3;i++)if(largos[i]>maxLargo){maxLargo=largos[i];mejor=ejes[i];}
        }
        return mejor.normalized;
    }
    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarHerramientaEnManoCuello).
void SoltarHerramientaEnManoCuello(Transform herramienta)
    {
        if(!herramienta)return;
        herramienta.SetParent(null,true);
        var cuerpo=herramienta.GetComponent<Rigidbody>();
        if(cuerpo){cuerpo.velocity=Vector3.zero;cuerpo.angularVelocity=Vector3.zero;cuerpo.isKinematic=true;}
    }
    // Configura los objetos antes de iniciar la mecánica. (PrepararBandejaCuello).
void PrepararBandejaCuello()
    {
        if(!bandejaCuello)return;
        var apoyo=GameObject.CreatePrimitive(PrimitiveType.Cube);apoyo.name="Soporte_bandeja_nivel_5";
        apoyo.transform.position=bandejaCuello.position-Vector3.up*(alturaSuperficieCuello*.5f+.035f);
        apoyo.transform.localScale=new Vector3(.46f,alturaSuperficieCuello,.34f);
        apoyo.GetComponent<Renderer>().material.color=new Color(.24f,.38f,.43f);
        var modelo=Resources.Load<GameObject>("Nivel3/Bandeja");if(!modelo)return;
        var visual=Instantiate(modelo,bandejaCuello.position,Quaternion.identity,bandejaCuello);
        visual.name="Modelo_bandeja_nivel_5";
        Bounds original=LimitesMallaCuello(visual.transform);
        if(original.size.magnitude<.001f){Destroy(visual);return;}
        float escala=Mathf.Min(.38f/Mathf.Max(original.size.x,.001f),.26f/Mathf.Max(original.size.z,.001f));
        visual.transform.localScale=Vector3.one*Mathf.Clamp(escala,.01f,20f);
        Bounds ajustado=LimitesMallaCuello(visual.transform);
        visual.transform.position+=bandejaCuello.position-ajustado.center;
        foreach(var col in visual.GetComponentsInChildren<Collider>())col.enabled=false;
        var baseVisual=bandejaCuello.GetComponent<Renderer>();if(baseVisual)baseVisual.enabled=false;
    }
    // Implementa la operación ApuntaObjetivoCuello de este componente.
bool ApuntaObjetivoCuello(Transform objetivo)
    {
        if(!objetivo)return false;
        Ray r;if(!ObtenerRayoCuello(!modoPC,out r))return false;
        foreach(var hit in Physics.RaycastAll(r,4.5f,~0,QueryTriggerInteraction.Collide))
        {
            if(hit.collider.transform==objetivo||hit.collider.transform.IsChildOf(objetivo))return true;
            var accion=hit.collider.GetComponentInParent<AccionQuirurgica>();
            if(accion&&accion.tipo==objetivo.GetComponent<AccionQuirurgica>()?.tipo)return true;
        }
        return false;
    }
    // Refresca el estado o la representación en pantalla. (ActualizarCorteConBisturiCuello).
void ActualizarCorteConBisturiCuello()
    {
        if(!gatilloMantenido||!bisturiCuello)
        {return;}

        Vector3 punta=PuntaHerramientaCuello(bisturiCuello,guiaIncisionCuello?guiaIncisionCuello.position:bisturiCuello.position);
        bool sobreGuia=false;
        // Los tres objetos solo componen visualmente una misma línea; aceptar
        // cualquiera de ellos evita tener que soltar y volver a pulsar el gatillo.
        foreach(var tramo in tramosGuiaCuello)
        {
            if(!tramo)continue;
            Vector3 local=tramo.InverseTransformPoint(punta);
            if(Mathf.Abs(local.y)<=.55f&&Mathf.Abs(local.z)<=.55f&&Mathf.Abs(local.x)<=.8f)
            {sobreGuia=true;break;}
        }
        if(!sobreGuia)return;

        // Una única acción continua: basta mantener el gatillo con la punta
        // aproximadamente sobre la línea para terminar la incisión completa.
        progresoCorteCuello+=Time.deltaTime*1.2f;
        float avance=Mathf.Clamp01(progresoCorteCuello);
        ActualizarColoresTramosCuello();
        ActualizarEstado("Cortando línea · "+Mathf.RoundToInt(avance*100f)+"% · mantén el gatillo");
        if(avance<1f)return;

        progresoCorteCuello=1f;tramoCorteCuello=tramosGuiaCuello.Length;
        foreach(var tramo in tramosGuiaCuello)if(tramo){var r=tramo.GetComponent<Renderer>();if(r)r.material.color=new Color(.18f,.76f,.56f);}
        siguiendoCorteCuello=false;bisturiTomadoCuello=false;
        if(bisturiCuello){bisturiCuello.gameObject.SetActive(false);var nodo=bisturiCuello.GetComponent<NodoFisicoVR>();if(nodo)nodo.GuardarEnCampo();}
        AvanzarNivelCinco("Incisión completa · toma la pinza");
    }
    // Implementa la operación PuntaHerramientaCuello de este componente.
Vector3 PuntaHerramientaCuello(Transform herramienta,Vector3 objetivo)
    {
        Bounds b=LimitesMallaCuello(herramienta);
        Vector3 eje=EjeHerramientaCuello(herramienta);
        Vector3 extremoA=b.center+eje*b.extents.magnitude,extremoB=b.center-eje*b.extents.magnitude;
        return (extremoA-objetivo).sqrMagnitude<(extremoB-objetivo).sqrMagnitude?extremoA:extremoB;
    }
    // Número de fase que ve el jugador. El panel agrupa alarma y monitor en la
    // FASE 1, así que a partir de ahí el número es el propio paso.
    // Implementa la operación NumeroFaseCuello de este componente.
int NumeroFaseCuello(){return paso<=1?1:Mathf.Min(paso,10);}
    // Devuelve el nombre descriptivo del elemento. (NombreFaseCuello).
string NombreFaseCuello()
    {
        switch(paso){case 0:return "Desactiva la alarma";case 1:return "Revisa el monitor";case 2:return "Estabiliza la cabeza";case 3:return "Toma el bisturí";case 4:return "Corta por la guía";case 5:return "Toma la pinza";case 6:return "Libera las uniones";case 7:return "Extrae lentamente";case 8:return "Deposita en bandeja";case 9:return "Coloca el apósito";default:return "Revisa el monitor final";}
    }
    // Colorea los tres tramos según el avance: pendiente, en curso (con relleno de
    // progreso) y terminado. Fuera de la fase 4 todos quedan verdes.
    // Refresca el estado o la representación en pantalla. (ActualizarColoresTramosCuello).
void ActualizarColoresTramosCuello()
    {
        if(tramosGuiaCuello==null)return;
        for(int i=0;i<tramosGuiaCuello.Length;i++)
        {
            Transform t=tramosGuiaCuello[i];if(!t)continue;
            var r=t.GetComponent<Renderer>();if(!r)continue;
            Color c;
            if(paso>4)c=new Color(.18f,.76f,.56f);
            else if(paso<4)c=new Color(.55f,.25f,.06f);
            else if(i<tramoCorteCuello)c=new Color(.18f,.76f,.56f);
            else if(i==tramoCorteCuello)c=Color.Lerp(new Color(1f,.78f,.08f),new Color(.18f,.76f,.56f),Mathf.Clamp01(progresoCorteCuello/.055f));
            else c=new Color(.55f,.25f,.06f);
            r.material.color=c;
        }
    }
    // Cuánto se resiste la cabeza en el tramo que se está cortando: cada tramo
    // abierto la enfurece un poco más, así el corte se pone más difícil al final.
    // Implementa la operación ResistenciaCuello de este componente.
float ResistenciaCuello(){return .35f+tramoCorteCuello*.3f;}
    // El tejido se cierra si el bisturí se para: sin esto se podía cortar a ratos.
    // Implementa la operación CerrarHeridaCuello de este componente.
void CerrarHeridaCuello(float dt)
    {
        if(dt<=0f||progresoCorteCuello<=0f)return;
        progresoCorteCuello=Mathf.Max(0f,progresoCorteCuello-dt*(.012f+ResistenciaCuello()*.022f));
    }
    // Segundos que tarda la cabeza en dar el próximo espasmo.
    // Devuelve el nivel a su estado inicial. (ReiniciarEspasmoCuello).
void ReiniciarEspasmoCuello(){tiempoSiguienteEspasmoCuello=Mathf.Lerp(4.6f,2.1f,Mathf.Clamp01(ResistenciaCuello()));}
    // Mueve la línea de incisión y la cabeza a partir de sus posiciones de reposo.
    // Aplica los valores calculados al objeto o sistema. (AplicarTemblorGuiaCuello).
void AplicarTemblorGuiaCuello(Vector3 d)
    {
        guiaDesplazadaCuello=d.sqrMagnitude>0f;
        if(guiaIncisionCuello)guiaIncisionCuello.position=posicionBaseGuiaCuello+d;
        if(cabezaAccesoria)cabezaAccesoria.position=cabezaPosicionInicialCuello+d;
        if(tramosGuiaCuello!=null)for(int i=0;i<tramosGuiaCuello.Length;i++)if(tramosGuiaCuello[i])tramosGuiaCuello[i].position=posicionBaseTramosCuello[i]+d;
    }
    // Espasmo: la cabeza no quiere que la corten. Arranca el progreso del tramo
    // y tembla la línea el tiempo justo para que tengas que volver a seguirla.
    // Devuelve si el objeto o estado satisface la condición indicada. (EspasmoCuello).
void EspasmoCuello()
    {
        ReiniciarEspasmoCuello();sacudidaCuello=.55f;
        if(progresoCorteCuello>0f||siguiendoCorteCuello)
        {
            progresoCorteCuello=0f;siguiendoCorteCuello=false;
            AplicarResistenciaCuello("¡Espasmo! La cabeza se resiste y no quiere que la corten · repite el tramo "+(tramoCorteCuello+1)+"/3");
        }
        else ActualizarEstado("La cabeza se agita · espera a que se calme");
        // Efecto inmediato: el temblor se nota sin esperar al siguiente frame.
        AplicarTemblorGuiaCuello(new Vector3(.006f,0f,0f));
    }
    // Refresca el estado o la representación en pantalla. (ActualizarProcedimientoCuello).
void ActualizarProcedimientoCuello()
    {
        ActualizarPanelFasesCuello();
        ActualizarColoresTramosCuello();
        if(guiaIncisionCuello)guiaIncisionCuello.gameObject.SetActive(paso==4);
        foreach(var tramo in tramosGuiaCuello)if(tramo)
        {
            tramo.gameObject.SetActive(paso==4);
            var col=tramo.GetComponent<Collider>();if(col)col.enabled=paso==4;
        }
        if(zonaEstabilizacionCuello)zonaEstabilizacionCuello.gameObject.SetActive(paso==2);
        if(zonaCierreCuello)zonaCierreCuello.gameObject.SetActive(paso==9&&gasaTomadaCuello);
        if(paso==2&&gatilloMantenido&&ApuntaObjetivoCuello(zonaEstabilizacionCuello))
        {
            tiempoEstabilizacionCuello+=Time.deltaTime;
            if(tiempoEstabilizacionCuello>=1.3f){tiempoEstabilizacionCuello=0f;AvanzarNivelCinco("Cabeza estabilizada");}
        }
        else if(paso==2)tiempoEstabilizacionCuello=Mathf.Max(0f,tiempoEstabilizacionCuello-Time.deltaTime);
        if(paso==4&&bisturiTomadoCuello)
        {
            ActualizarCorteConBisturiCuello();
            return;
        }
        if(paso==7&&pinzaTomadaCuello)
        {
            if(cabezaSujetaPinzaCuello&&!cabezaLiberadaCuello)
            {
                progresoTraccionCuello=cabezaAccesoria.position.y-inicioAgarreCabezaCuello.y;
                if(progresoTraccionCuello>=.22f)
                {
                    cabezaLiberadaCuello=true;
                    AvanzarNivelCinco("Cabeza liberada entre las pinzas · llévala a la bandeja");
                }
            }
            return;
        }
        // La línea solo tiembla durante un espasmo de la fase 4: al salir de esa
        // fase, o al calmarse la cabeza, vuelve a su posición de reposo.
        if(guiaDesplazadaCuello&&(paso!=4||sacudidaCuello<=0f))AplicarTemblorGuiaCuello(Vector3.zero);
        // Las uniones de tejido solo existen en la fase 6: mientras tanto tapan los
        // tramos ya cortados y se pueden apuntar por error con la pinza.
        if(zonasAdherenciaCuello!=null)for(int i=0;i<zonasAdherenciaCuello.Length;i++)
        {
            var u=zonasAdherenciaCuello[i];if(!u)continue;bool activa=paso==6&&i>=adherenciaActual;
            if(u.gameObject.activeSelf==activa)continue;
            u.gameObject.SetActive(activa);
            if(activa){var r=u.GetComponent<Renderer>();if(r)r.material.color=new Color(.96f,.68f,.18f);}
        }
        if(separadorCuello&&separadorCuello.gameObject.activeSelf!=(paso==6))separadorCuello.gameObject.SetActive(paso==6);
        if(paso==2&&estabilizandoCuello&&agarreIzquierdoCuello){tiempoEstabilizacionCuello+=Time.deltaTime;if(tiempoEstabilizacionCuello>=1.6f){estabilizandoCuello=false;AvanzarNivelCinco("Cabeza estabilizada · toma el bisturí con grip derecho");}}
        // La cabeza se resiste mientras la cortas: el tejido se cierra si te paras
        // y, de vez en cuando, la cabeza da un espasmo que arranca el progreso y
        // sacude la línea de incisión. Por eso el corte no se puede hacer a ratos.
        if(paso==4&&bisturiTomadoCuello)
        {
            tiempoSiguienteEspasmoCuello-=Time.deltaTime;
            if(tiempoSiguienteEspasmoCuello<=0f)EspasmoCuello();
            if(sacudidaCuello>0f)
            {
                sacudidaCuello-=Time.deltaTime;
                AplicarTemblorGuiaCuello(new Vector3(Mathf.Sin(Time.time*52f)*.010f,Mathf.Sin(Time.time*67f)*.006f,0f));
                if(sacudidaCuello<=0f)AplicarTemblorGuiaCuello(Vector3.zero);
            }
            CerrarHeridaCuello(Time.deltaTime);
        }

        if(paso==9&&gasaTomadaCuello)
        {
            bool rayoEnCuello=ApuntaObjetivoCuello(zonaCierreCuello);
            bool cercaDelCuello=gasaCuello&&Vector3.Distance(gasaCuello.position,zonaCierreCuello.position)<=.48f;
            if(gatilloMantenido&&(rayoEnCuello||cercaDelCuello))tiempoCierreCuello+=Time.deltaTime;
            else tiempoCierreCuello=Mathf.Max(0f,tiempoCierreCuello-Time.deltaTime*2f);
            if(tiempoCierreCuello>=.65f)
            {
                if(gasaCuello)gasaCuello.gameObject.SetActive(false);
                vendajeCuello.gameObject.SetActive(true);
                AvanzarNivelCinco("Apósitos fijados · revisa el monitor final");
            }
        }
        // Fase 6: cada unión necesita mantenerse el gatillo encima un rato; soltarlo o
        // apuntar a otra unión reinicia el progreso de esa unión.
        if(paso==6&&separadorTomadoCuello&&separadorCuello&&adherenciaActual<zonasAdherenciaCuello.Length)
        {
            Transform union=zonasAdherenciaCuello[adherenciaActual];
            if(union)
            {
                Vector3 centroSeparador=LimitesMallaCuello(separadorCuello).center;
                if(Vector3.Distance(centroSeparador,union.position)<=.38f)
                {
                    var render=union.GetComponent<Renderer>();if(render)render.material.color=new Color(.18f,.76f,.56f);
                    union.gameObject.SetActive(false);adherenciaActual++;
                    if(adherenciaActual>=zonasAdherenciaCuello.Length)
                    {
                        var nodo=separadorCuello.GetComponent<NodoFisicoVR>();if(nodo)nodo.RegresarAPosicionSegura();
                        separadorTomadoCuello=false;
                        AvanzarNivelCinco("Uniones liberadas con el separador · usa la pinza para extraer la cabeza");return;
                    }
                    ActualizarMarcadorCuello();
                    ActualizarEstado("Unión liberada "+adherenciaActual+"/3 · lleva el separador a la unión marcada");
                }
                else if(Time.frameCount%30==0)ActualizarEstado("Lleva la punta del separador a la unión marcada · "+(adherenciaActual+1)+"/3");
            }
        }
        if(estado&&paso<11)estado.color=estabilidadCuello<50f?new Color(1f,.62f,.18f):new Color(.35f,1f,.78f);
    }
    // Mueve físicamente la mano derecha del modo PC.
    // Actualiza la lógica física en el ciclo fijo de Unity. (FixedUpdate).
void FixedUpdate()
    {
        if (esNivelDos) ActualizarTransporteNivelDos();
        if((esUrgencias||esNivelCinco)&&manoDerecha&&manoDerecha.gameObject.activeInHierarchy){var rb=manoDerecha.GetComponent<Rigidbody>();if(rb){rb.MovePosition(posicionMandoDerecho);rb.MoveRotation(rotacionMandoDerecho);}}
        if(esNivelCinco&&manoIzquierda&&manoIzquierda.gameObject.activeInHierarchy){var rb=manoIzquierda.GetComponent<Rigidbody>();if(rb){rb.MovePosition(posicionMandoIzquierdo);rb.MoveRotation(rotacionMandoIzquierdo);}}
    }
    // Mantiene la cabeza y el jugador dentro de los límites de la habitación.
    // Aplica ajustes después del movimiento y la actualización de cámara. (LateUpdate).
void LateUpdate()
    {
        if(esNivelDos||!jugador||!camara)return;
        Vector3 c=camara.position;Vector3 permitida=new Vector3(Mathf.Clamp(c.x,-3.62f,3.62f),c.y,Mathf.Clamp(c.z,-3.62f,3.62f));
        Vector3 correccion=permitida-c;if(correccion.sqrMagnitude>.000001f)jugador.position+=correccion;
    }
    // Sincroniza una mano con el dispositivo XR correspondiente.
    // Refresca el estado o la representación en pantalla. (ActualizarMano).
void ActualizarMano(XRNode nodo,Transform mano)
    {
        if(!mano||!jugador)return;
        if(esNivelCinco){if(nodo==XRNode.LeftHand)manoIzquierdaRastreada=false;else manoDerechaRastreada=false;}
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(nodo,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked)&&tracked&&d.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p)&&d.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q))
        {
            if(esNivelCinco&&p.sqrMagnitude<.0025f)continue;
            Vector3 posicion=jugador.TransformPoint(p);Quaternion rotacion=jugador.rotation*q;
            if(esNivelCinco){if(nodo==XRNode.LeftHand){posicionMandoIzquierdo=posicion;rotacionMandoIzquierdo=rotacion;manoIzquierdaRastreada=true;}else{posicionMandoDerecho=posicion;rotacionMandoDerecho=rotacion;manoDerechaRastreada=true;}mano.SetPositionAndRotation(posicion,rotacion);}
            // Implementa la operación if de este componente.
else if(esUrgencias&&nodo==XRNode.RightHand){posicionMandoDerecho=posicion;rotacionMandoDerecho=rotacion;}
            else mano.SetPositionAndRotation(posicion,rotacion);
            mano.gameObject.SetActive(true);return;
        }
        if(esNivelCinco&&ObtenerPoseDeQuest(nodo,out Vector3 pose,out Quaternion giro))
        {
            Vector3 posicion=jugador.TransformPoint(pose);Quaternion rotacion=jugador.rotation*giro;
            if(nodo==XRNode.LeftHand){posicionMandoIzquierdo=posicion;rotacionMandoIzquierdo=rotacion;manoIzquierdaRastreada=true;}else{posicionMandoDerecho=posicion;rotacionMandoDerecho=rotacion;manoDerechaRastreada=true;}
            mano.gameObject.SetActive(true);return;
        }
        if(esNivelCinco&&ObtenerPoseDeXRNode(nodo,out Vector3 poseXR,out Quaternion rotacionXR))
        {
            Vector3 posicion=jugador.TransformPoint(poseXR);Quaternion rotacion=jugador.rotation*rotacionXR;
            if(nodo==XRNode.LeftHand){posicionMandoIzquierdo=posicion;rotacionMandoIzquierdo=rotacion;manoIzquierdaRastreada=true;}else{posicionMandoDerecho=posicion;rotacionMandoDerecho=rotacion;manoDerechaRastreada=true;}
            mano.SetPositionAndRotation(posicion,rotacion);mano.gameObject.SetActive(true);return;
        }
        mano.gameObject.SetActive(false);
    }
    // Implementa la operación ObtenerPoseDeXRNode de este componente.
bool ObtenerPoseDeXRNode(XRNode nodo,out Vector3 posicion,out Quaternion rotacion)
    {
        posicion=Vector3.zero;rotacion=Quaternion.identity;estadosNodosXR.Clear();InputTracking.GetNodeStates(estadosNodosXR);
        foreach(var estadoXR in estadosNodosXR)
        {
            if(estadoXR.nodeType!=nodo||!estadoXR.tracked||!estadoXR.TryGetPosition(out posicion)||!estadoXR.TryGetRotation(out rotacion))continue;
            return posicion.sqrMagnitude>=.0025f;
        }
        return false;
    }
    // Implementa la operación ObtenerPoseDeQuest de este componente.
bool ObtenerPoseDeQuest(XRNode nodo,out Vector3 posicion,out Quaternion rotacion)
    {
        posicion=Vector3.zero;rotacion=Quaternion.identity;
        var controlador=nodo==XRNode.LeftHand?OVRInput.Controller.LTouch:OVRInput.Controller.RTouch;
        if((OVRInput.GetConnectedControllers()&controlador)==0)return false;
        if(!OVRInput.GetControllerPositionTracked(controlador)||!OVRInput.GetControllerOrientationTracked(controlador))return false;
        posicion=OVRInput.GetLocalControllerPosition(controlador);rotacion=OVRInput.GetLocalControllerRotation(controlador);
        return posicion.sqrMagnitude>=.0025f;
    }
    // Lee datos o entradas del sistema. (LeerControlesVisor).
void LeerControlesVisor()
    {
        bool botonTrigger=false,botonGrip=false,botonA=false,botonB=false;float valorTrigger=0,valorGrip=0;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid && (!esNivelDos || !modoPC))
        {
            d.TryGetFeatureValue(CommonUsages.triggerButton,out bool b);d.TryGetFeatureValue(CommonUsages.trigger,out float t);
            d.TryGetFeatureValue(CommonUsages.gripButton,out bool g);d.TryGetFeatureValue(CommonUsages.grip,out float gv);
            botonTrigger|=b;valorTrigger=Mathf.Max(valorTrigger,t);botonGrip|=g;valorGrip=Mathf.Max(valorGrip,gv);
            d.TryGetFeatureValue(CommonUsages.primaryButton,out bool a);d.TryGetFeatureValue(CommonUsages.secondaryButton,out bool bButton);
            botonA|=a;botonB|=bButton;
        }
        botonA|=OVRInput.Get(OVRInput.RawButton.A);botonB|=OVRInput.Get(OVRInput.RawButton.B);
        if(botonA&&!botonAAnterior&&jugador)jugador.position+=Vector3.up*.22f;
        if(botonB&&!botonBAnterior&&jugador)jugador.position-=Vector3.up*.22f;
        botonAAnterior=botonA;botonBAnterior=botonB;
        botonTrigger|=OVRInput.Get(OVRInput.RawButton.RIndexTrigger);valorTrigger=Mathf.Max(valorTrigger,OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger));
        botonGrip|=OVRInput.Get(OVRInput.RawButton.RHandTrigger);valorGrip=Mathf.Max(valorGrip,OVRInput.Get(OVRInput.RawAxis1D.RHandTrigger));
        gatilloMantenido=botonTrigger||valorTrigger>.35f;agarreDerecho=botonGrip||valorGrip>.35f;
        if(gatilloMantenido&&!gatilloAnterior)
        {
            if(esNivelCinco)Interactuar(true);
            else if(esNivelDos&&!objetoAgarrado&&(paso==1||paso==4))IntentarTomarEquipo();
            // Implementa la operación if de este componente.
else if(esNivelDos&&objetoAgarrado)
            {
                // En el nivel 2 el gatillo funciona como en el nivel 1:
                // primer toque toma el equipo y el siguiente lo coloca o lo
                // devuelve a su soporte.
                IntentarColocarEquipoDirectoNivelDos();
            }
            else Interactuar(true);
        }
        if(esUrgencias&&agarreDerecho&&!agarreAnterior)IntentarTomarEquipo();
        // En Play Mode del Editor también puede estar conectado un visor XR.
        // Application.isEditor no distingue entre una prueba con teclado y una
        // prueba real con mandos, por lo que bloqueaba la liberación del tanque
        // aunque el jugador soltara el grip. El modo PC ya sale antes de esta
        // sección; aquí solo deben procesarse liberaciones XR.
        if(esUrgencias&&!modoPC&&!agarreDerecho&&agarreAnterior)SoltarEquipo();
        gatilloAnterior=gatilloMantenido;agarreAnterior=agarreDerecho;

        Vector2 ejeIzquierdo=Vector2.zero;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.LeftHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
        {
            d.TryGetFeatureValue(CommonUsages.primary2DAxis,out ejeIzquierdo);
        }
        // El nivel 5 concentra el agarre en el rayo y el gatillo.
        agarreIzquierdoCuello=false;
        if(ejeIzquierdo.sqrMagnitude>.01f)
        {
            if(esNivelDos)ejeNivelDos=ejeIzquierdo;
            else Mover(ejeIzquierdo);
        }
        if(esNivelDos&&modoPC){gatilloAnterior=false;agarreAnterior=false;return;}
        Vector2 giro=OVRInput.Get(OVRInput.RawAxis2D.RThumbstick);if(giro.sqrMagnitude<.01f){dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.primary2DAxis,out giro))break;}
        if(esNivelDos)giroNivelDos=giro.x;
        else {pausaGiro-=Time.deltaTime;bool gira=Mathf.Abs(giro.x)>.72f;if(gira&&!giroAnterior&&pausaGiro<=0){jugador.Rotate(0,giro.x>0?30:-30,0);pausaGiro=.25f;}giroAnterior=gira;}
    }
    // Implementa la operación HerramientaCuelloTomada de este componente.
bool HerramientaCuelloTomada(){return paso==3||paso==4?bisturiTomadoCuello:paso==5||paso==7?pinzaTomadaCuello:paso==6?separadorTomadoCuello:paso==9&&gasaTomadaCuello;}
    // Implementa la operación ApuntaHerramientaCuello de este componente.
bool ApuntaHerramientaCuello()
    {
        var a=BuscarAccionCuello(false);return a&&(((paso==3||paso==4)&&a.tipo=="bisturi_cuello")||((paso==5||paso==7)&&a.tipo=="pinza_cuello")||(paso==6&&a.tipo=="separador_cuello")||(paso==9&&a.tipo=="gasa_cuello"));
    }

    // Desplaza al jugador en relación con la orientación de la cámara.
    // Desplaza el jugador u objeto según la entrada recibida. (Mover).
void Mover(Vector2 eje)
    {
        if(!jugador||!camara)return;Vector3 frente=Vector3.ProjectOnPlane(camara.forward,Vector3.up).normalized;Vector3 derecha=Vector3.ProjectOnPlane(camara.right,Vector3.up).normalized;
        if (esNivelDos)
        {
            eje = Vector2.ClampMagnitude(eje, 1f);
            Vector3 objetivo = (frente * eje.y + derecha * eje.x) * 2f;
            velocidadNivelDos = Vector3.MoveTowards(velocidadNivelDos, objetivo, 13f * Time.deltaTime);
            controladorJugador.Move(velocidadNivelDos * Time.deltaTime);
            return;
        }
        Vector3 d=(frente*eje.y+derecha*eje.x)*(Time.deltaTime*1.05f);if(controladorJugador&&controladorJugador.enabled)controladorJugador.Move(d);else jugador.position+=d;
        if(!controladorJugador)jugador.position=new Vector3(Mathf.Clamp(jugador.position.x,-3.25f,3.25f),jugador.position.y,Mathf.Clamp(jugador.position.z,-3.25f,3.25f));
    }
    // Decide si el botón de interacción debe tomar, soltar o usar un objetivo.
    // Procesa la acción del jugador sobre los objetivos. (Interactuar).
void Interactuar(bool visor)
    {
        if(esNivelCinco){InteractuarNivelCinco(visor);return;}
        if(esUrgencias){InteractuarUrgencias(visor);return;}
        RaycastHit golpe=default(RaycastHit);bool acierto=false;
        if(visor&&manoDerecha)acierto=Physics.Raycast(manoDerecha.position,manoDerecha.forward,out golpe,4f);
        else if(camara)acierto=Physics.Raycast(camara.position,camara.forward,out golpe,4f);
        if(!acierto)return;var accion=golpe.collider.GetComponentInParent<AccionQuirurgica>();if(!accion)return;
        if(accion.tipo=="continuar")
        {
            if(paso<secuencia.Length){ActualizarEstado("Completa primero: "+NombrePasoActual());return;}
            if(nivelFinal){ActualizarEstado("Nivel 5 completado · práctica terminada");return;}
            if(!string.IsNullOrEmpty(escenaSiguiente))SceneManager.LoadScene(escenaSiguiente);return;
        }
        if(paso>=secuencia.Length){ActualizarEstado(nivelFinal?"Nivel completado":"Ve a la salida para continuar");return;}
        if(accion.tipo==secuencia[paso])
        {
            var render=accion.GetComponentInChildren<Renderer>();if(render)render.material.color=new Color(.12f,.72f,.52f);
            paso++;ActualizarEstado(paso<secuencia.Length?"Correcto · siguiente: "+NombrePasoActual():nivelFinal?"Objetivos listos · práctica completada":"Objetivos listos · busca la salida");
        }
        else ActualizarEstado("Ahora completa: "+NombrePasoActual());
    }
    // Busca y configura todos los objetos y zonas específicas del Nivel 2.
    // Configura los objetos antes de iniciar la mecánica. (PrepararUrgencias).
void PrepararUrgencias()
    {
        tanqueOxigeno=BuscarObjetivo("oxigeno");desfibrilador=BuscarObjetivo("desfibrilador");puntoCamilla=BuscarObjetivo("camilla");
        OcultarDuplicados("Tanque_Oxigeno",tanqueOxigeno);OcultarDuplicados("Desfibrilador",desfibrilador);
        if (esNivelDos) PrepararEscenografiaNivelDos();
        PrepararCuerpo(tanqueOxigeno,.9f);PrepararCuerpo(desfibrilador,1.2f);PrepararMano(manoDerecha);
        FijarEquipoEnMesa(tanqueOxigeno);FijarEquipoEnMesa(desfibrilador);
        Vector3 centroCamilla=puntoCamilla?puntoCamilla.position-new Vector3(0,.92f,.08f):new Vector3(0,0,.7f);
        zonaOxigeno=CrearMarcaFisica("Zona_de_Oxigeno_del_paciente",centroCamilla+new Vector3(-.34f,.82f,0),new Vector3(.34f,.16f,.3f),"zona_oxigeno",new Color(.1f,.72f,.53f)).transform;
        zonaOxigeno.gameObject.SetActive(false);
        zonaFlujo=CrearMarcaFisica("Zona_de_Ajuste_de_Flujo",centroCamilla+new Vector3(-.34f,1.02f,0),new Vector3(.24f,.08f,.2f),"zona_flujo",new Color(.1f,.85f,.65f)).transform;zonaFlujo.gameObject.SetActive(false);
        zonaElectrodos=CrearMarcaFisica("Zona_de_Electrodos",centroCamilla+new Vector3(0,.98f,0),new Vector3(.45f,.06f,.34f),"zona_electrodos",new Color(.15f,.7f,1f)).transform;zonaElectrodos.gameObject.SetActive(false);
        zonaDescarga=CrearMarcaFisica("Zona_de_Descarga_del_paciente",centroCamilla+new Vector3(.31f,.86f,0),new Vector3(.35f,.12f,.28f),"zona_descarga",new Color(.95f,.48f,.08f)).transform;
        zonaRitmo=CrearMarcaFisica("Zona_de_Confirmacion_de_Ritmo",centroCamilla+new Vector3(.31f,1.04f,0),new Vector3(.25f,.08f,.18f),"zona_ritmo",new Color(1f,.75f,.1f)).transform;zonaRitmo.gameObject.SetActive(false);
        zonaPulso=CrearMarcaFisica("Zona_de_Pulso_y_Respiracion",centroCamilla+new Vector3(0,1.12f,.18f),new Vector3(.3f,.08f,.18f),"zona_pulso",new Color(.3f,1f,.55f)).transform;zonaPulso.gameObject.SetActive(false);
        puntoReinicio=CrearMarcaFisica("Punto_de_reinicio",new Vector3(0,1.05f,-3.25f),new Vector3(.48f,.18f,.1f),"reiniciar",Color.red).transform;
        puntoReinicio.gameObject.SetActive(false);if(puntoCamilla){var aviso=puntoCamilla.GetComponentInChildren<TextMesh>();if(aviso)aviso.text="ACERCA LA CAMILLA";}
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararEscenografiaNivelDos).
void PrepararEscenografiaNivelDos()
    {
        var piso = BuscarRenderer("Piso");
        pisoNivelDos = piso ? piso.bounds.max.y : 0f;
        var camilla = GameObject.Find("Camilla_Emergencia");
        var paciente = GameObject.Find("Modelo_paciente_integrado");
        if (camilla)
        {
            ApoyarEnAltura(camilla.transform, pisoNivelDos);
            colchonNivelDos = BuscarRenderer("Colchon_segmentado");
            var colchonAnterior = BuscarRenderer("Colchon_de_emergencia");
            if (colchonNivelDos && colchonAnterior)
            {
                colchonAnterior.enabled = false;
                foreach (var colision in colchonAnterior.GetComponents<Collider>()) colision.enabled = false;
            }
            else if (!colchonNivelDos) colchonNivelDos = colchonAnterior;
            if (colchonNivelDos)
            {
                var colchon = colchonNivelDos.bounds;
                CrearBloqueoNivelDos("Colisión sólida de camilla", colchon, colchon.max.y);
                foreach (var pieza in camilla.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!pieza.name.StartsWith("Barandal_lateral")) continue;
                    pieza.transform.RotateAround(pieza.bounds.center, camilla.transform.right, 90f);
                    Vector3 centro = pieza.bounds.center;
                    pieza.transform.position += new Vector3(0f, colchon.max.y + .035f - centro.y, colchon.center.z - centro.z);
                    if (centro.x < colchon.center.x) barandalNivelDos = pieza;
                }
                if (paciente && LimitesVisibles(paciente.transform, out Bounds cuerpo))
                {
                    foreach (string nombre in new[] { "Cuerpo_del_paciente", "Cabeza_del_paciente", "Cobija" })
                    {
                        var prototipo = GameObject.Find(nombre);
                        if (prototipo && !prototipo.transform.IsChildOf(paciente.transform))
                            prototipo.SetActive(false);
                    }
                    if (cuerpo.size.z > colchon.size.z - .04f)
                        paciente.transform.localScale *= (colchon.size.z - .04f) / cuerpo.size.z;
                    LimitesVisibles(paciente.transform, out cuerpo);
                    paciente.transform.position += new Vector3(
                        colchon.center.x - cuerpo.center.x,
                        colchon.max.y - cuerpo.min.y - .006f,
                        colchon.center.z - cuerpo.center.z);
                    torsoNivelDos = BuscarRenderer("Torso_base");
                }
            }
        }

        if (puntoCamilla)
        {
            foreach (var render in puntoCamilla.GetComponentsInChildren<Renderer>()) render.enabled = false;
            foreach (var colision in puntoCamilla.GetComponentsInChildren<Collider>()) colision.enabled = false;
        }
        if (tanqueOxigeno) ApoyarEnAltura(tanqueOxigeno, pisoNivelDos);
        if (desfibrilador)
        {
            const float mesa = .54f;
            CrearMesaDeEquipo("Mesa_del_desfibrilador", desfibrilador, mesa);
            var carcasa = desfibrilador.Find("Carcasa_desfibrilador");
            if (carcasa && carcasa.TryGetComponent(out Renderer baseEquipo))
            {
                var baseVisible = baseEquipo.bounds;
                float alto = baseVisible.min.y - mesa;
                if (alto > .015f)
                    CrearApoyo("Apoyo_del_desfibrilador",
                        new Vector3(baseVisible.center.x, mesa + alto * .5f, baseVisible.center.z),
                        new Vector3(baseVisible.size.x * .88f, alto, baseVisible.size.z * .88f));
            }
        }
        var monitor = GameObject.Find("Monitor_Signos_Vitales");
        if (monitor && LimitesVisibles(monitor.transform, out Bounds equipo))
            CrearMesaDeEquipo("Soporte_del_monitor", monitor.transform, equipo.min.y);
        pantallaNivelDos = BuscarRenderer("Pantalla_activa");
        monitorNivelDos = BuscarObjetivo("monitor");

        var techo = BuscarRenderer("Techo");
        var luminaria = BuscarRenderer("Lampara_de_techo");
        if (techo && luminaria)
        {
            var luz = luminaria.bounds;
            float arriba = techo.bounds.min.y;
            float alto = arriba - luz.max.y;
            if (alto > .02f)
                CrearApoyo("Anclaje_de_lampara", new Vector3(luz.center.x, arriba - alto * .5f, luz.center.z),
                    new Vector3(.13f, alto + .02f, .13f));
        }
        if (luzAlerta) luzAlerta.localScale = Vector3.one * .18f;
    }

    // Implementa la operación MontarPanelesNivelDos de este componente.
void MontarPanelesNivelDos()
    {
        var pared = BuscarRenderer("Pared_del_fondo");
        var puerta = BuscarRenderer("Puerta_de_salida");
        if (!pared) return;
        MontarEnPared(BuscarRenderer("Panel_de_titulo"), pared.bounds.min.z);
        MontarEnPared(BuscarRenderer("Panel_para_continuar"), puerta ? puerta.bounds.min.z : pared.bounds.min.z);
        MontarEnPared(luzAlerta ? luzAlerta.GetComponent<Renderer>() : null, pared.bounds.min.z);
    }

    // Implementa la operación MontarEnPared de este componente.
void MontarEnPared(Renderer pieza, float paredZ)
    {
        if (!pieza) return;
        var caja = pieza.bounds;
        float fondo = paredZ - caja.max.z;
        if (fondo <= .01f) return;
        CrearApoyo("Montura_" + pieza.name,
            new Vector3(caja.center.x, caja.center.y, caja.max.z + fondo * .5f),
            new Vector3(Mathf.Min(caja.size.x * .75f, .8f), Mathf.Min(caja.size.y * .85f, .25f), fondo + .03f));
    }

    // Construye objetos o elementos de la escena. (CrearMesaDeEquipo).
void CrearMesaDeEquipo(string nombre, Transform equipo, float altura)
    {
        if (altura <= pisoNivelDos + .1f || !LimitesVisibles(equipo, out Bounds caja)) return;
        ApoyarEnAltura(equipo, altura);
        float ancho = Mathf.Max(.55f, caja.size.x + .12f);
        float fondo = Mathf.Max(.45f, caja.size.z + .10f);
        CrearApoyo(nombre, new Vector3(caja.center.x, altura - .035f, caja.center.z), new Vector3(ancho, .07f, fondo), true);
        float alto = altura - pisoNivelDos - .07f;
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                CrearApoyo(nombre + "_pata",
                    new Vector3(caja.center.x + x * ancho * .39f, pisoNivelDos + alto * .5f, caja.center.z + z * fondo * .38f),
                    new Vector3(.06f, alto, .06f), true);
    }

    // Construye objetos o elementos de la escena. (CrearApoyo).
void CrearApoyo(string nombre, Vector3 posicion, Vector3 medidas, bool colision = false)
    {
        var pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pieza.name = nombre;
        pieza.transform.SetParent(transform, false);
        pieza.transform.position = posicion;
        pieza.transform.localScale = medidas;
        pieza.GetComponent<Collider>().enabled = colision;
        var referencia = BuscarRenderer("Lampara_de_techo");
        if (referencia) pieza.GetComponent<Renderer>().sharedMaterial = referencia.sharedMaterial;
    }

    // Localiza un objeto o componente. (BuscarRenderer).
static Renderer BuscarRenderer(string nombre)
    {
        var objeto = GameObject.Find(nombre);
        return objeto ? objeto.GetComponent<Renderer>() : null;
    }

    // Implementa la operación LimitesVisibles de este componente.
static bool LimitesVisibles(Transform objetivo, out Bounds limites)
    {
        limites = default;
        bool hayMalla = false;
        foreach (var render in objetivo.GetComponentsInChildren<Renderer>())
        {
            if (!render.enabled) continue;
            if (hayMalla) limites.Encapsulate(render.bounds);
            else { limites = render.bounds; hayMalla = true; }
        }
        return hayMalla;
    }

    // Implementa la operación ApoyarEnAltura de este componente.
static void ApoyarEnAltura(Transform objeto, float altura)
    {
        if (LimitesVisibles(objeto, out Bounds limites))
            objeto.position += Vector3.up * (altura - limites.min.y);
    }

    // Presenta información o activa la visualización indicada. (MostrarGuiaNivelDos).
void MostrarGuiaNivelDos(Transform objetivo, Transform monitor)
    {
        if (!marcadorObjetivo)
        {
            var marca = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marca.name = "Marcador_luminoso_objetivo_urgencias";
            marca.GetComponent<Collider>().enabled = false;
            AplicarColor(marca, new Color(1f, .76f, .10f));
            marcadorObjetivo = marca.transform;
        }
        Renderer superficie = null;
        if (objetivo == monitor || pantallaNivelDos && objetivo == pantallaNivelDos.transform) superficie = pantallaNivelDos;
        if (objetivo == puntoCamilla) superficie = barandalNivelDos;
        if (objetivo == pechoPaciente || objetivo == zonaElectrodos || objetivo == zonaPulso || objetivo == zonaDescarga)
            superficie = torsoNivelDos ? torsoNivelDos : colchonNivelDos;
        if (objetivo == zonaFlujo || (objetivo == zonaOxigeno && paso == 9))
            objetivo = tanqueOxigeno ? tanqueOxigeno : objetivo;

        Bounds limites;
        if (superficie) limites = superficie.bounds;
        // Implementa la operación if de este componente.
else if (!LimitesVisibles(objetivo, out limites))
        {
            var zona = objetivo.GetComponent<Collider>();
            limites = zona && zona.enabled ? zona.bounds : new Bounds(objetivo.position, Vector3.zero);
        }
        bool vertical = superficie && superficie == pantallaNivelDos;
        Vector3 posicion = vertical
            ? new Vector3(limites.center.x, limites.center.y + .075f, limites.min.z - .006f)
            : new Vector3(limites.center.x, limites.max.y + .006f, limites.center.z);
        posicion += vertical ? Vector3.back * .036f : Vector3.up * .037f;
        if (objetivo == zonaOxigeno) posicion = new Vector3(-1.22f, pisoNivelDos + .04f, .82f);
        if (objetivo == marcaPaletaNivelDos) posicion = PuntoPaletaNivelDos() + Vector3.up * .07f;
        marcadorObjetivo.SetPositionAndRotation(posicion, vertical ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity);
        marcadorObjetivo.localScale = Vector3.one * .075f;
        marcadorObjetivo.gameObject.SetActive(true);
    }
    // Devuelve un equipo a la posición guardada en la mesa.
    // Implementa la operación FijarEquipoEnMesa de este componente.
void FijarEquipoEnMesa(Transform equipo){var nodo=equipo?equipo.GetComponent<NodoFisicoVR>():null;if(nodo)nodo.RegresarAPosicionSegura();}
    // Busca el primer objeto etiquetado con el tipo indicado.
    // Localiza un objeto o componente. (BuscarObjetivo).
Transform BuscarObjetivo(string tipo)
    {
        foreach(var accion in FindObjectsOfType<AccionQuirurgica>())if(accion.gameObject.scene.IsValid()&&accion.tipo==tipo)return accion.transform;
        return null;
    }
    // Oculta copias antiguas de un objeto cuando se creó una versión corregida.
    // Desactiva u oculta el elemento indicado. (OcultarDuplicados).
void OcultarDuplicados(string nombre,Transform principal)
    {
        if(!principal)return;
        foreach(var raiz in FindObjectsOfType<Transform>())if(raiz!=principal&&raiz.name==nombre)
        {
            if (esNivelDos) { raiz.gameObject.SetActive(false); continue; }
            foreach(var col in raiz.GetComponentsInChildren<Collider>())col.enabled=false;
            foreach(var render in raiz.GetComponentsInChildren<Renderer>())render.enabled=false;
        }
    }
    // Añade Rigidbody y collider trigger a una mano de interacción.
    // Configura los objetos antes de iniciar la mecánica. (PrepararMano).
void PrepararMano(Transform mano)
    {
        if(!mano)return;var rb=mano.GetComponent<Rigidbody>();if(!rb)rb=mano.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        posicionMandoDerecho = mano.position;
        rotacionMandoDerecho = mano.rotation;
        var zona=mano.GetComponent<SphereCollider>();if(!zona)zona=mano.gameObject.AddComponent<SphereCollider>();zona.radius=.055f;zona.isTrigger=true;
    }
    // Configura la física básica de un equipo agarrable.
    // Configura los objetos antes de iniciar la mecánica. (PrepararCuerpo).
void PrepararCuerpo(Transform equipo,float masa)
    {
        if (!equipo) return;
        foreach (var malla in equipo.GetComponentsInChildren<MeshCollider>())
        {
            if (!esNivelDos)
            {
                malla.convex = true;
                continue;
            }
            malla.enabled = false;
            if (!malla.sharedMesh || malla.GetComponent<BoxCollider>()) continue;
            Bounds limites = malla.sharedMesh.bounds;
            var caja = malla.gameObject.AddComponent<BoxCollider>();
            caja.center = limites.center;
            caja.size = limites.size;
        }
        var rb = equipo.GetComponent<Rigidbody>();
        if (!rb) rb = equipo.gameObject.AddComponent<Rigidbody>();
        rb.mass = masa;
        rb.useGravity = !esNivelDos;
        rb.isKinematic = esNivelDos;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = esNivelDos ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.ContinuousDynamic;
        if(!equipo.GetComponentInChildren<Collider>())equipo.gameObject.AddComponent<SphereCollider>();
        if (esNivelDos && !equipo.GetComponent<Collider>())
        {
            // El modelo del tanque es un FBX con colliders en sus hijos. Un
            // collider principal hace que el rayo siempre quede asociado al
            // Rigidbody del equipo, incluso si el rayo toca una pieza interna.
            if (LimitesVisibles(equipo, out Bounds limites))
            {
                var caja = equipo.gameObject.AddComponent<BoxCollider>();
                Vector3 escala = equipo.lossyScale;
                caja.center = equipo.InverseTransformPoint(limites.center);
                caja.size = new Vector3(
                    limites.size.x / Mathf.Max(Mathf.Abs(escala.x), .0001f),
                    limites.size.y / Mathf.Max(Mathf.Abs(escala.y), .0001f),
                    limites.size.z / Mathf.Max(Mathf.Abs(escala.z), .0001f));
            }
        }
        if(!equipo.GetComponent<NodoFisicoVR>())equipo.gameObject.AddComponent<NodoFisicoVR>();
    }
    // Crea una zona visible que también puede ser detectada por el rayo.
    // Construye objetos o elementos de la escena. (CrearMarcaFisica).
GameObject CrearMarcaFisica(string nombre,Vector3 posicion,Vector3 escala,string tipo,Color color)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=nombre;g.transform.position=posicion;g.transform.localScale=escala;g.GetComponent<Collider>().isTrigger=true;
        var render = g.GetComponent<Renderer>();
        if (esNivelDos && tipo != "reiniciar") render.enabled = false;
        else
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader) render.sharedMaterial = new Material(shader) { color = color };
        }
        var accion=g.AddComponent<AccionQuirurgica>();accion.tipo=tipo;return g;
    }
    // Busca el collider del equipo entre todos los impactos del rayo. Esto
    // evita que el suelo o una pieza secundaria bloquee el agarre.
    // Implementa la operación RayoEncuentraEquipo de este componente.
bool RayoEncuentraEquipo(Transform equipo, Vector3 origen, Vector3 direccion, float distancia, out RaycastHit impactoValido)
    {
        impactoValido = default(RaycastHit);
        if (!equipo) return false;
        var nodo = equipo.GetComponent<NodoFisicoVR>();
        var cuerpo = nodo ? nodo.cuerpo : null;
        var impactos = Physics.RaycastAll(origen + direccion * .07f, direccion, distancia, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var impacto in impactos)
        {
            bool perteneceAlEquipo = impacto.rigidbody && impacto.rigidbody == cuerpo;
            perteneceAlEquipo |= impacto.collider.transform == equipo || impacto.collider.transform.IsChildOf(equipo);
            if (perteneceAlEquipo)
            {
                impactoValido = impacto;
                return true;
            }
        }
        return false;
    }

    // Intenta tomar el tanque o desfibrilador mediante el apuntado XR.
    // Comprueba y ejecuta una acción si se cumplen sus condiciones. (IntentarTomarEquipo).
void IntentarTomarEquipo()
    {
        if (esNivelDos)
        {
            if (tiempoAgotadoNivelDos || objetoAgarrado || (paso != 1 && paso != 4)) return;
            Transform objetivo = paso == 1 ? tanqueOxigeno : EquipoDescargaNivelDos();
            var nodoObjetivo = objetivo ? objetivo.GetComponent<NodoFisicoVR>() : null;
            var mano = manoDerecha ? manoDerecha.GetComponent<Rigidbody>() : null;
            Vector3 direccion = rotacionMandoDerecho * Vector3.forward;
            if (!nodoObjetivo || !mano ||
                !RayoEncuentraEquipo(objetivo, posicionMandoDerecho, direccion, 2.4f, out _))
            {
                ActualizarEstado("Acércate y apunta al equipo que tiene la marca amarilla.");
                return;
            }
            mano.position = posicionMandoDerecho;
            mano.rotation = rotacionMandoDerecho;
            if (AgarrarEquipo(nodoObjetivo, mano))
            {
                objetoAgarrado = objetivo;
                ActualizarEstado("Equipo en mano · llévalo a la esfera amarilla y mantén el gatillo.");
            }
            return;
        }
        if(modoPC){IntentarTomarEquipoDirecto();return;}
        if(paso!=1&&paso!=4||!manoDerecha)return;
        Transform equipo=paso==1?tanqueOxigeno:desfibrilador;
        if(!equipo||!RayoDeControl(manoDerecha,1.6f,out RaycastHit golpe)||golpe.collider.GetComponentInParent<AccionQuirurgica>()==null||golpe.collider.GetComponentInParent<AccionQuirurgica>().transform!=equipo)return;
        if(Vector3.Distance(equipo.position,manoDerecha.position)>.72f){ActualizarEstado("Acércate al equipo antes de agarrarlo");return;}
        var nodo=equipo.GetComponent<NodoFisicoVR>();if(nodo&&nodo.Agarrar(manoDerecha.GetComponent<Rigidbody>())){objetoAgarrado=equipo;ActualizarEstado(paso==1?"Oxígeno en mano · acóplalo junto a la camilla":"Desfibrilador en mano · llévalo hasta el pecho del paciente");}
    }

    // Adjunta un objeto a la mano para permitir manipularlo. (AgarrarEquipo).
bool AgarrarEquipo(NodoFisicoVR nodo, Rigidbody mano)
    {
        if (!esNivelDos) return Interacciones.Tomar(nodo, mano);
        PrepararTransporteNivelDos(nodo);
        return true;
    }
    // Suelta el equipo y lo devuelve a su posición segura.
    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarEquipo).
void SoltarEquipo()
    {
        if (esNivelDos && objetoAgarrado)
        {
            Transform equipo=objetoAgarrado;
            bool esTanque=equipo==tanqueOxigeno;
            bool esDesfibrilador=equipo==desfibrilador;
            Transform zona=esTanque?zonaOxigeno:esDesfibrilador?zonaDescarga:null;
            bool cerca=zona&&Vector3.Distance(equipo.position,zona.position)<=.55f;
            LiberarTransporteNivelDos();
            var nodo=equipo.GetComponent<NodoFisicoVR>();
            if(cerca)
            {
                equipo.position=zona.position;
                equipo.rotation=Quaternion.identity;
                if(nodo)nodo.ActualizarPosicionSegura(equipo.position,equipo.rotation);
                if(esTanque&&paso==1){paso=2;if(zonaFlujo)zonaFlujo.gameObject.SetActive(true);ActualizarEstado("Oxígeno colocado · ajusta ahora el flujo");}
                // Implementa la operación if de este componente.
else if(esDesfibrilador&&paso==4){paso=5;if(zonaRitmo)zonaRitmo.gameObject.SetActive(true);ActualizarEstado("Desfibrilador colocado · confirma el ritmo");}
            }
            else if(nodo)nodo.RegresarAPosicionSegura();
            objetoAgarrado = null;
            if(!cerca)ActualizarEstado("Equipo devuelto a su soporte");
            return;
        }
        if(!objetoAgarrado)return;var nodoAnterior=objetoAgarrado.GetComponent<NodoFisicoVR>();if(nodoAnterior)nodoAnterior.RegresarAPosicionSegura();objetoAgarrado=null;ActualizarEstado("Equipo devuelto a su posición inicial");
    }
    // Procesa las interacciones avanzadas del Nivel 2 mediante rayo y gatillo.
    // Procesa la acción del jugador sobre los objetivos. (InteractuarUrgencias).
void InteractuarUrgencias(bool visor)
    {
        if (esNivelDos) { InteraccionDirecta(); return; }
        if(visor){InteraccionDirecta();return;}
        Transform origen=visor?manoDerecha:camara;
        if(!RayoDeControl(origen,4f,out RaycastHit golpe))return;
        var accion=golpe.collider.GetComponentInParent<AccionQuirurgica>();if(!accion)return;
        if(paso==99&&accion.tipo=="reiniciar"){SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);return;}
        if(paso==0&&accion.tipo=="monitor"){paso=1;if(zonaOxigeno)zonaOxigeno.gameObject.SetActive(true);ActualizarEstado("Monitor revisado · agarra el tanque de oxígeno con el mando derecho");return;}
        if(paso==1&&accion.tipo=="zona_oxigeno"&&objetoAgarrado==tanqueOxigeno&&Vector3.Distance(tanqueOxigeno.position,zonaOxigeno.position)<.42f)
        {GuardarEquipo(tanqueOxigeno);objetoAgarrado=null;paso=2;ActualizarEstado("Oxígeno conectado · toma el desfibrilador y acércalo al pecho");return;}
        if(paso==2&&accion.tipo=="zona_descarga"&&objetoAgarrado==desfibrilador&&Vector3.Distance(desfibrilador.position,zonaDescarga.position)<.42f){ActualizarEstado("Mantén el gatillo para cargar · "+Mathf.RoundToInt(cargaDescarga/2.5f*100)+"%");return;}
        if(paso==3&&accion.tipo=="camilla")
        {
            if(Vector3.Distance(jugador.position,accion.transform.position)>1.5f){ActualizarEstado("Acércate y asegura la camilla junto al paciente");return;}
            paso=4;SoltarEquipo();if(puntoCamilla){var aviso=puntoCamilla.GetComponentInChildren<TextMesh>();if(aviso)aviso.text="PACIENTE ASEGURADO";}ActualizarEstado("Rescate estabilizado · puedes continuar al siguiente nivel");return;
        }
        if(accion.tipo=="continuar")
        {
            if(paso<4){ActualizarEstado("Completa primero: "+NombrePasoUrgencias());return;}
            if(!string.IsNullOrEmpty(escenaSiguiente))SceneManager.LoadScene(escenaSiguiente);
        }
    }
    // Lanza un rayo desde la cámara o mando y devuelve el impacto válido más cercano.
    // Implementa la operación RayoDeControl de este componente.
bool RayoDeControl(Transform origen,float distancia,out RaycastHit golpe)
    {
        golpe=default(RaycastHit);if(!origen)return false;return Physics.Raycast(origen.position+origen.forward*.07f,origen.forward,out golpe,distancia,~0,QueryTriggerInteraction.Collide);
    }
    // Comprueba acciones continuas, como mantener el desfibrilador en la zona correcta.
    // Refresca el estado o la representación en pantalla. (ActualizarRetoUrgencias).
void ActualizarRetoUrgencias()
    {
        if (esNivelDos) { ActualizarRelojNivelDos(Time.deltaTime); return; }
        if(paso<11&&paso<99)
        {
            if(paso==0)return;
            tiempoRescate-=Time.deltaTime;
            if(tiempoRescate<=0){paso=99;if(puntoReinicio)puntoReinicio.gameObject.SetActive(true);ActualizarEstado("Tiempo agotado · paciente crítico · pulsa el panel de reinicio");return;}
        }
        if(paso==2&&objetoAgarrado==desfibrilador&&gatilloMantenido&&RayoDeControl(manoDerecha,4f,out RaycastHit h)&&h.collider.GetComponentInParent<AccionQuirurgica>()?.tipo=="zona_descarga"&&Vector3.Distance(desfibrilador.position,zonaDescarga.position)<.42f)
        {
            if(zonaDescarga&&!zonaDescarga.gameObject.activeSelf)zonaDescarga.gameObject.SetActive(true);
            cargaDescarga+=Time.deltaTime;
            if(cargaDescarga>=2.5f){if(zonaDescarga)zonaDescarga.gameObject.SetActive(false);GuardarEquipo(desfibrilador);objetoAgarrado=null;paso=3;ActualizarEstado("Descarga aplicada · acércate y asegura la camilla");}
        }
        else if(paso==2)cargaDescarga=Mathf.Max(0,cargaDescarga-Time.deltaTime*.5f);
        if(tiempo-tiempoCartel>1f)
        {
            tiempoCartel=tiempo;int restante=Mathf.CeilToInt(tiempoRescate);
            if(paso<11)ActualizarEstado("Tiempo "+(restante/60).ToString("00")+":"+(restante%60).ToString("00")+" · "+NombrePasoUrgencias());
        }
    }
    // Congela un equipo después de colocarlo correctamente.
    // Implementa la operación GuardarEquipo de este componente.
void GuardarEquipo(Transform equipo)
    {
        var nodo = equipo ? equipo.GetComponent<NodoFisicoVR>() : null;
        if (!nodo) return;
        if (esNivelDos)
        {
            LiberarTransporteNivelDos();
            nodo.RegresarAPosicionSegura();
            if (equipo == tanqueOxigeno)
            {
                // El objetivo sigue en su sitio. El equipo conectado queda al lado de la camilla.
                Vector3 sitio = nodo.cuerpo.position;
                sitio.x = -1.22f;
                sitio.z = .82f;
                nodo.cuerpo.position = sitio;
            }
            return;
        }
        nodo.GuardarEnCampo();
    }
    // Traduce el número de fase a una instrucción legible.
    // Devuelve el nombre descriptivo del elemento. (NombrePasoUrgencias).
string NombrePasoUrgencias(){return paso==0?"revisa signos vitales":paso==1?"conecta el oxígeno":paso==2?"ajusta el flujo":paso==3?"coloca los electrodos":paso==4?"aplica el desfibrilador":paso==5?"confirma el ritmo":paso==6?"revisa pulso y respiración":paso==7?"comprueba la respuesta":paso==8?"revisa el monitor final":paso==9?"verifica el oxígeno":paso==10?"asegura la camilla":"rescate completo";}
    // Devuelve el nombre del objetivo actual a partir del arreglo de secuencia.
    // Devuelve el nombre descriptivo del elemento. (NombrePasoActual).
string NombrePasoActual(){if(secuencia==null||paso>=secuencia.Length)return "todos los objetivos";return secuencia[paso].Replace('_',' ');}
    // Cambia el texto de estado mostrado al jugador.
    // Refresca el estado o la representación en pantalla. (ActualizarEstado).
void ActualizarEstado(string s)
    {
        RegistrarEstado(paso, s);
        if(!estado)return;
        // En el nivel 5 la burbuja parte los textos largos en dos líneas y ajusta su
        // fondo al tamaño real: así se lee de un vistazo en el visor.
        if(esNivelCinco&&fondoBurbujaCuello){estado.text=PartirTextoCuello(s);AjustarBurbujaCuello();}
        else estado.text=s;
    }
}







