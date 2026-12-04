using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using System.Collections.Generic;

//Recorrido, interacciones por rayo y secuencia de objetivos para los niveles
public class ControlNivelVR : MonoBehaviour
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
    Vector3 posicionMandoDerecho, posicionMandoIzquierdo;
    Quaternion rotacionMandoDerecho, rotacionMandoIzquierdo;
    bool manoIzquierdaRastreada, manoDerechaRastreada;
    bool modoPC, agarreIzquierdoCuello, agarreAnteriorIzquierdoCuello, siguiendoCorteCuello;
    Transform cabezaAccesoria, guiaIncisionCuello, zonaEstabilizacionCuello, zonaCierreCuello, bandejaCuello, bisturiCuello, pinzaCuello, gasaCuello, vendajeCuello, mesaHerramientasCuello;
    Transform[] zonasAdherenciaCuello=new Transform[3];
    bool bisturiTomadoCuello, pinzaTomadaCuello, gasaTomadaCuello, cabezaLiberadaCuello, cabezaEnManoCuello, estabilizandoCuello;
    int adherenciaActual;
    float estabilidadCuello=100f, progresoTraccionCuello, progresoCorteCuello, tiempoEstabilizacionCuello, tiempoCierreCuello;
    Vector3 cabezaPosicionInicialCuello, ultimaPuntaCorteCuello, inicioAgarreCabezaCuello;

    // Inicializa el nivel, detecta si la escena es de urgencias y prepara la presentación.
    void Start()
    {
        if(pechoPaciente) escalaPaciente=pechoPaciente.localScale;
        if(trazoMonitor) posicionTrazo=trazoMonitor.localPosition;
        esUrgencias=secuencia!=null&&secuencia.Length>=8&&secuencia[0]=="monitor"&&secuencia[1]=="oxigeno";
        esNivelCinco=SceneManager.GetActiveScene().name=="Nivel_5_Estabilizacion";
        if(esUrgencias)PrepararUrgencias();
        if(SceneManager.GetActiveScene().name=="Nivel_2_Urgencias"&&!FindObjectOfType<EstiloVisualQuest>())gameObject.AddComponent<EstiloVisualQuest>();
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);bool manoDerechaRastreada=dispositivos.Count>0;dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.LeftHand,dispositivos);bool manoIzquierdaRastreada=dispositivos.Count>0;modoPC=Application.platform!=RuntimePlatform.Android&&!manoIzquierdaRastreada&&!manoDerechaRastreada;
        ConfigurarPresentacion();
        if(esNivelCinco)PrepararNivelCinco();
        if(esUrgencias){ActualizarEstado("FASE 1/9 · Revisa el monitor");ActualizarMarcador();}
        else if(!esNivelCinco)ActualizarEstado("Objetivo 1: "+NombrePasoActual());
    }
    // Bucle principal: animaciones, entrada, movimiento, interacción y marcador.
    void Update()
    {
        tiempo+=Time.deltaTime;
        if(pechoPaciente) pechoPaciente.localScale=escalaPaciente+new Vector3(0,0,Mathf.Sin(tiempo*1.15f)*.025f);
        if(trazoMonitor) trazoMonitor.localPosition=posicionTrazo+new Vector3(Mathf.PingPong(tiempo*.85f,.24f)-.12f,0,0);
        if(lampara) lampara.localRotation=Quaternion.Euler(0,0,Mathf.Sin(tiempo*.28f)*.7f);
        if(luzAlerta) luzAlerta.localScale=Vector3.one*(.38f+Mathf.PingPong(tiempo*1.8f,.08f));
        if(esUrgencias)ActualizarRetoUrgencias();
        ActualizarMano(XRNode.LeftHand,manoIzquierda);ActualizarMano(XRNode.RightHand,manoDerecha);
        if(esNivelCinco)modoPC=Application.platform!=RuntimePlatform.Android&&!manoIzquierdaRastreada&&!manoDerechaRastreada;
        if(modoPC)ActualizarManosPC();
        if(rayo&&manoDerecha){rayo.SetPosition(0,manoDerecha.position);rayo.SetPosition(1,manoDerecha.position+manoDerecha.forward*4f);}
        LeerControlesVisor();
        if((esUrgencias||esNivelCinco)&&modoPC)LeerControlesPC();
        if(esNivelCinco)ActualizarProcedimientoCuello();
        if(Input.GetMouseButtonDown(0))Interactuar(false);
        if(Input.GetKeyDown(KeyCode.Space)){if(esNivelCinco&&modoPC)AccionAsistidaCuelloPC();else Interactuar(false);}
        if(Input.GetKey(KeyCode.W)) Mover(Vector2.up); if(Input.GetKey(KeyCode.S)) Mover(Vector2.down);
        if(Input.GetKey(KeyCode.A)) Mover(Vector2.left); if(Input.GetKey(KeyCode.D)) Mover(Vector2.right);
        if(Input.GetKeyDown(KeyCode.LeftArrow)) jugador.Rotate(0,-30,0);
        if(Input.GetKeyDown(KeyCode.RightArrow)) jugador.Rotate(0,30,0);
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
        if(estado){estado.characterSize=esNivelCinco?.0055f:.007f;estado.fontSize=esNivelCinco?58:62;estado.fontStyle=FontStyle.Bold;estado.color=new Color(.35f,1f,.78f);if(esNivelCinco&&camara)estado.transform.rotation=Quaternion.LookRotation(camara.position-estado.transform.position,Vector3.up);else estado.transform.rotation=Quaternion.identity;}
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
        CrearTextoPanelUrgencias("Titulo_fases_urgencias",p,new Vector3(0,.35f,-.56f),"NIVEL 2 · Papi",.0135f,72,TextAnchor.MiddleCenter,Color.white);
        CrearTextoPanelUrgencias("Fases_urgencias_1_a_6",p,new Vector3(-.255f,.16f,-.56f),"FASE 1  Revisar los signos del papi\nFASE 2  Conectar el oxígeno\nFASE 3  Ajustar el flujo\nFASE 4  Colocar los electrodos\nFASE 5  Aplicar el desfibrilador\nFASE 6  Confirmar el ritmo",.0095f,62,TextAnchor.UpperCenter,Color.white);
        CrearTextoPanelUrgencias("Fases_urgencias_7_a_11",p,new Vector3(.255f,.16f,-.56f),"FASE 7  Revisar pulso y respiración\nFASE 8  Comprobar la respuesta\nFASE 9  Revisar el monitor final\nFASE 10  Verificar el oxígeno\nFASE 11  Asegurar la camilla",.0095f,62,TextAnchor.UpperCenter,Color.white);
        if(estado)estado.gameObject.SetActive(false);
        estado=CrearTextoPanelUrgencias("Estado_urgencias",p,new Vector3(0,-.34f,-.56f),"FASE ACTUAL: 1/11 · Revisa el monitor",.0085f,62,TextAnchor.MiddleCenter,new Color(.2f,1f,.95f));
    }
    // Crea un TextMesh orientado correctamente dentro del panel de instrucciones.
    TextMesh CrearTextoPanelUrgencias(string nombre,Transform panel,Vector3 posicion,string contenido,float tamano,int fuente,TextAnchor ancla,Color color)
    {
        var objeto=new GameObject(nombre);objeto.transform.SetPositionAndRotation(panel.TransformPoint(posicion),panel.rotation);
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
            CrearMandoVisual(mano.transform);
        }
    }

    // Construye la forma visual simplificada del mando para pruebas en PC.
    void CrearMandoVisual(Transform mano)
    {
        var disco=GameObject.CreatePrimitive(PrimitiveType.Cylinder);disco.name="Control_visual_nivel_1";disco.transform.SetParent(mano,false);disco.transform.localPosition=new Vector3(0,.02f,0);disco.transform.localRotation=Quaternion.Euler(90,0,0);disco.transform.localScale=new Vector3(.13f,.035f,.13f);AplicarColor(disco,new Color(.72f,.8f,.88f));
        var mango=GameObject.CreatePrimitive(PrimitiveType.Capsule);mango.name="Mango_control_visual";mango.transform.SetParent(mano,false);mango.transform.localPosition=new Vector3(0,-.13f,0);mango.transform.localScale=new Vector3(.065f,.16f,.065f);AplicarColor(mango,new Color(.025f,.035f,.045f));
        var boton=GameObject.CreatePrimitive(PrimitiveType.Cube);boton.name="Boton_rojo_control_visual";boton.transform.SetParent(mano,false);boton.transform.localPosition=new Vector3(0,.035f,-.065f);boton.transform.localScale=new Vector3(.055f,.025f,.045f);AplicarColor(boton,new Color(.55f,.015f,.02f));
        foreach(var c in mano.GetComponentsInChildren<Collider>(true))if(c.gameObject!=mano.gameObject)Destroy(c);
    }
    // Aplica un material simple al modelo visual del mando.
    void AplicarColor(GameObject objeto,Color color){var r=objeto.GetComponent<Renderer>();if(r){var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Universal Render Pipeline/Lit");r.material=new Material(shader);r.material.color=color;}}

    // Lee las teclas configuradas para las pruebas de escritorio.
    void LeerControlesPC()
    {
        if(esNivelCinco){LeerControlesNivelCincoPC();return;}
        if(Input.GetKeyDown(KeyCode.T)||Input.GetKeyDown(KeyCode.Space))InteraccionDirecta();
        if(Input.GetKeyDown(KeyCode.R))SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if(Input.GetKeyDown(KeyCode.U)){if(objetoAgarrado)SoltarEquipo();else IntentarTomarEquipoDirecto();}
        if(Input.GetKeyDown(KeyCode.M))InteraccionDirecta();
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

    // Selecciona directamente el equipo que corresponde a la fase actual.
    void IntentarTomarEquipoDirecto(){if(paso==1&&tanqueOxigeno){TomarEquipoDirecto(tanqueOxigeno);return;}if(paso==4&&desfibrilador){TomarEquipoDirecto(desfibrilador);return;}ActualizarEstado("Ahora no necesitas agarrar un equipo");}
    // Comprueba la distancia y une el equipo a la mano derecha.
    void TomarEquipoDirecto(Transform equipo)
    {
        if(Vector3.Distance(equipo.position,camara.position)>3f){ActualizarEstado("Acércate al equipo");return;}
        var nodo=equipo.GetComponent<NodoFisicoVR>();var rb=manoDerecha?manoDerecha.GetComponent<Rigidbody>():null;
        if(nodo&&rb&&nodo.Agarrar(rb)){objetoAgarrado=equipo;ActualizarEstado("Equipo tomado · llévalo al marcador amarillo");}
    }

    // Mueve la esfera amarilla hacia el objetivo correspondiente a la fase actual.
    void ActualizarMarcador()
    {
        if(esNivelCinco){ActualizarMarcadorCuello();return;}
        if(!esUrgencias)return;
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
        if(!cabezaAccesoria){ActualizarEstado("No se encontró la cabeza objetivo del paciente");return;}
        cabezaPosicionInicialCuello=cabezaAccesoria.position;
        var cabezaAccion=cabezaAccesoria.GetComponent<AccionQuirurgica>();if(!cabezaAccion)cabezaAccion=cabezaAccesoria.gameObject.AddComponent<AccionQuirurgica>();cabezaAccion.tipo="cabeza_objetivo";
        if(!cabezaAccesoria.GetComponent<Rigidbody>()){var body=cabezaAccesoria.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;}
        if(!cabezaAccesoria.GetComponent<NodoFisicoVR>()){var nodo=cabezaAccesoria.gameObject.AddComponent<NodoFisicoVR>();nodo.completarColliders=false;}
        PrepararMano(manoIzquierda);PrepararMano(manoDerecha);
        var collider=cabezaAccesoria.GetComponent<Collider>();Bounds limites=collider?collider.bounds:new Bounds(cabezaAccesoria.position,new Vector3(.18f,.18f,.18f));
        Vector3 frente=camara?(camara.position-limites.center).normalized:-Vector3.forward;
        guiaIncisionCuello=CrearObjetivoCuello("Guia_de_incision_cuello",limites.center+Vector3.down*(limites.extents.y*.72f)+frente*(limites.extents.z+.035f),new Vector3(.2f,.045f,.025f),"guia_incision_cuello",new Color(1f,.48f,.12f));
        guiaIncisionCuello.rotation=Quaternion.LookRotation(frente,Vector3.up);
        zonaEstabilizacionCuello=CrearObjetivoCuello("Zona_de_estabilizacion_cuello",limites.center+Vector3.up*(limites.extents.y+.04f)+frente*(limites.extents.z+.04f),new Vector3(.1f,.06f,.045f),"zona_estabilizacion_cuello",new Color(.18f,.65f,.76f));
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*limites.extents.x*.78f;
            zonasAdherenciaCuello[i]=CrearObjetivoCuello("Union_de_tejido_"+(i+1),guiaIncisionCuello.position+guiaIncisionCuello.right*x, new Vector3(.065f,.065f,.035f),"union_cuello_"+i,new Color(.96f,.68f,.18f));
        }
        Vector3 mesa=limites.center+Vector3.right*.95f-frente*.25f;mesa.y=0f;
        CrearMesaHerramientasCuello(mesa,frente);
        Vector3 superficie=mesa+Vector3.up*.95f;
        bisturiCuello=CrearHerramientaCuello("Bisturi_de_precision",superficie+Vector3.left*.32f,"bisturi_cuello",new Color(.76f,.87f,.9f)).transform;
        pinzaCuello=CrearHerramientaCuello("Pinza_de_diseccion",superficie,"pinza_cuello",new Color(.65f,.79f,.82f)).transform;
        gasaCuello=CrearHerramientaCuello("Apósito_estéril",superficie+Vector3.right*.32f,"gasa_cuello",new Color(.78f,.92f,.88f)).transform;
        bandejaCuello=CrearObjetivoCuello("Bandeja_de_retiro",mesa+Vector3.right*.82f+Vector3.up*.08f,new Vector3(.4f,.06f,.28f),"bandeja_cuello",new Color(.12f,.46f,.49f));
        zonaCierreCuello=CrearObjetivoCuello("Zona_de_cierre_cuello",cabezaPosicionInicialCuello-Vector3.up*(limites.extents.y*.92f)+frente*(limites.extents.z+.04f),new Vector3(.2f,.055f,.045f),"zona_vendaje",new Color(.2f,.72f,.63f));zonaCierreCuello.rotation=Quaternion.LookRotation(frente,Vector3.up);
        vendajeCuello=CrearObjetivoCuello("Vendaje_de_cuello",cabezaPosicionInicialCuello-Vector3.up*(limites.extents.y*1.25f),new Vector3(.23f,.055f,.12f),"vendaje_cuello",new Color(.5f,.88f,.83f));vendajeCuello.gameObject.SetActive(false);
        var alerta=GameObject.Find("Alarma_de_emergencia");if(alerta&&!alerta.GetComponent<AccionQuirurgica>())alerta.AddComponent<AccionQuirurgica>().tipo="alarma";
        var monitor=BuscarObjetivo("monitor");
        if(!monitor){var pantalla=GameObject.Find("Pantalla_activa");if(pantalla){pantalla.AddComponent<AccionQuirurgica>().tipo="monitor";}}
        if(estado){estado.gameObject.SetActive(false);estado=CrearBurbujaInstruccionesCuello();}
        var panel=GameObject.Find("Panel_de_titulo");if(panel)
        {
            panel.transform.position=new Vector3(0,2.57f,3.72f);panel.transform.localScale=new Vector3(3.75f,1.18f,.09f);
            var titulo=GameObject.Find("Titulo_del_nivel")?.GetComponent<TextMesh>();if(titulo)titulo.text="NIVEL 5 · EXTIRPACIÓN CERVICAL";
            var pasos1=CrearTextoPanelUrgencias("Fases_extirpacion_1",panel.transform,new Vector3(-.66f,.08f,-.06f),"1  Revisar alarma y monitor\n2  Estabilizar la cabeza\n3  Tomar bisturí de precisión\n4  Abrir la guía por tramos\n5  Tomar pinza de disección",.0078f,54,TextAnchor.UpperLeft,Color.white);
            pasos1.transform.rotation=Quaternion.Euler(0,180,0);
            var pasos2=CrearTextoPanelUrgencias("Fases_extirpacion_2",panel.transform,new Vector3(.66f,.08f,-.06f),"6  Liberar tres uniones\n7  Extraer con tracción lenta\n8  Depositar en bandeja\n9  Colocar apósito\n10  Revisar monitor final",.0078f,54,TextAnchor.UpperLeft,Color.white);
            pasos2.transform.rotation=Quaternion.Euler(0,180,0);
        }
        ActualizarEstado("FASE 1/10 · Apunta a la alarma y pulsa "+ControlGatilloCuello());
    }
    TextMesh CrearBurbujaInstruccionesCuello()
    {
        if(!camara)return estado;
        var raiz=new GameObject("Burbuja_instrucciones_Nivel_5");raiz.transform.SetParent(camara,false);raiz.transform.localPosition=new Vector3(0,.28f,1.0f);raiz.transform.localRotation=Quaternion.identity;
        var fondo=GameObject.CreatePrimitive(PrimitiveType.Cube);fondo.name="Fondo_burbuja_fases";fondo.transform.SetParent(raiz.transform,false);fondo.transform.localPosition=Vector3.zero;fondo.transform.localScale=new Vector3(1.35f,.24f,.025f);Destroy(fondo.GetComponent<Collider>());var fr=fondo.GetComponent<Renderer>();var sh=Shader.Find("Universal Render Pipeline/Unlit");if(!sh)sh=Shader.Find("Standard");fr.material=new Material(sh);fr.material.color=new Color(.015f,.09f,.12f,.92f);
        var go=new GameObject("Texto_burbuja_fases");go.transform.SetParent(raiz.transform,false);go.transform.localPosition=new Vector3(0,0,.018f);go.transform.localRotation=Quaternion.identity;var tm=go.AddComponent<TextMesh>();tm.characterSize=.004f;tm.fontSize=52;tm.fontStyle=FontStyle.Bold;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=new Color(.35f,1f,.88f);tm.text="FASE 1/10 · Apunta a la alarma";return tm;
    }
    void CrearMesaHerramientasCuello(Vector3 centro,Vector3 frente)
    {
        var mesa=new GameObject("Mesa_de_instrumental_Nivel_5");mesaHerramientasCuello=mesa.transform;var modeloMesa=Resources.Load<GameObject>("Nivel5/Carrito_instrumental");if(modeloMesa){var carrito=Instantiate(modeloMesa,centro,Quaternion.identity);carrito.name="Carrito_instrumental_Nivel_5";carrito.transform.localScale=Vector3.one*.7f;mesaHerramientasCuello=carrito.transform;}
        Vector3 lado=Vector3.Cross(Vector3.up,frente).normalized;if(lado.sqrMagnitude<.01f)lado=Vector3.right;
        if(!modeloMesa){GameObject pieza=GameObject.CreatePrimitive(PrimitiveType.Cube);pieza.name="Superficie_mesa_esteril";pieza.transform.SetParent(mesaHerramientasCuello);pieza.transform.position=centro+Vector3.up*.91f;pieza.transform.rotation=Quaternion.identity;pieza.transform.localScale=new Vector3(1.45f,.08f,.62f);pieza.GetComponent<Renderer>().material.color=new Color(.12f,.28f,.31f);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){var pata=GameObject.CreatePrimitive(PrimitiveType.Cube);pata.name="Pata_mesa";pata.transform.SetParent(mesaHerramientasCuello);pata.transform.position=centro+lado*(.62f*i)+frente*(.22f*j)+Vector3.up*.47f;pata.transform.localScale=new Vector3(.055f,.82f,.055f);pata.GetComponent<Renderer>().material.color=new Color(.32f,.42f,.44f);}
        }
        CrearEtiquetaHerramientaCuello("BISTURÍ",centro+lado*.32f+Vector3.up*.99f);
        CrearEtiquetaHerramientaCuello("PINZA",centro+Vector3.up*.99f);
        CrearEtiquetaHerramientaCuello("APÓSITO",centro-lado*.32f+Vector3.up*.99f);
    }
    void CrearEtiquetaHerramientaCuello(string texto,Vector3 posicion)
    {
        var go=new GameObject("Etiqueta_instrumental_"+texto);go.transform.position=posicion;go.transform.rotation=camara?Quaternion.LookRotation(camara.position-posicion,Vector3.up):Quaternion.Euler(0,180,0);var tm=go.AddComponent<TextMesh>();tm.text=texto;tm.characterSize=.0028f;tm.fontSize=48;tm.fontStyle=FontStyle.Bold;tm.anchor=TextAnchor.MiddleCenter;tm.color=new Color(.82f,1f,.96f);
    }
    GameObject CrearHerramientaCuello(string nombre,Vector3 posicion,string tipo,Color color)
    {
        string ruta=tipo=="bisturi_cuello"?"Nivel5/Bisturi_cervical":tipo=="pinza_cuello"?"Nivel5/Pinza_cervical":"Nivel5/Gasa_cuello";var modelo=Resources.Load<GameObject>(ruta);var herramienta=modelo?Instantiate(modelo,posicion,Quaternion.identity):GameObject.CreatePrimitive(PrimitiveType.Capsule);herramienta.name=nombre;herramienta.transform.position=posicion;if(!modelo)herramienta.transform.localScale=new Vector3(.075f,.22f,.075f);else herramienta.transform.localScale=Vector3.one*.45f;
        foreach(var rr in herramienta.GetComponentsInChildren<Renderer>(true))rr.material.color=color;var accion=herramienta.AddComponent<AccionQuirurgica>();accion.tipo=tipo;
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
        else if(paso==4)objetivo=guiaIncisionCuello;
        else if(paso==5||paso==6)objetivo=pinzaCuello;
        else if(paso==7)objetivo=cabezaAccesoria;
        else if(paso==8)objetivo=bandejaCuello;
        else if(paso==9)objetivo=zonaCierreCuello;
        if(!objetivo){if(marcadorObjetivo)marcadorObjetivo.gameObject.SetActive(false);return;}
        if(!marcadorObjetivo){var esfera=GameObject.CreatePrimitive(PrimitiveType.Sphere);esfera.name="Marcador_objetivo_nivel_5";Destroy(esfera.GetComponent<Collider>());var r=esfera.GetComponent<Renderer>();var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Standard");var m=new Material(shader);m.color=new Color(1f,.52f,.015f);if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1f,.38f,.01f)*2.2f);}r.sharedMaterial=m;marcadorObjetivo=esfera.transform;}
        Bounds bounds=new Bounds(objetivo.position,Vector3.zero);bool tieneBounds=false;foreach(var rr in objetivo.GetComponentsInChildren<Renderer>(true)){if(!rr.enabled)continue;if(!tieneBounds){bounds=rr.bounds;tieneBounds=true;}else bounds.Encapsulate(rr.bounds);}Vector3 centro=tieneBounds?bounds.center:objetivo.position;float altura=tieneBounds?bounds.extents.y:0;marcadorObjetivo.gameObject.SetActive(true);marcadorObjetivo.position=centro+Vector3.up*(altura+.16f);marcadorObjetivo.localScale=Vector3.one*(.12f+Mathf.PingPong(Time.time*2.6f,.035f));
    }
    void AlternarHerramientaCuello()
    {
        Transform herramienta=paso==3?bisturiCuello:paso==5?pinzaCuello:paso==9?gasaCuello:null;
        if(!herramienta){ActualizarEstado("En esta fase no necesitas tomar una herramienta");return;}
        bool tomada=paso==3?bisturiTomadoCuello:paso==5?pinzaTomadaCuello:gasaTomadaCuello;
        if(tomada){herramienta.GetComponent<NodoFisicoVR>().RegresarAPosicionSegura();if(paso==3)bisturiTomadoCuello=false;else if(paso==5)pinzaTomadaCuello=false;else gasaTomadaCuello=false;ActualizarEstado("Herramienta devuelta a la mesa");return;}
        Transform mano=manoDerecha;var accion=BuscarAccionCuello(modoPC);
        if(!accion||accion.transform!=herramienta){ActualizarEstado("Apunta a la herramienta correcta y usa E o grip derecho");return;}
        var rb=mano?mano.GetComponent<Rigidbody>():null;var nodo=herramienta.GetComponent<NodoFisicoVR>();if(!rb||!nodo||!nodo.Agarrar(rb)){ActualizarEstado("Acércate a la mesa para tomar la herramienta");return;}
        if(paso==3){bisturiTomadoCuello=true;ActualizarEstado("Bisturí tomado · mantén gatillo y recorre despacio la guía");}
        else if(paso==5){pinzaTomadaCuello=true;ActualizarEstado("Pinza tomada · apunta a cada unión y pulsa el gatillo");}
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
        if(paso==4&&bisturiTomadoCuello){progresoCorteCuello=Mathf.Min(.24f,progresoCorteCuello+.06f);if(progresoCorteCuello>=.24f)AvanzarNivelCinco("Incisión abierta · toma la pinza con grip derecho");else ActualizarEstado("Corte guiado "+Mathf.RoundToInt(progresoCorteCuello/.24f*100)+"% · sigue la guía con el ratón y mantén botón derecho");return;}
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
            case 4:return modoPC?"Mantén botón derecho y pulsa Espacio para el corte guiado":"Mantén el gatillo y desliza el bisturí por la línea naranja";
            case 5:return "Apunta a la pinza y usa "+ControlAgarreDerechoCuello();
            case 6:return modoPC?"Mantén botón derecho y haz clic en cada unión de izquierda a derecha":"Pulsa el gatillo en cada unión, de izquierda a derecha";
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
        if(paso==6&&tipo.StartsWith("union_cuello_")&&pinzaTomadaCuello&&gatilloMantenido)
        {
            int indice=tipo["union_cuello_".Length]-'0';
            if(indice!=adherenciaActual){adherenciaActual=0;AplicarResistenciaCuello("La unión se resiste · empieza otra vez por el lado izquierdo");return;}
            zonasAdherenciaCuello[indice].GetComponent<Renderer>().material.color=new Color(.18f,.76f,.56f);adherenciaActual++;
            if(adherenciaActual<3){ActualizarEstado("Unión liberada " + adherenciaActual+"/3 · sigue hacia el otro lado");return;}
            AvanzarNivelCinco("Uniones liberadas · sujeta la cabeza con el grip izquierdo y tira despacio");return;
        }
        if(paso==8&&tipo=="bandeja_cuello"&&cabezaLiberadaCuello&&cabezaEnManoCuello){ColocarCabezaEnBandeja();AvanzarNivelCinco("Pieza asegurada · toma el apósito con grip y presiónalo en su sitio");return;}
        if(paso==9&&tipo=="zona_vendaje"&&gasaTomadaCuello){ActualizarEstado("Mantén el gatillo sobre la zona para fijar el apósito");return;}
        if(paso==10&&tipo=="monitor"){paso=11;ActualizarEstado("FASE 10/10 · Paciente estable · procedimiento completado");return;}
        if(tipo=="continuar"&&paso>=11)ActualizarEstado("Práctica del nivel 5 terminada");
        else AplicarResistenciaCuello("Esa acción aún no corresponde · fase " +(paso+1)+"/10: "+NombreFaseCuello());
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
        ActualizarEstado("FASE "+Mathf.Min(paso+1,10)+"/10 · "+InstruccionFaseCuello());
    }
    string NombreFaseCuello()
    {
        switch(paso){case 0:return "Desactiva la alarma";case 1:return "Revisa el monitor";case 2:return "Estabiliza la cabeza";case 3:return "Toma el bisturí";case 4:return "Corta por la guía";case 5:return "Toma la pinza";case 6:return "Libera las uniones";case 7:return "Extrae lentamente";case 8:return "Deposita en bandeja";case 9:return "Coloca el apósito";default:return "Revisa el monitor final";}
    }
    void ActualizarProcedimientoCuello()
    {
        if(paso==2&&estabilizandoCuello&&agarreIzquierdoCuello){tiempoEstabilizacionCuello+=Time.deltaTime;if(tiempoEstabilizacionCuello>=1.6f){estabilizandoCuello=false;AvanzarNivelCinco("Cabeza estabilizada · toma el bisturí con grip derecho");}}
        if(paso==4&&bisturiTomadoCuello&&gatilloMantenido&&bisturiCuello){Vector3 punta=bisturiCuello.position+bisturiCuello.forward*.11f;Vector3 local=guiaIncisionCuello.InverseTransformPoint(punta);bool sobreGuia=Mathf.Abs(local.y)<.075f&&Mathf.Abs(local.z)<.11f&&Mathf.Abs(local.x)<.2f;if(sobreGuia){if(!siguiendoCorteCuello){ultimaPuntaCorteCuello=punta;siguiendoCorteCuello=true;}else{float delta=Vector3.Distance(punta,ultimaPuntaCorteCuello);if(delta<.045f)progresoCorteCuello+=delta;else{progresoCorteCuello=Mathf.Max(0,progresoCorteCuello-.025f);estabilidadCuello=Mathf.Max(25,estabilidadCuello-1);}ultimaPuntaCorteCuello=punta;}if(progresoCorteCuello>=.24f){siguiendoCorteCuello=false;AvanzarNivelCinco("Incisión abierta · toma la pinza con grip derecho");}}else if(siguiendoCorteCuello){progresoCorteCuello=Mathf.Max(0,progresoCorteCuello-.008f);siguiendoCorteCuello=false;}}
        if(paso==7&&cabezaEnManoCuello&&!cabezaLiberadaCuello){float avance=cabezaAccesoria.position.y-inicioAgarreCabezaCuello.y;if(avance-progresoTraccionCuello>.075f){AplicarResistenciaCuello("Tirón brusco · suelta y vuelve a intentarlo con suavidad");SoltarAgarreIzquierdoCuello();}else if(avance>progresoTraccionCuello)progresoTraccionCuello=avance;if(progresoTraccionCuello>.24f){cabezaLiberadaCuello=true;cabezaAccesoria.SetParent(null,true);AvanzarNivelCinco("Cabeza liberada · llévala a la bandeja");}}
        if(paso==9&&gasaTomadaCuello&&gatilloMantenido){Transform mano=modoPC?camara:manoDerecha;if(mano){Ray r=new Ray(mano.position,mano.forward);if(Physics.Raycast(r,out RaycastHit h,1.5f)&&h.collider.GetComponentInParent<AccionQuirurgica>()?.tipo=="zona_vendaje")tiempoCierreCuello+=Time.deltaTime;else tiempoCierreCuello=Mathf.Max(0,tiempoCierreCuello-Time.deltaTime);}if(tiempoCierreCuello>1.4f){vendajeCuello.gameObject.SetActive(true);AvanzarNivelCinco("Apósitos fijados · revisa el monitor final");}}
        if(estado&&paso<11)estado.color=estabilidadCuello<50f?new Color(1f,.62f,.18f):new Color(.35f,1f,.78f);
    }
    // Mueve físicamente la mano derecha del modo PC.
    void FixedUpdate()
    {
        if((esUrgencias||esNivelCinco)&&manoDerecha&&manoDerecha.gameObject.activeInHierarchy){var rb=manoDerecha.GetComponent<Rigidbody>();if(rb){rb.MovePosition(posicionMandoDerecho);rb.MoveRotation(rotacionMandoDerecho);}}
        if(esNivelCinco&&manoIzquierda&&manoIzquierda.gameObject.activeInHierarchy){var rb=manoIzquierda.GetComponent<Rigidbody>();if(rb){rb.MovePosition(posicionMandoIzquierdo);rb.MoveRotation(rotacionMandoIzquierdo);}}
    }
    // Mantiene la cabeza y el jugador dentro de los límites de la habitación.
    void LateUpdate()
    {
        if(!jugador||!camara)return;
        Vector3 c=camara.position;Vector3 permitida=new Vector3(Mathf.Clamp(c.x,-3.62f,3.62f),c.y,Mathf.Clamp(c.z,-3.62f,3.62f));
        Vector3 correccion=permitida-c;if(correccion.sqrMagnitude>.000001f)jugador.position+=correccion;
    }
    // Sincroniza una mano con el dispositivo XR correspondiente.
    void ActualizarMano(XRNode nodo,Transform mano)
    {
        if(!mano||!jugador)return;
        if(esNivelCinco){if(nodo==XRNode.LeftHand)manoIzquierdaRastreada=false;else manoDerechaRastreada=false;}
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(nodo,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p)&&d.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q))
        {
            if(d.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked)&&!tracked)continue;
            Vector3 posicion=jugador.TransformPoint(p);Quaternion rotacion=jugador.rotation*q;
            if(esNivelCinco){if(nodo==XRNode.LeftHand){posicionMandoIzquierdo=posicion;rotacionMandoIzquierdo=rotacion;manoIzquierdaRastreada=true;}else{posicionMandoDerecho=posicion;rotacionMandoDerecho=rotacion;manoDerechaRastreada=true;}}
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
        mano.gameObject.SetActive(false);
    }
    bool ObtenerPoseDeQuest(XRNode nodo,out Vector3 posicion,out Quaternion rotacion)
    {
        posicion=Vector3.zero;rotacion=Quaternion.identity;
        var controlador=nodo==XRNode.LeftHand?OVRInput.Controller.LTouch:OVRInput.Controller.RTouch;
        if((OVRInput.GetConnectedControllers()&controlador)==0)return false;
        if(!OVRInput.GetControllerPositionTracked(controlador)&&!OVRInput.GetControllerOrientationTracked(controlador))return false;
        posicion=OVRInput.GetLocalControllerPosition(controlador);rotacion=OVRInput.GetLocalControllerRotation(controlador);
        return posicion.sqrMagnitude>.000001f||Quaternion.Angle(rotacion,Quaternion.identity)>.1f;
    }
    void LeerControlesVisor()
    {
        bool botonTrigger=false,botonGrip=false;float valorTrigger=0,valorGrip=0;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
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
        if(ejeIzquierdo.sqrMagnitude>.01f)Mover(ejeIzquierdo);
        if(esNivelCinco&&agarreIzquierdoCuello&&!agarreAnteriorIzquierdoCuello)IniciarAgarreIzquierdoCuello();
        if(esNivelCinco&&!agarreIzquierdoCuello&&agarreAnteriorIzquierdoCuello)SoltarAgarreIzquierdoCuello();
        if(esNivelCinco)agarreAnteriorIzquierdoCuello=agarreIzquierdoCuello;
        Vector2 giro=OVRInput.Get(OVRInput.RawAxis2D.RThumbstick);if(giro.sqrMagnitude<.01f){dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.primary2DAxis,out giro))break;}
        pausaGiro-=Time.deltaTime;bool gira=Mathf.Abs(giro.x)>.72f;if(gira&&!giroAnterior&&pausaGiro<=0){jugador.Rotate(0,giro.x>0?30:-30,0);pausaGiro=.25f;}giroAnterior=gira;
    }
    bool HerramientaCuelloTomada(){return paso==3?bisturiTomadoCuello:paso==5?pinzaTomadaCuello:paso==9&&gasaTomadaCuello;}
    bool ApuntaHerramientaCuello()
    {
        var a=BuscarAccionCuello(false);return a&&((paso==3&&a.tipo=="bisturi_cuello")||(paso==5&&a.tipo=="pinza_cuello")||(paso==9&&a.tipo=="gasa_cuello"));
    }

    // Desplaza al jugador en relación con la orientación de la cámara.
    void Mover(Vector2 eje)
    {
        if(!jugador||!camara)return;Vector3 frente=Vector3.ProjectOnPlane(camara.forward,Vector3.up).normalized;Vector3 derecha=Vector3.ProjectOnPlane(camara.right,Vector3.up).normalized;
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
            foreach(var col in raiz.GetComponentsInChildren<Collider>())col.enabled=false;
            foreach(var render in raiz.GetComponentsInChildren<Renderer>())render.enabled=false;
        }
    }
    // Añade Rigidbody y collider trigger a una mano de interacción.
    void PrepararMano(Transform mano)
    {
        if(!mano)return;var rb=mano.GetComponent<Rigidbody>();if(!rb)rb=mano.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        var zona=mano.GetComponent<SphereCollider>();if(!zona)zona=mano.gameObject.AddComponent<SphereCollider>();zona.radius=.055f;zona.isTrigger=true;
    }
    // Configura la física básica de un equipo agarrable.
    void PrepararCuerpo(Transform equipo,float masa)
    {
        if(!equipo)return;var rb=equipo.GetComponent<Rigidbody>();if(!rb)rb=equipo.gameObject.AddComponent<Rigidbody>();rb.mass=masa;rb.useGravity=true;rb.isKinematic=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        foreach(var col in equipo.GetComponentsInChildren<MeshCollider>())col.convex=true;
        if(!equipo.GetComponentInChildren<Collider>())equipo.gameObject.AddComponent<SphereCollider>();
        if(!equipo.GetComponent<NodoFisicoVR>())equipo.gameObject.AddComponent<NodoFisicoVR>();
    }
    // Crea una zona visible que también puede ser detectada por el rayo.
    GameObject CrearMarcaFisica(string nombre,Vector3 posicion,Vector3 escala,string tipo,Color color)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=nombre;g.transform.position=posicion;g.transform.localScale=escala;g.GetComponent<Collider>().isTrigger=true;
        var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader)g.GetComponent<Renderer>().sharedMaterial=new Material(shader){color=color};var accion=g.AddComponent<AccionQuirurgica>();accion.tipo=tipo;return g;
    }
    // Intenta tomar el tanque o desfibrilador mediante el apuntado XR.
    void IntentarTomarEquipo()
    {
        if(modoPC){IntentarTomarEquipoDirecto();return;}
        if(paso!=1&&paso!=4||!manoDerecha)return;
        Transform equipo=paso==1?tanqueOxigeno:desfibrilador;
        if(!equipo||!RayoDeControl(manoDerecha,1.6f,out RaycastHit golpe)||golpe.collider.GetComponentInParent<AccionQuirurgica>()==null||golpe.collider.GetComponentInParent<AccionQuirurgica>().transform!=equipo)return;
        if(Vector3.Distance(equipo.position,manoDerecha.position)>.72f){ActualizarEstado("Acércate al equipo antes de agarrarlo");return;}
        var nodo=equipo.GetComponent<NodoFisicoVR>();if(nodo&&nodo.Agarrar(manoDerecha.GetComponent<Rigidbody>())){objetoAgarrado=equipo;ActualizarEstado(paso==1?"Oxígeno en mano · acóplalo junto a la camilla":"Desfibrilador en mano · llévalo hasta el pecho del paciente");}
    }
    // Suelta el equipo y lo devuelve a su posición segura.
    void SoltarEquipo()
    {
        if(!objetoAgarrado)return;var nodo=objetoAgarrado.GetComponent<NodoFisicoVR>();if(nodo)nodo.RegresarAPosicionSegura();objetoAgarrado=null;ActualizarEstado("Equipo devuelto a su posición inicial");
    }
    // Procesa las interacciones avanzadas del Nivel 2 mediante rayo y gatillo.
    void InteractuarUrgencias(bool visor)
    {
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
            tiempoCartel=tiempo;int restante=Mathf.CeilToInt(tiempoRescate);if(paso<11)ActualizarEstado("Tiempo "+(restante/60).ToString("00")+":"+(restante%60).ToString("00")+" · "+NombrePasoUrgencias());
        }
    }
    // Congela un equipo después de colocarlo correctamente.
    void GuardarEquipo(Transform equipo){var nodo=equipo?equipo.GetComponent<NodoFisicoVR>():null;if(nodo)nodo.GuardarEnCampo();}
    // Traduce el número de fase a una instrucción legible.
    string NombrePasoUrgencias(){return paso==0?"revisa signos vitales":paso==1?"conecta el oxígeno":paso==2?"ajusta el flujo":paso==3?"coloca los electrodos":paso==4?"aplica el desfibrilador":paso==5?"confirma el ritmo":paso==6?"revisa pulso y respiración":paso==7?"comprueba la respuesta":paso==8?"revisa el monitor final":paso==9?"verifica el oxígeno":paso==10?"asegura la camilla":"rescate completo";}
    // Devuelve el nombre del objetivo actual a partir del arreglo de secuencia.
    string NombrePasoActual(){if(secuencia==null||paso>=secuencia.Length)return "todos los objetivos";return secuencia[paso].Replace('_',' ');}
    // Cambia el texto de estado mostrado al jugador.
    void ActualizarEstado(string s){if(estado)estado.text=s;}
}







