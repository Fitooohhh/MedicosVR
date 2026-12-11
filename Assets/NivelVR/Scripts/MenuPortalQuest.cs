// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

/// <summary>
/// Menú de selección para Quest: apunta con el Touch derecho y pulsa el gatillo.
/// Mantiene toda la presentación dentro de la escena principal y carga los niveles
/// incluidos en Build Settings.
/// </summary>
public sealed class MenuPortalQuest : MonoBehaviour
{
    [System.Serializable]
    sealed class Nivel
    {
        public string objetoTexto;
        public string escena;
        public string etiqueta;
        public Color acento;
    }

    readonly Nivel[] niveles =
    {
        new Nivel { objetoTexto = "Tarjeta_Nivel_1", escena = "Nivel_1_Quirofano", etiqueta = "<color=#7DE7DB><size=125%><b>01</b></size></color>\n<size=82%>QUIROFANO</size>", acento = new Color(.18f, .88f, .79f) },
        new Nivel { objetoTexto = "Tarjeta_Nivel_2", escena = "Nivel_2_Urgencias", etiqueta = "<color=#63C8FF><size=125%><b>02</b></size></color>\n<size=82%>URGENCIAS</size>", acento = new Color(.22f, .67f, 1f) },
        new Nivel { objetoTexto = "Tarjeta_Nivel_3", escena = "Nivel_3_Preparacion", etiqueta = "<color=#A3A1FF><size=125%><b>03</b></size></color>\n<size=78%>PREPARACION</size>", acento = new Color(.49f, .47f, 1f) },
        new Nivel { objetoTexto = "Tarjeta_Nivel_4", escena = "Nivel_4_Recuperacion", etiqueta = "<color=#FFC978><size=125%><b>04</b></size></color>\n<size=72%>RECUPERACION</size>", acento = new Color(1f, .65f, .2f) },
        new Nivel { objetoTexto = "Tarjeta_Nivel_5", escena = "Nivel_5_Estabilizacion", etiqueta = "<color=#FF9BBA><size=125%><b>05</b></size></color>\n<size=70%>ESTABILIZACION</size>", acento = new Color(1f, .35f, .58f) }
    };

    const int CapaMenu = 2; // Ignore Raycast, consultada explícitamente por el rayo.
    const float DistanciaRayo = 8f;
    readonly List<InputDevice> mandosDerechos = new List<InputDevice>(2);
    readonly Dictionary<Collider, int> destinos = new Dictionary<Collider, int>();
    readonly Dictionary<string, TMP_Text> textosExistentes = new Dictionary<string, TMP_Text>();
    readonly List<Renderer> marcos = new List<Renderer>();

    Transform camara;
    Transform panel;
    LineRenderer laser;
    GameObject cursor;
    Material matLaser;
    int nivelActual = -1;
    int nivelAnterior = -1;
    bool gatilloAnterior;

    // Inicializa el componente y prepara sus referencias y estado inicial. (Start).
void Start()
    {
        camara = Camera.main ? Camera.main.transform : null;
        if (!camara)
        {
            Debug.LogError("MenuPortalQuest necesita una cámara con tag MainCamera.");
            enabled = false;
            return;
        }

        foreach (Nivel nivel in niveles)
        {
            GameObject g = GameObject.Find(nivel.objetoTexto);
            if (g)
            {
                TMP_Text texto = g.GetComponent<TMP_Text>();
                if (texto) textosExistentes[nivel.objetoTexto] = texto;
            }
        }
        GameObject textoTitulo = GameObject.Find("Text (TMP)");
        GameObject textoCreditos = GameObject.Find("Creditos_Menu");
        if (textoTitulo && textoTitulo.GetComponent<TMP_Text>()) textosExistentes["Text (TMP)"] = textoTitulo.GetComponent<TMP_Text>();
        if (textoCreditos && textoCreditos.GetComponent<TMP_Text>()) textosExistentes["Creditos_Menu"] = textoCreditos.GetComponent<TMP_Text>();

        OcultarDecoracionAnterior();
        CrearPresentacion();
        CrearLaser();
    }

    // Actualiza la lógica del componente en cada frame. (Update).
void Update()
    {
        if (!LeerRayo(out Ray rayo, out bool trigger))
        {
            if (laser) laser.enabled = false;
            if (cursor) cursor.SetActive(false);
            nivelActual = -1;
            ActualizarRealce();
            gatilloAnterior = false;
            return;
        }

        laser.enabled = true;
        bool impacto = Physics.Raycast(rayo, out RaycastHit hit, DistanciaRayo, 1 << CapaMenu, QueryTriggerInteraction.Ignore);
        float largo = impacto ? hit.distance : DistanciaRayo;
        laser.SetPosition(0, rayo.origin);
        laser.SetPosition(1, rayo.origin + rayo.direction * largo);
        cursor.SetActive(impacto);
        if (impacto) cursor.transform.position = hit.point;

        nivelAnterior = nivelActual;
        nivelActual = impacto && destinos.TryGetValue(hit.collider, out int indice) ? indice : -1;
        ActualizarRealce();

        if (trigger && !gatilloAnterior && nivelActual >= 0)
            Entrar(nivelActual);
        gatilloAnterior = trigger;
    }

    // Lee datos o entradas del sistema. (LeerRayo).
bool LeerRayo(out Ray rayo, out bool trigger)
    {
        rayo = default;
        trigger = false;
        bool poseValida = false;

        mandosDerechos.Clear();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, mandosDerechos);
        foreach (InputDevice mando in mandosDerechos)
        {
            if (!mando.isValid) continue;
            if (mando.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 posicion) &&
                mando.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion giro))
            {
                Vector3 origen = OrigenSeguro(transform.TransformPoint(posicion));
                Vector3 direccion = transform.TransformDirection(giro * Vector3.forward);
                if (direccion.sqrMagnitude > .1f)
                {
                    rayo = new Ray(origen, direccion.normalized);
                    poseValida = true;
                }
            }
            mando.TryGetFeatureValue(CommonUsages.triggerButton, out bool boton);
            mando.TryGetFeatureValue(CommonUsages.trigger, out float eje);
            trigger |= boton || eje > .72f;
        }

        OVRInput.Controller derecha = OVRInput.Controller.RTouch;
        if ((OVRInput.GetConnectedControllers() & derecha) != 0 &&
            (OVRInput.GetControllerPositionTracked(derecha) || OVRInput.GetControllerOrientationTracked(derecha)))
        {
            Vector3 posicion = OVRInput.GetLocalControllerPosition(derecha);
            Quaternion giro = OVRInput.GetLocalControllerRotation(derecha);
            Vector3 direccion = transform.TransformDirection(giro * Vector3.forward);
            if (direccion.sqrMagnitude > .1f)
            {
                rayo = new Ray(OrigenSeguro(transform.TransformPoint(posicion)), direccion.normalized);
                poseValida = true;
            }
        }
        trigger |= OVRInput.Get(OVRInput.RawButton.RIndexTrigger) || OVRInput.Get(OVRInput.RawAxis1D.RIndexTrigger) > .72f;

#if UNITY_EDITOR
        if (!poseValida && Input.GetMouseButtonDown(0))
        {
            rayo = camara.GetComponent<Camera>().ScreenPointToRay(Input.mousePosition);
            trigger = true;
            poseValida = true;
        }
        // Implementa la operación if de este componente.
else if (!poseValida)
        {
            rayo = camara.GetComponent<Camera>().ScreenPointToRay(Input.mousePosition);
            poseValida = true;
        }
#endif
        return poseValida;
    }

    // Implementa la operación OrigenSeguro de este componente.
Vector3 OrigenSeguro(Vector3 origen)
    {
        // Evita que la perspectiva convierta el primer tramo del láser en una
        // cuña gigante cuando el simulador entrega una pose cerca del ojo.
        if (Vector3.Distance(origen, camara.position) < .32f)
            return camara.position + camara.right * .24f - camara.up * .18f;
        return origen;
    }

    // Implementa la operación Entrar de este componente.
void Entrar(int indice)
    {
        string escena = niveles[indice].escena;
        if (!Application.CanStreamedLevelBeLoaded(escena))
        {
            Debug.LogError($"La escena {escena} no está habilitada en Build Settings.");
            return;
        }
        SceneManager.LoadScene(escena);
    }

    // Refresca el estado o la representación en pantalla. (ActualizarRealce).
void ActualizarRealce()
    {
        if (nivelActual == nivelAnterior) return;
        for (int i = 0; i < marcos.Count; i++)
        {
            Renderer r = marcos[i];
            if (!r) continue;
            // El índice se obtiene desde el material marcado por nombre, para no depender del orden jerárquico.
            string n = r.transform.parent ? r.transform.parent.name : string.Empty;
            int nivel = -1;
            for (int j = 0; j < niveles.Length; j++) if (n == "Marco_Nivel_" + (j + 1)) { nivel = j; break; }
            bool activo = nivel == nivelActual;
            Color c = nivel >= 0 ? niveles[nivel].acento : Color.cyan;
            // Las cuatro barras comparten material: cambiar sharedMaterial mantiene
            // el marco completo iluminado y evita clonar materiales cada vez que
            // el jugador mueve el rayo.
            Material marcoMaterial = r.sharedMaterial;
            if (marcoMaterial)
            {
                Color colorMarco = activo ? Color.Lerp(c, Color.white, .3f) : c;
                if (marcoMaterial.HasProperty("_BaseColor")) marcoMaterial.SetColor("_BaseColor", colorMarco);
                if (marcoMaterial.HasProperty("_Color")) marcoMaterial.SetColor("_Color", colorMarco);
                if (marcoMaterial.HasProperty("_EmissionColor")) marcoMaterial.SetColor("_EmissionColor", c * (activo ? 2.5f : .65f));
            }
            if (nivel >= 0)
            {
                Transform tarjeta = panel.Find("Tarjeta_Visual_" + (nivel + 1));
                if (tarjeta) tarjeta.localScale = Vector3.one * (activo ? 1.045f : 1f);
            }
        }
        if (matLaser)
        {
            Color c = nivelActual >= 0 ? niveles[nivelActual].acento : new Color(.35f, .92f, 1f);
            matLaser.color = c;
        }
    }

    // Desactiva u oculta el elemento indicado. (OcultarDecoracionAnterior).
void OcultarDecoracionAnterior()
    {
        foreach (Nivel nivel in niveles)
        {
            GameObject g = GameObject.Find(nivel.objetoTexto);
            if (g) g.SetActive(false);
        }
        GameObject titulo = GameObject.Find("Text (TMP)");
        if (titulo) titulo.SetActive(false);
        GameObject creditos = GameObject.Find("Creditos_Menu");
        if (creditos) creditos.SetActive(false);
        foreach (GameObject g in FindObjectsOfType<GameObject>())
            if (g.name.StartsWith("Portal_")) g.SetActive(false);
    }

    // Construye objetos o elementos de la escena. (CrearPresentacion).
void CrearPresentacion()
    {
        Vector3 adelante = Vector3.ProjectOnPlane(camara.forward, Vector3.up).normalized;
        if (adelante.sqrMagnitude < .01f) adelante = Vector3.forward;
        panel = new GameObject("Menu_Quest_Visual").transform;
        panel.SetPositionAndRotation(camara.position + adelante * 3f, Quaternion.LookRotation(adelante, Vector3.up));

        Material fondo = Material("Panel_Clinico", new Color(.025f, .055f, .09f), .18f, .32f);
        Material cara = Material("Tarjeta_Clinica", new Color(.04f, .095f, .14f), .16f, .42f);
        Bloque("Fondo_Menu", panel, Vector3.zero + Vector3.forward * .16f, new Vector3(4.65f, 3.55f, .16f), fondo, false);
        Texto("Titulo_Menu", "MEDIVR", 46f, new Vector3(0, 1.38f, .055f), Vector3.one * .7f, Color.white, TextAlignmentOptions.Center);
        Texto("Subtitulo_Menu", "CENTRO DE ENTRENAMIENTO CLINICO", 18f, new Vector3(0, 1.04f, .05f), Vector3.one * .5f, new Color(.64f, .81f, .88f), TextAlignmentOptions.Center);

        Vector2[] posiciones = { new Vector2(-1.42f, .36f), new Vector2(0, .36f), new Vector2(1.42f, .36f), new Vector2(-.71f, -.67f), new Vector2(.71f, -.67f) };
        for (int i = 0; i < niveles.Length; i++)
        {
            Vector3 centro = new Vector3(posiciones[i].x, posiciones[i].y, 0);
            Transform tarjeta = new GameObject("Tarjeta_Visual_" + (i + 1)).transform;
            tarjeta.SetParent(panel, false);
            tarjeta.localPosition = centro;
            Material tarjetaMat = Material("Panel_Nivel_" + (i + 1), new Color(.035f, .075f, .12f), .1f, .35f);
            GameObject caraNivel = Bloque("Seleccion_Nivel_" + (i + 1), tarjeta, Vector3.zero, new Vector3(1.25f, .86f, .12f), cara, true);
            caraNivel.layer = CapaMenu;
            BoxCollider col = caraNivel.GetComponent<BoxCollider>();
            col.size = new Vector3(1.25f, .86f, .18f);
            destinos[col] = i;

            Transform marco = new GameObject("Marco_Nivel_" + (i + 1)).transform;
            marco.SetParent(tarjeta, false);
            Material brillo = Material("Acento_Nivel_" + (i + 1), niveles[i].acento, .28f, .58f);
            brillo.EnableKeyword("_EMISSION");
            if (brillo.HasProperty("_EmissionColor")) brillo.SetColor("_EmissionColor", niveles[i].acento * .65f);
            marcos.Add(Bloque("Lateral_Izquierdo", marco, new Vector3(-.605f, 0, -.075f), new Vector3(.04f, .86f, .065f), brillo, false).GetComponent<Renderer>());
            marcos.Add(Bloque("Lateral_Derecho", marco, new Vector3(.605f, 0, -.075f), new Vector3(.04f, .86f, .065f), brillo, false).GetComponent<Renderer>());
            marcos.Add(Bloque("Arco_Superior", marco, new Vector3(0, .41f, -.075f), new Vector3(1.25f, .04f, .065f), brillo, false).GetComponent<Renderer>());
            marcos.Add(Bloque("Base_Inferior", marco, new Vector3(0, -.41f, -.075f), new Vector3(1.25f, .04f, .065f), brillo, false).GetComponent<Renderer>());

            TMP_Text etiqueta = BuscarTexto(niveles[i].objetoTexto);
            if (etiqueta)
            {
                etiqueta.gameObject.SetActive(true);
                etiqueta.transform.SetParent(tarjeta, false);
                etiqueta.transform.localPosition = new Vector3(0, 0, -.095f);
                etiqueta.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                etiqueta.transform.localScale = Vector3.one * .42f;
                etiqueta.text = niveles[i].etiqueta;
                etiqueta.color = Color.white;
                etiqueta.alignment = TextAlignmentOptions.Center;
                etiqueta.enableWordWrapping = false;
                etiqueta.fontSize = 34f;
            }
        }

        Texto("Instruccion_Mando", "APUNTA CON EL MANDO DERECHO  ·  PULSA EL GATILLO", 18f,
            new Vector3(0, -1.34f, .02f), Vector3.one * .38f, new Color(.65f, .87f, .9f), TextAlignmentOptions.Center);
        Texto("Creditos_Autores", "AUTORES   123rafael123  ·  fabiCas-D-04  ·  Fitooohhh", 21f,
            new Vector3(0, -1.58f, .02f), Vector3.one * .28f, new Color(.66f, .78f, .83f), TextAlignmentOptions.Center);
    }

    // Implementa la operación FuenteTMP de este componente.
TMP_FontAsset FuenteTMP()
    {
        TMP_Text existente = FindObjectOfType<TMP_Text>(true);
        if (existente && existente.font) return existente.font;
        TMP_FontAsset fuente = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        return fuente ? fuente : TMP_Settings.defaultFontAsset;
    }

    // Localiza un objeto o componente. (BuscarTexto).
TMP_Text BuscarTexto(string nombre)
    {
        return textosExistentes.TryGetValue(nombre, out TMP_Text texto) ? texto : null;
    }

    // Implementa la operación Texto de este componente.
void Texto(string nombre, string valor, float tamano, Vector3 posicion, Vector3 escala, Color color, TextAlignmentOptions alineacion)
    {
        GameObject g = new GameObject(nombre, typeof(TextMeshPro));
        g.transform.SetParent(panel, false);
        g.transform.localPosition = posicion;
        // El panel está delante de la cámara y su eje +Z mira hacia fuera;
        // invierte solo el texto para que su cara mire al jugador.
        g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        g.transform.localScale = escala;
        TextMeshPro texto = g.GetComponent<TextMeshPro>();
        texto.font = FuenteTMP();
        texto.fontSize = tamano;
        texto.text = valor;
        texto.alignment = alineacion;
        texto.color = color;
        texto.enableWordWrapping = false;
        texto.richText = true;
        texto.outlineWidth = .12f;
        texto.outlineColor = new Color(.015f, .035f, .06f, .8f);
        RectTransform rect = g.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(700, 100);
    }

    // Implementa la operación Bloque de este componente.
GameObject Bloque(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material material, bool colision)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = nombre;
        g.transform.SetParent(padre, false);
        g.transform.localPosition = posicion;
        g.transform.localScale = escala;
        Renderer r = g.GetComponent<Renderer>();
        r.sharedMaterial = material;
        if (!colision)
        {
            Collider c = g.GetComponent<Collider>();
            if (c) Destroy(c);
        }
        return g;
    }

    // Implementa la operación Material de este componente.
Material Material(string nombre, Color color, float metal, float smooth)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        Material m = new Material(shader) { name = nombre, color = color };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        return m;
    }

    // Construye objetos o elementos de la escena. (CrearLaser).
void CrearLaser()
    {
        GameObject go = new GameObject("Laser_Mando_Derecho");
        laser = go.AddComponent<LineRenderer>();
        matLaser = new Material(Shader.Find("Sprites/Default")) { color = new Color(.35f, .92f, 1f) };
        laser.material = matLaser;
        laser.positionCount = 2;
        laser.useWorldSpace = true;
        laser.alignment = LineAlignment.View;
        laser.startWidth = .006f;
        laser.endWidth = .003f;
        laser.numCapVertices = 4;
        laser.enabled = false;
        cursor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cursor.name = "Punto_Laser_Menu";
        cursor.transform.localScale = Vector3.one * .022f;
        cursor.GetComponent<Renderer>().material = matLaser;
        Destroy(cursor.GetComponent<Collider>());
        cursor.SetActive(false);
    }
}
