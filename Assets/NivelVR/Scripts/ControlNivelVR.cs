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
    // Estado de la fase y de las acciones repetidas de cada objetivo.
    int paso;
    int accionesEtapa;
    bool gatilloAnterior, gatilloMantenido, agarreDerecho, agarreAnterior, giroAnterior, esUrgencias;
    float tiempo, pausaGiro, tiempoRescate=135f, cargaDescarga, tiempoCartel;
    // Valores originales para animar al paciente y el monitor sin perder su pose inicial.
    Vector3 escalaPaciente, posicionTrazo;
    // Objetos interactivos y zonas donde deben colocarse.
    Transform tanqueOxigeno, desfibrilador, zonaOxigeno, zonaFlujo, zonaElectrodos, zonaDescarga, zonaRitmo, zonaPulso, puntoReinicio, puntoCamilla, objetoAgarrado, marcadorObjetivo;
    TextMesh textoMarcador;
    CharacterController controladorJugador;
    Vector3 posicionMandoDerecho;
    Quaternion rotacionMandoDerecho;
    bool modoPC;
    bool esNivelDos;
    Vector2 ejeNivelDos;
    Vector3 velocidadNivelDos;
    float cargaNivelDos;
    float pisoNivelDos;
    Renderer pantallaNivelDos, colchonNivelDos, torsoNivelDos, barandalNivelDos;
    Transform monitorNivelDos;

    // Inicializa el nivel, detecta si la escena es de urgencias y prepara la presentación.
    void Start()
    {
        if(pechoPaciente) escalaPaciente=pechoPaciente.localScale;
        if(trazoMonitor) posicionTrazo=trazoMonitor.localPosition;
        esNivelDos = gameObject.scene.name == "Nivel_2_Urgencias";
        esUrgencias=secuencia!=null&&secuencia.Length>=8&&secuencia[0]=="monitor"&&secuencia[1]=="oxigeno";
        if(esUrgencias)PrepararUrgencias();
        if(esNivelDos&&!FindObjectOfType<EstiloVisualQuest>())gameObject.AddComponent<EstiloVisualQuest>();
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);modoPC=Application.isEditor||dispositivos.Count==0;
        ConfigurarPresentacion();
        if (esNivelDos)
        {
            MontarPanelesNivelDos();
            PrepararMecanicasNivelDos();
            EstabilizarMaterialesCamillaNivelDos();
        }
        if(esUrgencias){ActualizarEstado(esNivelDos ? "FASE 1/11 · Revisa el monitor" : "FASE 1/9 · Revisa el monitor");ActualizarMarcador();}
        else ActualizarEstado("Objetivo 1: "+NombrePasoActual());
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
        if(modoPC)ActualizarManosPC();
        if (!esNivelDos && rayo && manoDerecha)
        {
            rayo.SetPosition(0, manoDerecha.position);
            rayo.SetPosition(1, manoDerecha.position + manoDerecha.forward * 4f);
        }
        ejeNivelDos = Vector2.zero;
        giroNivelDos = 0f;
        LeerControlesVisor();
        if(esUrgencias && (!esNivelDos || modoPC))LeerControlesPC();
        if(!esNivelDos && (Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.Space))) Interactuar(false);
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
        if(manoDerecha){posicionMandoDerecho=camara.position+camara.forward*.55f+derecha;rotacionMandoDerecho=camara.rotation;manoDerecha.gameObject.SetActive(true);}
        if(manoIzquierda){manoIzquierda.position=camara.position+camara.forward*.55f-derecha;manoIzquierda.rotation=camara.rotation;manoIzquierda.gameObject.SetActive(true);}
    }

    // Ajusta textos, paneles, rayo, mandos visuales y colisión del jugador.
    void ConfigurarPresentacion()
    {
        if(instrucciones){instrucciones.gameObject.SetActive(false);}
        if(estado){estado.characterSize=.007f;estado.fontSize=62;estado.fontStyle=FontStyle.Bold;estado.color=new Color(.35f,1f,.78f);estado.transform.rotation=Quaternion.identity;}
        ConfigurarPanelUrgencias();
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
            if (!esNivelDos) CrearMandoVisual(mano.transform);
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
        if (esNivelDos && Input.GetKeyDown(KeyCode.P)) AlternarModoNivelDos();
        if (esNivelDos && Input.GetKeyDown(KeyCode.G)) AlternarGiroNivelDos();
        if(Input.GetKeyDown(KeyCode.R))SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if(Input.GetKeyDown(KeyCode.U) && (!esNivelDos || !tiempoAgotadoNivelDos)){if(objetoAgarrado)SoltarEquipo();else IntentarTomarEquipoDirecto();}
        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.M) ||
            (esNivelDos && Input.GetMouseButtonDown(0))) InteraccionDirecta();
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
    // Mueve físicamente la mano derecha del modo PC.
    void FixedUpdate()
    {
        if (esNivelDos) ActualizarTransporteNivelDos();
        if(esUrgencias&&manoDerecha&&manoDerecha.gameObject.activeInHierarchy){var rb=manoDerecha.GetComponent<Rigidbody>();if(rb){rb.MovePosition(posicionMandoDerecho);rb.MoveRotation(rotacionMandoDerecho);}}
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
        if(!mano)return;dispositivos.Clear();InputDevices.GetDevicesAtXRNode(nodo,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p)&&d.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q)){if(esUrgencias&&nodo==XRNode.RightHand){posicionMandoDerecho=jugador.TransformPoint(p);rotacionMandoDerecho=jugador.rotation*q;}else mano.SetPositionAndRotation(jugador.TransformPoint(p),jugador.rotation*q);mano.gameObject.SetActive(true);return;}
        mano.gameObject.SetActive(false);
    }
    // Lee botones y gatillos del visor o de Meta XR Simulator.
    void LeerControlesVisor()
    {
        gatilloMantenido=false;agarreDerecho=false;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid && (!esNivelDos || !modoPC))
        {
            bool boton=false,agarre=false;float gatillo=0,agarreValor=0;
            d.TryGetFeatureValue(CommonUsages.triggerButton,out boton);d.TryGetFeatureValue(CommonUsages.trigger,out gatillo);
            d.TryGetFeatureValue(CommonUsages.gripButton,out agarre);d.TryGetFeatureValue(CommonUsages.grip,out agarreValor);
            gatilloMantenido=boton||gatillo>.55f;agarreDerecho=agarre||agarreValor>.55f;
            bool inicioAgarre = agarreDerecho && !agarreAnterior;
            if(esNivelDos&&esUrgencias&&inicioAgarre)
            {
                if (paso == 1 || paso == 4) IntentarTomarEquipo();
                else if (paso == 2 || paso == 3 || paso == 10) InteraccionDirecta();
            }
            if(gatilloMantenido&&!gatilloAnterior && (!esNivelDos || !inicioAgarre || paso != 2 && paso != 3 && paso != 10))Interactuar(true);
            if(!esNivelDos&&esUrgencias&&agarreDerecho&&!agarreAnterior)IntentarTomarEquipo();
            if(esUrgencias&&!agarreDerecho&&agarreAnterior&&(esNivelDos || !Application.isEditor))SoltarEquipo();
            gatilloAnterior=gatilloMantenido;agarreAnterior=agarreDerecho;break;
        }
        if (esNivelDos && modoPC) { gatilloAnterior = false; agarreAnterior = false; return; }
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.LeftHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 eje)&&eje.sqrMagnitude>.0225f)
        {
            if (esNivelDos) ejeNivelDos = eje;
            else Mover(eje);
            break;
        }
        pausaGiro-=Time.deltaTime;dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 eje))
        {
            if (esNivelDos) giroNivelDos = eje.x;
            else
            {
                bool gira=Mathf.Abs(eje.x)>.72f;
                if(gira&&!giroAnterior&&pausaGiro<=0){jugador.Rotate(0,eje.x>0?30:-30,0);pausaGiro=.25f;}
                giroAnterior=gira;
            }
            break;
        }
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
    void ActualizarEstado(string s){if(estado)estado.text=s;}
}







