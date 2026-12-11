// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using System.Collections.Generic;

public sealed class MenuPrincipalVR : MonoBehaviour
{
    const string NivelInicial = "Nivel_1_Quirofano";
    readonly List<InputDevice> dispositivos = new List<InputDevice>();
    Camera camara;
    Transform raiz, mano;
    LineRenderer rayoMenu;
    Collider jugar, opciones, salir, volver;
    TextMesh estado;
    TextMesh titulo;
    Vector3 camaraInicial;
    float tiempoMenu;
    int seleccion;
    float inicio;
    bool presentacion = true;
    bool gatilloAnterior;

    // Inicializa el componente y prepara sus referencias y estado inicial. (Start).
void Start()
    {
        camara = Camera.main;
        if (!camara) { Debug.LogError("El menú necesita una cámara principal."); enabled = false; return; }
        camaraInicial = camara.transform.position;
        raiz = new GameObject("Interfaz_Menu_MedicosVR").transform;
        raiz.SetParent(camara.transform, false);
        raiz.localPosition = new Vector3(0, 0, 1.45f);
        CrearRayoMenu();
        ConstruirPresentacion();
        inicio = Time.time;
    }

    // Actualiza la lógica del componente en cada frame. (Update).
void Update()
    {
        bool gatilloActual = Gatillo();
        bool pulsado = Input.GetMouseButtonDown(0) || (gatilloActual && !gatilloAnterior);
        gatilloAnterior = gatilloActual;
        if (presentacion)
        {
            if (Time.time - inicio > 3.8f || pulsado)
            {
                presentacion = false;
                Limpiar();
                ConstruirMenu();
            }
            return;
        }

        Ray rayo = ObtenerRayo(out bool mando);
        DibujarRayoMenu(rayo);
        MoverEnSala();
        AnimarMenu();
        Collider boton = null;
        float distancia = 5f;
        foreach (var hit in Physics.RaycastAll(rayo, 5f))
        {
            if ((hit.collider == jugar || hit.collider == opciones || hit.collider == salir || hit.collider == volver) && hit.distance < distancia)
            { boton = hit.collider; distancia = hit.distance; }
        }
        Seleccionar(boton);
        if (!boton && pulsado)
        {
            Ray mirada = new Ray(camara.transform.position, camara.transform.forward);
            foreach (var hit in Physics.SphereCastAll(mirada, .13f, 3f))
                if (hit.collider == jugar || hit.collider == opciones || hit.collider == salir || hit.collider == volver)
                { boton = hit.collider; break; }
        }
        if (boton)
        {
            if (pulsado && boton == jugar) SceneManager.LoadScene(NivelInicial);
            else if (pulsado && boton == salir) Application.Quit();
            else if (pulsado && boton == opciones) MostrarOpciones();
            else if (pulsado && boton == volver) ConstruirMenu();
        }
    }

    // Implementa la operación Gatillo de este componente.
bool Gatillo()
    {
        dispositivos.Clear();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
        foreach (var dispositivo in dispositivos)
        {
            if (dispositivo.TryGetFeatureValue(CommonUsages.triggerButton, out bool boton) && boton) return true;
            if (dispositivo.TryGetFeatureValue(CommonUsages.trigger, out float valor) && valor > .7f) return true;
        }
        return OVRInput.Get(OVRInput.RawButton.RIndexTrigger) ||
               OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger) > .35f;
    }

    // Implementa la operación ObtenerRayo de este componente.
Ray ObtenerRayo(out bool mando)
    {
        dispositivos.Clear();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
        foreach (var dispositivo in dispositivos)
        {
            if (dispositivo.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 posicion) &&
                dispositivo.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotacion))
            {
                mando = true;
                Transform origen = camara.transform.parent;
                return new Ray(origen ? origen.TransformPoint(posicion) : posicion,
                    origen ? origen.TransformDirection(rotacion * Vector3.forward) : rotacion * Vector3.forward);
            }
        }
        mando = false;
        return camara.ScreenPointToRay(Input.mousePosition);
    }

    // Construye objetos o elementos de la escena. (CrearRayoMenu).
void CrearRayoMenu()
    {
        var objeto=new GameObject("Rayo_azul_Menu");
        objeto.transform.SetParent(raiz,false);
        rayoMenu=objeto.AddComponent<LineRenderer>();
        rayoMenu.positionCount=2;rayoMenu.useWorldSpace=true;
        rayoMenu.startWidth=.018f;rayoMenu.endWidth=.008f;
        rayoMenu.numCapVertices=6;rayoMenu.numCornerVertices=4;
        var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Sprites/Default");
        if(shader)rayoMenu.material=new Material(shader);
        rayoMenu.startColor=new Color(.05f,.85f,1f,1f);rayoMenu.endColor=new Color(.1f,.55f,1f,.35f);
    }

    // Actualiza la representación visual de la interacción. (DibujarRayoMenu).
void DibujarRayoMenu(Ray rayo)
    {
        if(!rayoMenu)return;
        rayoMenu.enabled=true;
        rayoMenu.SetPosition(0,rayo.origin);
        rayoMenu.SetPosition(1,rayo.origin+rayo.direction*5f);
    }

    // Crea la estructura indicada. (ConstruirPresentacion).
void ConstruirPresentacion()
    {
        var fondo = CrearQuad("Imagen_inicial", new Vector3(0, 0, 0), new Vector2(1.8f, 1.05f));
        var textura = Resources.Load<Texture2D>("InicioMedicosVR");
        if (textura)
        {
            var material = new Material(Shader.Find("Unlit/Texture"));
            material.mainTexture = textura;
            fondo.GetComponent<Renderer>().material = material;
        }
    }

    // Crea la estructura indicada. (ConstruirMenu).
void ConstruirMenu()
    {
        Limpiar();
        CrearPanel();
        titulo = CrearTexto("Titulo", "MÉDICOS VR", new Vector3(0, .42f, -.015f), .052f, new Color(.35f, 1f, .78f));
        CrearTexto("Subtitulo", "CENTRO DE SIMULACIÓN CLÍNICA", new Vector3(0, .29f, -.015f), .018f, Color.white);
        jugar = CrearBoton("Jugar", "JUGAR", new Vector3(0, .09f, -.04f), new Color(.08f, .67f, .51f));
        opciones = CrearBoton("Opciones", "OPCIONES", new Vector3(0, -.13f, -.04f), new Color(.08f, .36f, .49f));
        salir = CrearBoton("Salir", "SALIR", new Vector3(0, -.35f, -.04f), new Color(.33f, .16f, .22f));
        estado = CrearTexto("Ayuda", "RAYO AZUL  ·  GATILLO PARA ELEGIR", new Vector3(0, -.55f, -.015f), .016f, new Color(.75f, .88f, .90f));
    }

    // Presenta información o activa la visualización indicada. (MostrarOpciones).
void MostrarOpciones()
    {
        Limpiar();
        CrearPanel();
        CrearTexto("TituloOpciones", "CONTROLES", new Vector3(0, .42f, -.015f), .048f, new Color(.35f, 1f, .78f));
        CrearTexto("Controles", "GATILLO DERECHO  ·  Elegir\nJOYSTICK  ·  Moverse en los niveles\nPC  ·  Clic izquierdo / WASD", new Vector3(0, .05f, -.015f), .022f, Color.white);
        volver = CrearBoton("Volver", "VOLVER", new Vector3(0, -.38f, -.04f), new Color(.08f, .36f, .49f));
    }

    // Desplaza el jugador u objeto según la entrada recibida. (MoverEnSala).
void MoverEnSala()
    {
        if (!camara || presentacion) return;
        InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, dispositivos);
        Vector2 eje = Vector2.zero;
        foreach (var dispositivo in dispositivos)
            dispositivo.TryGetFeatureValue(CommonUsages.primary2DAxis, out eje);
        eje.x += (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        eje.y += (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        eje = Vector2.ClampMagnitude(eje, 1f);
        Vector3 frente = Vector3.ProjectOnPlane(camara.transform.forward, Vector3.up).normalized;
        Vector3 derecha = Vector3.Cross(Vector3.up, frente);
        camara.transform.position += (frente * eje.y + derecha * eje.x) * (1.15f * Time.deltaTime);
        camara.transform.position = new Vector3(Mathf.Clamp(camara.transform.position.x, -3.2f, 3.2f), camara.transform.position.y, Mathf.Clamp(camara.transform.position.z, -3.2f, 3.2f));
    }

    // Actualiza el movimiento visual del elemento. (AnimarMenu).
void AnimarMenu()
    {
        tiempoMenu += Time.deltaTime;
        if (titulo) titulo.color = Color.Lerp(new Color(.35f,1f,.78f), new Color(.65f,1f,.90f), (Mathf.Sin(tiempoMenu * 2.2f)+1f)*.5f);
        // La interfaz permanece fija y legible frente al punto de inicio.
    }

    // Construye objetos o elementos de la escena. (CrearPanel).
void CrearPanel()
    {
        CrearPlaca("Panel", new Vector3(0, 0, .07f), new Vector3(1.92f, 1.42f, .025f), new Color(.012f, .055f, .075f));
        CrearPlaca("Borde_superior", new Vector3(0, .69f, .046f), new Vector3(1.92f, .025f, .008f), new Color(.05f, .85f, .85f));
        CrearPlaca("Borde_inferior", new Vector3(0, -.69f, .046f), new Vector3(1.92f, .012f, .008f), new Color(.05f, .45f, .5f));
        CrearPlaca("Separador", new Vector3(0, .22f, .04f), new Vector3(1.36f, .004f, .008f), new Color(.08f, .38f, .45f));
        CrearPlaca("Icono_cruz_vertical", new Vector3(-.78f, .42f, .025f), new Vector3(.025f, .11f, .008f), new Color(.25f, .95f, .8f));
        CrearPlaca("Icono_cruz_horizontal", new Vector3(-.78f, .42f, .024f), new Vector3(.11f, .025f, .008f), new Color(.25f, .95f, .8f));
    }

    // Construye objetos o elementos de la escena. (CrearPlaca).
void CrearPlaca(string nombre, Vector3 posicion, Vector3 escala, Color color)
    {
        var placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        placa.name = nombre;
        placa.transform.SetParent(raiz, false);
        placa.transform.localPosition = posicion;
        placa.transform.localScale = escala;
        placa.GetComponent<Renderer>().material = Material(color);
        Destroy(placa.GetComponent<Collider>());
    }

    // Construye objetos o elementos de la escena. (CrearQuad).
GameObject CrearQuad(string nombre, Vector3 posicion, Vector2 tamano)
    {
        var objeto = GameObject.CreatePrimitive(PrimitiveType.Quad);
        objeto.name = nombre;
        objeto.transform.SetParent(raiz);
        objeto.transform.localPosition = posicion;
        objeto.transform.localRotation = Quaternion.identity;
        objeto.transform.localScale = new Vector3(tamano.x, tamano.y, 1);
        Destroy(objeto.GetComponent<Collider>());
        return objeto;
    }

    // Construye objetos o elementos de la escena. (CrearBoton).
Collider CrearBoton(string nombre, string texto, Vector3 posicion, Color color)
    {
        var boton = GameObject.CreatePrimitive(PrimitiveType.Cube);
        boton.name = nombre;
        boton.transform.SetParent(raiz);
        boton.transform.localPosition = posicion;
        boton.transform.localScale = new Vector3(1.15f, .16f, .035f);
        boton.GetComponent<Renderer>().material = Material(color);
        CrearTexto("Texto_" + nombre, texto, posicion + Vector3.back * .023f, .029f, Color.white);
        return boton.GetComponent<Collider>();
    }

    // Construye objetos o elementos de la escena. (CrearTexto).
TextMesh CrearTexto(string nombre, string contenido, Vector3 posicion, float tamano, Color color)
    {
        var objeto = new GameObject(nombre);
        objeto.transform.SetParent(raiz);
        objeto.transform.localPosition = posicion;
        objeto.transform.localRotation = Quaternion.identity;
        var texto = objeto.AddComponent<TextMesh>();
        texto.text = contenido;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.fontSize = 52;
        texto.characterSize = tamano;
        texto.color = color;
        texto.richText = false;
        return texto;
    }

    // Implementa la operación Material de este componente.
Material Material(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        var material = new Material(shader);
        material.color = color;
        return material;
    }

    // Determina el elemento seleccionado. (Seleccionar).
void Seleccionar(Collider boton)
    {
        foreach (var candidato in new[] { jugar, opciones, salir, volver })
        {
            if (!candidato) continue;
            var renderer = candidato.GetComponent<Renderer>();
            if (renderer) { renderer.material.color = candidato == boton ? new Color(.5f, 1f, .82f) : candidato == salir ? new Color(.33f,.16f,.22f) : candidato == jugar ? new Color(.08f,.67f,.51f) : new Color(.08f, .36f, .49f); renderer.transform.localScale = candidato == boton ? new Vector3(1.2f,.18f,.035f) : new Vector3(1.15f,.16f,.035f); }
        }
    }

    // Retira o reinicia los datos temporales. (Limpiar).
void Limpiar()
    {
        if (!raiz) return;
        for (int i = raiz.childCount - 1; i >= 0; i--) Destroy(raiz.GetChild(i).gameObject);
        jugar = opciones = salir = volver = null;
        estado = null;
        CrearRayoMenu();
    }
}
