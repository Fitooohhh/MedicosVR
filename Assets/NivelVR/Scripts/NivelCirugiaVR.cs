// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Controles Touch y práctica quirúrgica simulada del primer nivel
public class NivelCirugiaVR : NivelVRBase
{
    // Buffer reutilizable para detectar varios impactos sin generar memoria cada frame.
    static readonly RaycastHit[] resultadosRayo=new RaycastHit[32];
    // Referencias del jugador, cámara y manos.
    [SerializeField] public Transform jugador, camara, manoIzquierda, manoDerecha;
    // Elementos clínicos y herramientas del nivel.
    [SerializeField] public Transform pechoPaciente, lampara, trazoMonitor;
    [SerializeField] public Transform bisturi, separador, gasa;
    [SerializeField] public Transform pinzaExtraccion, hemostato;
    [SerializeField] public Transform cubiertaAbdominal, cavidadAbdominal, bordeIzquierdo, bordeDerecho, zonaIncision, zonaRetraccion, zonaHerida;
    [SerializeField] public Transform zonaCoagulo, zonaSangrado, marcadorHemorragia, coagulo;
    [SerializeField] public Transform higado, estomago, intestino, rinones;
    [SerializeField] public TextMesh instrucciones, estado;
    [SerializeField] public LineRenderer rayo;
    [SerializeField] public string escenaSiguiente;

    // Dispositivos XR encontrados en el visor o en Meta XR Simulator.
    readonly List<InputDevice> dispositivos=new List<InputDevice>();
    // Fases: 0 monitor, 1 corte, 2 separador, 3 órganos, 4 hemostasia, 5 sujetar coágulo, 6 depositarlo, 7 cierre, 8 salida.
    int paso, organoActual;
    bool gatilloDerecho, gripDerecho, gripIzquierdo;
    bool gatilloDerechoAnterior, gripDerechoAnterior, gripIzquierdoAnterior, botonBAnterior, botonAAnterior;
    bool bisturiEnMano, separadorEnMano, gasaEnMano, pinzaEnMano, hemostatoEnMano, coaguloEnPinza, sangradoControlado;
    Transform organoEnMano;
    Transform monitorCompleto,pantallaMonitor,puntoSalida,marcadorObjetivo;
    bool organoEnManoIzquierda;
    Transform trazoCorteVisual;
    bool animarOrganos;
    bool organoResaltadoHigado,organoResaltadoEstomago,organoResaltadoIntestino;
    bool giroAnterior, tienePosicionCorte;
    float tiempo, pausaGiro, avanceCorte, tiempoHemorragia, progresoHemostasia, estabilidad=100f, tiempoTexto, progresoApertura, inclinacionCamara;
    Vector3 escalaPecho, posicionTrazo, ultimaPosicionCorte, bordeIzqInicial, bordeDerInicial;
    Quaternion giroLampara, giroHerramienta;
    Renderer[] renderHigado,renderEstomago,renderIntestino;
    MaterialPropertyBlock bloqueMaterial;
    LineRenderer ecgAnimado;
    Vector3 destinoManoIzquierda,destinoManoDerecha,direccionMandoDerecho;
    Quaternion giroManoIzquierda,giroManoDerecha;
    bool manoIzquierdaRastreada,manoDerechaRastreada,modoPC;
    CharacterController controladorJugador;
    // Radio de asistencia para que los objetivos pequeños respondan mejor en Quest.
    [SerializeField] public float escalaCampoModelado=1f;
    float LargoCorte => .42f*escalaCampoModelado;
    const float LimiteHemorragia=38f, TiempoHemostasia=1.35f, RadioApuntadoSuave=.16f, DistanciaHemostasia=.48f;

    // Inicializa la escena, prepara la física, la interfaz y el estado inicial del paciente.
    // Inicializa el componente y prepara sus referencias y estado inicial. (Start).
void Start()
    {
        PrepararEscenaFisica();
        CompletarParedesYColisionDelJugador();
        AjustarColisionPaciente();
        CrearVisualDeCorte();
        CrearMarcadorDeObjetivo();
        ConfigurarRayoDeInteraccion();
        OcultarVisualIncisionFlotante();
        if(!FindObjectOfType<EstiloVisualQuest>())gameObject.AddComponent<EstiloVisualQuest>();
        ConfigurarPanelDeFases();
        if(pechoPaciente) escalaPecho=pechoPaciente.localScale;
        AjustarTrazoMonitor();
        if(trazoMonitor) posicionTrazo=trazoMonitor.localPosition;
        if(lampara) giroLampara=lampara.localRotation;
        if(camara)inclinacionCamara=NormalizarAngulo(camara.localEulerAngles.x);
        if(higado)renderHigado=higado.GetComponentsInChildren<Renderer>();if(estomago)renderEstomago=estomago.GetComponentsInChildren<Renderer>();if(intestino)renderIntestino=intestino.GetComponentsInChildren<Renderer>();
        bloqueMaterial=new MaterialPropertyBlock();
        if(bordeIzquierdo)bordeIzqInicial=bordeIzquierdo.localPosition;if(bordeDerecho)bordeDerInicial=bordeDerecho.localPosition;
        Mostrar("NIVEL 1 · CIRUGÍA EN QUIRÓFANO\n\nFASE 1: Revisa el monitor\nFASE 2: Toma el bisturí y realiza la incisión\nFASE 3: Toma el separador y abre el campo\nFASE 4: Revisa hígado, estómago e intestino\nFASE 5: Controla la hemorragia con el hemostato\nFASE 6: Extrae el coágulo con la pinza\nFASE 7: Deposita el coágulo en la bandeja\nFASE 8: Coloca la gasa y cierra la herida");
        Estado("FASE ACTUAL: 1/8 · Revisa el monitor");
        if(cavidadAbdominal)cavidadAbdominal.gameObject.SetActive(false);
        if(cubiertaAbdominal)cubiertaAbdominal.gameObject.SetActive(true);
        if(zonaRetraccion)zonaRetraccion.gameObject.SetActive(false);
        MostrarOrganos(false);
        if(bordeIzquierdo)bordeIzquierdo.gameObject.SetActive(false);if(bordeDerecho)bordeDerecho.gameObject.SetActive(false);
        if(coagulo)coagulo.gameObject.SetActive(false);if(zonaCoagulo)zonaCoagulo.gameObject.SetActive(false);
        if(zonaSangrado)zonaSangrado.gameObject.SetActive(false);if(marcadorHemorragia)marcadorHemorragia.gameObject.SetActive(false);if(rinones)rinones.gameObject.SetActive(false);
        // El indicador debe nacer exactamente sobre la fuga del abdomen, aunque
        // la escena conserve una posición antigua del marcador.
        ReubicarMarcadorHemorragia();
        if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(false);if(hemostato)hemostato.gameObject.SetActive(false);
        // El separador aparece únicamente después de completar la incisión.
        if(separador)separador.gameObject.SetActive(false);
    }

    // Añade paredes faltantes y configura el CharacterController del jugador.
    // Marca la operación indicada como completada. (CompletarParedesYColisionDelJugador).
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
            if(jugador.localScale.x<1.05f)jugador.localScale*=1.08f;
            controladorJugador=jugador.GetComponent<CharacterController>();
            if(!controladorJugador)controladorJugador=jugador.gameObject.AddComponent<CharacterController>();
            controladorJugador.radius=.16f;
            controladorJugador.height=1.75f;
            controladorJugador.center=new Vector3(0,.875f,0);
            controladorJugador.skinWidth=.11f;
            controladorJugador.stepOffset=.18f;
            controladorJugador.slopeLimit=45f;
        }
    }
    // Permite que el jugador se acerque y penetre ligeramente el torso sin
    // atravesarlo por completo. Las paredes y el suelo conservan su colisión.
    // Corrige los valores para alcanzar el resultado deseado. (AjustarColisionPaciente).
void AjustarColisionPaciente()
    {
        if(!pechoPaciente)pechoPaciente=Buscar("Torso_del_paciente");
        if(!pechoPaciente)return;
        var collider=pechoPaciente.GetComponent<SphereCollider>();
        if(collider&&!collider.isTrigger)collider.radius=.34f;
    }
    // Ajusta tamaño, color y orientación de los textos usados en PC.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarTextosPC).
void ConfigurarTextosPC()
    {
        if(instrucciones){instrucciones.transform.localRotation=Quaternion.identity;instrucciones.characterSize=.012f;instrucciones.lineSpacing=.84f;instrucciones.fontSize=68;instrucciones.fontStyle=FontStyle.Bold;instrucciones.color=new Color(.92f,.97f,1f);}
        if(estado){estado.transform.localRotation=Quaternion.identity;estado.characterSize=.0065f;estado.fontSize=62;estado.fontStyle=FontStyle.Bold;estado.color=new Color(.2f,1f,.72f);}
        var salida=GameObject.Find("Texto_de_salida");
        if(salida){var texto=salida.GetComponent<TextMesh>();if(texto){salida.transform.localRotation=Quaternion.identity;texto.characterSize=.012f;texto.fontSize=72;texto.fontStyle=FontStyle.Bold;texto.color=new Color(.3f,1f,.78f);}}
    }
    // Construye el panel dividido con las ocho fases de cirugía.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarPanelDeFases).
void ConfigurarPanelDeFases()
    {
        ConfigurarTextosPC();
        var objetoPanel=GameObject.Find("Panel_de_instrucciones");
        if(!objetoPanel)return;
        Transform panel=objetoPanel.transform;
        if(instrucciones)instrucciones.gameObject.SetActive(false);
        if(estado)estado.gameObject.SetActive(false);

        bool quest=Application.platform==RuntimePlatform.Android;
        float titulo=quest?.020f:.0135f;
        float fase=quest?.014f:.0095f;
        float estadoPanel=quest?.012f:.0085f;
        CrearTextoDePanel("Titulo_de_fases",panel,new Vector3(0,.35f,-.56f),
            "NIVEL 1 · CIRUGÍA EN QUIRÓFANO",titulo,quest?82:72,TextAnchor.MiddleCenter,Color.white);
        CrearTextoDePanel("Fases_1_a_4",panel,new Vector3(-.255f,.16f,-.56f),
            "FASE 1  Revisar el monitor\nFASE 2  Realizar la incisión\nFASE 3  Abrir con el separador\nFASE 4  Revisar los órganos",
            fase,quest?72:62,TextAnchor.UpperCenter,Color.white);
        CrearTextoDePanel("Fases_5_a_8",panel,new Vector3(.255f,.16f,-.56f),
            "FASE 5  Controlar la hemorragia\nFASE 6  Extraer el coágulo\nFASE 7  Depositarlo en la bandeja\nFASE 8  Colocar la gasa y cerrar",
            fase,quest?72:62,TextAnchor.UpperCenter,Color.white);
        estado=CrearTextoDePanel("Estado_actual_del_panel",panel,new Vector3(0,-.47f,-.56f),
            "FASE ACTUAL: 1/8 · Revisa el monitor",quest?.0095f:estadoPanel,quest?64:62,TextAnchor.MiddleCenter,new Color(.2f,1f,.95f));
        CrearDivisorDelPanel(panel);
    }
    // Crea un texto orientado según el panel de instrucciones.
    // Construye objetos o elementos de la escena. (CrearTextoDePanel).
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
    // Construye objetos o elementos de la escena. (CrearDivisorDelPanel).
void CrearDivisorDelPanel(Transform panel)
    {
        var divisor=GameObject.CreatePrimitive(PrimitiveType.Cube);divisor.name="Divisor_de_fases";
        divisor.transform.SetPositionAndRotation(panel.TransformPoint(new Vector3(0,-.01f,-.57f)),panel.rotation);
        divisor.transform.localScale=new Vector3(.012f,.48f,.008f);
        var col=divisor.GetComponent<Collider>();if(col)Destroy(col);
        var render=divisor.GetComponent<Renderer>();if(render){render.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));render.sharedMaterial.color=new Color(.72f,.8f,.84f,.8f);}
    }
    // Encuentra o crea herramientas, órganos, zonas de interacción y cuerpos físicos.
    // Configura los objetos antes de iniciar la mecánica. (PrepararEscenaFisica).
void PrepararEscenaFisica()
    {
        Transform raiz=higado?higado.parent:transform;
        if(!raiz)raiz=transform;
        var objetoMonitor=GameObject.Find("Monitor_Signos_Vitales");monitorCompleto=objetoMonitor?objetoMonitor.transform:Buscar("Pantalla_del_monitor");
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
        // Los órganos empiezan ocultos y quietos. NodoFisicoVR los libera al agarrarlos.
        FijarEnMesa(higado);FijarEnMesa(estomago);FijarEnMesa(intestino);FijarEnMesa(coagulo);
        AlinearCoaguloYBandeja();
        AlinearPinzasEnMesa();
        AlinearGuiasConPaciente();
        AlinearCoaguloYBandeja();
        PrepararMano(manoIzquierda);PrepararMano(manoDerecha);
        OcultarGeometriaDeMandos();
    }

    // Conserva los transforms para el rayo y el agarre, pero oculta los
    // modelos de los mandos: el jugador verá únicamente el rayo azul.
    // Desactiva u oculta el elemento indicado. (OcultarGeometriaDeMandos).
void OcultarGeometriaDeMandos()
    {
        foreach(var mano in new[]{manoIzquierda,manoDerecha})
            if(mano)foreach(var render in mano.GetComponentsInChildren<Renderer>(true))render.enabled=false;
    }

    // El modelo importado de la zona de incisión conserva una copia antigua
    // que aparece flotando al comenzar. La incisión se representa con la guía
    // roja generada por el nivel, así que ocultamos solo esa malla sobrante.
    // Desactiva u oculta el elemento indicado. (OcultarVisualIncisionFlotante).
void OcultarVisualIncisionFlotante()
    {
        var todos=FindObjectsOfType<Transform>(true);
        foreach(var objeto in todos)
            if(objeto.name.IndexOf("Modelo_nuevo_Zona_de_Incision",System.StringComparison.OrdinalIgnoreCase)>=0||
               objeto.name.IndexOf("Zona_de_Incision",System.StringComparison.OrdinalIgnoreCase)>=0||
               objeto.name.IndexOf("Pulmon",System.StringComparison.OrdinalIgnoreCase)>=0||
               objeto.name.IndexOf("Pulmón",System.StringComparison.OrdinalIgnoreCase)>=0)
                foreach(var render in objeto.GetComponentsInChildren<Renderer>(true))render.enabled=false;
    }
    // Coloca una herramienta en su pose inicial y la deja fija sobre la mesa.
    // Implementa la operación FijarEnMesa de este componente.
void FijarEnMesa(Transform objeto){var nodo=objeto?objeto.GetComponent<NodoFisicoVR>():null;if(nodo)nodo.RegresarAPosicionSegura();}

    // Corrige la posición u orientación para que coincida con el objetivo. (AlinearPinzasEnMesa).
void AlinearPinzasEnMesa()
    {
        Transform mesa=Buscar("Bandeja_de_acero");if(!mesa)mesa=Buscar("Bandeja_instrumental");if(!mesa)mesa=Buscar("Mesa_Instrumental");
        if(!mesa)return;
        var renderizadores=mesa.GetComponentsInChildren<Renderer>(true);if(renderizadores.Length==0)return;
        Bounds limites=renderizadores[0].bounds;for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);
        Vector3 baseMesa=new Vector3(limites.center.x,limites.max.y+.055f,limites.center.z);
        if(pinzaExtraccion){pinzaExtraccion.position=baseMesa+mesa.right*.18f;pinzaExtraccion.rotation=mesa.rotation;var nodo=pinzaExtraccion.GetComponent<NodoFisicoVR>();if(nodo)nodo.ActualizarPosicionSegura(pinzaExtraccion.position,pinzaExtraccion.rotation);}
        if(hemostato){hemostato.position=baseMesa-mesa.right*.18f;hemostato.rotation=mesa.rotation;var nodo=hemostato.GetComponent<NodoFisicoVR>();if(nodo)nodo.ActualizarPosicionSegura(hemostato.position,hemostato.rotation);}
    }

    // El separador tiene un objeto lógico para la interacción y un modelo
    // visual importado. Ocultamos solo la malla antigua para evitar que se
    // vean dos separadores superpuestos.
    // Desactiva u oculta el elemento indicado. (OcultarVisualDuplicadoSeparador).
void OcultarVisualDuplicadoSeparador()
    {
        if(!separador)return;
        Transform modelo=separador.Find("Modelo_nuevo_Separador_Abdominal");
        if(!modelo)return;
        foreach(var render in separador.GetComponentsInChildren<Renderer>(true))
        {
            if(modelo&&render.transform.IsChildOf(modelo))render.enabled=true;
            else if(render.transform!=separador)render.enabled=false;
        }
        var todos=FindObjectsOfType<Transform>(true);
        foreach(var objeto in todos)
            if(objeto!=separador&&objeto.name.IndexOf("Separador",System.StringComparison.OrdinalIgnoreCase)>=0&&!objeto.IsChildOf(separador))
                foreach(var render in objeto.GetComponentsInChildren<Renderer>(true))render.enabled=false;
    }

    // Alinea la pieza y su objetivo con la geometría visible del quirófano.
    // Las posiciones serializadas pueden quedar desfasadas al cambiar el paciente
    // o al ejecutar una escena importada en Quest.
    // Corrige la posición u orientación para que coincida con el objetivo. (AlinearCoaguloYBandeja).
void AlinearCoaguloYBandeja()
    {
        if(!coagulo||!zonaCoagulo||!zonaSangrado)return;

        // El coágulo nace dentro de la cavidad, justo sobre la zona de sangrado.
        Vector3 posicionCoagulo=zonaSangrado.position+zonaSangrado.up*.12f;
        coagulo.position=posicionCoagulo;
        coagulo.rotation=zonaSangrado.rotation;
        var nodoCoagulo=coagulo.GetComponent<NodoFisicoVR>();
        if(nodoCoagulo)nodoCoagulo.ActualizarPosicionSegura(coagulo.position,coagulo.rotation);

        // El objetivo se coloca encima de la bandeja instrumental real, no en una
        // coordenada fija que puede quedar lejos al cambiar el modelo de mesa.
        Transform bandeja=Buscar("Bandeja_de_acero");
        if(!bandeja)bandeja=Buscar("Bandeja_instrumental");
        if(!bandeja)bandeja=Buscar("Mesa_Instrumental");
        if(bandeja)
        {
            var renderizadores=bandeja.GetComponentsInChildren<Renderer>(true);
            if(renderizadores.Length>0)
            {
                Bounds limites=renderizadores[0].bounds;
                for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);
                zonaCoagulo.position=new Vector3(limites.center.x,limites.max.y+.035f,limites.center.z);
                zonaCoagulo.rotation=bandeja.rotation;
            }
        }
    }

    // Mantiene las guías de incisión y hemorragia sobre el abdomen real.
    // Algunas posiciones antiguas de la escena apuntaban al quirófano y por eso
    // aparecían flotando detrás del monitor.
    // Corrige la posición u orientación para que coincida con el objetivo. (AlinearGuiasConPaciente).
void AlinearGuiasConPaciente()
    {
        if(!zonaSangrado)return;
        if(pechoPaciente)
        {
            var renderizadores=pechoPaciente.GetComponentsInChildren<Renderer>(true);
            if(renderizadores.Length>0)
            {
                Bounds limites=renderizadores[0].bounds;
                for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);
                zonaSangrado.position=limites.center+Vector3.up*.015f;
                zonaSangrado.rotation=Quaternion.identity;
            }
        }
        if(zonaIncision)
        {
            zonaIncision.position=zonaSangrado.position-zonaSangrado.up*.018f;
            zonaIncision.rotation=zonaSangrado.rotation;
        }
        ReubicarMarcadorHemorragia();
    }
    // Reubica el trazo ECG sobre la pantalla real del monitor, incluso si el prefab
    // importado tiene una posición distinta cuando se ejecuta en Quest.
    // Corrige los valores para alcanzar el resultado deseado. (AjustarTrazoMonitor).
void AjustarTrazoMonitor()
    {
        if(!trazoMonitor)return;
        pantallaMonitor=Buscar("Pantalla_del_monitor");
        if(!pantallaMonitor)return;
        // El ECG queda dentro de la jerarquía de la pantalla, no en el suelo ni
        // en la jerarquía general del quirófano.
        trazoMonitor.SetParent(pantallaMonitor,false);
        trazoMonitor.localPosition=new Vector3(0,-.10f,-.80f);
        trazoMonitor.localRotation=Quaternion.identity;
        trazoMonitor.localScale=new Vector3(.78f,.05f,.50f);
        var render=trazoMonitor.GetComponent<Renderer>();
        if(render)render.enabled=false;

        // El objeto original era una barra estática. Lo ocultamos y creamos una
        // línea ECG real para que el movimiento sea visible en Quest y en el
        // simulador, sin depender del material del modelo importado.
        var objetoECG=new GameObject("ECG_animado_en_monitor");
        objetoECG.transform.SetParent(pantallaMonitor,false);
        // La cara visible del monitor queda hacia -Z en Quest. Mantener la
        // línea cerca de esa superficie evita que se vea detrás del monitor.
        objetoECG.transform.localPosition=new Vector3(0,-.10f,-.035f);
        objetoECG.transform.localRotation=Quaternion.identity;
        objetoECG.transform.localScale=Vector3.one;
        ecgAnimado=objetoECG.AddComponent<LineRenderer>();
        ecgAnimado.useWorldSpace=false;
        ecgAnimado.positionCount=48;
        ecgAnimado.startWidth=.055f;
        ecgAnimado.endWidth=.055f;
        ecgAnimado.numCapVertices=4;
        ecgAnimado.numCornerVertices=4;
        ecgAnimado.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        ecgAnimado.receiveShadows=false;
        var shaderECG=Shader.Find("Universal Render Pipeline/Unlit");if(!shaderECG)shaderECG=Shader.Find("Sprites/Default");
        if(shaderECG){ecgAnimado.material=new Material(shaderECG);if(ecgAnimado.material.HasProperty("_BaseColor"))ecgAnimado.material.SetColor("_BaseColor",new Color(.05f,1f,.55f,1f));}
        ecgAnimado.startColor=new Color(.05f,1f,.55f,1f);
        ecgAnimado.endColor=new Color(.15f,1f,.8f,1f);
        ActualizarFormaECG();
    }
    // Mantiene el ECG pegado a la pantalla mientras anima su recorrido horizontal.
    // Implementa la operación MantenerTrazoEnPantalla de este componente.
void MantenerTrazoEnPantalla()
    {
        if(!pantallaMonitor)return;
        if(ecgAnimado){ActualizarFormaECG();return;}
        if(trazoMonitor)trazoMonitor.localPosition=new Vector3(Mathf.PingPong(tiempo*2.4f,.42f)-.21f,-.10f,-.035f);
    }
    // Dibuja una onda pulsante y claramente animada sobre el monitor.
    // Refresca el estado o la representación en pantalla. (ActualizarFormaECG).
void ActualizarFormaECG()
    {
        if(!ecgAnimado)return;
        const int puntos=48;
        for(int i=0;i<puntos;i++)
        {
            float progreso=i/(float)(puntos-1);
            float x=Mathf.Lerp(-.78f,.78f,progreso);
            float fase=x*8.5f-tiempo*5.5f;
            float onda=Mathf.Sin(fase)*.075f;
            float pulso=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(fase*.72f)),22f)*.34f;
            float y=onda+pulso;
            // La pantalla usa X-Z como plano visible; en Y la onda queda de canto.
            ecgAnimado.SetPosition(i,new Vector3(x,0,y));
        }
    }
    // Configura un rayo brillante y visible tanto en el simulador como en Quest.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarRayoDeInteraccion).
void ConfigurarRayoDeInteraccion()
    {
        if(!rayo)return;
        rayo.positionCount=2;rayo.useWorldSpace=true;rayo.startWidth=.014f;rayo.endWidth=.006f;
        var shader=Shader.Find("Sprites/Default");if(!shader)shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(shader)rayo.material=new Material(shader);
        rayo.startColor=new Color(.12f,.95f,1f,.95f);rayo.endColor=new Color(.12f,.75f,1f,.45f);
    }
    // Amplía la zona trigger para que el jugador pueda tomar el objeto con más facilidad.
    // Implementa la operación AmpliarZonaDeAgarre de este componente.
void AmpliarZonaDeAgarre(Transform objeto,float radio)
    {
        if(!objeto)return;var zona=objeto.gameObject.AddComponent<SphereCollider>();zona.radius=radio;zona.isTrigger=true;
    }
    // Busca un objeto de la escena por nombre y devuelve su Transform.
    // Localiza un objeto o componente. (Buscar).
Transform Buscar(string nombre){return BuscarObjetoEscena(nombre);}
    // Sustituye una cavidad antigua por una versión sencilla y estable para la práctica.
    // Configura los objetos antes de iniciar la mecánica. (PrepararCavidadAntigua).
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
    // Configura los objetos antes de iniciar la mecánica. (PrepararMano).
void PrepararMano(Transform mano)
    {
        if(!mano)return;var rb=mano.GetComponent<Rigidbody>();if(!rb)rb=mano.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        var col=mano.GetComponent<SphereCollider>();if(!col)col=mano.gameObject.AddComponent<SphereCollider>();col.radius=.085f;col.isTrigger=true;
    }
    // Añade Rigidbody, colliders convexos y NodoFisicoVR a un objeto interactivo.
    // Configura los objetos antes de iniciar la mecánica. (PrepararCuerpoFisico).
void PrepararCuerpoFisico(Transform raiz,float masa,bool gravedad)
    {
        if(!raiz)return;var rb=raiz.GetComponent<Rigidbody>();if(!rb)rb=raiz.gameObject.AddComponent<Rigidbody>();rb.mass=masa;rb.useGravity=gravedad;rb.isKinematic=false;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        foreach(var m in raiz.GetComponentsInChildren<MeshCollider>())m.convex=true;
        if(!raiz.GetComponentInChildren<Collider>())raiz.gameObject.AddComponent<SphereCollider>();
        if(!raiz.GetComponent<NodoFisicoVR>())raiz.gameObject.AddComponent<NodoFisicoVR>();
    }
    // Crea una pinza simple y la etiqueta con el tipo de interacción indicado.
    // Construye objetos o elementos de la escena. (CrearPinzaFisica).
GameObject CrearPinzaFisica(string nombre,Transform raiz,Vector3 posicion,string tipo)
    {
        var m=new GameObject(nombre);m.transform.SetParent(raiz);m.transform.position=posicion;
        var rama1=CrearCubo("Rama_izquierda",m.transform,new Vector3(-.018f,0,0),new Vector3(.012f,.012f,.24f),new Color(.58f,.66f,.68f));
        var rama2=CrearCubo("Rama_derecha",m.transform,new Vector3(.018f,0,0),new Vector3(.012f,.012f,.24f),new Color(.58f,.66f,.68f));
        rama1.transform.localRotation=Quaternion.Euler(0,-7,0);rama2.transform.localRotation=Quaternion.Euler(0,7,0);
        var accion=m.AddComponent<AccionQuirurgica>();accion.tipo=tipo;return m;
    }
    // Crea el coágulo agarrable que se extrae durante la fase de pinza.
    // Construye objetos o elementos de la escena. (CrearCoaguloFisico).
GameObject CrearCoaguloFisico(Transform raiz)
    {
        var m=new GameObject("Coagulo_Simulado");m.transform.SetParent(raiz);m.transform.position=new Vector3(0,1.39f,.735f);var accion=m.AddComponent<AccionQuirurgica>();accion.tipo="coagulo";
        CrearEsfera("Fragmento_principal",m.transform,Vector3.zero,new Vector3(.105f,.075f,.09f),new Color(.22f,.018f,.025f));CrearEsfera("Fragmento_secundario",m.transform,new Vector3(.045f,.008f,.025f),new Vector3(.055f,.045f,.052f),new Color(.22f,.018f,.025f));return m;
    }
    // Crea una zona de objetivo visible y detectable por raycast.
    // Construye objetos o elementos de la escena. (CrearZonaFisica).
GameObject CrearZonaFisica(string nombre,Transform raiz,Vector3 posicion,Vector3 escala,string tipo,Color color)
    {
        var m=CrearCubo(nombre,raiz,posicion,escala,color);m.GetComponent<Collider>().isTrigger=true;var accion=m.AddComponent<AccionQuirurgica>();accion.tipo=tipo;return m;
    }
    // Crea un cubo con material de color para piezas simples del escenario.
    // Construye objetos o elementos de la escena. (CrearCubo).
GameObject CrearCubo(string nombre,Transform raiz,Vector3 posicion,Vector3 escala,Color color)
    {
        var m=GameObject.CreatePrimitive(PrimitiveType.Cube);m.name=nombre;m.transform.SetParent(raiz);m.transform.localPosition=posicion;m.transform.localScale=escala;var r=m.GetComponent<Renderer>();var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};r.sharedMaterial=mat;return m;
    }
    // Crea una esfera con material de color para marcadores y piezas anatómicas.
    // Construye objetos o elementos de la escena. (CrearEsfera).
GameObject CrearEsfera(string nombre,Transform raiz,Vector3 posicion,Vector3 escala,Color color)
    {
        var m=GameObject.CreatePrimitive(PrimitiveType.Sphere);m.name=nombre;m.transform.SetParent(raiz);m.transform.localPosition=posicion;m.transform.localScale=escala;var r=m.GetComponent<Renderer>();var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};r.sharedMaterial=mat;return m;
    }
    // Crea la línea visual que muestra el avance de la incisión.
    // Construye objetos o elementos de la escena. (CrearVisualDeCorte).
void CrearVisualDeCorte()
    {
        if(!zonaIncision||trazoCorteVisual)return;
        var linea=GameObject.CreatePrimitive(PrimitiveType.Cube);linea.name="Apertura_Visual_del_Corte";
        linea.transform.SetParent(zonaIncision.parent,true);linea.transform.position=zonaIncision.position+zonaIncision.up*.004f;linea.transform.rotation=zonaIncision.rotation;
        linea.transform.localScale=new Vector3(.006f,.012f,.028f);
        var col=linea.GetComponent<Collider>();if(col)col.enabled=false;
        var render=linea.GetComponent<Renderer>();render.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.48f,.015f,.02f)};
        trazoCorteVisual=linea.transform;trazoCorteVisual.gameObject.SetActive(false);
    }
    // Actualiza el largo y posición de la línea de corte según el progreso.
    // Refresca el estado o la representación en pantalla. (ActualizarVisualDeCorte).
void ActualizarVisualDeCorte()
    {
        if(!trazoCorteVisual||!zonaIncision)return;
        float p=Mathf.Clamp01(avanceCorte/LargoCorte);float largo=Mathf.Lerp(.006f,LargoCorte,p);
        // La línea queda sobre el pecho, no elevada por encima del paciente.
        trazoCorteVisual.position=zonaIncision.position+zonaIncision.right*(-LargoCorte*.5f+largo*.5f)+zonaIncision.up*.02f;
        trazoCorteVisual.rotation=zonaIncision.rotation;trazoCorteVisual.localScale=new Vector3(largo,.012f,.028f);
        trazoCorteVisual.gameObject.SetActive(true);
        var render=trazoCorteVisual.GetComponent<Renderer>();if(render)render.enabled=true;
    }
    // Crea la esfera amarilla que indica al jugador dónde actuar.
    // Construye objetos o elementos de la escena. (CrearMarcadorDeObjetivo).
void CrearMarcadorDeObjetivo()
    {
        var marcador=GameObject.CreatePrimitive(PrimitiveType.Sphere);marcador.name="Marcador_luminoso_del_objetivo";
        var col=marcador.GetComponent<Collider>();if(col)col.enabled=false;
        var render=marcador.GetComponent<Renderer>();
        var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)shader=Shader.Find("Standard");
        var material=new Material(shader);material.color=new Color(1f,.72f,.04f);
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",new Color(1f,.72f,.04f));
        if(material.HasProperty("_EmissionColor")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(1f,.42f,.015f)*2.2f);}
        render.sharedMaterial=material;render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;
        render.enabled=true;marcadorObjetivo=marcador.transform;marcadorObjetivo.localScale=Vector3.one*.14f;
    }
    // Selecciona el objeto o zona correspondiente a la fase actual.
    // Implementa la operación ObjetivoActual de este componente.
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
    // Refresca el estado o la representación en pantalla. (ActualizarMarcadorDeObjetivo).
void ActualizarMarcadorDeObjetivo()
    {
        if(!marcadorObjetivo)return;var objetivo=ObjetivoActual();
        if(!objetivo||!objetivo.gameObject.activeInHierarchy){marcadorObjetivo.gameObject.SetActive(false);return;}
        marcadorObjetivo.gameObject.SetActive(true);
        var renderizadores=objetivo.GetComponentsInChildren<Renderer>();
        Bounds limites=new Bounds(objetivo.position,Vector3.one*.05f);
        if(renderizadores.Length>0){limites=renderizadores[0].bounds;for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);}
        marcadorObjetivo.position=limites.center+Vector3.up*(limites.extents.y+.13f);
        float pulso=.13f+Mathf.PingPong(tiempo*1.8f,.055f);marcadorObjetivo.localScale=Vector3.one*pulso;
    }
    // Bucle principal de animaciones, entrada, interacción y progresión quirúrgica.
    // Actualiza la lógica del componente en cada frame. (Update).
void Update()
    {
        tiempo+=Time.deltaTime;
        if(pechoPaciente)pechoPaciente.localScale=escalaPecho+new Vector3(0,0,Mathf.Sin(tiempo*1.15f)*.018f);
        MantenerTrazoEnPantalla();
        if(lampara)lampara.localRotation=giroLampara*Quaternion.Euler(0,0,Mathf.Sin(tiempo*.3f)*.7f);
        if(animarOrganos){AnimarOrgano(renderHigado,organoResaltadoHigado);AnimarOrgano(renderEstomago,organoResaltadoEstomago);AnimarOrgano(renderIntestino,organoResaltadoIntestino);}
        ActualizarHemorragia();

        LeerDispositivos();
        if(Input.GetKeyDown(KeyCode.B))ElevarJugador();
        ActualizarMano(XRNode.LeftHand,manoIzquierda);
        ActualizarMano(XRNode.RightHand,manoDerecha);
        // Aplicar la pose también en Update evita que el mando visual se quede
        // congelado entre pasos de física cuando el jugador camina.
        MoverMandoFisico(manoIzquierda,manoIzquierdaRastreada,destinoManoIzquierda,giroManoIzquierda);
        MoverMandoFisico(manoDerecha,manoDerechaRastreada,destinoManoDerecha,giroManoDerecha);
        // En Quest no debemos reemplazar una pérdida momentánea de tracking por
        // manos virtuales pegadas a la cámara. Ese respaldo solo es para PC y
        // Meta XR Simulator.
        modoPC=Application.platform!=RuntimePlatform.Android&&!manoIzquierdaRastreada&&!manoDerechaRastreada;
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
    // Eleva al jugador ligeramente para ajustar la altura dentro del escenario.
    // Aumenta la altura del jugador u objeto. (ElevarJugador).
void ElevarJugador()
    {
        if(!jugador)return;
        jugador.position+=Vector3.up*.22f;
    }
    // Baja al jugador ligeramente con el botón B del mando derecho.
    // Reduce la altura del jugador u objeto. (BajarJugador).
void BajarJugador()
    {
        if(!jugador)return;
        jugador.position-=Vector3.up*.22f;
    }
    // Devuelve un ángulo Euler al intervalo -180..180.
    // Implementa la operación NormalizarAngulo de este componente.
float NormalizarAngulo(float angulo){while(angulo>180f)angulo-=360f;while(angulo<-180f)angulo+=360f;return angulo;}
    // Gira la vista de forma continua con el joystick derecho.
    // Rota la cámara, jugador u objeto. (GirarCamaraSuave).
void GirarCamaraSuave(Vector2 eje)
    {
        if(!jugador)return;
        const float sensibilidadYaw=125f,sensibilidadPitch=90f;
        jugador.Rotate(0,eje.x*sensibilidadYaw*Time.deltaTime,0,Space.World);
        if(!camara)return;
        inclinacionCamara=Mathf.Clamp(inclinacionCamara-eje.y*sensibilidadPitch*Time.deltaTime,-55f,55f);
        camara.localRotation=Quaternion.Euler(inclinacionCamara,0,0);
    }
    // Actualiza movimientos físicos de manos y objetos.
    // Actualiza la lógica física en el ciclo fijo de Unity. (FixedUpdate).
void FixedUpdate()
    {
        MoverMandoFisico(manoIzquierda,manoIzquierdaRastreada,destinoManoIzquierda,giroManoIzquierda);
        MoverMandoFisico(manoDerecha,manoDerechaRastreada,destinoManoDerecha,giroManoDerecha);
    }
    // Corrige la posición del rig después de que la cámara se haya movido.
    // Aplica ajustes después del movimiento y la actualización de cámara. (LateUpdate).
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
    // Desplaza el jugador u objeto según la entrada recibida. (MoverMandoFisico).
void MoverMandoFisico(Transform mano,bool rastreada,Vector3 destino,Quaternion giro)
    {
        if(!mano||!rastreada||!mano.gameObject.activeInHierarchy)return;
        mano.SetPositionAndRotation(destino,giro);
        var rb=mano.GetComponent<Rigidbody>();if(rb){rb.position=destino;rb.rotation=giro;}
    }
    // Lee botones, gatillos y agarres de ambos controladores XR.
    // Lee datos o entradas del sistema. (LeerDispositivos).
void LeerDispositivos()
    {
        gatilloDerecho=false;gripDerecho=false;gripIzquierdo=false;
        bool botonDerecho=false,agarreDerecho=false,botonBEste=false,botonAEste=false;float triggerDerecho=0,valorAgarreDerecho=0;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
        {
            d.TryGetFeatureValue(CommonUsages.triggerButton,out bool boton);d.TryGetFeatureValue(CommonUsages.trigger,out float trigger);
            d.TryGetFeatureValue(CommonUsages.gripButton,out bool agarre);d.TryGetFeatureValue(CommonUsages.grip,out float grip);
            d.TryGetFeatureValue(CommonUsages.secondaryButton,out bool botonB);d.TryGetFeatureValue(CommonUsages.primaryButton,out bool botonA);botonBEste|=botonB;botonAEste|=botonA;
            botonDerecho|=boton;triggerDerecho=Mathf.Max(triggerDerecho,trigger);agarreDerecho|=agarre;valorAgarreDerecho=Mathf.Max(valorAgarreDerecho,grip);
            break;
        }
        // En Quest el proveedor XR puede no exponer InputDevice en el primer frame.
        // OVRInput se consulta fuera del foreach para que los gatillos sigan funcionando.
        botonDerecho|=OVRInput.Get(OVRInput.RawButton.RIndexTrigger);
        triggerDerecho=Mathf.Max(triggerDerecho,OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger));
        agarreDerecho|=OVRInput.Get(OVRInput.RawButton.RHandTrigger);
        valorAgarreDerecho=Mathf.Max(valorAgarreDerecho,OVRInput.Get(OVRInput.RawAxis1D.RHandTrigger));
        botonBEste|=OVRInput.Get(OVRInput.RawButton.B);
        botonAEste|=OVRInput.Get(OVRInput.RawButton.A);
        if(botonAEste&&!botonAAnterior)ElevarJugador();
        if(botonBEste&&!botonBAnterior)BajarJugador();
        botonBAnterior=botonBEste;
        botonAAnterior=botonAEste;
        // El umbral moderado funciona con el valor analógico de Quest y con el simulador.
        gatilloDerecho=botonDerecho||triggerDerecho>.35f;gripDerecho=agarreDerecho||valorAgarreDerecho>.35f;
        if(gatilloDerecho&&!gatilloDerechoAnterior)
        {
            Debug.Log("[NivelCirugiaVR] Trigger derecho detectado");
            // Respaldo: si el perfil no entrega Grip, el gatillo permite tomar el objeto.
            bool teniaObjeto=HayObjetoEnManoDerecha();
            if(!modoPC&&!teniaObjeto&&paso>0&&paso<8)TomarHerramientaDerecha();
            if(teniaObjeto||!HayObjetoEnManoDerecha())AccionGatilloDerecho();
        }
        if(gripDerecho&&!gripDerechoAnterior)
        {
            Debug.Log("[NivelCirugiaVR] Grip derecho detectado");
            if(paso>=8)Continuar();
            else if(HayObjetoEnManoDerecha())SoltarHerramientaDerecha(true);
            else TomarHerramientaDerecha();
        }
        gripDerechoAnterior=gripDerecho;gatilloDerechoAnterior=gatilloDerecho;

        bool agarreIzquierdo=false;float valorAgarreIzquierdo=0;Vector2 ejeIzquierdo=Vector2.zero;bool tieneEjeIzquierdo=false;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.LeftHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
        {
            d.TryGetFeatureValue(CommonUsages.gripButton,out bool agarre);d.TryGetFeatureValue(CommonUsages.grip,out float grip);
            agarreIzquierdo|=agarre;valorAgarreIzquierdo=Mathf.Max(valorAgarreIzquierdo,grip);
            if(d.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 eje)){ejeIzquierdo=eje;tieneEjeIzquierdo=true;}
            break;
        }
        agarreIzquierdo|=OVRInput.Get(OVRInput.RawButton.LHandTrigger);
        valorAgarreIzquierdo=Mathf.Max(valorAgarreIzquierdo,OVRInput.Get(OVRInput.RawAxis1D.LHandTrigger));
        gripIzquierdo=agarreIzquierdo||valorAgarreIzquierdo>.35f;
        if(gripIzquierdo&&!gripIzquierdoAnterior)TomarConManoIzquierda();
        if(!gripIzquierdo&&gripIzquierdoAnterior)SoltarManoIzquierda();
        gripIzquierdoAnterior=gripIzquierdo;
        if(tieneEjeIzquierdo&&ejeIzquierdo.sqrMagnitude>.03f)Mover(ejeIzquierdo);
        Vector2 ejeGiro=Vector2.zero;bool tieneEjeGiro=false;
        dispositivos.Clear();InputDevices.GetDevicesAtXRNode(XRNode.RightHand,dispositivos);
        foreach(var d in dispositivos)if(d.isValid)
        {
            if(d.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 ejePrimario)&&ejePrimario.sqrMagnitude>ejeGiro.sqrMagnitude){ejeGiro=ejePrimario;tieneEjeGiro=true;}
            if(d.TryGetFeatureValue(CommonUsages.secondary2DAxis,out Vector2 ejeSecundario)&&ejeSecundario.sqrMagnitude>ejeGiro.sqrMagnitude){ejeGiro=ejeSecundario;tieneEjeGiro=true;}
            break;
        }
        Vector2 ejeQuest=OVRInput.Get(OVRInput.RawAxis2D.RThumbstick);if(ejeQuest.sqrMagnitude>ejeGiro.sqrMagnitude){ejeGiro=ejeQuest;tieneEjeGiro=true;}
        if(tieneEjeGiro&&ejeGiro.sqrMagnitude>.015f)GirarCamaraSuave(ejeGiro);
    }
    // Sincroniza posición y rotación de una mano con el nodo XR indicado.
    // Refresca el estado o la representación en pantalla. (ActualizarMano).
void ActualizarMano(XRNode nodo,Transform mano)
    {
        if(!mano||!jugador)return;dispositivos.Clear();InputDevices.GetDevicesAtXRNode(nodo,dispositivos);
        foreach(var d in dispositivos)if(d.isValid&&d.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 p)&&d.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion q))
        {
            if(d.TryGetFeatureValue(CommonUsages.isTracked,out bool seguimiento)&&!seguimiento)continue;
            if(nodo==XRNode.LeftHand){destinoManoIzquierda=jugador.TransformPoint(p);giroManoIzquierda=jugador.rotation*q;manoIzquierdaRastreada=true;}
            else{destinoManoDerecha=jugador.TransformPoint(p);giroManoDerecha=jugador.rotation*q;direccionMandoDerecho=giroManoDerecha*Vector3.forward;manoDerechaRastreada=true;}
            mano.gameObject.SetActive(true);return;
        }
        if(ObtenerPoseDeQuest(nodo,out Vector3 pose,out Quaternion rotacion))
        {
            if(nodo==XRNode.LeftHand){destinoManoIzquierda=jugador.TransformPoint(pose);giroManoIzquierda=jugador.rotation*rotacion;manoIzquierdaRastreada=true;}
            else{destinoManoDerecha=jugador.TransformPoint(pose);giroManoDerecha=jugador.rotation*rotacion;direccionMandoDerecho=giroManoDerecha*Vector3.forward;manoDerechaRastreada=true;}
            mano.gameObject.SetActive(true);return;
        }
        if(nodo==XRNode.LeftHand)manoIzquierdaRastreada=false;else manoDerechaRastreada=false;
        mano.gameObject.SetActive(false);
    }
    // Respaldo de pose para Quest cuando Unity XR todavía no publica el InputDevice.
    // Implementa la operación ObtenerPoseDeQuest de este componente.
bool ObtenerPoseDeQuest(XRNode nodo,out Vector3 posicion,out Quaternion rotacion)
    {
        posicion=Vector3.zero;rotacion=Quaternion.identity;
        var controlador=nodo==XRNode.LeftHand?OVRInput.Controller.LTouch:OVRInput.Controller.RTouch;
        if((OVRInput.GetConnectedControllers()&controlador)==0)return false;
        if(!OVRInput.GetControllerPositionTracked(controlador)&&!OVRInput.GetControllerOrientationTracked(controlador))return false;
        posicion=OVRInput.GetLocalControllerPosition(controlador);rotacion=OVRInput.GetLocalControllerRotation(controlador);
        return posicion.sqrMagnitude>.000001f||Quaternion.Angle(rotacion,Quaternion.identity)>.1f;
    }
    // Simula las dos manos delante de la cámara durante las pruebas en PC.
    // Refresca el estado o la representación en pantalla. (ActualizarManosPC).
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
    // Actualiza la representación visual de la interacción. (DibujarRayo).
void DibujarRayo()
    {
        if(!rayo)return;
        if(!manoDerecha||!manoDerecha.gameObject.activeInHierarchy)
        {
            if(!modoPC){rayo.enabled=false;return;}
            rayo.enabled=true;
            if(camara){rayo.SetPosition(0,camara.position);rayo.SetPosition(1,camara.position+camara.forward*3.2f);}return;
        }
        rayo.enabled=true;
        Vector3 inicio=manoDerecha.position;Vector3 direccion=direccionMandoDerecho.sqrMagnitude>.01f?direccionMandoDerecho.normalized:manoDerecha.forward;Vector3 fin=inicio+direccion*3.2f;
        if(LanzarRayo(manoDerecha,out RaycastHit h,3.2f))fin=h.point;
        rayo.SetPosition(0,inicio);rayo.SetPosition(1,fin);
    }
    // Busca el impacto interactivo más adecuado en la dirección de apuntado.
    // Ejecuta la acción o consulta indicada. (LanzarRayo).
bool LanzarRayo(Transform origen,out RaycastHit golpe,float distancia=3.2f)
    {
        golpe=default(RaycastHit);if(!origen)return false;
        Vector3 direccion=origen==manoDerecha&&direccionMandoDerecho.sqrMagnitude>.01f?direccionMandoDerecho.normalized:origen.forward;
        if(BuscarImpactoInteractivo(origen,direccion,distancia,out golpe))return true;
        // Respaldo de mirada para perfiles OpenXR cuya orientación visual del mando
        // no coincide con el eje del modelo personalizado.
        if(origen==manoDerecha&&camara&&BuscarImpactoInteractivo(camara,camara.forward,distancia+1.3f,out golpe))return true;
        return false;
    }
    // Busca primero con rayo y después con esfera, ignorando objetos no interactivos.
    // Localiza un objeto o componente. (BuscarImpactoInteractivo).
bool BuscarImpactoInteractivo(Transform origen,Vector3 direccion,float distancia,out RaycastHit golpe)
    {
        golpe=default(RaycastHit);if(!origen)return false;
        direccion.Normalize();Vector3 inicio=origen.position+direccion*.045f;
        int cantidad=Physics.RaycastNonAlloc(inicio,direccion,resultadosRayo,distancia,~0,QueryTriggerInteraction.Collide);
        int indice=-1;float mejor=float.MaxValue;
        for(int i=0;i<cantidad;i++)
        {
            var h=resultadosRayo[i];var accion=h.collider.GetComponentInParent<AccionQuirurgica>();
            if(!accion||EsHerramientaEnMano(accion.transform))continue;
            if(h.distance<mejor){mejor=h.distance;indice=i;}
        }
        if(indice>=0){golpe=resultadosRayo[indice];return true;}

        cantidad=Physics.SphereCastNonAlloc(inicio,RadioApuntadoSuave,direccion,resultadosRayo,distancia,~0,QueryTriggerInteraction.Collide);
        indice=-1;mejor=float.MaxValue;
        for(int i=0;i<cantidad;i++)
        {
            var h=resultadosRayo[i];var accion=h.collider.GetComponentInParent<AccionQuirurgica>();
            if(!accion||EsHerramientaEnMano(accion.transform))continue;
            if(h.distance<mejor){mejor=h.distance;indice=i;}
        }
        if(indice<0)return false;
        golpe=resultadosRayo[indice];return true;
    }
    // Comprueba si el objeto indicado ya está sujeto por la mano derecha.
    // Devuelve si el objeto o estado satisface la condición indicada. (EsHerramientaEnMano).
bool EsHerramientaEnMano(Transform t){return (bisturiEnMano&&bisturi&&t==bisturi)||(separadorEnMano&&separador&&t==separador)||(pinzaEnMano&&pinzaExtraccion&&t==pinzaExtraccion)||(hemostatoEnMano&&hemostato&&t==hemostato)||(gasaEnMano&&gasa&&t==gasa);}
    // Busca la herramienta más cercana y válida para el agarre asistido.
    // Localiza un objeto o componente. (BuscarParaAgarrar).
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
    // Localiza un objeto o componente. (BuscarParaAgarrarPC).
AccionQuirurgica BuscarParaAgarrarPC()
    {
        if(!camara)return null;
        if(LanzarRayo(camara,out RaycastHit golpe,4.5f))return golpe.collider.GetComponentInParent<AccionQuirurgica>();
        return null;
    }
    // Usa el gatillo derecho para cortar, activar pinzas o ejecutar una fase.
    // Implementa la operación AccionGatilloDerecho de este componente.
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
    // Procesa la acción del jugador sobre los objetivos. (Interactuar).
void Interactuar(Transform origen,bool visor)
    {
        if(!LanzarRayo(origen,out RaycastHit h))return;var a=h.collider.GetComponentInParent<AccionQuirurgica>();if(!a)return;
        if(a.tipo=="monitor")RevisarMonitor();else if(a.tipo=="siguiente")Continuar();
    }
    // Interacción equivalente para teclado y mouse.
    // Procesa la acción del jugador sobre los objetivos. (InteractuarPC).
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
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarHerramientaDerecha).
void TomarHerramientaDerecha()
    {
        if(!manoDerecha)return;var a=modoPC?BuscarParaAgarrarPC():BuscarParaAgarrar(manoDerecha);if(!a){if(modoPC)Estado("Apunta al objeto correcto con el centro de la vista y pulsa E");return;}
        if(paso==1&&a.tipo=="bisturi"&&bisturi){if(!TomarBisturiConPose()){Estado("Acércate a la mesa para tomar el bisturí");return;}bisturiEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*bisturi.rotation;Estado("Bisturí tomado · mantén el gatillo y recorre la guía");}
        // Implementa la operación if de este componente.
else if(paso==2&&a.tipo=="separador"&&separador){if(TomarFisico(separador,manoDerecha)){separadorEnMano=true;Estado("Separador tomado · llévalo al marcador amarillo");}}
        // Implementa la operación if de este componente.
else if(paso==3&&a.tipo.StartsWith("organo_")&&a.transform==OrganoEsperado()){if(!TomarFisico(a.transform,manoDerecha)){Estado("Acércate al órgano y usa el agarre para sujetarlo");return;}organoEnMano=a.transform;Estado("Órgano sujeto · inspecciónalo con cuidado y pulsa gatillo");}
        // Implementa la operación if de este componente.
else if(paso==4&&a.tipo=="pinza_hemostatica"&&hemostato){if(!TomarFisico(hemostato,manoDerecha)){Estado("Acércate a la mesa para tomar el hemostato");return;}hemostatoEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*hemostato.rotation;Estado("Hemostato tomado · pulsa y mantén sobre la fuga");}
        // Implementa la operación if de este componente.
else if((paso==5||paso==6)&&a.tipo=="pinza_extraccion"&&pinzaExtraccion){if(!TomarFisico(pinzaExtraccion,manoDerecha)){Estado("Acércate a la mesa para tomar la pinza de extracción");return;}pinzaEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*pinzaExtraccion.rotation;Estado(paso==5?"Pinza tomada · acerca las puntas al coágulo y pulsa gatillo":"Vuelve a tomar la pinza y sujeta el coágulo");}
        // Implementa la operación if de este componente.
else if(paso==7&&a.tipo=="gasa"&&gasa){if(!TomarFisico(gasa,manoDerecha)){Estado("Acércate a la mesa para tomar la gasa");return;}gasaEnMano=true;Estado("Gasa tomada · cúbrela sobre la zona de cierre y pulsa gatillo");}
        else if(paso==0&&a.tipo=="monitor")RevisarMonitor();
    }
    // Une físicamente un objeto a una mano y devuelve si el agarre fue correcto.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarFisico).
bool TomarFisico(Transform objeto,Transform mano)
    {
        if(!objeto||!mano||!mano.gameObject.activeInHierarchy)return false;
        var cuerpoMano=mano.GetComponent<Rigidbody>();
        // El rayo ya validó el objetivo: no bloqueamos el agarre por una
        // distancia artificial que hacía que el bisturí siguiera en la mesa.
        return cuerpoMano&&Interacciones.Tomar(objeto,cuerpoMano);
    }
    // Corrige la orientación del bisturí para que la hoja apunte correctamente.
    // Corrige la posición u orientación para que coincida con el objetivo. (AlinearBisturiConMano).
void AlinearBisturiConMano()
    {
        if(!bisturi||!manoDerecha)return;
        Vector3 direccion=direccionMandoDerecho.sqrMagnitude>.01f?direccionMandoDerecho.normalized:manoDerecha.forward;
        // El modelo importado puede tener la punta en el eje negativo. Tomamos
        // el eje real más largo y orientamos la punta en el mismo sentido del láser.
        Vector3 eje=EjeLongitudinalBisturi();
        bisturi.rotation=Quaternion.FromToRotation(-eje,direccion)*bisturi.rotation;
    }
    // Coloca el mango cerca de la mano y deja la hoja adelantada hacia el láser.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarBisturiConPose).
bool TomarBisturiConPose()
    {
        if(!bisturi||!manoDerecha)return false;
        AlinearBisturiConMano();
        var nodo=bisturi.GetComponent<NodoFisicoVR>();var cuerpoMano=manoDerecha.GetComponent<Rigidbody>();
        if(!nodo||!cuerpoMano)return false;
        Vector3 direccion=direccionMandoDerecho.sqrMagnitude>.01f?direccionMandoDerecho.normalized:manoDerecha.forward;
        Bounds limites=ObtenerLimitesBisturi();
        Vector3 desplazamientoCentro=limites.center-bisturi.position;
        Vector3 centroDeseado=manoDerecha.position+direccion*.22f;
        Vector3 posicionDeseada=centroDeseado-desplazamientoCentro;
        return nodo.AgarrarConPose(cuerpoMano,posicionDeseada,bisturi.rotation);
    }
    // Implementa la operación ObtenerLimitesBisturi de este componente.
Bounds ObtenerLimitesBisturi()
    {
        var renderizadores=bisturi.GetComponentsInChildren<Renderer>();
        if(renderizadores.Length==0)return new Bounds(bisturi.position,Vector3.one*.2f);
        Bounds limites=renderizadores[0].bounds;
        for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);
        return limites;
    }
    // Obtiene el eje longitudinal real del modelo, aunque el FBX no use X como
    // eje principal del objeto raíz.
    // Implementa la operación EjeLongitudinalBisturi de este componente.
Vector3 EjeLongitudinalBisturi()
    {
        if(!bisturi)return Vector3.right;
        Vector3 mejorEje=bisturi.right;float mayor=.0001f;
        foreach(var filtro in bisturi.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filtro.sharedMesh)continue;
            Vector3 tamano=filtro.sharedMesh.bounds.size;
            Vector3[] ejes={filtro.transform.right,filtro.transform.up,filtro.transform.forward};
            float[] largos={tamano.x*Mathf.Abs(filtro.transform.lossyScale.x),tamano.y*Mathf.Abs(filtro.transform.lossyScale.y),tamano.z*Mathf.Abs(filtro.transform.lossyScale.z)};
            for(int i=0;i<3;i++)if(largos[i]>mayor){mayor=largos[i];mejorEje=ejes[i];}
        }
        return mejorEje.normalized;
    }
    // Toma o prepara el separador abdominal para abrir el campo quirúrgico.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarSeparador).
void TomarSeparador()
    {
        if(paso!=2||!separador)return;
        Transform mano=manoIzquierda;
        var a=modoPC?BuscarParaAgarrarPC():BuscarParaAgarrar(mano);
        if(!(a&&a.tipo=="separador")){mano=manoDerecha;a=modoPC?BuscarParaAgarrarPC():BuscarParaAgarrar(mano);}
        if(a&&a.tipo=="separador"){if(!TomarFisico(separador,mano)){Estado("Acércate a la mesa para tomar el separador");return;}separadorEnMano=true;Estado("Separador tomado · apóyalo en el punto de retracción");}else if(modoPC)Estado("Apunta al separador con el centro de la vista y pulsa Q");
    }
    // Permite probar el agarre asistido desde el editor sin depender de XR real.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarHerramientaAsistidaEditor).
bool TomarHerramientaAsistidaEditor()
    {
        if(!manoDerecha)return false;
        if(paso==0){RevisarMonitor();return true;}
        if(paso==1&&bisturi&&!bisturiEnMano)
        {if(TomarBisturiConPose()){bisturiEnMano=true;giroHerramienta=Quaternion.Inverse(manoDerecha.rotation)*bisturi.rotation;Estado("Bisturí tomado · mantén el gatillo y recorre la guía");}return true;}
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
    // Implementa la operación AccionAsistidaEditor de este componente.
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
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarConManoIzquierda).
void TomarConManoIzquierda()
    {
        if(paso==2){TomarSeparador();return;}
        if(paso!=3||!manoIzquierda)return;var a=modoPC?BuscarParaAgarrarPC():BuscarParaAgarrar(manoIzquierda);if(!a||!a.tipo.StartsWith("organo_")||a.transform!=OrganoEsperado())return;
        if(!TomarFisico(a.transform,manoIzquierda)){Estado("Acércate al órgano y usa el agarre para sujetarlo");return;}
        organoEnMano=a.transform;organoEnManoIzquierda=true;Estado("Órgano sujeto con la mano izquierda · apunta con la derecha y pulsa gatillo");
    }
    // Indica si la mano derecha ya está ocupada por una herramienta u órgano.
    // Implementa la operación HayObjetoEnManoDerecha de este componente.
bool HayObjetoEnManoDerecha(){return bisturiEnMano||gasaEnMano||hemostatoEnMano||pinzaEnMano||separadorEnMano||(organoEnMano&&!organoEnManoIzquierda);}
    // Libera la herramienta activa y opcionalmente la devuelve a su mesa.
    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarHerramientaDerecha).
void SoltarHerramientaDerecha(bool regresarALaMesa=true)
    {
        bool soltandoCoagulo=coaguloEnPinza;
        if(bisturiEnMano){bisturiEnMano=false;SoltarFisico(bisturi,true);}
        if(gasaEnMano){gasaEnMano=false;SoltarFisico(gasa,true);}
        if(hemostatoEnMano){hemostatoEnMano=false;SoltarFisico(hemostato,true);}
        if(pinzaEnMano){pinzaEnMano=false;SoltarFisico(pinzaExtraccion,true);}
        if(separadorEnMano){separadorEnMano=false;SoltarFisico(separador,true);}
        var nodoCoagulo=coagulo?coagulo.GetComponent<NodoFisicoVR>():null;if(nodoCoagulo&&nodoCoagulo.estaAgarrado){SoltarFisico(coagulo,true);coaguloEnPinza=false;}
        if(soltandoCoagulo&&paso==6)
        {
            paso=5;
            if(zonaCoagulo)zonaCoagulo.gameObject.SetActive(false);
            Estado("Pinza y coágulo devueltos · vuelve a tomar la pinza y pulsa T cerca del coágulo");
        }
        if(organoEnMano&&!organoEnManoIzquierda){SoltarFisico(organoEnMano,true);organoEnMano=null;}
        if(regresarALaMesa&&!soltandoCoagulo)Estado("Herramienta devuelta a su posición inicial");
    }
    // Decide si un objeto físico se suelta normalmente o regresa a su pose inicial.
    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarFisico).
void SoltarFisico(Transform objeto,bool regresarALaMesa=true){var nodo=objeto?objeto.GetComponent<NodoFisicoVR>():null;if(nodo){if(regresarALaMesa)nodo.RegresarAPosicionSegura();else nodo.Soltar();}}
    // Suelta específicamente el separador de la mano izquierda.
    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarSeparador).
void SoltarSeparador(){if(separadorEnMano){separadorEnMano=false;SoltarFisico(separador,true);}}
    // Libera cualquier herramienta u órgano sujeto por la mano izquierda.
    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarManoIzquierda).
void SoltarManoIzquierda(){SoltarSeparador();if(organoEnManoIzquierda&&organoEnMano){SoltarFisico(organoEnMano);organoEnMano=null;}organoEnManoIzquierda=false;}
    // Mantiene las herramientas alineadas con la mano mientras siguen agarradas.
    // Implementa la operación MantenerHerramientas de este componente.
void MantenerHerramientas()
    {
        // NodoFisicoVR sigue cada objeto directamente a su mano o a la pinza.
    }
    // Convierte el movimiento del bisturí sobre la guía en progreso de corte.
    // Refresca el estado o la representación en pantalla. (ActualizarGestoDeCorte).
void ActualizarGestoDeCorte()
    {
        if(paso!=1||!bisturiEnMano||!gatilloDerecho||!bisturi||!zonaIncision)
        {tienePosicionCorte=false;return;}
        Vector3 punta=PuntaDelBisturiMasCercana(zonaIncision.position);
        float distanciaPunta=Vector3.Distance(punta,zonaIncision.position);
        float distanciaMango=Vector3.Distance(bisturi.position,zonaIncision.position);
        if(distanciaPunta>.38f&&distanciaMango>.62f){tienePosicionCorte=false;Estado("Acerca el bisturí a la guía roja");return;}
        // Si el modelo llega con una orientación distinta en Quest, usamos el
        // centro del bisturí como referencia asistida en vez de bloquear la fase.
        Vector3 referencia=distanciaPunta<=.38f?punta:bisturi.position;
        Vector3 local=zonaIncision.InverseTransformPoint(referencia);
        if(Mathf.Abs(local.z)>.52f||Mathf.Abs(local.x)>.62f){tienePosicionCorte=false;return;}
        if(tienePosicionCorte)
        {
            float delta=Vector2.Distance(new Vector2(local.x,local.z),new Vector2(ultimaPosicionCorte.x,ultimaPosicionCorte.z));
            if(delta>.001f&&delta<.25f)avanceCorte+=delta*2.8f;
            else if(delta>.25f)tienePosicionCorte=false;
        }
        ultimaPosicionCorte=local;tienePosicionCorte=true;
        // Ayuda adicional: mantener el gatillo cerca de la guía también avanza
        // lentamente, evitando que la incisión dependa de una alineación exacta.
        if(distanciaPunta<=.38f||distanciaMango<=.62f)avanceCorte+=Time.deltaTime*.065f;
        ActualizarVisualDeCorte();
        Estado("Corte guiado · "+Mathf.Clamp01(avanceCorte/LargoCorte).ToString("P0"));
        if(avanceCorte>=LargoCorte)AbrirCampo();
    }
    // Implementa la operación PuntaDelBisturiMasCercana de este componente.
Vector3 PuntaDelBisturiMasCercana(Vector3 objetivo)
    {
        var renderizadores=bisturi.GetComponentsInChildren<Renderer>();
        Vector3 ejeLongitudinal=EjeLongitudinalBisturi();
        if(renderizadores.Length==0)return bisturi.position+ejeLongitudinal*.2f;
        Bounds limites=renderizadores[0].bounds;for(int i=1;i<renderizadores.Length;i++)limites.Encapsulate(renderizadores[i].bounds);
        Vector3 eje=ejeLongitudinal.normalized,ext=limites.extents;
        float alcance=Mathf.Abs(eje.x)*ext.x+Mathf.Abs(eje.y)*ext.y+Mathf.Abs(eje.z)*ext.z;
        Vector3 puntaA=limites.center+eje*alcance,puntaB=limites.center-eje*alcance;
        return (puntaA-objetivo).sqrMagnitude<(puntaB-objetivo).sqrMagnitude?puntaA:puntaB;
    }
    // Abre visualmente la cavidad cuando el separador se usa correctamente.
    // Implementa la operación AbrirCampo de este componente.
void AbrirCampo()
    {
        // Terminar la incisión no abre todavía el cuerpo. Solo habilita el
        // separador que debe colocarse para realizar la apertura.
        if(cubiertaAbdominal)cubiertaAbdominal.gameObject.SetActive(true);
        if(cavidadAbdominal)cavidadAbdominal.gameObject.SetActive(false);
        if(bordeIzquierdo)bordeIzquierdo.gameObject.SetActive(false);if(bordeDerecho)bordeDerecho.gameObject.SetActive(false);if(zonaRetraccion)zonaRetraccion.gameObject.SetActive(true);
        if(zonaIncision)zonaIncision.gameObject.SetActive(false);
        if(trazoCorteVisual)trazoCorteVisual.gameObject.SetActive(false);
        MostrarOrganos(false);
        if(separador){separador.gameObject.SetActive(true);foreach(var render in separador.GetComponentsInChildren<Renderer>(true))render.enabled=true;OcultarVisualDuplicadoSeparador();var nodo=separador.GetComponent<NodoFisicoVR>();if(nodo)nodo.RegresarAPosicionSegura();}
        if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(false);if(hemostato)hemostato.gameObject.SetActive(false);
        if(zonaHerida)zonaHerida.gameObject.SetActive(false);
        bisturiEnMano=false;SoltarFisico(bisturi,true);paso=2;avanceCorte=0;
        Estado(Application.isEditor?"Incisión completa · apunta al separador y pulsa U":"Incisión completa · toma el separador con el agarre izquierdo");
    }
    // Comprueba la posición del separador y avanza la fase de apertura.
    // Implementa la operación AbrirConSeparador de este componente.
void AbrirConSeparador()
    {
        if(paso!=2)return;
        AlinearGuiasConPaciente();
        if(cubiertaAbdominal)cubiertaAbdominal.gameObject.SetActive(false);
        if(cavidadAbdominal)cavidadAbdominal.gameObject.SetActive(true);
        if(bordeIzquierdo)bordeIzquierdo.gameObject.SetActive(true);if(bordeDerecho)bordeDerecho.gameObject.SetActive(true);
        if(zonaRetraccion)zonaRetraccion.gameObject.SetActive(false);
        if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(true);if(hemostato)hemostato.gameObject.SetActive(true);
        if(zonaHerida)zonaHerida.gameObject.SetActive(true);
        paso=3;progresoApertura=.001f;MostrarOrganos(true);animarOrganos=true;
        if(zonaSangrado)zonaSangrado.gameObject.SetActive(true);if(marcadorHemorragia)marcadorHemorragia.gameObject.SetActive(true);
        Estado("Retracción estable · revisa los tres órganos en el orden indicado");
    }
    // Valida que el separador haya cumplido su objetivo.
    // Implementa la operación RevisarSeparador de este componente.
void RevisarSeparador()
    {
        if(paso!=2||!separadorEnMano||!separador||!zonaRetraccion)return;
        if(Vector3.Distance(separador.position,zonaRetraccion.position)<.38f)
        {
            SoltarSeparador();AbrirConSeparador();
        }
    }
    // Comprueba si el órgano tomado es el esperado y actualiza la fase.
    // Implementa la operación RevisarOrgano de este componente.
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
    // Implementa la operación RevisarMonitor de este componente.
void RevisarMonitor(){if(paso!=0)return;AlinearGuiasConPaciente();paso=1;if(zonaIncision)zonaIncision.gameObject.SetActive(true);if(trazoCorteVisual)trazoCorteVisual.gameObject.SetActive(true);ActualizarVisualDeCorte();Estado("Monitor estable · toma el bisturí y sigue la guía de corte");}
    // Avanza a la siguiente etapa después de completar una acción válida.
    // Avanza a la siguiente fase o escena. (Continuar).
void Continuar()
    {
        if(paso<8){Estado("Completa primero todas las fases quirúrgicas");return;}
        if(!string.IsNullOrEmpty(escenaSiguiente))SceneManager.LoadScene(escenaSiguiente);
    }
    // Devuelve el órgano que corresponde revisar en la fase actual.
    // Implementa la operación OrganoEsperado de este componente.
Transform OrganoEsperado(){return organoActual==0?higado:organoActual==1?estomago:intestino;}
    // Muestra u oculta todos los órganos internos.
    // Presenta información o activa la visualización indicada. (MostrarOrganos).
void MostrarOrganos(bool visible)
    {
        var organos=new[]{higado,estomago,intestino,rinones};
        foreach(var organo in organos)if(organo)
        {
            organo.gameObject.SetActive(visible);
            if(visible)foreach(var render in organo.GetComponentsInChildren<Renderer>(true))render.enabled=true;
            // Al aparecer deben conservar la pose del campo; NodoFisicoVR los libera
            // únicamente cuando el jugador los toma.
            var nodo=organo.GetComponent<NodoFisicoVR>();if(nodo)nodo.RegresarAPosicionSegura();
            var rb=organo.GetComponent<Rigidbody>();if(rb){rb.isKinematic=true;rb.useGravity=false;rb.velocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
        }
        if(!visible)animarOrganos=false;
    }
    // Controla el avance del sangrado y la posición correcta del hemostato.
    // Refresca el estado o la representación en pantalla. (ActualizarHemorragia).
void ActualizarHemorragia()
    {
        if(paso!=4||sangradoControlado)return;
        ReubicarMarcadorHemorragia();
        tiempoHemorragia+=Time.deltaTime;estabilidad=Mathf.Clamp(100f-tiempoHemorragia/LimiteHemorragia*100f,0,100);
        bool bienColocado=hemostatoEnMano&&hemostato&&zonaSangrado&&Vector3.Distance(hemostato.position,zonaSangrado.position)<DistanciaHemostasia&&gatilloDerecho;
        progresoHemostasia=bienColocado?progresoHemostasia+Time.deltaTime:Mathf.Max(0,progresoHemostasia-Time.deltaTime*.65f);
        if(marcadorHemorragia)marcadorHemorragia.localScale=Vector3.one*(.045f+Mathf.PingPong(tiempo*7f,.035f));
        if(progresoHemostasia>=TiempoHemostasia){ControlarHemorragia();return;}
        if(tiempo-tiempoTexto>.6f){tiempoTexto=tiempo;Estado("Hemorragia · estabilidad "+Mathf.RoundToInt(estabilidad)+"% · hemostasia "+Mathf.RoundToInt(progresoHemostasia/TiempoHemostasia*100)+"%");}
        if(estabilidad<=0){paso=9;Estado("Paciente inestable · pulsa T para reiniciar la simulación");}
    }
    // Mantiene el punto negro sobre la zona de sangrado y evita que una pose
    // guardada en la escena lo deje flotando lejos del paciente.
    // Implementa la operación ReubicarMarcadorHemorragia de este componente.
void ReubicarMarcadorHemorragia()
    {
        if(!marcadorHemorragia||!zonaSangrado)return;
        marcadorHemorragia.position=zonaSangrado.position+Vector3.up*.035f;
        marcadorHemorragia.rotation=zonaSangrado.rotation;
    }
    // Finaliza la fase de hemostasia cuando se mantiene el hemostato correctamente.
    // Implementa la operación ControlarHemorragia de este componente.
void ControlarHemorragia()
    {
        if(paso!=4||!hemostatoEnMano||!hemostato||!zonaSangrado||Vector3.Distance(hemostato.position,zonaSangrado.position)>DistanciaHemostasia)return;
        if(progresoHemostasia<TiempoHemostasia){Estado("Mantén el gatillo y fija el hemostato sobre la fuga");return;}
        sangradoControlado=true;paso=5;SoltarHerramientaDerecha();if(zonaSangrado)zonaSangrado.gameObject.SetActive(false);if(marcadorHemorragia)marcadorHemorragia.gameObject.SetActive(false);
        if(coagulo){AlinearCoaguloYBandeja();coagulo.gameObject.SetActive(true);var nodo=coagulo.GetComponent<NodoFisicoVR>();if(nodo)nodo.RegresarAPosicionSegura();}Estado("Hemorragia controlada · ahora extrae el coágulo simulado con la pinza");
    }
    // Toma el coágulo con las pinzas de extracción.
    // Adjunta un objeto a la mano para permitir manipularlo. (TomarCoagulo).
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
    // Implementa la operación DepositarCoagulo de este componente.
void DepositarCoagulo()
    {
        if(!coaguloEnPinza||!coagulo||!zonaCoagulo||Vector3.Distance(coagulo.position,zonaCoagulo.position)>.24f){Estado("Lleva el coágulo hasta la bandeja verde");return;}
        var nodo=coagulo.GetComponent<NodoFisicoVR>();if(nodo)nodo.GuardarEnCampo();coagulo.position=zonaCoagulo.position;coaguloEnPinza=false;paso=7;
        pinzaEnMano=false;SoltarFisico(pinzaExtraccion,true);
        if(hemostato)hemostato.gameObject.SetActive(false);if(pinzaExtraccion)pinzaExtraccion.gameObject.SetActive(false);if(gasa){gasa.gameObject.SetActive(true);foreach(var render in gasa.GetComponentsInChildren<Renderer>(true))render.enabled=true;var nodoGasa=gasa.GetComponent<NodoFisicoVR>();if(nodoGasa)nodoGasa.RegresarAPosicionSegura();}
        Estado("Extracción completa · toma la gasa y cierra el campo");
    }
    // Coloca la gasa, cierra la herida y completa el procedimiento.
    // Implementa la operación CerrarHeridaConGasa de este componente.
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
    // Actualiza el movimiento visual del elemento. (AnimarOrgano).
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
    // Ajusta las propiedades necesarias para el componente. (ConfigurarColision).
void ConfigurarColision(Transform t,bool activa){if(!t)return;foreach(var c in t.GetComponentsInChildren<Collider>())c.enabled=activa;}
    // Mueve al jugador usando el CharacterController y la dirección de la cámara.
    // Desplaza el jugador u objeto según la entrada recibida. (Mover).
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
    // Presenta información o activa la visualización indicada. (Mostrar).
void Mostrar(string s){if(instrucciones)instrucciones.text=s;}
    // Actualiza el texto de estado de la fase actual sin invadir la lista de fases.
    // Devuelve si el objeto o estado satisface la condición indicada. (Estado).
void Estado(string s){RegistrarEstado(paso,s);if(estado)estado.text=FormatearEstado(s);}
    // Divide mensajes largos en dos líneas para mantenerlos dentro del panel.
    // Implementa la operación FormatearEstado de este componente.
string FormatearEstado(string s)
    {
        if(string.IsNullOrEmpty(s)||s.Contains("\n")||s.Length<48)return s;
        int corte=Mathf.Min(44,s.Length/2+8);int espacio=s.LastIndexOf(' ',corte);
        if(espacio<20)espacio=s.IndexOf(' ',corte);
        return espacio>0?s.Insert(espacio,"\n"):s;
    }
}

