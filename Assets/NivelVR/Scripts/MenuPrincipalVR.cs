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
    Collider jugar, opciones, salir, volver;
    TextMesh estado;
    TextMesh titulo;
    Vector3 camaraInicial;
    float tiempoMenu;
    int seleccion;
    float inicio;
    bool presentacion = true;

    void Start()
    {
        camara = Camera.main;
        camaraInicial = camara ? camara.transform.position : Vector3.zero;
        raiz = new GameObject("Interfaz_Menu_MedicosVR").transform;
        ConstruirPresentacion();
        inicio = Time.time;
    }

    void Update()
    {
        if (presentacion)
        {
            if (Time.time - inicio > 3.8f || Input.GetMouseButtonDown(0) || Gatillo())
            {
                presentacion = false;
                Limpiar();
                ConstruirMenu();
            }
            return;
        }

        Ray rayo = ObtenerRayo(out bool mando);
        MoverEnSala();
        AnimarMenu();
        bool pulsado = Input.GetMouseButtonDown(0) || (mando && Gatillo());
        if (Physics.Raycast(rayo, out RaycastHit hit, 5f))
        {
            var boton = hit.collider;
            Seleccionar(boton);
            if (pulsado && boton == jugar) SceneManager.LoadScene(NivelInicial);
            else if (pulsado && boton == salir) Application.Quit();
            else if (pulsado && boton == opciones) MostrarOpciones();
            else if (pulsado && boton == volver) ConstruirMenu();
        }
    }

    bool Gatillo()
    {
        dispositivos.Clear();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, dispositivos);
        foreach (var dispositivo in dispositivos)
        {
            if (dispositivo.TryGetFeatureValue(CommonUsages.triggerButton, out bool boton) && boton) return true;
            if (dispositivo.TryGetFeatureValue(CommonUsages.trigger, out float valor) && valor > .7f) return true;
        }
        return false;
    }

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
                return new Ray(posicion, rotacion * Vector3.forward);
            }
        }
        mando = false;
        return camara.ScreenPointToRay(Input.mousePosition);
    }

    void ConstruirPresentacion()
    {
        var fondo = CrearQuad("Imagen_inicial", new Vector3(0, 1.62f, 2.55f), new Vector2(3.9f, 2.2f));
        var textura = Resources.Load<Texture2D>("InicioMedicosVR");
        if (textura)
        {
            var material = new Material(Shader.Find("Unlit/Texture"));
            material.mainTexture = textura;
            fondo.GetComponent<Renderer>().material = material;
        }
    }

    void ConstruirMenu()
    {
        Limpiar();
        var fondo = CrearQuad("Fondo_menu", new Vector3(0, 1.62f, 2.72f), new Vector2(4.5f, 2.65f));
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = new Color(.025f, .10f, .14f);
        fondo.GetComponent<Renderer>().material = material;
        titulo = CrearTexto("Titulo", "MÉDICOS VR", new Vector3(0, 2.45f, 2.60f), .18f, new Color(.35f, 1f, .78f));
        CrearTexto("Subtitulo", "CENTRO DE SIMULACIÓN CLÍNICA", new Vector3(0, 2.16f, 2.60f), .055f, Color.white);
        jugar = CrearBoton("Jugar", "JUGAR", new Vector3(0, 1.72f, 2.57f), new Color(.08f, .67f, .51f));
        opciones = CrearBoton("Opciones", "OPCIONES", new Vector3(0, 1.35f, 2.57f), new Color(.08f, .36f, .49f));
        salir = CrearBoton("Salir", "SALIR", new Vector3(0, .98f, 2.57f), new Color(.33f, .16f, .22f));
        estado = CrearTexto("Ayuda", "Apunta con el mando derecho · Gatillo para seleccionar", new Vector3(0, .59f, 2.57f), .035f, new Color(.75f, .88f, .90f));
    }

    void MostrarOpciones()
    {
        Limpiar();
        var fondo = CrearQuad("Fondo_opciones", new Vector3(0, 1.62f, 2.72f), new Vector2(4.5f, 2.65f));
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = new Color(.025f, .10f, .14f);
        fondo.GetComponent<Renderer>().material = material;
        CrearTexto("TituloOpciones", "OPCIONES", new Vector3(0, 2.28f, 2.60f), .14f, new Color(.35f, 1f, .78f));
        CrearTexto("Controles", "Gatillo derecho · Seleccionar\nJoysticks · Moverse en los niveles\nPC · clic izquierdo / WASD", new Vector3(0, 1.65f, 2.60f), .065f, Color.white);
        volver = CrearBoton("Volver", "VOLVER", new Vector3(0, .83f, 2.57f), new Color(.08f, .36f, .49f));
    }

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

    void AnimarMenu()
    {
        tiempoMenu += Time.deltaTime;
        if (titulo) titulo.color = Color.Lerp(new Color(.35f,1f,.78f), new Color(.65f,1f,.90f), (Mathf.Sin(tiempoMenu * 2.2f)+1f)*.5f);
        if (raiz) raiz.localRotation = Quaternion.Euler(0f, Mathf.Sin(tiempoMenu * .35f) * .35f, 0f);
    }

    GameObject CrearQuad(string nombre, Vector3 posicion, Vector2 tamano)
    {
        var objeto = GameObject.CreatePrimitive(PrimitiveType.Quad);
        objeto.name = nombre;
        objeto.transform.SetParent(raiz);
        objeto.transform.position = posicion;
        objeto.transform.localScale = new Vector3(tamano.x, tamano.y, 1);
        objeto.transform.LookAt(camara.transform);
        // Unity quads/TextMesh face their local back side after LookAt when
        // placed in front of the menu camera; flip them so labels are readable.
        objeto.transform.Rotate(0f, 180f, 0f, Space.Self);
        return objeto;
    }

    Collider CrearBoton(string nombre, string texto, Vector3 posicion, Color color)
    {
        var boton = GameObject.CreatePrimitive(PrimitiveType.Cube);
        boton.name = nombre;
        boton.transform.SetParent(raiz);
        boton.transform.position = posicion;
        boton.transform.localScale = new Vector3(1.65f, .24f, .08f);
        boton.GetComponent<Renderer>().material = Material(color);
        CrearTexto("Texto_" + nombre, texto, posicion + Vector3.back * .045f, .07f, Color.white);
        return boton.GetComponent<Collider>();
    }

    TextMesh CrearTexto(string nombre, string contenido, Vector3 posicion, float tamano, Color color)
    {
        var objeto = new GameObject(nombre);
        objeto.transform.SetParent(raiz);
        objeto.transform.position = posicion;
        objeto.transform.LookAt(camara.transform);
        objeto.transform.Rotate(0f, 180f, 0f, Space.Self);
        var texto = objeto.AddComponent<TextMesh>();
        texto.text = contenido;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.fontSize = 64;
        texto.characterSize = tamano;
        texto.color = color;
        return texto;
    }

    Material Material(Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color;
        return material;
    }

    void Seleccionar(Collider boton)
    {
        foreach (var candidato in new[] { jugar, opciones, salir, volver })
        {
            if (!candidato) continue;
            var renderer = candidato.GetComponent<Renderer>();
            if (renderer) { renderer.material.color = candidato == boton ? new Color(.5f, 1f, .82f) : candidato == salir ? new Color(.33f,.16f,.22f) : new Color(.08f, .36f, .49f); renderer.transform.localScale = candidato == boton ? new Vector3(1.75f,.27f,.10f) : new Vector3(1.65f,.24f,.08f); }
        }
    }

    void Limpiar()
    {
        if (!raiz) return;
        for (int i = raiz.childCount - 1; i >= 0; i--) Destroy(raiz.GetChild(i).gameObject);
        jugar = opciones = salir = volver = null;
        estado = null;
    }
}
