using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using System.Collections.Generic;

//Recorrido, interacciones por rayo y secuencia de objetivos para los niveles
public partial class ControlNivelVR : MonoBehaviour
{
    // Control de urgencias preparado para teclado, mando y Meta XR Simulator.
    // Referencias principales del jugador, cámara, manos y elementos de la escena.
    public Transform jugador, camara, manoIzquierda, manoDerecha;
    // Elementos visuales y textos que se actualizan durante el rescate.
    public Transform pechoPaciente, trazoMonitor, lampara, luzAlerta;
    public TextMesh instrucciones, estado;
    public LineRenderer rayo;
    public string[] secuencia;
    public string escenaSiguiente;
    public bool nivelFinal;

    // Lista reutilizable de dispositivos XR detectados por Unity.
    readonly List<InputDevice> dispositivos=new List<InputDevice>();
    readonly List<XRNodeState> estadosNodosXR=new List<XRNodeState>();
    // Estado de la fase y de las acciones repetidas de cada objetivo.
    int paso;
    int accionesEtapa;
    bool gatilloAnterior, gatilloMantenido, agarreDerecho, agarreAnterior, giroAnterior, esUrgencias, esNivelCinco;
    float tiempo, pausaGiro, tiempoRescate=135f, cargaDescarga, tiempoCartel;
    // Valores originales para animar al paciente y el monitor sin perder su pose inicial.
    Vector3 escalaPaciente, posicionTrazo;
    // Objetos interactivos y zonas donde deben colocarse.
    Transform tanqueOxigeno, desfibrilador, zonaOxigeno, zonaFlujo, zonaElectrodos, zonaDescarga, zonaRitmo, zonaPulso, puntoReinicio, puntoCamilla, objetoAgarrado, marcadorObjetivo;
    TextMesh textoMarcador;
    CharacterController controladorJugador;
    Vector3 posicionMandoDerecho;
    Vector3 posicionMandoIzquierdo;
    Quaternion rotacionMandoDerecho, rotacionMandoIzquierdo;
    bool manoIzquierdaRastreada, manoDerechaRastreada;
    bool modoPC, agarreIzquierdoCuello, agarreAnteriorIzquierdoCuello, siguiendoCorteCuello;
    bool esNivelDos;
    Vector2 ejeNivelDos;
    Vector3 velocidadNivelDos;
    float cargaNivelDos;
    float pisoNivelDos;
    Renderer pantallaNivelDos, colchonNivelDos, torsoNivelDos, barandalNivelDos;
    Transform monitorNivelDos;
    Transform cabezaAccesoria, guiaIncisionCuello, zonaEstabilizacionCuello, zonaCierreCuello, bandejaCuello, bisturiCuello, pinzaCuello, gasaCuello, vendajeCuello, mesaHerramientasCuello;
    Transform[] zonasAdherenciaCuello=new Transform[3];
    bool bisturiTomadoCuello, pinzaTomadaCuello, gasaTomadaCuello, cabezaLiberadaCuello, cabezaEnManoCuello, estabilizandoCuello;
    int adherenciaActual;
    float estabilidadCuello=100f, progresoTraccionCuello, progresoCorteCuello, tiempoEstabilizacionCuello, tiempoCierreCuello;
    Vector3 cabezaPosicionInicialCuello, ultimaPuntaCorteCuello, inicioAgarreCabezaCuello;
    // Corta la guía en tres tramos encadenados y libera las uniones manteniendo el gatillo.
    int tramoCorteCuello, unionApuntadaPrevio=-1;
    float progresoUnionCuello;
    // La segunda cabeza se resiste mientras la cortan: el tejido se cierra si el
    // bisturí se para y, de vez en cuando, la cabeza da un espasmo que arranca el
    // progreso y sacude la línea de incisión.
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

    // Inicializa el nivel, detecta si la escena es de urgencias y prepara la presentación.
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
        if(esNivelCinco)
        {
            CrearMesaHerramientasCuello(new Vector3(1.55f,0f,.2f),camara?-camara.forward:Vector3.back);
            ConfigurarPanelFasesCuello();
            PrepararNivelCinco();
        }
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
        if (!esNivelDos && rayo && manoDerecha)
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
            if(Input.GetKeyDown(KeyCode.Space)){if(esNivelCinco&&modoPC)AccionAsistidaCuelloPC();else Interactuar(false);}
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
    void ActualizarManosPC()
    {
        if(!camara)return;Vector3 derecha=camara.right*.18f-camara.up*.14f;
        posicionMandoDerecho=camara.position+camara.forward*.55f+derecha;rotacionMandoDerecho=camara.rotation;
        posicionMandoIzquierdo=camara.position+camara.forward*.55f-derecha;rotacionMandoIzquierdo=camara.rotation;
        if(manoDerecha)manoDerecha.gameObject.SetActive(true);if(manoIzquierda){if(esNivelCinco)manoIzquierda.gameObject.SetActive(true);else{manoIzquierda.SetPositionAndRotation(posicionMandoIzquierdo,rotacionMandoIzquierdo);manoIzquierda.gameObject.SetActive(true);}}
    }

    // Ajusta textos, paneles, rayo, mandos visuales y colisión del jugador.
    void ConfigurarPresentacion()
    {
        if(instrucciones){instrucciones.gameObject.SetActive(false);}
        if(estado){estado.characterSize=.007f;estado.fontSize=esNivelCinco?60:62;estado.fontStyle=FontStyle.Bold;estado.color=new Color(.35f,1f,.78f);if(esNivelCinco&&camara)estado.transform.rotation=Quaternion.LookRotation(camara.position-estado.transform.position,Vector3.up);else estado.transform.rotation=Quaternion.identity;}
        if(esUrgencias)ConfigurarPanelUrgencias();
        var salida=GameObject.Find("Texto_de_salida");if(salida){var t=salida.GetComponent<TextMesh>();if(t){t.text="SIGUIENTE NIVEL";t.characterSize=.011f;t.fontSize=68;t.fontStyle=FontStyle.Bold;t.color=new Color(.35f,1f,.78f);salida.transform.rotation=Quaternion.identity;salida.transform.position=new Vector3(0,1.96f,3.62f);}}
        var panelSalida=GameObject.Find("Panel_para_continuar");if(panelSalida){panelSalida.transform.position=new Vector3(0,1.96f,3.69f);panelSalida.transform.localScale=new Vector3(1.6f,.34f,.07f);}
        if(rayo){rayo.startWidth=.012f;rayo.endWidth=.004f;rayo.material=new Material(Shader.Find("Sprites/Default"));rayo.material.color=new Color(.15f,.9f,1f,.85f);}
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
    void ConfigurarPanelUrgencias()
    {
        var panel=GameObject.Find("Panel_de_instrucciones");
        if(!panel)panel=GameObject.Find("Panel_de_titulo");
        if(!panel)return;
        Transform p=panel.transform;
        if (esNivelDos) p.position -= Vector3.up * .25f;
        CrearTextoPanelUrgencias("Titulo_fases_urgencias",p,new Vector3(0,.35f,-.56f),"NIVEL 2 · Papi",.0135f,72,TextAnchor.MiddleCenter,Color.white);
        CrearTextoPanelUrgencias("Fases_urgencias_1_a_6",p,new Vector3(-.255f,.16f,-.56f),"FASE 1  Revisar los signos del papi\nFASE 2  Conectar el oxígeno\nFASE 3  Ajustar el flujo\nFASE 4  Colocar los electrodos\nFASE 5  Aplicar el desfibrilador\nFASE 6  Confirmar el ritmo",.0095f,62,TextAnchor.UpperCenter,Color.white);
        CrearTextoPanelUrgencias("Fases_urgencias_7_a_11",p,new Vector3(.255f,.16f,-.56f),"FASE 7  Revisar pulso y respiración\nFASE 8  Comprobar la respuesta\nFASE 9  Revisar el monitor final\nFASE 10  Verificar el oxígeno\nFASE 11  Asegurar la camilla",.0095f,62,TextAnchor.UpperCenter,Color.white);
        if(estado)estado.gameObject.SetActive(false);
        estado=CrearTextoPanelUrgencias("Estado_urgencias",p,new Vector3(0,-.34f,-.56f),"FASE ACTUAL: 1/11 · Revisa el monitor",.0085f,62,TextAnchor.MiddleCenter,new Color(.2f,1f,.95f));
    }
    // Crea un TextMesh orientado correctamente dentro del panel de instrucciones.
    TextMesh CrearTextoPanelUrgencias(string nombre,Transform panel,Vector3 posicion,string contenido,float tamano,int fuente,TextAnchor ancla,Color color)
    {
        var objeto=new GameObject(nombre);Vector3 mundo=panel.TransformPoint(posicion);objeto.transform.SetPositionAndRotation(mundo,camara?Quaternion.LookRotation(camara.position-mundo,Vector3.up):panel.rotation);
        var texto=objeto.AddComponent<TextMesh>();texto.text=contenido;texto.characterSize=tamano;texto.fontSize=fuente;texto.fontStyle=FontStyle.Bold;texto.anchor=ancla;texto.alignment=TextAlignment.Center;texto.lineSpacing=1.18f;texto.color=color;
        var render=objeto.GetComponent<MeshRenderer>();if(render){render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;}
        return texto;
    }

    // Completa las paredes laterales que faltan en la entrada del quirófano.
    void CompletarParedesEntrada()
    {
        var entrada=GameObject.Find("Pared_de_entrada");var raiz=entrada?entrada.transform.parent:null;
        if(!raiz||GameObject.Find("Pared_entrada_lateral_izquierda"))return;
        CrearPared("Pared_entrada_lateral_izquierda",raiz,new Vector3(-2.65f,1.6f,-4f),new Vector3(2.7f,3.2f,.16f));
        CrearPared("Pared_entrada_lateral_derecha",raiz,new Vector3(2.65f,1.6f,-4f),new Vector3(2.7f,3.2f,.16f));
    }
    // Crea una pared visual y física usando un cubo.
    void CrearPared(string nombre,Transform raiz,Vector3 posicion,Vector3 escala)
    {
        var p=GameObject.CreatePrimitive(PrimitiveType.Cube);p.name=nombre;p.transform.SetParent(raiz);p.transform.position=posicion;p.transform.localScale=escala;var r=p.GetComponent<Renderer>();r.material=new Material(Shader.Find("Universal Render Pipeline/Lit"));r.material.color=new Color(.42f,.52f,.58f);
    }

    // Oculta prototipos incorrectos y prepara la representación de los mandos.
    void PrepararMandosVisuales()
    {
        foreach(var nombre in new[]{"Mano_izquierda","Mano_derecha"})
        {
            var mano=GameObject.Find(nombre);if(!mano)continue;
            // El simulador ya dibuja los Touch Controllers, igual que en el nivel 1.
            // Las esferas del prototipo solo sirven como puntos físicos y no deben verse.
            mano.transform.localScale=Vector3.one;
            foreach(var render in mano.GetComponentsInChildren<Renderer>(true))render.enabled=false;
            if (!esNivelDos) CrearMandoVisual(mano.transform);
        }
    }

    // Construye la forma visual simplificada del mando para pruebas en PC.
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
    void AplicarColor(GameObject objeto,Color color){var r=objeto.GetComponent<Renderer>();if(r){var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Universal Render Pipeline/Lit");r.material=new Material(shader);r.material.color=color;}}

    // Lee las teclas configuradas para las pruebas de escritorio.
    void LeerControlesPC()
    {
        if (esNivelDos && Input.GetKeyDown(KeyCode.P)) AlternarModoNivelDos();
        if (esNivelDos && Input.GetKeyDown(KeyCode.G)) AlternarGiroNivelDos();
        if(esNivelCinco){LeerControlesNivelCincoPC();return;}
        if(Input.GetKeyDown(KeyCode.T)||Input.GetKeyDown(KeyCode.Space))InteraccionDirecta();
        if(Input.GetKeyDown(KeyCode.R))SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if(Input.GetKeyDown(KeyCode.U) && (!esNivelDos || !tiempoAgotadoNivelDos)){if(objetoAgarrado)SoltarEquipo();else IntentarTomarEquipoDirecto();}
        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.M) ||
            (esNivelDos && Input.GetMouseButtonDown(0))) InteraccionDirecta();
    }
    void LeerControlesNivelCincoPC()
    {
        gatilloMantenido=Input.GetMouseButton(1);
        if(Input.GetKeyDown(KeyCode.E))AlternarHerramientaCuello();
        bool q=Input.GetKey(KeyCode.Q);
        if(q&&!agarreIzquierdoCuello)IniciarAgarreIzquierdoCuello();
        if(!q&&agarreIzquierdoCuello)SoltarAgarreIzquierdoCuello();
        if(Input.GetKeyDown(KeyCode.M))Interactuar(false);
    }

    // Ejecuta la progresión del nivel cuando se interactúa con teclado o mouse.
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
    void IntentarTomarEquipoDirecto()
    {
        if (paso == 1 && tanqueOxigeno) { TomarEquipoDirecto(tanqueOxigeno); return; }
        if (paso == 4 && desfibrilador) { TomarEquipoDirecto(esNivelDos ? EquipoDescargaNivelDos() : desfibrilador); return; }
        ActualizarEstado("Ahora no necesitas agarrar un equipo");
    }
    // Comprueba la distancia y une el equipo a la mano derecha.
    void TomarEquipoDirecto(Transform equipo)
    {
        if(!equipo || Vector3.Distance(equipo.position,camara.position)>3f){ActualizarEstado("Acércate al equipo");return;}
        var nodo=equipo.GetComponent<NodoFisicoVR>();var rb=manoDerecha?manoDerecha.GetComponent<Rigidbody>():null;
        if(nodo&&rb&&AgarrarEquipo(nodo,rb)){objetoAgarrado=equipo;ActualizarEstado("Equipo tomado · llévalo a la esfera amarilla");}
    }

    // Mueve la esfera amarilla hacia el objetivo correspondiente a la fase actual.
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
    void PrepararNivelCinco()
    {
        var paciente=FindObjectOfType<PacienteModeladoVR>();
        cabezaAccesoria=paciente?paciente.objetivoCuello:null;
        if(!cabezaAccesoria){var obj=GameObject.Find("Cabeza_objetivo_extirpacion");if(obj)cabezaAccesoria=obj.transform;}
        if(!cabezaAccesoria)
        {
            Vector3 centro=new Vector3(1.55f,0f,.2f), frenteRespaldo=camara?-camara.forward:Vector3.back;
            CrearMesaHerramientasCuello(centro,frenteRespaldo);
            Vector3 tapa=centro+Vector3.up*(alturaSuperficieCuello+.005f);
            bisturiCuello=CrearHerramientaCuello("Bisturi_de_precision",tapa+Vector3.left*.32f,"bisturi_cuello",new Color(.76f,.87f,.9f)).transform;
            pinzaCuello=CrearHerramientaCuello("Pinza_de_diseccion",tapa,"pinza_cuello",new Color(.65f,.79f,.82f)).transform;
            gasaCuello=CrearHerramientaCuello("Apósito_estéril",tapa+Vector3.right*.32f,"gasa_cuello",new Color(.78f,.92f,.88f)).transform;
            estadoPanelCuello=GameObject.Find("Estado_fase_actual")?.GetComponent<TextMesh>();
            if(estado){estado.gameObject.SetActive(false);estado=CrearBurbujaInstruccionesCuello();}
            CrearBurbujaObjetivoCuello();
            etiquetaObjetivoCuello.position=camara?camara.position+camara.forward*1.25f:centro+Vector3.up*1.2f;
            if(camara)etiquetaObjetivoCuello.rotation=Quaternion.LookRotation(camara.position-etiquetaObjetivoCuello.position,Vector3.up);
            ActualizarEstado("FASE 1/10 · Preparando instrumental · revisa alarma y monitor");
            return;
        }
        cabezaPosicionInicialCuello=cabezaAccesoria.position;
        var cabezaAccion=cabezaAccesoria.GetComponent<AccionQuirurgica>();if(!cabezaAccion)cabezaAccion=cabezaAccesoria.gameObject.AddComponent<AccionQuirurgica>();cabezaAccion.tipo="cabeza_objetivo";
        if(!cabezaAccesoria.GetComponent<Rigidbody>()){var body=cabezaAccesoria.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;}
        if(!cabezaAccesoria.GetComponent<NodoFisicoVR>()){var nodo=cabezaAccesoria.gameObject.AddComponent<NodoFisicoVR>();nodo.completarColliders=false;}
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
        bisturiCuello=CrearHerramientaCuello("Bisturi_de_precision",superficie+Vector3.left*.32f,"bisturi_cuello",new Color(.76f,.87f,.9f)).transform;
        pinzaCuello=CrearHerramientaCuello("Pinza_de_diseccion",superficie,"pinza_cuello",new Color(.65f,.79f,.82f)).transform;
        gasaCuello=CrearHerramientaCuello("Apósito_estéril",superficie+Vector3.right*.32f,"gasa_cuello",new Color(.78f,.92f,.88f)).transform;
        bandejaCuello=CrearObjetivoCuello("Bandeja_de_retiro",mesa+Vector3.right*.82f+Vector3.up*.08f,new Vector3(.4f,.06f,.28f),"bandeja_cuello",new Color(.12f,.46f,.49f));
        // La zona de cierre y el vendaje iban a 0,67 m del cuello (sobre el abdomen,
        // lejos de donde se cortó): se anclan a la guía de incisión, que es el punto
        // real donde hay que vendar tras extraer la cabeza.
        zonaCierreCuello=CrearObjetivoCuello("Zona_de_cierre_cuello",pGuia+frente*.03f,new Vector3(.2f,.055f,.045f),"zona_vendaje",new Color(.2f,.72f,.63f));zonaCierreCuello.rotation=Quaternion.LookRotation(frente,Vector3.up);
        vendajeCuello=CrearObjetivoCuello("Vendaje_de_cuello",pGuia+frente*.05f+Vector3.down*.03f,new Vector3(.23f,.055f,.12f),"vendaje_cuello",new Color(.5f,.88f,.83f));vendajeCuello.gameObject.SetActive(false);
        var alerta=GameObject.Find("Alarma_de_emergencia");if(alerta&&!alerta.GetComponent<AccionQuirurgica>())alerta.AddComponent<AccionQuirurgica>().tipo="alarma";
        var monitor=BuscarObjetivo("monitor");
        if(!monitor){var pantalla=GameObject.Find("Pantalla_activa");if(pantalla){pantalla.AddComponent<AccionQuirurgica>().tipo="monitor";}}
        if(estado){estado.gameObject.SetActive(false);estado=CrearBurbujaInstruccionesCuello();}
        ConfigurarPanelFasesCuello();
        ActualizarEstado("FASE 1/10 · Apunta a la alarma y pulsa "+ControlGatilloCuello());
    }
    // Construye el panel dividido con las diez fases de la extirpación cervical.
    // Las coordenadas locales se multiplican por la escala del panel (3.75,1.18,.09),
    // por eso se usa z=-.56 para que el texto quede delante de la cara del panel.
    void ConfigurarPanelFasesCuello()
    {
        if(GameObject.Find("Fases_extirpacion_1")){estadoPanelCuello=GameObject.Find("Estado_fase_actual")?.GetComponent<TextMesh>();return;}
        var panel=GameObject.Find("Panel_de_titulo");if(!panel)return;
        if(camara)
        {
            panel.transform.SetParent(camara,false);
            panel.transform.localPosition=new Vector3(0,.86f,2.1f);
            panel.transform.localRotation=Quaternion.Euler(0,180,0);
        }
        else panel.transform.SetPositionAndRotation(new Vector3(0,2.57f,3.72f),Quaternion.LookRotation(Vector3.back,Vector3.up));
        panel.transform.localScale=new Vector3(1.9f,.92f,.055f);
        var titulo=GameObject.Find("Titulo_del_nivel");
        if(titulo)
        {
            // El título venía rotado 180° y se leía espejado desde la posición del jugador.
            titulo.transform.SetParent(panel.transform,false);
            titulo.transform.localRotation=Quaternion.identity;
            titulo.transform.localPosition=new Vector3(0,.36f,.53f);
            var textoTitulo=titulo.GetComponent<TextMesh>();
            if(textoTitulo){textoTitulo.text="NIVEL 5 · EXTIRPACIÓN CERVICAL";textoTitulo.characterSize=.0065f;textoTitulo.fontSize=64;textoTitulo.fontStyle=FontStyle.Bold;textoTitulo.color=Color.white;textoTitulo.anchor=TextAnchor.MiddleCenter;textoTitulo.alignment=TextAlignment.Center;titulo.transform.localScale=new Vector3(1f/panel.transform.localScale.x,1f/panel.transform.localScale.y,1f);}
        }
        // Textos del panel más grandes que al principio (.0105/.009): a 6 m de los
        // ojos apenas se llegaba a leer. Las columnas se separan para que el texto
        // mayor no cruce el divisor.
        var izquierda=CrearTextoPanelNivelCinco("Fases_extirpacion_1",panel.transform,new Vector3(-.25f,.27f,.53f),
            "1 Revisar alarma y monitor\n2 Estabilizar la cabeza\n3 Coger bisturí\n4 Cortar la guía en 3 tramos\n5 Coger pinza",.0048f,52,TextAnchor.UpperCenter,Color.white);
        var derecha=CrearTextoPanelNivelCinco("Fases_extirpacion_2",panel.transform,new Vector3(.25f,.27f,.53f),
            "6 Soltar las 3 uniones\n7 Extraer la cabeza\n8 Ponerla en bandeja\n9 Colocar el apósito\n10 Revisar monitor",.0048f,52,TextAnchor.UpperCenter,Color.white);
        estadoPanelCuello=CrearTextoPanelNivelCinco("Estado_fase_actual",panel.transform,new Vector3(0,-.34f,.53f),
            "FASE ACTUAL: 1/10 · Revisar alarma",.0055f,52,TextAnchor.MiddleCenter,new Color(.2f,1f,.95f));
        CrearDivisorPanelCuello(panel.transform);
    }
    TextMesh CrearTextoPanelNivelCinco(string nombre,Transform panel,Vector3 posicion,string contenido,float tamano,int fuente,TextAnchor ancla,Color color)
    {
        var go=new GameObject(nombre);go.transform.SetParent(panel,false);go.transform.localPosition=posicion;go.transform.localRotation=Quaternion.identity;
        go.transform.localScale=new Vector3(1f/Mathf.Max(.01f,panel.localScale.x),1f/Mathf.Max(.01f,panel.localScale.y),1f);
        var tm=go.AddComponent<TextMesh>();tm.text=contenido;tm.characterSize=tamano;tm.fontSize=fuente;tm.fontStyle=FontStyle.Bold;tm.anchor=ancla;tm.alignment=TextAlignment.Center;tm.lineSpacing=1.1f;tm.color=color;
        var mr=go.GetComponent<MeshRenderer>();if(mr){mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;}return tm;
    }
    // Crea la línea vertical que separa las fases izquierda y derecha.
    void CrearDivisorPanelCuello(Transform panel)
    {
        var divisor=GameObject.CreatePrimitive(PrimitiveType.Cube);divisor.name="Divisor_de_fases";
        divisor.transform.SetParent(panel,false);divisor.transform.localPosition=new Vector3(0,-.04f,.53f);divisor.transform.localScale=new Vector3(.004f,.72f,.08f);
        var col=divisor.GetComponent<Collider>();if(col)Destroy(col);
        var render=divisor.GetComponent<Renderer>();if(render){render.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));render.sharedMaterial.color=new Color(.72f,.8f,.84f,.8f);}
    }
    // Actualiza la línea de fase actual del panel, incluida la estabilidad.
    void ActualizarPanelFasesCuello()
    {
        if(!estadoPanelCuello)return;
        string fase=paso>=11?"FASE COMPLETADA · procedimiento terminado":"FASE ACTUAL: "+NumeroFaseCuello()+"/10 · "+NombreFaseCuello();
        if(paso<11)fase+=" · estabilidad "+Mathf.RoundToInt(estabilidadCuello)+"%";
        estadoPanelCuello.text=fase;
        estadoPanelCuello.color=estabilidadCuello<50f?new Color(1f,.62f,.18f):new Color(.2f,1f,.95f);
    }
    TextMesh CrearBurbujaInstruccionesCuello()
    {
        if(!camara)return estado;
        var raiz=new GameObject("Burbuja_instrucciones_Nivel_5");raiz.transform.SetParent(camara,false);raiz.transform.localPosition=new Vector3(0,-.16f,1.05f);raiz.transform.localRotation=Quaternion.identity;
        var fondo=GameObject.CreatePrimitive(PrimitiveType.Cube);fondo.name="Fondo_burbuja_fases";fondo.transform.SetParent(raiz.transform,false);fondo.transform.localPosition=Vector3.zero;fondo.transform.localScale=new Vector3(1.9f,.34f,.025f);Destroy(fondo.GetComponent<Collider>());var fr=fondo.GetComponent<Renderer>();var sh=Shader.Find("Universal Render Pipeline/Unlit");if(!sh)sh=Shader.Find("Standard");fr.material=new Material(sh);fr.material.color=new Color(.015f,.09f,.12f,.92f);fondoBurbujaCuello=fondo.transform;
        var go=new GameObject("Texto_burbuja_fases");go.transform.SetParent(raiz.transform,false);go.transform.localPosition=new Vector3(0,0,-.018f);go.transform.localRotation=Quaternion.Euler(0,180,0);var tm=go.AddComponent<TextMesh>();
        // Texto grande: con .004/52 se leía mal en el visor. Ahora va como el de los
        // demás niveles (0,007) y el fondo se ajusta solo al tamaño real del texto.
        tm.characterSize=.007f;tm.fontSize=60;tm.fontStyle=FontStyle.Bold;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.lineSpacing=1.2f;tm.color=new Color(.45f,1f,.9f);tm.text="FASE 1/10 · Apunta a la alarma";return tm;
    }
    // Parte el texto de la burbuja en dos líneas si es demasiado largo para leerlo
    // de un vistazo: se corta por la palabra más cercana al centro.
    string PartirTextoCuello(string s)
    {
        if(string.IsNullOrEmpty(s)||s.Length<=44)return s;
        int medio=s.Length/2,corte=-1;
        for(int i=medio;i>=0;i--)if(s[i]==' '){corte=i;break;}
        if(corte<=0)return s;
        return s.Substring(0,corte)+"\n"+s.Substring(corte+1);
    }
    // Ajusta el fondo de la burbuja al tamaño real del texto (una o dos líneas).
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
            Vector3 ladoExistente=Vector3.Cross(Vector3.up,frente).normalized;if(ladoExistente.sqrMagnitude<.01f)ladoExistente=Vector3.right;
            float alturaEtiqueta=alturaSuperficieCuello+.045f;
            var bisturi=GameObject.Find("Etiqueta_instrumental_BISTURÍ");if(bisturi)bisturi.transform.position=centro+ladoExistente*.32f+Vector3.up*alturaEtiqueta;
            var pinza=GameObject.Find("Etiqueta_instrumental_PINZA");if(pinza)pinza.transform.position=centro+Vector3.up*alturaEtiqueta;
            var aposito=GameObject.Find("Etiqueta_instrumental_APÓSITO");if(aposito)aposito.transform.position=centro-ladoExistente*.32f+Vector3.up*alturaEtiqueta;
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
        // Las etiquetas quedan justo sobre la tapa, alineadas con las herramientas.
        float etiqueta=alturaSuperficieCuello+.045f;
        CrearEtiquetaHerramientaCuello("BISTURÍ",centro+lado*.32f+Vector3.up*etiqueta);
        CrearEtiquetaHerramientaCuello("PINZA",centro+Vector3.up*etiqueta);
        CrearEtiquetaHerramientaCuello("APÓSITO",centro-lado*.32f+Vector3.up*etiqueta);
    }
    // Límites en mundo de todas las mallas hijas: Renderer.bounds llega
    // desactualizado justo después de cambiar la escala, y esto no depende de ello.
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
    void CrearEtiquetaHerramientaCuello(string texto,Vector3 posicion)
    {
        // El texto se lee desde -Z: hay que mirar el eje +Z hacia fuera, hacia el
        // jugador. Apuntando +Z al jugador se veía en espejo (IRUTSIB).
        var go=new GameObject("Etiqueta_instrumental_"+texto);go.transform.position=posicion;go.transform.rotation=camara?Quaternion.LookRotation(camara.position-posicion,Vector3.up):Quaternion.identity;var tm=go.AddComponent<TextMesh>();tm.text=texto;tm.characterSize=.0075f;tm.fontSize=64;tm.fontStyle=FontStyle.Bold;tm.anchor=TextAnchor.MiddleCenter;tm.color=new Color(.9f,1f,.98f);
    }
    GameObject CrearHerramientaCuello(string nombre,Vector3 posicion,string tipo,Color color)
    {
        string ruta=tipo=="bisturi_cuello"?"Nivel5/Bisturi_cervical":tipo=="pinza_cuello"?"Nivel5/Pinza_cervical":"Nivel5/Gasa_cuello";
        var modelo=Resources.Load<GameObject>(ruta);GameObject herramienta=null;
        if(modelo)
        {
            herramienta=Instantiate(modelo,posicion,Quaternion.identity);herramienta.transform.localScale=Vector3.one*.72f;
            if(herramienta.GetComponentsInChildren<Renderer>(true).Length==0||LimitesMallaCuello(herramienta.transform).size.magnitude<.06f)
            {Destroy(herramienta);herramienta=null;}
        }
        if(!herramienta)
        {
            herramienta=GameObject.CreatePrimitive(tipo=="gasa_cuello"?PrimitiveType.Cube:PrimitiveType.Capsule);
            herramienta.transform.localScale=tipo=="gasa_cuello"?new Vector3(.11f,.025f,.075f):new Vector3(.018f,tipo=="pinza_cuello"?.14f:.12f,.018f);
        }
        herramienta.name=nombre;herramienta.transform.position=posicion;
        var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)shader=Shader.Find("Standard");var material=new Material(shader);material.color=color;
        foreach(var rr in herramienta.GetComponentsInChildren<Renderer>(true))rr.sharedMaterial=material;
        var accion=herramienta.AddComponent<AccionQuirurgica>();accion.tipo=tipo;
        var cuerpo=herramienta.AddComponent<Rigidbody>();cuerpo.mass=.15f;cuerpo.isKinematic=false;cuerpo.useGravity=false;
        var nodo=herramienta.AddComponent<NodoFisicoVR>();nodo.RegresarAPosicionSegura();return herramienta;
    }
    Transform CrearObjetivoCuello(string nombre,Vector3 posicion,Vector3 escala,string tipo,Color color)
    {
        var objeto=GameObject.CreatePrimitive(PrimitiveType.Cube);objeto.name=nombre;objeto.transform.position=posicion;objeto.transform.localScale=escala;
        var render=objeto.GetComponent<Renderer>();render.material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));render.material.color=color;
        var col=objeto.GetComponent<Collider>();col.isTrigger=true;objeto.AddComponent<AccionQuirurgica>().tipo=tipo;return objeto.transform;
    }
    void ActualizarMarcadorCuello()
    {
        if(!cabezaAccesoria)return;
        Transform objetivo=null;
        if(paso==0)objetivo=GameObject.Find("Alarma_de_emergencia")?.transform;
        else if(paso==1||paso==10)objetivo=BuscarObjetivo("monitor");
        else if(paso==2)objetivo=zonaEstabilizacionCuello;
        else if(paso==3)objetivo=bisturiCuello;
        else if(paso==4)objetivo=tramoCorteCuello<3&&tramosGuiaCuello[tramoCorteCuello]?tramosGuiaCuello[tramoCorteCuello]:guiaIncisionCuello;
        else if(paso==5)objetivo=pinzaCuello;
        else if(paso==6)objetivo=pinzaTomadaCuello&&adherenciaActual<3?zonasAdherenciaCuello[adherenciaActual]:pinzaCuello;
        else if(paso==7)objetivo=cabezaAccesoria;
        else if(paso==8)objetivo=bandejaCuello;
        else if(paso==9)objetivo=zonaCierreCuello;
        if(!objetivo){if(marcadorObjetivo)marcadorObjetivo.gameObject.SetActive(false);if(etiquetaObjetivoCuello)etiquetaObjetivoCuello.gameObject.SetActive(false);return;}
        if(!marcadorObjetivo){var esfera=GameObject.CreatePrimitive(PrimitiveType.Sphere);esfera.name="Marcador_objetivo_nivel_5";Destroy(esfera.GetComponent<Collider>());var r=esfera.GetComponent<Renderer>();var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Standard");var m=new Material(shader);m.color=new Color(1f,.52f,.015f);if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1f,.38f,.01f)*2.2f);}r.sharedMaterial=m;marcadorObjetivo=esfera.transform;CrearBurbujaObjetivoCuello();}
        Bounds bounds=new Bounds(objetivo.position,Vector3.zero);bool tieneBounds=false;foreach(var rr in objetivo.GetComponentsInChildren<Renderer>(true)){if(!rr.enabled)continue;if(!tieneBounds){bounds=rr.bounds;tieneBounds=true;}else bounds.Encapsulate(rr.bounds);}Vector3 centro=tieneBounds?bounds.center:objetivo.position;float altura=tieneBounds?bounds.extents.y:0;
        // La esfera se sube y además se acerca a los ojos del jugador: solo con el
        // desplazamiento hacia arriba se metía dentro de la cabeza y no se veía.
        Vector3 ojos=camara?camara.position:centro+Vector3.back;Vector3 hacia=(ojos-centro).normalized;
        marcadorObjetivo.gameObject.SetActive(true);
        marcadorObjetivo.position=centro+Vector3.up*(altura+.14f)+hacia*.24f;
        // Más grande que en los niveles 1-4 (0,09-0,115) para que se vea de un vistazo.
        marcadorObjetivo.localScale=Vector3.one*(.14f+Mathf.PingPong(Time.time*2.6f,.055f));
        if(etiquetaObjetivoCuello)
        {
            etiquetaObjetivoCuello.gameObject.SetActive(true);
            float offsetY=marcadorObjetivo.position.y>2.35f?-.24f:.29f;
            etiquetaObjetivoCuello.position=marcadorObjetivo.position+Vector3.up*offsetY;
            if(camara)etiquetaObjetivoCuello.rotation=Quaternion.LookRotation(camara.position-etiquetaObjetivoCuello.position,Vector3.up);
            if(textoObjetivoCuello)textoObjetivoCuello.text=EtiquetaObjetivoCuello();
        }
    }
    void CrearBurbujaObjetivoCuello()
    {
        var fondo=GameObject.CreatePrimitive(PrimitiveType.Cube);fondo.name="Burbuja_objetivo_Nivel_5";Destroy(fondo.GetComponent<Collider>());fondo.transform.localScale=new Vector3(.72f,.17f,.025f);
        var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Standard");var r=fondo.GetComponent<Renderer>();r.material=new Material(shader);r.material.color=new Color(.025f,.12f,.14f,.96f);etiquetaObjetivoCuello=fondo.transform;
        var go=new GameObject("Texto_objetivo_Nivel_5");go.transform.SetParent(etiquetaObjetivoCuello,false);go.transform.localPosition=new Vector3(0,0,.018f);go.transform.localRotation=Quaternion.identity;
        textoObjetivoCuello=go.AddComponent<TextMesh>();textoObjetivoCuello.text="ALARMA";textoObjetivoCuello.characterSize=.006f;textoObjetivoCuello.fontSize=54;textoObjetivoCuello.fontStyle=FontStyle.Bold;textoObjetivoCuello.anchor=TextAnchor.MiddleCenter;textoObjetivoCuello.alignment=TextAlignment.Center;textoObjetivoCuello.color=new Color(1f,.88f,.34f);
    }
    string EtiquetaObjetivoCuello()
    {
        switch(paso)
        {
            case 0:return "ALARMA";case 1:case 10:return "MONITOR";case 2:return "ESTABILIZA";case 3:return "BISTURÍ";
            case 4:return "CORTA AQUÍ · "+(tramoCorteCuello+1)+"/3";case 5:return "PINZA";case 6:return "UNIÓN · "+(adherenciaActual+1)+"/3";
            case 7:return "SUJETA Y TIRA";case 8:return "BANDEJA";case 9:return "APÓSITO";default:return "COMPLETADO";
        }
    }
    void AlternarHerramientaCuello()
    {
        // En la fase de corte y en la de uniones se puede soltar y volver a tomar la
        // herramienta: sin eso, un descarte accidental dejaría el nivel bloqueado.
        Transform herramienta=paso==3||paso==4?bisturiCuello:paso==5||paso==6?pinzaCuello:paso==9?gasaCuello:null;
        if(!herramienta){ActualizarEstado("En esta fase no necesitas tomar una herramienta");return;}
        bool tomada=paso==3||paso==4?bisturiTomadoCuello:paso==5||paso==6?pinzaTomadaCuello:gasaTomadaCuello;
        if(tomada){herramienta.GetComponent<NodoFisicoVR>().RegresarAPosicionSegura();if(paso==3||paso==4)bisturiTomadoCuello=false;else if(paso==5||paso==6)pinzaTomadaCuello=false;else gasaTomadaCuello=false;ActualizarEstado("Herramienta devuelta a la mesa");return;}
        Transform mano=manoDerecha;var accion=BuscarAccionCuello(modoPC);
        if(!accion||accion.transform!=herramienta){ActualizarEstado("Apunta a la herramienta correcta y usa E o grip derecho");return;}
        var rb=mano?mano.GetComponent<Rigidbody>():null;var nodo=herramienta.GetComponent<NodoFisicoVR>();if(!rb||!nodo||!nodo.Agarrar(rb)){ActualizarEstado("Acércate a la mesa para tomar la herramienta");return;}
        // Tomar la herramienta es lo que abre la siguiente fase: sin este avance el
        // nivel se quedaba clavado en "toma el bisturí" y en "toma la pinza".
        if(paso==3){bisturiTomadoCuello=true;AvanzarNivelCinco("Bisturí tomado · mantén gatillo y recorre despacio la guía");}
        else if(paso==4){bisturiTomadoCuello=true;ActualizarEstado("Bisturí tomado · mantén gatillo y recorre despacio la guía");}
        else if(paso==5){pinzaTomadaCuello=true;AvanzarNivelCinco("Pinza tomada · apunta a cada unión y mantén el gatillo");}
        else if(paso==6){pinzaTomadaCuello=true;ActualizarEstado("Pinza tomada · apunta a cada unión y pulsa el gatillo");}
        else{gasaTomadaCuello=true;ActualizarEstado("Apósito tomado · mantén gatillo y apunta al cuello");}
    }
    AccionQuirurgica BuscarAccionCuello(bool usarMouse)
    {
        Transform origen=modoPC?camara:manoDerecha;Ray r;
        var cam=camara?camara.GetComponent<Camera>():null;
        if(modoPC&&cam)r=cam.ScreenPointToRay(Input.mousePosition);
        else if(origen)r=new Ray(origen.position,origen.forward);else return null;
        var hits=Physics.RaycastAll(r,4.5f,~0,QueryTriggerInteraction.Collide);System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var h in hits){var accion=h.collider.GetComponentInParent<AccionQuirurgica>();if(accion)return accion;}return null;
    }
    void IniciarAgarreIzquierdoCuello()
    {
        agarreIzquierdoCuello=true;Transform mano=manoIzquierda;if(!mano)return;
        if(paso==2&&Vector3.Distance(mano.position,zonaEstabilizacionCuello.position)<.8f){estabilizandoCuello=true;tiempoEstabilizacionCuello=0;ActualizarEstado("Mantén el grip izquierdo quieto para estabilizar la cabeza");return;}
        if((paso==7||paso==8)&&Vector3.Distance(mano.position,cabezaAccesoria.position)<.9f)
        {
            var nodo=cabezaAccesoria.GetComponent<NodoFisicoVR>();var rb=mano.GetComponent<Rigidbody>();
            if(nodo&&rb&&nodo.Agarrar(rb)){cabezaEnManoCuello=true;inicioAgarreCabezaCuello=cabezaAccesoria.position;progresoTraccionCuello=0;ActualizarEstado(paso==7?"Sujeta la base · tira hacia arriba muy despacio":"Cabeza sujeta · apunta a la bandeja y pulsa gatillo");return;}
        }
        ActualizarEstado("Acerca la mano izquierda al punto indicado y mantén el grip");
    }
    void SoltarAgarreIzquierdoCuello()
    {
        agarreIzquierdoCuello=false;estabilizandoCuello=false;
        if(!cabezaEnManoCuello){tiempoEstabilizacionCuello=0;return;}
        cabezaEnManoCuello=false;var nodo=cabezaAccesoria.GetComponent<NodoFisicoVR>();
        if(paso==7&&!cabezaLiberadaCuello){nodo.RegresarAPosicionSegura();progresoTraccionCuello=0;AplicarResistenciaCuello("La cabeza ofrece resistencia · vuelve a sujetar y tira despacio");}
        else if(paso==8){nodo.GuardarEnCampo();ActualizarEstado("Cabeza en la mano · apunta a la bandeja y pulsa gatillo");}
    }
    void ColocarCabezaEnBandeja()
    {
        var nodo=cabezaAccesoria.GetComponent<NodoFisicoVR>();nodo.GuardarEnCampo();cabezaAccesoria.SetParent(null,true);cabezaAccesoria.position=bandejaCuello.position+Vector3.up*.12f;cabezaAccesoria.rotation=bandejaCuello.rotation;cabezaEnManoCuello=false;
    }
    void AccionAsistidaCuelloPC()
    {
        if(!modoPC)return;
        if(paso==4&&bisturiTomadoCuello)
        {
            // En PC el corte asistido también exige completar los tres tramos en orden.
            if(!gatilloMantenido){ActualizarEstado("Mantén pulsado el botón derecho y pulsa Espacio para cortar el tramo "+(tramoCorteCuello+1)+"/3");return;}
            progresoCorteCuello+=.0185f;
            if(progresoCorteCuello>=.055f)
            {
                tramosGuiaCuello[tramoCorteCuello].GetComponent<Renderer>().material.color=new Color(.18f,.76f,.56f);
                tramoCorteCuello++;progresoCorteCuello=0f;
                if(tramoCorteCuello>=3){AvanzarNivelCinco("Incisión completa en 3 tramos · toma la pinza con grip derecho");return;}
                ActualizarEstado("Tramo "+tramoCorteCuello+"/3 abierto · corta ahora el tramo "+(tramoCorteCuello+1)+"/3");
            }
            else ActualizarEstado("Tramo "+(tramoCorteCuello+1)+"/3 · corte al "+Mathf.RoundToInt(progresoCorteCuello/.055f*100)+"% · mantén botón derecho y pulsa Espacio");
            return;
        }
        if(paso==7&&agarreIzquierdoCuello&&cabezaEnManoCuello){progresoTraccionCuello+=.06f;cabezaAccesoria.position+=Vector3.up*.06f;if(progresoTraccionCuello>=.24f){cabezaLiberadaCuello=true;cabezaAccesoria.SetParent(null,true);AvanzarNivelCinco("Cabeza liberada · llévala a la bandeja");}return;}
        Interactuar(false);
    }
    string ControlGatilloCuello(){return modoPC?"botón izquierdo":"gatillo";}
    string ControlAgarreDerechoCuello(){return modoPC?"E":"grip derecho";}
    string ControlAgarreIzquierdoCuello(){return modoPC?"Q":"grip izquierdo";}
    string InstruccionFaseCuello()
    {
        switch(paso)
        {
            case 0:return "Apunta a la alarma y pulsa "+ControlGatilloCuello();
            case 1:return "Apunta al monitor y pulsa "+ControlGatilloCuello();
            case 2:return "Mantén "+ControlAgarreIzquierdoCuello()+" en el punto azul";
            case 3:return "Apunta al bisturí y usa "+ControlAgarreDerechoCuello();
            case 4:return modoPC?"Mantén botón derecho y pulsa Espacio sobre cada tramo (1/3 → 3/3)":"Mantén el gatillo y recorre despacio el tramo naranja actual";
            case 5:return "Apunta a la pinza y usa "+ControlAgarreDerechoCuello();
            case 6:return modoPC?"Mantén botón derecho quieto sobre cada unión hasta seccionarla":"Mantén el gatillo quieto sobre cada unión hasta seccionarla";
            case 7:return modoPC?"Sujeta con Q y pulsa Espacio despacio para extraer":"Sujeta con grip izquierdo y tira hacia arriba lentamente";
            case 8:return "Sujeta la cabeza, apunta a la bandeja y pulsa "+ControlGatilloCuello();
            case 9:return "Toma el apósito y mantén "+ControlGatilloCuello()+" sobre el cuello";
            case 10:return "Apunta al monitor y pulsa "+ControlGatilloCuello();
            default:return "Procedimiento completado";
        }
    }
    void InteractuarNivelCinco(bool visor)
    {
        if(!cabezaAccesoria)return;
        if(paso==4)return;
        Transform origen=visor&&manoDerecha?manoDerecha:camara;if(!origen)return;
        Ray rayoObjetivo;var cam=camara?camara.GetComponent<Camera>():null;
        if(!visor&&modoPC&&cam)rayoObjetivo=cam.ScreenPointToRay(Input.mousePosition);
        else rayoObjetivo=new Ray(origen.position+origen.forward*.06f,origen.forward);
        var impactos=Physics.RaycastAll(rayoObjetivo,4.5f,~0,QueryTriggerInteraction.Collide);System.Array.Sort(impactos,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var impacto in impactos)
        {
            var accion=impacto.collider.GetComponentInParent<AccionQuirurgica>();if(!accion)continue;
            ProcesarAccionCuello(accion.tipo);return;
        }
        if(paso==7)ActualizarEstado("La cabeza se resiste · apunta a la base y aplica tracción lenta");
    }
    void ProcesarAccionCuello(string tipo)
    {
        if(paso>=11){ActualizarEstado("Procedimiento completado · práctica terminada");return;}
        if(paso==0&&tipo=="alarma"){AvanzarNivelCinco("Alarma atendida · revisa los signos vitales");return;}
        if(paso==1&&tipo=="monitor"){AvanzarNivelCinco("Monitor revisado · estabiliza la cabeza antes de trabajar");return;}
        if(paso==6&&tipo.StartsWith("union_cuello_"))
        {
            if(!pinzaTomadaCuello){ActualizarEstado("Necesitas la pinza de disección en la mano derecha");return;}
            if(!gatilloMantenido){ActualizarEstado("Mantén el gatillo sobre la unión para seccionarla");return;}
            int indice=tipo["union_cuello_".Length]-'0';
            if(indice!=adherenciaActual){adherenciaActual=0;progresoUnionCuello=0f;AplicarResistenciaCuello("La unión se resiste · empieza otra vez por la unión 1 (izquierda)");return;}
            ActualizarEstado("Unión "+(indice+1)+"/3 · mantén el gatillo quieto hasta seccionarla");
            return;
        }
        if(paso==8&&tipo=="bandeja_cuello"&&cabezaLiberadaCuello&&cabezaEnManoCuello){ColocarCabezaEnBandeja();AvanzarNivelCinco("Pieza asegurada · toma el apósito con grip y presiónalo en su sitio");return;}
        if(paso==9&&tipo=="zona_vendaje"&&gasaTomadaCuello){ActualizarEstado("Mantén el gatillo sobre la zona para fijar el apósito");return;}
        // Al completar se refresca el panel en el mismo acto, igual que hace
        // AvanzarNivelCinco: si no, la línea se quedaría un frame en "10/10".
        if(paso==10&&tipo=="monitor"){paso=11;ActualizarPanelFasesCuello();ActualizarEstado("FASE 10/10 · Paciente estable · procedimiento completado");return;}
        if(tipo=="continuar"&&paso>=11)ActualizarEstado("Práctica del nivel 5 terminada");
        else AplicarResistenciaCuello("Esa acción aún no corresponde · fase " +NumeroFaseCuello()+"/10: "+NombreFaseCuello());
    }
    void AplicarResistenciaCuello(string mensaje)
    {
        estabilidadCuello=Mathf.Max(25f,estabilidadCuello-8f);
        if(paso==7&&!cabezaLiberadaCuello&&cabezaAccesoria){progresoTraccionCuello=0f;cabezaAccesoria.position=cabezaPosicionInicialCuello;}
        ActualizarEstado(mensaje+" · estabilidad "+Mathf.RoundToInt(estabilidadCuello)+"%");
    }
    void AvanzarNivelCinco(string mensaje)
    {
        paso++;adherenciaActual=0;progresoCorteCuello=0f;progresoTraccionCuello=0f;tiempoCierreCuello=0f;
        tramoCorteCuello=0;progresoUnionCuello=0f;unionApuntadaPrevio=-1;siguiendoCorteCuello=false;
        ActualizarColoresTramosCuello();
        ActualizarPanelFasesCuello();
        ActualizarEstado("FASE "+NumeroFaseCuello()+"/10 · "+InstruccionFaseCuello());
    }
    // Número de fase que ve el jugador. El panel agrupa alarma y monitor en la
    // FASE 1, así que a partir de ahí el número es el propio paso.
    int NumeroFaseCuello(){return paso<=1?1:Mathf.Min(paso,10);}
    string NombreFaseCuello()
    {
        switch(paso){case 0:return "Desactiva la alarma";case 1:return "Revisa el monitor";case 2:return "Estabiliza la cabeza";case 3:return "Toma el bisturí";case 4:return "Corta por la guía";case 5:return "Toma la pinza";case 6:return "Libera las uniones";case 7:return "Extrae lentamente";case 8:return "Deposita en bandeja";case 9:return "Coloca el apósito";default:return "Revisa el monitor final";}
    }
    // Colorea los tres tramos según el avance: pendiente, en curso (con relleno de
    // progreso) y terminado. Fuera de la fase 4 todos quedan verdes.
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
    float ResistenciaCuello(){return .35f+tramoCorteCuello*.3f;}
    // El tejido se cierra si el bisturí se para: sin esto se podía cortar a ratos.
    void CerrarHeridaCuello(float dt)
    {
        if(dt<=0f||progresoCorteCuello<=0f)return;
        progresoCorteCuello=Mathf.Max(0f,progresoCorteCuello-dt*(.012f+ResistenciaCuello()*.022f));
    }
    // Segundos que tarda la cabeza en dar el próximo espasmo.
    void ReiniciarEspasmoCuello(){tiempoSiguienteEspasmoCuello=Mathf.Lerp(4.6f,2.1f,Mathf.Clamp01(ResistenciaCuello()));}
    // Mueve la línea de incisión y la cabeza a partir de sus posiciones de reposo.
    void AplicarTemblorGuiaCuello(Vector3 d)
    {
        guiaDesplazadaCuello=d.sqrMagnitude>0f;
        if(guiaIncisionCuello)guiaIncisionCuello.position=posicionBaseGuiaCuello+d;
        if(cabezaAccesoria)cabezaAccesoria.position=cabezaPosicionInicialCuello+d;
        if(tramosGuiaCuello!=null)for(int i=0;i<tramosGuiaCuello.Length;i++)if(tramosGuiaCuello[i])tramosGuiaCuello[i].position=posicionBaseTramosCuello[i]+d;
    }
    // Espasmo: la cabeza no quiere que la corten. Arranca el progreso del tramo
    // y tembla la línea el tiempo justo para que tengas que volver a seguirla.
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
    void ActualizarProcedimientoCuello()
    {
        ActualizarPanelFasesCuello();
        ActualizarColoresTramosCuello();
        // La línea solo tiembla durante un espasmo de la fase 4: al salir de esa
        // fase, o al calmarse la cabeza, vuelve a su posición de reposo.
        if(guiaDesplazadaCuello&&(paso!=4||sacudidaCuello<=0f))AplicarTemblorGuiaCuello(Vector3.zero);
        // Las uniones de tejido solo existen en la fase 6: mientras tanto tapan los
        // tramos ya cortados y se pueden apuntar por error con la pinza.
        if(zonasAdherenciaCuello!=null)foreach(var u in zonasAdherenciaCuello)
        {
            if(!u)continue;bool activa=paso==6;
            if(u.gameObject.activeSelf==activa)continue;
            u.gameObject.SetActive(activa);
            if(activa){var r=u.GetComponent<Renderer>();if(r)r.material.color=new Color(.96f,.68f,.18f);}
        }
        if(paso==2&&estabilizandoCuello&&agarreIzquierdoCuello){tiempoEstabilizacionCuello+=Time.deltaTime;if(tiempoEstabilizacionCuello>=1.6f){estabilizandoCuello=false;AvanzarNivelCinco("Cabeza estabilizada · toma el bisturí con grip derecho");}}
        if(paso==4&&bisturiTomadoCuello&&gatilloMantenido&&bisturiCuello)
        {
            Vector3 punta=bisturiCuello.position+bisturiCuello.forward*.11f;
            // El tramo actual solo avanza si la punta entra por su lado y avanza lento
            // en la dirección correcta: movimientos bruscos o al revés castigan el corte.
            Transform tramo=tramosGuiaCuello[tramoCorteCuello];if(!tramo)return;
            Vector3 localTramo=tramo.InverseTransformPoint(punta);
            bool dentroTramo=Mathf.Abs(localTramo.x)<.7f&&Mathf.Abs(localTramo.y)<.9f&&Mathf.Abs(localTramo.z)<1.2f;
            if(!dentroTramo){if(siguiendoCorteCuello){siguiendoCorteCuello=false;progresoCorteCuello=0f;AplicarResistenciaCuello("Saliste del tramo "+(tramoCorteCuello+1)+"/3 · empieza ese tramo otra vez");}return;}
            if(!siguiendoCorteCuello){ultimaPuntaCorteCuello=punta;siguiendoCorteCuello=true;return;}
            float delta=Vector3.Distance(punta,ultimaPuntaCorteCuello);
            if(delta<.002f)return;
            float avance=Vector3.Dot(punta-ultimaPuntaCorteCuello,-tramo.right);
            if(delta>.03f||avance<-.005f)
            {
                progresoCorteCuello=Mathf.Max(0,progresoCorteCuello-.06f);estabilidadCuello=Mathf.Max(25,estabilidadCuello-2f);
                siguiendoCorteCuello=false;ultimaPuntaCorteCuello=punta;
                ActualizarEstado(delta>.03f?"Movimiento brusco · repite el tramo "+(tramoCorteCuello+1)+"/3 con suavidad · estabilidad "+Mathf.RoundToInt(estabilidadCuello)+"%":"Cortas al revés · ve de izquierda a derecha en el tramo "+(tramoCorteCuello+1)+"/3");
                return;
            }
            progresoCorteCuello+=avance;ultimaPuntaCorteCuello=punta;
            if(progresoCorteCuello>=.055f)
            {
                tramo.GetComponent<Renderer>().material.color=new Color(.18f,.76f,.56f);
                tramoCorteCuello++;progresoCorteCuello=0f;siguiendoCorteCuello=false;ReiniciarEspasmoCuello();
                if(tramoCorteCuello>=3){AvanzarNivelCinco("Incisión completa en 3 tramos · toma la pinza con grip derecho");return;}
                ActualizarEstado("Tramo "+tramoCorteCuello+"/3 abierto · corta ahora el tramo "+(tramoCorteCuello+1)+"/3 de izquierda a derecha");
            }
            else ActualizarEstado("Tramo "+(tramoCorteCuello+1)+"/3 · corte al "+Mathf.RoundToInt(progresoCorteCuello/.055f*100)+"% · sigue la línea con suavidad");
        }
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
        if(paso==7&&cabezaEnManoCuello&&!cabezaLiberadaCuello){float avance=cabezaAccesoria.position.y-inicioAgarreCabezaCuello.y;if(avance-progresoTraccionCuello>.075f){AplicarResistenciaCuello("Tirón brusco · suelta y vuelve a intentarlo con suavidad");SoltarAgarreIzquierdoCuello();}else if(avance>progresoTraccionCuello)progresoTraccionCuello=avance;if(progresoTraccionCuello>.24f){cabezaLiberadaCuello=true;cabezaAccesoria.SetParent(null,true);AvanzarNivelCinco("Cabeza liberada · llévala a la bandeja");}}
        if(paso==9&&gasaTomadaCuello&&gatilloMantenido){Transform mano=modoPC?camara:manoDerecha;if(mano){Ray r=new Ray(mano.position,mano.forward);if(Physics.Raycast(r,out RaycastHit h,1.5f)&&h.collider.GetComponentInParent<AccionQuirurgica>()?.tipo=="zona_vendaje")tiempoCierreCuello+=Time.deltaTime;else tiempoCierreCuello=Mathf.Max(0,tiempoCierreCuello-Time.deltaTime);}if(tiempoCierreCuello>1.4f){vendajeCuello.gameObject.SetActive(true);AvanzarNivelCinco("Apósitos fijados · revisa el monitor final");}}
        // Fase 6: cada unión necesita mantenerse el gatillo encima un rato; soltarlo o
        // apuntar a otra unión reinicia el progreso de esa unión.
        if(paso==6&&pinzaTomadaCuello&&gatilloMantenido)
        {
            Transform origen=modoPC?camara:manoDerecha;
            Ray r=modoPC&&camara?camara.GetComponent<Camera>().ScreenPointToRay(Input.mousePosition):new Ray(origen.position,origen.forward);
            var hits=Physics.RaycastAll(r,4.5f,~0,QueryTriggerInteraction.Collide);
            System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            Transform unionApuntada=null;
            foreach(var h in hits){var a=h.collider.GetComponentInParent<AccionQuirurgica>();if(a&&a.tipo.StartsWith("union_cuello_")){unionApuntada=a.transform;break;}}
            int indiceActual=-1;
            if(unionApuntada){var acc=unionApuntada.GetComponent<AccionQuirurgica>();if(acc&&acc.tipo.Length>"union_cuello_".Length)indiceActual=acc.tipo["union_cuello_".Length]-'0';}
            if(indiceActual<0){progresoUnionCuello=Mathf.Max(0,progresoUnionCuello-Time.deltaTime*2f);}
            else if(indiceActual!=adherenciaActual){if(indiceActual!=unionApuntadaPrevio){unionApuntadaPrevio=indiceActual;AplicarResistenciaCuello("Unión fuera de orden · corta primero la unión "+(adherenciaActual+1));}progresoUnionCuello=0f;}
            else
            {
                unionApuntadaPrevio=indiceActual;progresoUnionCuello+=Time.deltaTime;
                var render=unionApuntada.GetComponent<Renderer>();
                if(render)render.material.color=Color.Lerp(new Color(.96f,.68f,.18f),new Color(.18f,.76f,.56f),Mathf.Clamp01(progresoUnionCuello/.9f));
                if(progresoUnionCuello>=.9f)
                {
                    if(render)render.material.color=new Color(.18f,.76f,.56f);
                    adherenciaActual++;progresoUnionCuello=0f;
                    if(adherenciaActual>=3){AvanzarNivelCinco("Uniones liberadas · sujeta la cabeza con el grip izquierdo y tira despacio");return;}
                    ActualizarEstado("Unión liberada "+adherenciaActual+"/3 · mantén el gatillo sobre la unión "+(adherenciaActual+1));
                }
                else ActualizarEstado("Separando unión "+(indiceActual+1)+"/3 · "+Mathf.RoundToInt(progresoUnionCuello/.9f*100)+"% · no sueltes el gatillo");
            }
        }
        else if(paso==6)progresoUnionCuello=0f;
        if(estado&&paso<11)estado.color=estabilidadCuello<50f?new Color(1f,.62f,.18f):new Color(.35f,1f,.78f);
    }
    // Mueve físicamente la mano derecha del modo PC.
    void FixedUpdate()
    {
        if (esNivelDos) ActualizarTransporteNivelDos();
        if((esUrgencias||esNivelCinco)&&manoDerecha&&manoDerecha.gameObject.activeInHierarchy){var rb=manoDerecha.GetComponent<Rigidbody>();if(rb){rb.MovePosition(posicionMandoDerecho);rb.MoveRotation(rotacionMandoDerecho);}}
        if(esNivelCinco&&manoIzquierda&&manoIzquierda.gameObject.activeInHierarchy){var rb=manoIzquierda.GetComponent<Rigidbody>();if(rb){rb.MovePosition(posicionMandoIzquierdo);rb.MoveRotation(rotacionMandoIzquierdo);}}
    }
    // Mantiene la cabeza y el jugador dentro de los límites de la habitación.
    void LateUpdate()
    {
        if(esNivelDos||!jugador||!camara)return;
        Vector3 c=camara.position;Vector3 permitida=new Vector3(Mathf.Clamp(c.x,-3.62f,3.62f),c.y,Mathf.Clamp(c.z,-3.62f,3.62f));
        Vector3 correccion=permitida-c;if(correccion.sqrMagnitude>.000001f)jugador.position+=correccion;
    }
    // Sincroniza una mano con el dispositivo XR correspondiente.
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
    bool ObtenerPoseDeQuest(XRNode nodo,out Vector3 posicion,out Quaternion rotacion)
    {
        posicion=Vector3.zero;rotacion=Quaternion.identity;
        var controlador=nodo==XRNode.LeftHand?OVRInput.Controller.LTouch:OVRInput.Controller.RTouch;
        if((OVRInput.GetConnectedControllers()&controlador)==0)return false;
        if(!OVRInput.GetControllerPositionTracked(controlador)||!OVRInput.GetControllerOrientationTracked(controlador))return false;
        posicion=OVRInput.GetLocalControllerPosition(controlador);rotacion=OVRInput.GetLocalControllerRotation(controlador);
        return posicion.sqrMagnitude>=.0025f;
    }
    void LeerControlesVisor()
    {
        bool botonTrigger=false,botonGrip=false;float valorTrigger=0,valorGrip=0;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid && (!esNivelDos || !modoPC))
        {
            d.TryGetFeatureValue(CommonUsages.triggerButton,out bool b);d.TryGetFeatureValue(CommonUsages.trigger,out float t);
            d.TryGetFeatureValue(CommonUsages.gripButton,out bool g);d.TryGetFeatureValue(CommonUsages.grip,out float gv);
            botonTrigger|=b;valorTrigger=Mathf.Max(valorTrigger,t);botonGrip|=g;valorGrip=Mathf.Max(valorGrip,gv);
        }
        botonTrigger|=OVRInput.Get(OVRInput.RawButton.RIndexTrigger);valorTrigger=Mathf.Max(valorTrigger,OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger));
        botonGrip|=OVRInput.Get(OVRInput.RawButton.RHandTrigger);valorGrip=Mathf.Max(valorGrip,OVRInput.Get(OVRInput.RawAxis1D.RHandTrigger));
        gatilloMantenido=botonTrigger||valorTrigger>.35f;agarreDerecho=botonGrip||valorGrip>.35f;
        if(gatilloMantenido&&!gatilloAnterior)
        {
            bool intentaTomar=esNivelCinco&&!HerramientaCuelloTomada()&&ApuntaHerramientaCuello();
            if(intentaTomar)AlternarHerramientaCuello();else Interactuar(true);
        }
        if(esNivelCinco&&agarreDerecho&&!agarreAnterior)AlternarHerramientaCuello();
        if(esUrgencias&&agarreDerecho&&!agarreAnterior)IntentarTomarEquipo();
        if(esUrgencias&&!agarreDerecho&&agarreAnterior&&!Application.isEditor)SoltarEquipo();
        gatilloAnterior=gatilloMantenido;agarreAnterior=agarreDerecho;

        bool gripIzquierdo=false;float valorGripIzquierdo=0;Vector2 ejeIzquierdo=Vector2.zero;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.LeftHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
        {
            d.TryGetFeatureValue(CommonUsages.gripButton,out bool g);d.TryGetFeatureValue(CommonUsages.grip,out float gv);
            d.TryGetFeatureValue(CommonUsages.primary2DAxis,out ejeIzquierdo);gripIzquierdo|=g;valorGripIzquierdo=Mathf.Max(valorGripIzquierdo,gv);
        }
        gripIzquierdo|=OVRInput.Get(OVRInput.RawButton.LHandTrigger);valorGripIzquierdo=Mathf.Max(valorGripIzquierdo,OVRInput.Get(OVRInput.RawAxis1D.LHandTrigger));
        agarreIzquierdoCuello=esNivelCinco&&(gripIzquierdo||valorGripIzquierdo>.35f);
        if(ejeIzquierdo.sqrMagnitude>.01f)
        {
            if(esNivelDos)ejeNivelDos=ejeIzquierdo;
            else Mover(ejeIzquierdo);
        }
        if(esNivelCinco&&agarreIzquierdoCuello&&!agarreAnteriorIzquierdoCuello)IniciarAgarreIzquierdoCuello();
        if(esNivelCinco&&!agarreIzquierdoCuello&&agarreAnteriorIzquierdoCuello)SoltarAgarreIzquierdoCuello();
        if(esNivelCinco)agarreAnteriorIzquierdoCuello=agarreIzquierdoCuello;
        if(esNivelDos&&modoPC){gatilloAnterior=false;agarreAnterior=false;return;}
        Vector2 giro=OVRInput.Get(OVRInput.RawAxis2D.RThumbstick);if(giro.sqrMagnitude<.01f){dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.primary2DAxis,out giro))break;}
        if(esNivelDos)giroNivelDos=giro.x;
        else {pausaGiro-=Time.deltaTime;bool gira=Mathf.Abs(giro.x)>.72f;if(gira&&!giroAnterior&&pausaGiro<=0){jugador.Rotate(0,giro.x>0?30:-30,0);pausaGiro=.25f;}giroAnterior=gira;}
    }
    bool HerramientaCuelloTomada(){return paso==3||paso==4?bisturiTomadoCuello:paso==5||paso==6?pinzaTomadaCuello:paso==9&&gasaTomadaCuello;}
    bool ApuntaHerramientaCuello()
    {
        var a=BuscarAccionCuello(false);return a&&(((paso==3||paso==4)&&a.tipo=="bisturi_cuello")||((paso==5||paso==6)&&a.tipo=="pinza_cuello")||(paso==9&&a.tipo=="gasa_cuello"));
    }

    // Desplaza al jugador en relación con la orientación de la cámara.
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
        if(!controladorJugador)jugador.position=new Vector3(Mathf.Clamp(jugador.position.x,-3.25f,3.25f),0,Mathf.Clamp(jugador.position.z,-3.25f,3.25f));
    }
    // Decide si el botón de interacción debe tomar, soltar o usar un objetivo.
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

    void MontarPanelesNivelDos()
    {
        var pared = BuscarRenderer("Pared_del_fondo");
        var puerta = BuscarRenderer("Puerta_de_salida");
        if (!pared) return;
        MontarEnPared(BuscarRenderer("Panel_de_titulo"), pared.bounds.min.z);
        MontarEnPared(BuscarRenderer("Panel_para_continuar"), puerta ? puerta.bounds.min.z : pared.bounds.min.z);
        MontarEnPared(luzAlerta ? luzAlerta.GetComponent<Renderer>() : null, pared.bounds.min.z);
    }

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

    static Renderer BuscarRenderer(string nombre)
    {
        var objeto = GameObject.Find(nombre);
        return objeto ? objeto.GetComponent<Renderer>() : null;
    }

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

    static void ApoyarEnAltura(Transform objeto, float altura)
    {
        if (LimitesVisibles(objeto, out Bounds limites))
            objeto.position += Vector3.up * (altura - limites.min.y);
    }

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
    void FijarEquipoEnMesa(Transform equipo){var nodo=equipo?equipo.GetComponent<NodoFisicoVR>():null;if(nodo)nodo.RegresarAPosicionSegura();}
    // Busca el primer objeto etiquetado con el tipo indicado.
    Transform BuscarObjetivo(string tipo)
    {
        foreach(var accion in FindObjectsOfType<AccionQuirurgica>())if(accion.gameObject.scene.IsValid()&&accion.tipo==tipo)return accion.transform;
        return null;
    }
    // Oculta copias antiguas de un objeto cuando se creó una versión corregida.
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
    void PrepararMano(Transform mano)
    {
        if(!mano)return;var rb=mano.GetComponent<Rigidbody>();if(!rb)rb=mano.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        posicionMandoDerecho = mano.position;
        rotacionMandoDerecho = mano.rotation;
        var zona=mano.GetComponent<SphereCollider>();if(!zona)zona=mano.gameObject.AddComponent<SphereCollider>();zona.radius=.055f;zona.isTrigger=true;
    }
    // Configura la física básica de un equipo agarrable.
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
        if(!equipo.GetComponent<NodoFisicoVR>())equipo.gameObject.AddComponent<NodoFisicoVR>();
    }
    // Crea una zona visible que también puede ser detectada por el rayo.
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
    // Intenta tomar el tanque o desfibrilador mediante el apuntado XR.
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
                !Physics.Raycast(posicionMandoDerecho + direccion * .07f, direccion, out RaycastHit impacto,
                    1.35f, ~0, QueryTriggerInteraction.Ignore) || impacto.collider.attachedRigidbody != nodoObjetivo.cuerpo)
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

    bool AgarrarEquipo(NodoFisicoVR nodo, Rigidbody mano)
    {
        if (!esNivelDos) return nodo.Agarrar(mano);
        PrepararTransporteNivelDos(nodo);
        return true;
    }
    // Suelta el equipo y lo devuelve a su posición segura.
    void SoltarEquipo()
    {
        if (esNivelDos && objetoAgarrado)
        {
            LiberarTransporteNivelDos();
            objetoAgarrado = null;
            ActualizarEstado("Equipo soltado · puedes volver a tomarlo");
            return;
        }
        if(!objetoAgarrado)return;var nodo=objetoAgarrado.GetComponent<NodoFisicoVR>();if(nodo)nodo.RegresarAPosicionSegura();objetoAgarrado=null;ActualizarEstado("Equipo devuelto a su posición inicial");
    }
    // Procesa las interacciones avanzadas del Nivel 2 mediante rayo y gatillo.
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
    bool RayoDeControl(Transform origen,float distancia,out RaycastHit golpe)
    {
        golpe=default(RaycastHit);if(!origen)return false;return Physics.Raycast(origen.position+origen.forward*.07f,origen.forward,out golpe,distancia,~0,QueryTriggerInteraction.Collide);
    }
    // Comprueba acciones continuas, como mantener el desfibrilador en la zona correcta.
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
    string NombrePasoUrgencias(){return paso==0?"revisa signos vitales":paso==1?"conecta el oxígeno":paso==2?"ajusta el flujo":paso==3?"coloca los electrodos":paso==4?"aplica el desfibrilador":paso==5?"confirma el ritmo":paso==6?"revisa pulso y respiración":paso==7?"comprueba la respuesta":paso==8?"revisa el monitor final":paso==9?"verifica el oxígeno":paso==10?"asegura la camilla":"rescate completo";}
    // Devuelve el nombre del objetivo actual a partir del arreglo de secuencia.
    string NombrePasoActual(){if(secuencia==null||paso>=secuencia.Length)return "todos los objetivos";return secuencia[paso].Replace('_',' ');}
    // Cambia el texto de estado mostrado al jugador.
    void ActualizarEstado(string s)
    {
        if(!estado)return;
        // En el nivel 5 la burbuja parte los textos largos en dos líneas y ajusta su
        // fondo al tamaño real: así se lee de un vistazo en el visor.
        if(esNivelCinco&&fondoBurbujaCuello){estado.text=PartirTextoCuello(s);AjustarBurbujaCuello();}
        else estado.text=s;
    }
}







