using UnityEngine;
using UnityEngine.XR;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Controles Touch y práctica quirúrgica simulada del primer nivel
public class NivelCirugiaVR : MonoBehaviour
{
    // Buffer reutilizable para detectar varios impactos sin generar memoria cada frame.
    static readonly RaycastHit[] resultadosRayo=new RaycastHit[32];
    // Referencias del jugador, cámara y manos.
    public Transform jugador, camara, manoIzquierda, manoDerecha;
    // Elementos clínicos y herramientas del nivel.
    public Transform pechoPaciente, lampara, trazoMonitor;
    public Transform bisturi, separador, gasa;
    public Transform pinzaExtraccion, hemostato;
    public Transform cubiertaAbdominal, cavidadAbdominal, bordeIzquierdo, bordeDerecho, zonaIncision, zonaRetraccion, zonaHerida;
    public Transform zonaCoagulo, zonaSangrado, marcadorHemorragia, coagulo;
    public Transform higado, estomago, intestino, rinones;
    public TextMesh instrucciones, estado;
    public LineRenderer rayo;
    public string escenaSiguiente;

    // Dispositivos XR encontrados en el visor o en Meta XR Simulator.
    readonly List<InputDevice> dispositivos=new List<InputDevice>();
    // Fases: 0 monitor, 1 corte, 2 separador, 3 órganos, 4 hemostasia, 5 sujetar coágulo, 6 depositarlo, 7 cierre, 8 salida.
    int paso, organoActual;
    bool gatilloDerecho, gripDerecho, gripIzquierdo;
    bool gatilloDerechoAnterior, gripDerechoAnterior, gripIzquierdoAnterior;
    bool bisturiEnMano, separadorEnMano, gasaEnMano, pinzaEnMano, hemostatoEnMano, coaguloEnPinza, sangradoControlado;
    Transform organoEnMano;
    Transform monitorCompleto,puntoSalida,marcadorObjetivo;
    bool organoEnManoIzquierda;
    Transform trazoCorteVisual;
    bool animarOrganos;
    bool organoResaltadoHigado,organoResaltadoEstomago,organoResaltadoIntestino;
    bool giroAnterior, tienePosicionCorte;
    float tiempo, pausaGiro, avanceCorte, tiempoHemorragia, progresoHemostasia, estabilidad=100f, tiempoTexto, progresoApertura;
    Vector3 escalaPecho, posicionTrazo, ultimaPosicionCorte, bordeIzqInicial, bordeDerInicial;
    Quaternion giroLampara, giroHerramienta;
    Renderer[] renderHigado,renderEstomago,renderIntestino;
    MaterialPropertyBlock bloqueMaterial;
    Vector3 destinoManoIzquierda,destinoManoDerecha;
    Quaternion giroManoIzquierda,giroManoDerecha;
    bool manoIzquierdaRastreada,manoDerechaRastreada,modoPC;
    CharacterController controladorJugador;
    const float LargoCorte=.42f, LimiteHemorragia=38f, TiempoHemostasia=1.35f, RadioApuntadoSuave=.105f, DistanciaHemostasia=.48f;

    // Inicializa la escena, prepara la física, la interfaz y el estado inicial del paciente.
    void Start()
    {
        PrepararEscenaFisica();
        CompletarParedesYColisionDelJugador();
        CrearVisualDeCorte();
        CrearMarcadorDeObjetivo();
        if(!FindObjectOfType<EstiloVisualQuest>())gameObject.AddComponent<EstiloVisualQuest>();
        ConfigurarPanelDeFases();
        if(pechoPaciente) escalaPecho=pechoPaciente.localScale;
        if(trazoMonitor) posicionTrazo=trazoMonitor.localPosition;
        if(lampara) giroLampara=lampara.localRotation;
        if(higado)renderHigado=higado.GetComponentsInChildren<Renderer>();if(estomago)renderEstomago=estomago.GetComponentsInChildren<Renderer>();if(intestino)renderIntestino=intestino.GetComponentsInChildren<Renderer>();
        bloqueMaterial=new MaterialPropertyBlock();
        if(bordeIzquierdo)bordeIzqInicial=bordeIzquierdo.localPosition;if(bordeDerecho)bordeDerInicial=bordeDerecho.localPosition;
        Mostrar("NIVEL 1 · CIRUGÍA EN QUIRÓFANO\n\nFASE 1: Revisa el monitor\nFASE 2: Toma el bisturí y realiza la incisión\nFASE 3: Toma el separador y abre el campo\nFASE 4: Revisa hígado, estómago e intestino\nFASE 5: Controla la hemorragia con el hemostato\nFASE 6: Extrae el coágulo con la pinza\nFASE 7: Deposita el coágulo en la bandeja\nFASE 8: Coloca la gasa y cierra la herida");
        Estado("FASE ACTUAL: 1/8 · Revisa el monitor");
        if(cavidadAbdominal)cavidadAbdominal.gameObject.SetActive(false);
        MostrarOrganos(false);
        if(bordeIzquierdo)bordeIzquierdo.gameObject.SetActive(false);if(bordeDerecho)bordeDerecho.gameObject.SetActive(false);
        if(coagulo)coagulo.gameObject.SetActive(false);if(zonaCoagulo)zonaCoagulo.gameObject.SetActive(false);
        if(zonaSangrado)zonaSangrado.gameObject.SetActive(false);if(marcadorHemorragia)marcadorHemorragia.gameObject.SetActive(false);if(rinones)rinones.gameObject.SetActive(false);
        if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(false);if(hemostato)hemostato.gameObject.SetActive(false);
    }

    // Añade paredes faltantes y configura el CharacterController del jugador.
    void CompletarParedesYColisionDelJugador()
    {
        var paredEntrada=GameObject.Find("Pared_entrada");
        Transform arquitectura=paredEntrada?paredEntrada.transform.parent:null;
        if(arquitectura&&!GameObject.Find("Pared_entrada_lateral_izquierda"))
        {
            CrearCubo("Pared_entrada_lateral_izquierda",arquitectura,new Vector3(-2.65f,1.6f,-4f),new Vector3(2.7f,3.2f,.16f),new Color(.68f,.75f,.76f));
            CrearCubo("Pared_entrada_lateral_derecha",arquitectura,new Vector3(2.65f,1.6f,-4f),new Vector3(2.7f,3.2f,.16f),new Color(.68f,.75f,.76f));
        }
        if(jugador)
        {
            controladorJugador=jugador.GetComponent<CharacterController>();
            if(!controladorJugador)controladorJugador=jugador.gameObject.AddComponent<CharacterController>();
            controladorJugador.radius=.28f;
            controladorJugador.height=1.75f;
            controladorJugador.center=new Vector3(0,.875f,0);
            controladorJugador.skinWidth=.035f;
            controladorJugador.stepOffset=.18f;
            controladorJugador.slopeLimit=45f;
        }
    }
    // Ajusta tamaño, color y orientación de los textos usados en PC.
    void ConfigurarTextosPC()
    {
        if(instrucciones){instrucciones.transform.localRotation=Quaternion.identity;instrucciones.characterSize=.012f;instrucciones.lineSpacing=.84f;instrucciones.fontSize=68;instrucciones.fontStyle=FontStyle.Bold;instrucciones.color=new Color(.92f,.97f,1f);}
        if(estado){estado.transform.localRotation=Quaternion.identity;estado.characterSize=.0065f;estado.fontSize=62;estado.fontStyle=FontStyle.Bold;estado.color=new Color(.2f,1f,.72f);}
        var salida=GameObject.Find("Texto_de_salida");
        if(salida){var texto=salida.GetComponent<TextMesh>();if(texto){salida.transform.localRotation=Quaternion.identity;texto.characterSize=.012f;texto.fontSize=72;texto.fontStyle=FontStyle.Bold;texto.color=new Color(.3f,1f,.78f);}}
    }
    // Construye el panel dividido con las ocho fases de cirugía.
    void ConfigurarPanelDeFases()
    {
        ConfigurarTextosPC();
        var objetoPanel=GameObject.Find("Panel_de_instrucciones");
        if(!objetoPanel)return;
        Transform panel=objetoPanel.transform;
        if(instrucciones)instrucciones.gameObject.SetActive(false);
        if(estado)estado.gameObject.SetActive(false);

        CrearTextoDePanel("Titulo_de_fases",panel,new Vector3(0,.35f,-.56f),
            "NIVEL 1 · cirugiapapiO",.0135f,72,TextAnchor.MiddleCenter,Color.white);
        CrearTextoDePanel("Fases_1_a_4",panel,new Vector3(-.255f,.16f,-.56f),
            "FASE 1  Revisar el monitor\nFASE 2  Realizar la incisión\nFASE 3  Abrir con el separador\nFASE 4  Revisar los órganos",
            .0095f,62,TextAnchor.UpperCenter,Color.white);
        CrearTextoDePanel("Fases_5_a_8",panel,new Vector3(.255f,.16f,-.56f),
            "FASE 5  Controlar la hemorragia\nFASE 6  Extraer el coágulo\nFASE 7  Depositarlo en la bandeja\nFASE 8  Colocar la gasa y cerrar",
            .0095f,62,TextAnchor.UpperCenter,Color.white);
        estado=CrearTextoDePanel("Estado_actual_del_panel",panel,new Vector3(0,-.34f,-.56f),
            "FASE ACTUAL: 1/8 · Revisa el monitor",.0085f,62,TextAnchor.MiddleCenter,new Color(.2f,1f,.95f));
        CrearDivisorDelPanel(panel);
    }
    // Crea un texto orientado según el panel de instrucciones.
    TextMesh CrearTextoDePanel(string nombre,Transform panel,Vector3 posicionLocal,string contenido,float tamano,int fuente,TextAnchor ancla,Color color)
    {
        var objeto=new GameObject(nombre);
        objeto.transform.SetPositionAndRotation(panel.TransformPoint(posicionLocal),panel.rotation);
        var texto=objeto.AddComponent<TextMesh>();
        texto.text=contenido;texto.characterSize=tamano;texto.fontSize=fuente;texto.fontStyle=FontStyle.Bold;
        texto.anchor=ancla;texto.alignment=TextAlignment.Center;texto.lineSpacing=1.18f;texto.color=color;
        var render=objeto.GetComponent<MeshRenderer>();if(render){render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;}
        return texto;
    }
    // Crea la línea vertical que separa las fases izquierda y derecha.
    void CrearDivisorDelPanel(Transform panel)
    {
        var divisor=GameObject.CreatePrimitive(PrimitiveType.Cube);divisor.name="Divisor_de_fases";
        divisor.transform.SetPositionAndRotation(panel.TransformPoint(new Vector3(0,-.01f,-.57f)),panel.rotation);
        divisor.transform.localScale=new Vector3(.012f,.48f,.008f);
        var col=divisor.GetComponent<Collider>();if(col)Destroy(col);
        var render=divisor.GetComponent<Renderer>();if(render){render.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));render.sharedMaterial.color=new Color(.72f,.8f,.84f,.8f);}
    }
    // Encuentra o crea herramientas, órganos, zonas de interacción y cuerpos físicos.
    void PrepararEscenaFisica()
    {
        Transform raiz=higado?higado.parent:transform;
        if(!raiz)raiz=transform;
        var objetoMonitor=GameObject.Find("Monitor_Signos_Vitales");monitorCompleto=objetoMonitor?objetoMonitor.transform:null;
        puntoSalida=Buscar("Punto_de_salida");
        if(objetoMonitor&&!objetoMonitor.GetComponent<AccionQuirurgica>()){var accionMonitor=objetoMonitor.AddComponent<AccionQuirurgica>();accionMonitor.tipo="monitor";}
        if(!bisturi)bisturi=Buscar("Bisturi");if(!separador)separador=Buscar("Separador_Abdominal");if(!gasa)gasa=Buscar("Gasa_esteril");
        if(!cubiertaAbdominal)cubiertaAbdominal=Buscar("Cubierta_Abdominal");if(!cavidadAbdominal)cavidadAbdominal=Buscar("Cavidad_Abdominal");
        if(!zonaIncision)zonaIncision=Buscar("Zona_de_Incision");if(!zonaRetraccion)zonaRetraccion=Buscar("Zona_de_Separacion");if(!zonaHerida)zonaHerida=Buscar("Zona_de_Herida");
        if(!higado)higado=Buscar("Higado");if(!estomago)estomago=Buscar("Estomago");if(!intestino)intestino=Buscar("Intestino_delgado");
        PrepararCavidadAntigua();
        if(!bordeIzquierdo)bordeIzquierdo=CrearEsfera("Borde_de_tejido_izquierdo",raiz,new Vector3(-.20f,1.302f,.73f),new Vector3(.14f,.022f,.5f),new Color(.36f,.075f,.07f)).transform;
        if(!bordeDerecho)bordeDerecho=CrearEsfera("Borde_de_tejido_derecho",raiz,new Vector3(.20f,1.302f,.73f),new Vector3(.14f,.022f,.5f),new Color(.36f,.075f,.07f)).transform;
        if(!pinzaExtraccion)pinzaExtraccion=CrearPinzaFisica("Pinza_de_Extraccion",raiz,new Vector3(-1.55f,1.02f,.52f),"pinza_extraccion").transform;
        if(!hemostato)hemostato=CrearPinzaFisica("Pinza_Hemostatica_de_Control",raiz,new Vector3(-1.55f,1.02f,.76f),"pinza_hemostatica").transform;
        if(!gasa){gasa=CrearCubo("Gasa_esteril",raiz,new Vector3(-1.55f,1.025f,.12f),new Vector3(.13f,.022f,.13f),new Color(.92f,.96f,.95f)).transform;var a=gasa.gameObject.AddComponent<AccionQuirurgica>();a.tipo="gasa";}
        if(!coagulo)coagulo=CrearCoaguloFisico(raiz).transform;
        if(!zonaCoagulo)zonaCoagulo=CrearZonaFisica("Zona_de_Extraccion",raiz,new Vector3(-1.55f,1.015f,.45f),new Vector3(.16f,.025f,.15f),"zona_extraccion",new Color(.1f,.72f,.53f)).transform;
        if(!zonaSangrado)zonaSangrado=CrearZonaFisica("Zona_de_Hemorragia",raiz,new Vector3(.18f,1.405f,.72f),new Vector3(.09f,.03f,.1f),"zona_hemorragia",new Color(.78f,.035f,.05f)).transform;
        if(!marcadorHemorragia)marcadorHemorragia=CrearEsfera("Pulso_de_hemorragia",raiz,new Vector3(.18f,1.42f,.72f),new Vector3(.055f,.025f,.055f),new Color(.9f,.02f,.02f)).transform;
        if(zonaRetraccion)zonaRetraccion.gameObject.SetActive(false);if(zonaIncision)zonaIncision.gameObject.SetActive(false);if(zonaHerida)zonaHerida.gameObject.SetActive(false);
        if(zonaCoagulo)zonaCoagulo.gameObject.SetActive(false);if(zonaSangrado)zonaSangrado.gameObject.SetActive(false);if(marcadorHemorragia)marcadorHemorragia.gameObject.SetActive(false);
        if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(false);if(hemostato)hemostato.gameObject.SetActive(false);if(coagulo)coagulo.gameObject.SetActive(false);
        PrepararCuerpoFisico(bisturi,.18f,true);PrepararCuerpoFisico(separador,.32f,true);PrepararCuerpoFisico(gasa,.06f,true);
        PrepararCuerpoFisico(pinzaExtraccion,.2f,true);PrepararCuerpoFisico(hemostato,.2f,true);
        PrepararCuerpoFisico(higado,.7f,true);PrepararCuerpoFisico(estomago,.4f,true);PrepararCuerpoFisico(intestino,.5f,true);PrepararCuerpoFisico(coagulo,.12f,true);
        AmpliarZonaDeAgarre(bisturi,.28f);AmpliarZonaDeAgarre(separador,.3f);AmpliarZonaDeAgarre(gasa,.18f);
        AmpliarZonaDeAgarre(pinzaExtraccion,.24f);AmpliarZonaDeAgarre(hemostato,.24f);
        FijarEnMesa(bisturi);FijarEnMesa(separador);FijarEnMesa(gasa);FijarEnMesa(pinzaExtraccion);FijarEnMesa(hemostato);
        PrepararMano(manoIzquierda);PrepararMano(manoDerecha);
    }
    // Coloca una herramienta en su pose inicial y la deja fija sobre la mesa.
    void FijarEnMesa(Transform objeto){var nodo=objeto?objeto.GetComponent<NodoFisicoVR>():null;if(nodo)nodo.RegresarAPosicionSegura();}
    // Amplía la zona trigger para que el jugador pueda tomar el objeto con más facilidad.
    void AmpliarZonaDeAgarre(Transform objeto,float radio)
    {
        if(!objeto)return;var zona=objeto.gameObject.AddComponent<SphereCollider>();zona.radius=radio;zona.isTrigger=true;
    }
    // Busca un objeto de la escena por nombre y devuelve su Transform.
    Transform Buscar(string nombre){var g=GameObject.Find(nombre);return g?g.transform:null;}
    // Sustituye una cavidad antigua por una versión sencilla y estable para la práctica.
    void PrepararCavidadAntigua()
    {
        if(!cavidadAbdominal)return;
        var renderizadores=cavidadAbdominal.GetComponentsInChildren<Renderer>();
        if(renderizadores.Length>1)return;
        foreach(var render in renderizadores)render.enabled=false;
        foreach(var col in cavidadAbdominal.GetComponents<Collider>())col.enabled=false;
        cavidadAbdominal.localScale=Vector3.one;
        CrearCubo("Fondo_de_cavidad",cavidadAbdominal,new Vector3(0,.041f,0),new Vector3(.52f,.025f,.66f),new Color(.003f,.006f,.009f));
        CrearCubo("Pared_interna_izquierda",cavidadAbdominal,new Vector3(-.28f,.081f,0),new Vector3(.045f,.095f,.66f),new Color(.003f,.006f,.009f));
        CrearCubo("Pared_interna_derecha",cavidadAbdominal,new Vector3(.28f,.081f,0),new Vector3(.045f,.095f,.66f),new Color(.003f,.006f,.009f));
        CrearCubo("Pared_interna_superior",cavidadAbdominal,new Vector3(0,.081f,-.35f),new Vector3(.52f,.095f,.045f),new Color(.003f,.006f,.009f));
        CrearCubo("Pared_interna_inferior",cavidadAbdominal,new Vector3(0,.081f,.35f),new Vector3(.52f,.095f,.045f),new Color(.003f,.006f,.009f));
    }
    // Configura una mano como cuerpo cinemático con collider trigger.
    void PrepararMano(Transform mano)
    {
        if(!mano)return;var rb=mano.GetComponent<Rigidbody>();if(!rb)rb=mano.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        var col=mano.GetComponent<SphereCollider>();if(!col)col=mano.gameObject.AddComponent<SphereCollider>();col.radius=.085f;col.isTrigger=true;
    }
    // Añade Rigidbody, colliders convexos y NodoFisicoVR a un objeto interactivo.
    void PrepararCuerpoFisico(Transform raiz,float masa,bool gravedad)
    {
        if(!raiz)return;var rb=raiz.GetComponent<Rigidbody>();if(!rb)rb=raiz.gameObject.AddComponent<Rigidbody>();rb.mass=masa;rb.useGravity=gravedad;rb.isKinematic=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        foreach(var m in raiz.GetComponentsInChildren<MeshCollider>())m.convex=true;
        if(!raiz.GetComponentInChildren<Collider>())raiz.gameObject.AddComponent<SphereCollider>();
        if(!raiz.GetComponent<NodoFisicoVR>())raiz.gameObject.AddComponent<NodoFisicoVR>();
    }
    // Crea una pinza simple y la etiqueta con el tipo de interacción indicado.
    GameObject CrearPinzaFisica(string nombre,Transform raiz,Vector3 posicion,string tipo)
    {
        var m=new GameObject(nombre);m.transform.SetParent(raiz);m.transform.position=posicion;
        var rama1=CrearCubo("Rama_izquierda",m.transform,new Vector3(-.018f,0,0),new Vector3(.012f,.012f,.24f),new Color(.58f,.66f,.68f));
        var rama2=CrearCubo("Rama_derecha",m.transform,new Vector3(.018f,0,0),new Vector3(.012f,.012f,.24f),new Color(.58f,.66f,.68f));
        rama1.transform.localRotation=Quaternion.Euler(0,-7,0);rama2.transform.localRotation=Quaternion.Euler(0,7,0);
        var accion=m.AddComponent<AccionQuirurgica>();accion.tipo=tipo;return m;
    }
    // Crea el coágulo agarrable que se extrae durante la fase de pinza.
    GameObject CrearCoaguloFisico(Transform raiz)
    {
        var m=new GameObject("Coagulo_Simulado");m.transform.SetParent(raiz);m.transform.position=new Vector3(0,1.39f,.735f);var accion=m.AddComponent<AccionQuirurgica>();accion.tipo="coagulo";
        CrearEsfera("Fragmento_principal",m.transform,Vector3.zero,new Vector3(.105f,.075f,.09f),new Color(.22f,.018f,.025f));CrearEsfera("Fragmento_secundario",m.transform,new Vector3(.045f,.008f,.025f),new Vector3(.055f,.045f,.052f),new Color(.22f,.018f,.025f));return m;
    }
    // Crea una zona de objetivo visible y detectable por raycast.
    GameObject CrearZonaFisica(string nombre,Transform raiz,Vector3 posicion,Vector3 escala,string tipo,Color color)
    {
        var m=CrearCubo(nombre,raiz,posicion,escala,color);m.GetComponent<Collider>().isTrigger=true;var accion=m.AddComponent<AccionQuirurgica>();accion.tipo=tipo;return m;
    }
    // Crea un cubo con material de color para piezas simples del escenario.
    GameObject CrearCubo(string nombre,Transform raiz,Vector3 posicion,Vector3 escala,Color color)
    {
        var m=GameObject.CreatePrimitive(PrimitiveType.Cube);m.name=nombre;m.transform.SetParent(raiz);m.transform.localPosition=posicion;m.transform.localScale=escala;var r=m.GetComponent<Renderer>();var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};r.sharedMaterial=mat;return m;
    }
    // Crea una esfera con material de color para marcadores y piezas anatómicas.
    GameObject CrearEsfera(string nombre,Transform raiz,Vector3 posicion,Vector3 escala,Color color)
    {
        var m=GameObject.CreatePrimitive(PrimitiveType.Sphere);m.name=nombre;m.transform.SetParent(raiz);m.transform.localPosition=posicion;m.transform.localScale=escala;var r=m.GetComponent<Renderer>();var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};r.sharedMaterial=mat;return m;
    }
    // Crea la línea visual que muestra el avance de la incisión.
    void CrearVisualDeCorte()
    {
        if(!zonaIncision||trazoCorteVisual)return;
        var linea=GameObject.CreatePrimitive(PrimitiveType.Cube);linea.name="Apertura_Visual_del_Corte";
        linea.transform.SetParent(zonaIncision.parent,true);linea.transform.position=zonaIncision.position+zonaIncision.up*.018f;linea.transform.rotation=zonaIncision.rotation;
        linea.transform.localScale=new Vector3(.006f,.012f,.028f);
        var col=linea.GetComponent<Collider>();if(col)col.enabled=false;
        var render=linea.GetComponent<Renderer>();render.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.48f,.015f,.02f)};
        trazoCorteVisual=linea.transform;trazoCorteVisual.gameObject.SetActive(false);
    }
    // Actualiza el largo y posición de la línea de corte según el progreso.
    void ActualizarVisualDeCorte()
    {
        if(!trazoCorteVisual||!zonaIncision)return;
        float p=Mathf.Clamp01(avanceCorte/LargoCorte);float largo=Mathf.Lerp(.006f,LargoCorte,p);
        trazoCorteVisual.position=zonaIncision.position+zonaIncision.right*(-LargoCorte*.5f+largo*.5f)+zonaIncision.up*.018f;
        trazoCorteVisual.rotation=zonaIncision.rotation;trazoCorteVisual.localScale=new Vector3(largo,.012f,.028f);
    }
    // Crea la esfera amarilla que indica al jugador dónde actuar.
    void CrearMarcadorDeObjetivo()
    {
        var marcador=GameObject.CreatePrimitive(PrimitiveType.Sphere);marcador.name="Marcador_luminoso_del_objetivo";
        var col=marcador.GetComponent<Collider>();if(col)col.enabled=false;
        var render=marcador.GetComponent<Renderer>();
        var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Unlit/Color");
        var material=new Material(shader);material.color=new Color(1f,.72f,.04f);
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",new Color(1f,.72f,.04f));
        render.sharedMaterial=material;render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;
        marcadorObjetivo=marcador.transform;marcadorObjetivo.localScale=Vector3.one*.09f;
    }
    // Selecciona el objeto o zona correspondiente a la fase actual.
    Transform ObjetivoActual()
    {
        if(paso==0)return monitorCompleto;
        if(paso==1)return bisturiEnMano?zonaIncision:bisturi;
        if(paso==2)return separadorEnMano?zonaRetraccion:separador;
        if(paso==3)return organoEnMano?organoEnMano:OrganoEsperado();
        if(paso==4)return hemostatoEnMano?zonaSangrado:hemostato;
        if(paso==5)return pinzaEnMano?coagulo:pinzaExtraccion;
        if(paso==6)return coaguloEnPinza?zonaCoagulo:pinzaExtraccion;
        if(paso==7)return gasaEnMano?zonaHerida:gasa;
        if(paso>=8)return puntoSalida;
        return null;
    }
    // Coloca y muestra u oculta el marcador de objetivo.
    void ActualizarMarcadorDeObjetivo()
    {
        if(!marcadorObjetivo)return;var objetivo=ObjetivoActual();
        if(!objetivo||!objetivo.gameObject.activeInHierarchy){marcadorObjetivo.gameObject.SetActive(false);return;}
        marcadorObjetivo.gameObject.SetActive(true);
        var renderizadores=objetivo.GetComponentsInChildren<Renderer>();
        Bounds limites=new Bounds(objetivo.position,Vector3.one*.05f);
        if(renderizadores.Length>0){limites=renderizadores[0].bounds;for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);}
        marcadorObjetivo.position=limites.center+Vector3.up*(limites.extents.y+.13f);
        float pulso=.085f+Mathf.PingPong(tiempo*1.8f,.045f);marcadorObjetivo.localScale=Vector3.one*pulso;
    }
    // Bucle principal de animaciones, entrada, interacción y progresión quirúrgica.
    void Update()
    {
        tiempo+=Time.deltaTime;
        if(pechoPaciente)pechoPaciente.localScale=escalaPecho+new Vector3(0,0,Mathf.Sin(tiempo*1.15f)*.018f);
        if(trazoMonitor)trazoMonitor.localPosition=posicionTrazo+new Vector3(Mathf.PingPong(tiempo*1.1f,.22f)-.11f,0,0);
        if(lampara)lampara.localRotation=giroLampara*Quaternion.Euler(0,0,Mathf.Sin(tiempo*.3f)*.7f);
        if(animarOrganos){AnimarOrgano(renderHigado,organoResaltadoHigado);AnimarOrgano(renderEstomago,organoResaltadoEstomago);AnimarOrgano(renderIntestino,organoResaltadoIntestino);}
        ActualizarHemorragia();

        LeerDispositivos();
        ActualizarMano(XRNode.LeftHand,manoIzquierda);
        ActualizarMano(XRNode.RightHand,manoDerecha);
        modoPC=!manoIzquierdaRastreada&&!manoDerechaRastreada;
        if(modoPC)ActualizarManosPC();
        if(Application.isEditor&&Input.GetMouseButton(1))gatilloDerecho=true;
        MantenerHerramientas();
        DibujarRayo();
        ActualizarGestoDeCorte();
        RevisarSeparador();
        ActualizarMarcadorDeObjetivo();

        if(Input.GetMouseButtonDown(0))InteractuarPC();
        if(Input.GetMouseButtonDown(1)&&Application.isEditor&&paso==1&&bisturiEnMano)AccionGatilloDerecho();
        if(Input.GetKeyDown(KeyCode.M))RevisarMonitor();
        if(Input.GetKeyDown(KeyCode.E))TomarHerramientaDerecha();
        if(Input.GetKeyDown(KeyCode.Q))TomarSeparador();
        if(Input.GetKeyDown(KeyCode.R)&&paso==9)SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if(Input.GetKeyDown(KeyCode.Space))AccionGatilloDerecho();
        if(Input.GetKeyDown(KeyCode.W))Mover(Vector2.up);
        if(Input.GetKeyDown(KeyCode.S))Mover(Vector2.down);
        if(Input.GetKeyDown(KeyCode.A))Mover(Vector2.left);
        if(Input.GetKeyDown(KeyCode.D))Mover(Vector2.right);
        if(Input.GetKeyDown(KeyCode.LeftArrow))jugador.Rotate(0,-30,0);
        if(Input.GetKeyDown(KeyCode.RightArrow))jugador.Rotate(0,30,0);
        if(progresoApertura>0&&progresoApertura<1)
        {
            progresoApertura=Mathf.MoveTowards(progresoApertura,1,Time.deltaTime*1.8f);
            if(bordeIzquierdo)bordeIzquierdo.localPosition=Vector3.Lerp(bordeIzqInicial,bordeIzqInicial+Vector3.left*.18f,progresoApertura);
            if(bordeDerecho)bordeDerecho.localPosition=Vector3.Lerp(bordeDerInicial,bordeDerInicial+Vector3.right*.18f,progresoApertura);
        }
    }
    // Actualiza movimientos físicos de manos y objetos.
    void FixedUpdate()
    {
        MoverMandoFisico(manoIzquierda,manoIzquierdaRastreada,destinoManoIzquierda,giroManoIzquierda);
        MoverMandoFisico(manoDerecha,manoDerechaRastreada,destinoManoDerecha,giroManoDerecha);
    }
    // Corrige la posición del rig después de que la cámara se haya movido.
    void LateUpdate()
    {
        // Meta XR Simulator puede desplazar la cámara dentro del rig sin pasar por
        // CharacterController. Reubicar el rig mantiene la cabeza dentro del cuarto.
        if(!jugador||!camara)return;
        Vector3 cabeza=camara.position;
        Vector3 cabezaPermitida=new Vector3(Mathf.Clamp(cabeza.x,-3.62f,3.62f),cabeza.y,Mathf.Clamp(cabeza.z,-3.62f,3.62f));
        Vector3 correccion=cabezaPermitida-cabeza;
        if(correccion.sqrMagnitude>.000001f)jugador.position+=correccion;
    }
    // Mueve una mano física hacia la pose recibida del dispositivo XR.
    void MoverMandoFisico(Transform mano,bool rastreada,Vector3 destino,Quaternion giro)
    {
        if(!mano||!rastreada||!mano.gameObject.activeInHierarchy)return;
        var rb=mano.GetComponent<Rigidbody>();if(rb){rb.MovePosition(destino);rb.MoveRotation(giro);}else mano.SetPositionAndRotation(destino,giro);
    }
    // Lee botones, gatillos y agarres de ambos controladores XR.
    void LeerDispositivos()
    {
        gatilloDerecho=false;gripDerecho=false;gripIzquierdo=false;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
        {
            bool boton=false,agarre=false;float trigger=0,grip=0;
            d.TryGetFeatureValue(CommonUsages.triggerButton,out boton);d.TryGetFeatureValue(CommonUsages.trigger,out trigger);
            d.TryGetFeatureValue(CommonUsages.gripButton,out agarre);d.TryGetFeatureValue(CommonUsages.grip,out grip);
            boton|=OVRInput.Get(OVRInput.RawButton.RIndexTrigger);trigger=Mathf.Max(trigger,OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger));
            agarre|=OVRInput.Get(OVRInput.RawButton.RHandTrigger);grip=Mathf.Max(grip,OVRInput.Get(OVRInput.RawAxis1D.RHandTrigger));
            gatilloDerecho=boton||trigger>.55f;gripDerecho=agarre||grip>.55f;
            if(gatilloDerecho&&!gatilloDerechoAnterior){Debug.Log("[NivelCirugiaVR] Trigger derecho detectado");AccionGatilloDerecho();}
            if(gripDerecho&&!gripDerechoAnterior)
            {
                Debug.Log("[NivelCirugiaVR] Grip derecho detectado");
                if(paso>=8)Continuar();
                else if(Application.isEditor&&HayObjetoEnManoDerecha())SoltarHerramientaDerecha(true);
                else TomarHerramientaDerecha();
            }
            if(!gripDerecho&&gripDerechoAnterior&&!Application.isEditor)SoltarHerramientaDerecha();
            gripDerechoAnterior=gripDerecho;gatilloDerechoAnterior=gatilloDerecho;break;
        }
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.LeftHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
        {
            bool agarre=false;float grip=0;d.TryGetFeatureValue(CommonUsages.gripButton,out agarre);d.TryGetFeatureValue(CommonUsages.grip,out grip);
            agarre|=OVRInput.Get(OVRInput.RawButton.LHandTrigger);grip=Mathf.Max(grip,OVRInput.Get(OVRInput.RawAxis1D.LHandTrigger));
            gripIzquierdo=agarre||grip>.55f;
            if(gripIzquierdo&&!gripIzquierdoAnterior)TomarConManoIzquierda();
            if(!gripIzquierdo&&gripIzquierdoAnterior)SoltarManoIzquierda();
            gripIzquierdoAnterior=gripIzquierdo;
            if(d.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 eje)&&eje.sqrMagnitude>.03f)Mover(eje);
            break;
        }
        pausaGiro-=Time.deltaTime;dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 eje))
        {bool girando=Mathf.Abs(eje.x)>.72f;if(girando&&!giroAnterior&&pausaGiro<=0){jugador.Rotate(0,eje.x>0?30:-30,0);pausaGiro=.28f;}giroAnterior=girando;break;}
    }
    // Sincroniza posición y rotación de una mano con el nodo XR indicado.
    void ActualizarMano(XRNode nodo,Transform mano)
    {
        if(!mano||!jugador)return;dispositivos.Clear();InputDevices.GetDevicesAtXRNode(nodo,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p)&&d.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q))
        {
            if(nodo==XRNode.LeftHand){destinoManoIzquierda=jugador.TransformPoint(p);giroManoIzquierda=jugador.rotation*q;manoIzquierdaRastreada=true;}
            else{destinoManoDerecha=jugador.TransformPoint(p);giroManoDerecha=jugador.rotation*q;manoDerechaRastreada=true;}
            mano.gameObject.SetActive(true);return;
        }
        if(nodo==XRNode.LeftHand)manoIzquierdaRastreada=false;else manoDerechaRastreada=false;
        mano.gameObject.SetActive(false);
    }
    // Simula las dos manos delante de la cámara durante las pruebas en PC.
    void ActualizarManosPC()
    {
        if(!camara)return;
        destinoManoDerecha=camara.position+camara.forward*.55f+camara.right*.18f-camara.up*.14f;
        destinoManoIzquierda=camara.position+camara.forward*.55f-camara.right*.18f-camara.up*.14f;
        giroManoDerecha=camara.rotation;giroManoIzquierda=camara.rotation;
        manoDerechaRastreada=manoDerecha!=null;manoIzquierdaRastreada=manoIzquierda!=null;
        if(manoDerecha)manoDerecha.gameObject.SetActive(true);
        if(manoIzquierda)manoIzquierda.gameObject.SetActive(true);
        gatilloDerecho=Input.GetKey(KeyCode.Space);
    }
    // Dibuja el rayo de apuntado desde la mano o la cámara.
    void DibujarRayo()
    {
        if(!rayo)return;
        if(!manoDerecha||!manoDerecha.gameObject.activeInHierarchy){if(camara){rayo.SetPosition(0,camara.position);rayo.SetPosition(1,camara.position+camara.forward*3.2f);}return;}
        Vector3 inicio=manoDerecha.position;Vector3 fin=inicio+manoDerecha.forward*3.2f;
        if(LanzarRayo(manoDerecha,out RaycastHit h,3.2f))fin=h.point;
        rayo.SetPosition(0,inicio);rayo.SetPosition(1,fin);
    }
    // Busca el impacto interactivo más adecuado en la dirección de apuntado.
    bool LanzarRayo(Transform origen,out RaycastHit golpe,float distancia=3.2f)
    {
        golpe=default(RaycastHit);if(!origen)return false;
        Vector3 inicio=origen.position+origen.forward*.045f;
        int cantidad=Physics.RaycastNonAlloc(inicio,origen.forward,resultadosRayo,distancia,~0,QueryTriggerInteraction.Collide);
        int indiceCercano=-1;float distanciaCercana=float.MaxValue;
        for(int i=0;i<cantidad;i++)
        {
            var h=resultadosRayo[i];var accion=h.collider.GetComponentInParent<AccionQuirurgica>();
            if(accion&&EsHerramientaEnMano(accion.transform))continue;
            if(h.distance<distanciaCercana){distanciaCercana=h.distance;indiceCercano=i;}
        }
        if(indiceCercano>=0&&resultadosRayo[indiceCercano].collider.GetComponentInParent<AccionQuirurgica>())
        {golpe=resultadosRayo[indiceCercano];return true;}

        cantidad=Physics.SphereCastNonAlloc(inicio,RadioApuntadoSuave,origen.forward,resultadosRayo,distancia,~0,QueryTriggerInteraction.Collide);
        int indiceAyudado=-1;float distanciaAyudada=float.MaxValue;
        for(int i=0;i<cantidad;i++)
        {
            var h=resultadosRayo[i];var accion=h.collider.GetComponentInParent<AccionQuirurgica>();
            if(!accion||EsHerramientaEnMano(accion.transform))continue;
            if(h.distance<distanciaAyudada){distanciaAyudada=h.distance;indiceAyudado=i;}
        }
        if(indiceAyudado>=0&&(indiceCercano<0||distanciaAyudada<=distanciaCercana+.2f))
        {golpe=resultadosRayo[indiceAyudado];return true;}
        if(indiceCercano<0)return false;golpe=resultadosRayo[indiceCercano];return true;
    }
    // Comprueba si el objeto indicado ya está sujeto por la mano derecha.
    bool EsHerramientaEnMano(Transform t){return (bisturiEnMano&&bisturi&&t==bisturi)||(separadorEnMano&&separador&&t==separador)||(pinzaEnMano&&pinzaExtraccion&&t==pinzaExtraccion)||(hemostatoEnMano&&hemostato&&t==hemostato)||(gasaEnMano&&gasa&&t==gasa);}
    // Busca la herramienta más cercana y válida para el agarre asistido.
    AccionQuirurgica BuscarParaAgarrar(Transform mano,float distanciaRayo=1.8f)
    {
        if(!mano)return null;
        if(LanzarRayo(mano,out RaycastHit golpe,distanciaRayo))
        {
            var porRayo=golpe.collider.GetComponentInParent<AccionQuirurgica>();
            if(porRayo)return porRayo;
        }
        var cercanos=Physics.OverlapSphere(mano.position,.30f,~0,QueryTriggerInteraction.Collide);
        AccionQuirurgica mejor=null;float menor=float.MaxValue;
        foreach(var col in cercanos)
        {
            var accion=col.GetComponentInParent<AccionQuirurgica>();if(!accion)continue;
            float d=(col.ClosestPoint(mano.position)-mano.position).sqrMagnitude;
            if(d<menor){menor=d;mejor=accion;}
        }
        return mejor;
    }
    // Variante de búsqueda para el apuntado desde la cámara en PC.
    AccionQuirurgica BuscarParaAgarrarPC()
    {
        if(!camara)return null;
        if(LanzarRayo(camara,out RaycastHit golpe,4.5f))return golpe.collider.GetComponentInParent<AccionQuirurgica>();
        return null;
    }
    // Usa el gatillo derecho para cortar, activar pinzas o ejecutar una fase.
    void AccionGatilloDerecho()
    {
        if(paso==9){SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);return;}
        if(paso>=8){Continuar();return;}
        // Al tener la pinza tomada, el gatillo actua sobre sus puntas. No se exige
        // que el rayo del mando atraviese tambien el coagulo.
        if(paso==5&&pinzaEnMano){TomarCoagulo();return;}
        if(paso==7&&gasaEnMano){CerrarHeridaConGasa();return;}
        if(paso==6&&coaguloEnPinza&&coagulo&&zonaCoagulo&&Vector3.Distance(coagulo.position,zonaCoagulo.position)<.24f){DepositarCoagulo();return;}
        if(paso==3&&organoEnMano)
        {
            var organoRevisado=organoEnMano;organoEnMano=null;organoEnManoIzquierda=false;
            SoltarFisico(organoRevisado,true);RevisarOrgano(organoRevisado);return;
        }
        Transform origen=modoPC?camara:manoDerecha;
        if(!LanzarRayo(origen,out RaycastHit h,modoPC?4.5f:3.2f))return;
        var a=h.collider.GetComponentInParent<AccionQuirurgica>();if(!a)return;
        if(paso==0&&a.tipo=="monitor"){RevisarMonitor();return;}
        if(paso==3&&a.tipo.StartsWith("organo_")){if(organoEnMano!=a.transform){Estado("Sujeta el órgano correcto con el agarre antes de revisarlo");return;}RevisarOrgano(a.transform);return;}
        if(paso==4&&hemostatoEnMano&&a.tipo=="zona_hemorragia"){ControlarHemorragia();return;}
        if(paso==5&&pinzaEnMano&&a.tipo=="coagulo"){TomarCoagulo();return;}
        if(paso==6&&pinzaEnMano&&coaguloEnPinza&&a.tipo=="zona_extraccion"){DepositarCoagulo();return;}
        if(paso==7&&gasaEnMano&&a.tipo=="zona_herida")
        {
            CerrarHeridaConGasa();return;
        }
        if(a.tipo=="siguiente"){Continuar();return;}
        if(paso==1&&a.tipo=="zona_incision"&&bisturiEnMano)Estado("Mantén el gatillo y desliza el bisturí de izquierda a derecha por la guía");
    }
    // Decide la interacción general según el origen del rayo y la fase actual.
    void Interactuar(Transform origen,bool visor)
    {
        if(!LanzarRayo(origen,out RaycastHit h))return;var a=h.collider.GetComponentInParent<AccionQuirurgica>();if(!a)return;
        if(a.tipo=="monitor")RevisarMonitor();else if(a.tipo=="siguiente")Continuar();
    }
    // Interacción equivalente para teclado y mouse.
    void InteractuarPC()
    {
        if(!camara)return;
        var camaraReal=camara.GetComponent<Camera>();
        if(!camaraReal){Interactuar(camara,false);return;}
        Ray r=camaraReal.ScreenPointToRay(Input.mousePosition);
        if(Physics.Raycast(r,out RaycastHit h,8f,~0,QueryTriggerInteraction.Collide))
        {
            var a=h.collider.GetComponentInParent<AccionQuirurgica>();
            if(a){if(a.tipo=="monitor")RevisarMonitor();else if(a.tipo=="siguiente")Continuar();}
        }
        else Interactuar(camara,false);
    }
    // Intenta tomar la herramienta válida con la mano derecha.
    void TomarHerramientaDerecha()
    {
        if(!manoDerecha)return;var a=modoPC?BuscarParaAgarrarPC():BuscarParaAgarrar(manoDerecha);if(!a){if(modoPC)Estado("Apunta al objeto correcto con el centro de la vista y pulsa E");return;}
        if(paso==1&&a.tipo=="bisturi"&&bisturi){AlinearBisturiConMano();if(!TomarFisico(bisturi,manoDerecha)){Estado("Acércate a la mesa para tomar el bisturí");return;}bisturiEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*bisturi.rotation;Estado("Bisturí tomado · mantén el gatillo y recorre la guía");}
        else if(Application.isEditor&&paso==2&&a.tipo=="separador"&&separador){if(TomarFisico(separador,manoDerecha)){separadorEnMano=true;Estado("Separador tomado · llévalo al marcador amarillo");}}
        else if(paso==3&&a.tipo.StartsWith("organo_")&&a.transform==OrganoEsperado()){if(!TomarFisico(a.transform,manoDerecha)){Estado("Acércate al órgano y usa el agarre para sujetarlo");return;}organoEnMano=a.transform;Estado("Órgano sujeto · inspecciónalo con cuidado y pulsa gatillo");}
        else if(paso==4&&a.tipo=="pinza_hemostatica"&&hemostato){if(!TomarFisico(hemostato,manoDerecha)){Estado("Acércate a la mesa para tomar el hemostato");return;}hemostatoEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*hemostato.rotation;Estado("Hemostato tomado · pulsa y mantén sobre la fuga");}
        else if((paso==5||paso==6)&&a.tipo=="pinza_extraccion"&&pinzaExtraccion){if(!TomarFisico(pinzaExtraccion,manoDerecha)){Estado("Acércate a la mesa para tomar la pinza de extracción");return;}pinzaEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*pinzaExtraccion.rotation;Estado(paso==5?"Pinza tomada · acerca las puntas al coágulo y pulsa gatillo":"Vuelve a tomar la pinza y sujeta el coágulo");}
        else if(paso==7&&a.tipo=="gasa"&&gasa){if(!TomarFisico(gasa,manoDerecha)){Estado("Acércate a la mesa para tomar la gasa");return;}gasaEnMano=true;Estado("Gasa tomada · cúbrela sobre la zona de cierre y pulsa gatillo");}
        else if(paso==0&&a.tipo=="monitor")RevisarMonitor();
    }
    // Une físicamente un objeto a una mano y devuelve si el agarre fue correcto.
    bool TomarFisico(Transform objeto,Transform mano)
    {
        if(!objeto||!mano||(!modoPC&&!Application.isEditor&&Vector3.Distance(objeto.position,mano.position)>.62f))return false;
        var nodo=objeto.GetComponent<NodoFisicoVR>();var cuerpoMano=mano.GetComponent<Rigidbody>();return nodo&&nodo.Agarrar(cuerpoMano);
    }
    // Corrige la orientación del bisturí para que la hoja apunte correctamente.
    void AlinearBisturiConMano()
    {
        if(!bisturi||!manoDerecha)return;
        bisturi.rotation=manoDerecha.rotation*Quaternion.Euler(0,-90f,0);
    }
    // Toma o prepara el separador abdominal para abrir el campo quirúrgico.
    void TomarSeparador()
    {
        if(paso!=2||!manoIzquierda)return;
        var a=modoPC?BuscarParaAgarrarPC():BuscarParaAgarrar(manoIzquierda);if(a&&a.tipo=="separador"&&separador){if(!TomarFisico(separador,manoIzquierda)){Estado("Acércate a la mesa para tomar el separador");return;}separadorEnMano=true;Estado("Separador tomado · apóyalo en el punto de retracción");}else if(modoPC)Estado("Apunta al separador con el centro de la vista y pulsa Q");
    }
    // Permite probar el agarre asistido desde el editor sin depender de XR real.
    bool TomarHerramientaAsistidaEditor()
    {
        if(!manoDerecha)return false;
        if(paso==0){RevisarMonitor();return true;}
        if(paso==1&&bisturi&&!bisturiEnMano)
        {AlinearBisturiConMano();if(TomarFisico(bisturi,manoDerecha)){bisturiEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*bisturi.rotation;Estado("Bisturí tomado · mantén el gatillo y recorre la guía");}return true;}
        if(paso==3&&organoEnMano==null)
        {var organo=OrganoEsperado();if(organo&&TomarFisico(organo,manoDerecha)){organoEnMano=organo;Estado("Órgano sujeto · pulsa T para revisarlo");}return true;}
        if(paso==4&&hemostato&&!hemostatoEnMano)
        {if(TomarFisico(hemostato,manoDerecha)){hemostatoEnMano=true;Estado("Hemostato tomado · pulsa T para controlar la hemorragia");}return true;}
        if((paso==5||paso==6)&&pinzaExtraccion&&!pinzaEnMano)
        {if(TomarFisico(pinzaExtraccion,manoDerecha)){pinzaEnMano=true;Estado(paso==5?"Pinza tomada · pulsa T para sujetar el coágulo":"Pinza tomada · pulsa T para depositar el coágulo");}return true;}
        if(paso==7&&gasa&&!gasaEnMano)
        {if(TomarFisico(gasa,manoDerecha)){gasaEnMano=true;Estado("Gasa tomada · pulsa T para cerrar la herida");}return true;}
        return false;
    }
    // Ejecuta la acción equivalente cuando se usa la entrada asistida del editor.
    bool AccionAsistidaEditor()
    {
        if(paso==0){RevisarMonitor();return true;}
        if(paso==1&&bisturiEnMano)
        {avanceCorte+=LargoCorte*.26f;ActualizarVisualDeCorte();Estado("Corte guiado · "+Mathf.Clamp01(avanceCorte/LargoCorte).ToString("P0"));if(avanceCorte>=LargoCorte)AbrirCampo();return true;}
        if(paso==2&&separadorEnMano){SoltarSeparador();AbrirConSeparador();return true;}
        if(paso==3&&organoEnMano){var revisado=organoEnMano;SoltarFisico(revisado);organoEnMano=null;RevisarOrgano(revisado);return true;}
        if(paso==4&&hemostatoEnMano){if(hemostato&&zonaSangrado)hemostato.position=zonaSangrado.position;progresoHemostasia=TiempoHemostasia;ControlarHemorragia();return true;}
        if(paso==5&&pinzaEnMano)
        {if(pinzaExtraccion&&coagulo)pinzaExtraccion.position=coagulo.position-pinzaExtraccion.forward*.14f;TomarCoagulo();return true;}
        if(paso==6&&coaguloEnPinza)
        {if(coagulo&&zonaCoagulo)coagulo.position=zonaCoagulo.position;DepositarCoagulo();return true;}
        if(paso==7&&gasaEnMano)
        {paso=8;gasaEnMano=false;SoltarFisico(gasa);MostrarOrganos(false);if(zonaHerida)zonaHerida.gameObject.SetActive(false);Estado("Cierre completado · puedes salir al nivel 2");return true;}
        return false;
    }
    // Toma órganos con la mano izquierda durante la fase de revisión.
    void TomarConManoIzquierda()
    {
        if(paso==2){TomarSeparador();return;}
        if(paso!=3||!manoIzquierda)return;var a=modoPC?BuscarParaAgarrarPC():BuscarParaAgarrar(manoIzquierda);if(!a||!a.tipo.StartsWith("organo_")||a.transform!=OrganoEsperado())return;
        if(!TomarFisico(a.transform,manoIzquierda)){Estado("Acércate al órgano y usa el agarre para sujetarlo");return;}
        organoEnMano=a.transform;organoEnManoIzquierda=true;Estado("Órgano sujeto con la mano izquierda · apunta con la derecha y pulsa gatillo");
    }
    // Indica si la mano derecha ya está ocupada por una herramienta u órgano.
    bool HayObjetoEnManoDerecha(){return bisturiEnMano||gasaEnMano||hemostatoEnMano||pinzaEnMano||(Application.isEditor&&separadorEnMano)||(organoEnMano&&!organoEnManoIzquierda);}
    // Libera la herramienta activa y opcionalmente la devuelve a su mesa.
    void SoltarHerramientaDerecha(bool regresarALaMesa=false)
    {
        bool soltandoPinza=pinzaEnMano;
        bool soltandoCoagulo=coaguloEnPinza;
        if(bisturiEnMano){bisturiEnMano=false;SoltarFisico(bisturi,regresarALaMesa);}
        if(gasaEnMano){gasaEnMano=false;SoltarFisico(gasa,true);}
        if(hemostatoEnMano){hemostatoEnMano=false;SoltarFisico(hemostato,regresarALaMesa);}
        if(pinzaEnMano){pinzaEnMano=false;SoltarFisico(pinzaExtraccion,true);}
        if(Application.isEditor&&separadorEnMano){separadorEnMano=false;SoltarFisico(separador,regresarALaMesa);}
        var nodoCoagulo=coagulo?coagulo.GetComponent<NodoFisicoVR>():null;if(nodoCoagulo&&nodoCoagulo.estaAgarrado){SoltarFisico(coagulo,soltandoPinza||regresarALaMesa);coaguloEnPinza=false;}
        if(soltandoCoagulo&&paso==6)
        {
            paso=5;
            if(zonaCoagulo)zonaCoagulo.gameObject.SetActive(false);
            Estado("Pinza y coágulo devueltos · vuelve a tomar la pinza y pulsa T cerca del coágulo");
        }
        if(organoEnMano&&!organoEnManoIzquierda){SoltarFisico(organoEnMano,regresarALaMesa);organoEnMano=null;}
        if(regresarALaMesa&&!soltandoCoagulo)Estado("Herramienta devuelta a su posición inicial");
    }
    // Decide si un objeto físico se suelta normalmente o regresa a su pose inicial.
    void SoltarFisico(Transform objeto,bool regresarALaMesa=false){var nodo=objeto?objeto.GetComponent<NodoFisicoVR>():null;if(nodo){if(regresarALaMesa)nodo.RegresarAPosicionSegura();else nodo.Soltar();}}
    // Suelta específicamente el separador de la mano izquierda.
    void SoltarSeparador(){if(separadorEnMano){separadorEnMano=false;SoltarFisico(separador);}}
    // Libera cualquier herramienta u órgano sujeto por la mano izquierda.
    void SoltarManoIzquierda(){SoltarSeparador();if(organoEnManoIzquierda&&organoEnMano){SoltarFisico(organoEnMano);organoEnMano=null;}organoEnManoIzquierda=false;}
    // Mantiene las herramientas alineadas con la mano mientras siguen agarradas.
    void MantenerHerramientas()
    {
        // Las herramientas siguen al controlador mediante articulaciones FixedJoint físicas.
    }
    // Convierte el movimiento del bisturí sobre la guía en progreso de corte.
    void ActualizarGestoDeCorte()
    {
        if(paso!=1||!bisturiEnMano||!gatilloDerecho||!bisturi||!zonaIncision)
        {tienePosicionCorte=false;return;}
        Vector3 punta=PuntaDelBisturiMasCercana(zonaIncision.position);
        var colisionZona=zonaIncision.GetComponentInChildren<Collider>();
        Vector3 contacto=colisionZona?colisionZona.ClosestPoint(punta):zonaIncision.position;
        if(Vector3.Distance(punta,contacto)>.22f){tienePosicionCorte=false;Estado("Acerca la punta del bisturí a la guía roja");return;}
        Vector3 local=zonaIncision.InverseTransformPoint(contacto);
        if(Mathf.Abs(local.z)>.22f||Mathf.Abs(local.x)>.38f){tienePosicionCorte=false;return;}
        if(tienePosicionCorte)
        {
            float delta=Vector2.Distance(new Vector2(local.x,local.z),new Vector2(ultimaPosicionCorte.x,ultimaPosicionCorte.z));
            if(delta>.001f&&delta<.12f)avanceCorte+=delta*2.4f;
            else if(delta>.12f)tienePosicionCorte=false;
        }
        ultimaPosicionCorte=local;tienePosicionCorte=true;
        ActualizarVisualDeCorte();
        if(estado)estado.text="Corte guiado · "+Mathf.Clamp01(avanceCorte/LargoCorte).ToString("P0");
        if(avanceCorte>=LargoCorte)AbrirCampo();
    }
    Vector3 PuntaDelBisturiMasCercana(Vector3 objetivo)
    {
        var renderizadores=bisturi.GetComponentsInChildren<Renderer>();
        if(renderizadores.Length==0)return bisturi.position+bisturi.right*.2f;
        Bounds limites=renderizadores[0].bounds;for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);
        Vector3 eje=bisturi.right.normalized,ext=limites.extents;
        float alcance=Mathf.Abs(eje.x)*ext.x+Mathf.Abs(eje.y)*ext.y+Mathf.Abs(eje.z)*ext.z;
        Vector3 puntaA=limites.center+eje*alcance,puntaB=limites.center-eje*alcance;
        return (puntaA-objetivo).sqrMagnitude<(puntaB-objetivo).sqrMagnitude?puntaA:puntaB;
    }
    // Abre visualmente la cavidad cuando el separador se usa correctamente.
    void AbrirCampo()
    {
        if(cubiertaAbdominal)cubiertaAbdominal.gameObject.SetActive(false);
        if(cavidadAbdominal)cavidadAbdominal.gameObject.SetActive(true);
        if(bordeIzquierdo)bordeIzquierdo.gameObject.SetActive(true);if(bordeDerecho)bordeDerecho.gameObject.SetActive(true);if(zonaRetraccion)zonaRetraccion.gameObject.SetActive(true);
        if(zonaIncision)zonaIncision.gameObject.SetActive(false);
        if(trazoCorteVisual)trazoCorteVisual.gameObject.SetActive(false);
        if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(true);if(hemostato)hemostato.gameObject.SetActive(true);
        if(zonaHerida)zonaHerida.gameObject.SetActive(true);
        bisturiEnMano=false;SoltarFisico(bisturi,true);paso=2;avanceCorte=0;
        Estado(Application.isEditor?"Capas abiertas · apunta al separador y pulsa U":"Capas abiertas · toma el separador con el agarre izquierdo");
    }
    // Comprueba la posición del separador y avanza la fase de apertura.
    void AbrirConSeparador()
    {
        if(paso!=2)return;
        paso=3;progresoApertura=.001f;MostrarOrganos(true);animarOrganos=true;
        if(zonaSangrado)zonaSangrado.gameObject.SetActive(true);if(marcadorHemorragia)marcadorHemorragia.gameObject.SetActive(true);
        Estado("Retracción estable · revisa los tres órganos en el orden indicado");
    }
    // Valida que el separador haya cumplido su objetivo.
    void RevisarSeparador()
    {
        if(paso!=2||!separadorEnMano||!separador||!zonaRetraccion)return;
        if(Vector3.Distance(separador.position,zonaRetraccion.position)<.38f)
        {
            SoltarSeparador();AbrirConSeparador();
        }
    }
    // Comprueba si el órgano tomado es el esperado y actualiza la fase.
    void RevisarOrgano(Transform organo)
    {
        Transform esperado=organoActual==0?higado:organoActual==1?estomago:intestino;
        if(organo!=esperado){Estado(organoActual==0?"Revisa primero el hígado":organoActual==1?"Sigue con el estómago":"Sigue con el intestino");return;}
        if(organo==higado)organoResaltadoHigado=true;else if(organo==estomago)organoResaltadoEstomago=true;else organoResaltadoIntestino=true;
        organoActual++;
        if(organoActual>=3){paso=4;tiempoHemorragia=0;progresoHemostasia=0;if(hemostato)hemostato.gameObject.SetActive(true);Estado("¡Hemorragia simulada! Toma el hemostato y mantén el gatillo sobre la fuga");}
        else Estado("Órgano revisado · continúa con "+(organoActual==1?"estómago":"intestino"));
    }
    // Completa la primera fase al revisar el monitor.
    void RevisarMonitor(){if(paso!=0)return;paso=1;if(zonaIncision)zonaIncision.gameObject.SetActive(true);if(trazoCorteVisual)trazoCorteVisual.gameObject.SetActive(true);Estado("Monitor estable · toma el bisturí y sigue la guía de corte");}
    // Avanza a la siguiente etapa después de completar una acción válida.
    void Continuar()
    {
        if(paso<8){Estado("Completa primero todas las fases quirúrgicas");return;}
        if(!string.IsNullOrEmpty(escenaSiguiente))SceneManager.LoadScene(escenaSiguiente);
    }
    // Devuelve el órgano que corresponde revisar en la fase actual.
    Transform OrganoEsperado(){return organoActual==0?higado:organoActual==1?estomago:intestino;}
    // Muestra u oculta todos los órganos internos.
    void MostrarOrganos(bool visible)
    {
        var organos=new[]{higado,estomago,intestino,rinones};
        foreach(var organo in organos)if(organo)
        {
            organo.gameObject.SetActive(visible);
            var rb=organo.GetComponent<Rigidbody>();if(rb&&visible){rb.isKinematic=false;rb.useGravity=true;rb.WakeUp();}
        }
        if(!visible)animarOrganos=false;
    }
    // Controla el avance del sangrado y la posición correcta del hemostato.
    void ActualizarHemorragia()
    {
        if(paso!=4||sangradoControlado)return;
        tiempoHemorragia+=Time.deltaTime;estabilidad=Mathf.Clamp(100f-tiempoHemorragia/LimiteHemorragia*100f,0,100);
        bool bienColocado=hemostatoEnMano&&hemostato&&zonaSangrado&&Vector3.Distance(hemostato.position,zonaSangrado.position)<DistanciaHemostasia&&gatilloDerecho;
        progresoHemostasia=bienColocado?progresoHemostasia+Time.deltaTime:Mathf.Max(0,progresoHemostasia-Time.deltaTime*.65f);
        if(marcadorHemorragia)marcadorHemorragia.localScale=Vector3.one*(.045f+Mathf.PingPong(tiempo*7f,.035f));
        if(progresoHemostasia>=TiempoHemostasia){ControlarHemorragia();return;}
        if(tiempo-tiempoTexto>.6f){tiempoTexto=tiempo;Estado("Hemorragia · estabilidad "+Mathf.RoundToInt(estabilidad)+"% · hemostasia "+Mathf.RoundToInt(progresoHemostasia/TiempoHemostasia*100)+"%");}
        if(estabilidad<=0){paso=9;Estado("Paciente inestable · pulsa T para reiniciar la simulación");}
    }
    // Finaliza la fase de hemostasia cuando se mantiene el hemostato correctamente.
    void ControlarHemorragia()
    {
        if(paso!=4||!hemostatoEnMano||!hemostato||!zonaSangrado||Vector3.Distance(hemostato.position,zonaSangrado.position)>DistanciaHemostasia)return;
        if(progresoHemostasia<TiempoHemostasia){Estado("Mantén el gatillo y fija el hemostato sobre la fuga");return;}
        sangradoControlado=true;paso=5;SoltarHerramientaDerecha();if(zonaSangrado)zonaSangrado.gameObject.SetActive(false);if(marcadorHemorragia)marcadorHemorragia.gameObject.SetActive(false);
        if(coagulo){coagulo.gameObject.SetActive(true);var rb=coagulo.GetComponent<Rigidbody>();if(rb){rb.isKinematic=false;rb.useGravity=true;rb.WakeUp();}}Estado("Hemorragia controlada · ahora extrae el coágulo simulado con la pinza");
    }
    // Toma el coágulo con las pinzas de extracción.
    void TomarCoagulo()
    {
        if(!pinzaEnMano||!pinzaExtraccion||!coagulo)return;
        Vector3 puntaFrontal=pinzaExtraccion.position+pinzaExtraccion.forward*.14f;
        Vector3 puntaTrasera=pinzaExtraccion.position-pinzaExtraccion.forward*.14f;
        Vector3 punta=Vector3.SqrMagnitude(puntaFrontal-coagulo.position)<=Vector3.SqrMagnitude(puntaTrasera-coagulo.position)?puntaFrontal:puntaTrasera;
        if(Vector3.Distance(punta,coagulo.position)>.34f){Estado("Acerca cualquiera de las dos puntas de la pinza al coágulo y pulsa T");return;}
        var pieza=coagulo.GetComponent<NodoFisicoVR>();var rbPinza=pinzaExtraccion.GetComponent<Rigidbody>();
        coaguloEnPinza=pieza&&pieza.Agarrar(rbPinza,punta);
        if(coaguloEnPinza){paso=6;if(zonaCoagulo)zonaCoagulo.gameObject.SetActive(true);Estado("Coágulo sujeto · deposítalo en la bandeja marcada fuera de la cavidad");}
    }
    // Deposita el coágulo en la bandeja y prepara el cierre de la herida.
    void DepositarCoagulo()
    {
        if(!coaguloEnPinza||!coagulo||!zonaCoagulo||Vector3.Distance(coagulo.position,zonaCoagulo.position)>.24f){Estado("Lleva el coágulo hasta la bandeja verde");return;}
        var nodo=coagulo.GetComponent<NodoFisicoVR>();if(nodo)nodo.GuardarEnCampo();coagulo.position=zonaCoagulo.position;coaguloEnPinza=false;paso=7;
        pinzaEnMano=false;SoltarFisico(pinzaExtraccion,true);
        if(hemostato)hemostato.gameObject.SetActive(false);if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(false);if(gasa)gasa.gameObject.SetActive(true);
        Estado("Extracción completa · toma la gasa y cierra el campo");
    }
    // Coloca la gasa, cierra la herida y completa el procedimiento.
    void CerrarHeridaConGasa()
    {
        if(paso!=7||!gasaEnMano||!gasa||!zonaHerida)return;
        if(Vector3.Distance(gasa.position,zonaHerida.position)>.42f)
        {
            Estado("Acerca la gasa al marcador amarillo sobre la herida y pulsa T");
            return;
        }
        paso=8;gasaEnMano=false;SoltarFisico(gasa,true);MostrarOrganos(false);
        if(zonaHerida)zonaHerida.gameObject.SetActive(false);
        Estado("Cierre completado · pulsa T o U para ir al nivel 2");
    }
    // Resalta temporalmente el órgano que está siendo revisado.
    void AnimarOrgano(Renderer[] renderizadores,bool revisado)
    {
        if(renderizadores==null)return;float pulso=1f+Mathf.Sin(tiempo*1.8f)*.04f;
        foreach(var render in renderizadores)if(render&&render.sharedMaterial)
        {
            Color baseColor=render.sharedMaterial.color;
            if(revisado)baseColor=Color.Lerp(baseColor,new Color(.88f,.61f,.35f),.55f);
            Color color=baseColor*pulso;render.GetPropertyBlock(bloqueMaterial);
            bloqueMaterial.SetColor("_BaseColor",color);bloqueMaterial.SetColor("_Color",color);render.SetPropertyBlock(bloqueMaterial);
        }
    }
    // Activa o desactiva todos los colliders de una pieza anatómica.
    void ConfigurarColision(Transform t,bool activa){if(!t)return;foreach(var c in t.GetComponentsInChildren<Collider>())c.enabled=activa;}
    // Mueve al jugador usando el CharacterController y la dirección de la cámara.
    void Mover(Vector2 eje)
    {
        if(!jugador||!camara)return;
        Vector3 f=Vector3.ProjectOnPlane(camara.forward,Vector3.up).normalized;
        Vector3 d=Vector3.ProjectOnPlane(camara.right,Vector3.up).normalized;
        Vector3 desplazamiento=(f*eje.y+d*eje.x)*(Time.deltaTime*1.05f);
        if(controladorJugador&&controladorJugador.enabled)controladorJugador.Move(desplazamiento);
        else jugador.position+=desplazamiento;
        Vector3 limitada=jugador.position;
        limitada.x=Mathf.Clamp(limitada.x,-3.65f,3.65f);
        limitada.z=Mathf.Clamp(limitada.z,-3.65f,3.65f);
        if(!controladorJugador)limitada.y=0;
        jugador.position=limitada;
    }
    // Actualiza el texto grande de instrucciones.
    void Mostrar(string s){if(instrucciones)instrucciones.text=s;}
    // Actualiza el texto de estado de la fase actual.
    void Estado(string s){if(estado)estado.text=s;}
}

