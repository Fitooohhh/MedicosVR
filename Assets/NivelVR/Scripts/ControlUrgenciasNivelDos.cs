// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public partial class ControlNivelVR
{
    enum GestoNivelDos { Ninguno, Perilla, Electrodo, Barandal }

    static readonly Color ColorGuiaNivelDos = new Color(1f, .76f, .10f);
    static readonly Color ColorListoNivelDos = new Color(.2f, .92f, .56f);
    const float TiempoRetoNivelDos = 135f;
    const float TiempoReintentoNivelDos = 45f;
    readonly Transform[] electrodosNivelDos = new Transform[2];
    [SerializeField] GameObject electrodosCompartidosNivelDos;
    readonly Transform[] destinosElectrodosNivelDos = new Transform[2];
    readonly Vector3[] origenElectrodosNivelDos = new Vector3[2];
    GestoNivelDos gestoNivelDos;
    Transform perillaNivelDos, agujaNivelDos, asaNivelDos, modoNivelDos, salidaNivelDos;
    TextMesh textoModoNivelDos, textoMonitorNivelDos, textoSalidaNivelDos;
    Renderer indicadorFlujoNivelDos;
    Camera vistaNivelDos;
    Quaternion poseBarandalNivelDos, inicioRotacionNivelDos;
    Vector3 inicioManoNivelDos, inicioMouseNivelDos;
    float flujoNivelDos, flujoInicialNivelDos, confirmacionFlujoNivelDos;
    float giroNivelDos, velocidadGiroNivelDos;
    int electrodosColocadosNivelDos;
    bool retoNivelDos;
    bool tiempoAgotadoNivelDos;
    Rigidbody equipoTransportadoNivelDos;
    float baseTanqueNivelDos;
    readonly Rigidbody[] cuerposElectrodosNivelDos = new Rigidbody[2];
    readonly List<Transform> paletasNivelDos = new List<Transform>(2);
    Transform selectorGiroNivelDos, marcaPaletaNivelDos;
    TextMesh textoGiroNivelDos;
    int modoGiroNivelDos, paletasColocadasNivelDos;
    bool giroPorPasosListo = true;
    float direccionTanqueNivelDos, manoInicialTanqueNivelDos;

    // Configura los objetos antes de iniciar la mecánica. (PrepararMecanicasNivelDos).
void PrepararMecanicasNivelDos()
    {
        vistaNivelDos = camara.GetComponent<Camera>();
        Bounds tanque;
        LimitesVisibles(tanqueOxigeno, out tanque);
        Vector3 frenteTanque = new Vector3(-1.22f, tanque.max.y - .08f,
            .82f + tanque.min.z - tanqueOxigeno.position.z - .03f);
        perillaNivelDos = CrearPiezaNivelDos("Perilla de flujo", PrimitiveType.Cylinder, frenteTanque,
            new Vector3(.15f, .045f, .15f), new Color(.12f, .22f, .28f), true);
        perillaNivelDos.rotation = Quaternion.Euler(90f, 0f, 0f);
        agujaNivelDos = CrearPiezaNivelDos("Indicador de perilla", PrimitiveType.Cube,
            frenteTanque + new Vector3(0f, .032f, -.055f), new Vector3(.013f, .053f, .01f), Color.white, false);
        agujaNivelDos.SetParent(perillaNivelDos, true);
        indicadorFlujoNivelDos = CrearPiezaNivelDos("Estado del flujo", PrimitiveType.Sphere,
            frenteTanque + new Vector3(.10f, 0f, -.028f), Vector3.one * .033f,
            ColorGuiaNivelDos, false).GetComponent<Renderer>();

        Bounds cama = colchonNivelDos.bounds;
        Bounds torso = torsoNivelDos ? torsoNivelDos.bounds : cama;
        var bandeja = CrearPiezaNivelDos("Bandeja de electrodos", PrimitiveType.Cube,
            new Vector3(cama.min.x - .55f, cama.max.y - .055f, cama.min.z + .12f),
            new Vector3(.36f, .045f, .36f), new Color(.18f, .33f, .4f), false);
        CrearBloqueoNivelDos("Colisión sólida de bandeja", bandeja.GetComponent<Renderer>().bounds,
            bandeja.GetComponent<Renderer>().bounds.max.y);
        CrearPiezaNivelDos("Soporte de bandeja", PrimitiveType.Cube,
            new Vector3(bandeja.position.x, (bandeja.position.y + pisoNivelDos) * .5f, bandeja.position.z),
            new Vector3(.08f, bandeja.position.y - pisoNivelDos, .08f), new Color(.18f, .33f, .4f), false)
            .SetParent(bandeja, true);
        for (int i = 0; i < electrodosNivelDos.Length; i++)
        {
            origenElectrodosNivelDos[i] = bandeja.position + new Vector3(0f, .042f, (i == 0 ? -.085f : .085f));
            electrodosNivelDos[i] = CrearPiezaNivelDos("Electrodo " + (i + 1), PrimitiveType.Cylinder,
                origenElectrodosNivelDos[i], new Vector3(.105f, .015f, .105f),
                i == 0 ? new Color(.83f, .9f, .96f) : new Color(.35f, .75f, 1f), true);
            if (electrodosCompartidosNivelDos) MontarVisualElectrodoNivelDos(electrodosNivelDos[i], i + 1);
            var cuerpo = electrodosNivelDos[i].gameObject.AddComponent<Rigidbody>();
            cuerpo.isKinematic = true;
            cuerpo.useGravity = false;
            cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            cuerposElectrodosNivelDos[i] = cuerpo;
            destinosElectrodosNivelDos[i] = CrearPiezaNivelDos("Marca del electrodo " + (i + 1), PrimitiveType.Cylinder,
                new Vector3(torso.center.x - .065f, torso.max.y + .018f, torso.center.z + (i == 0 ? -.14f : .14f)),
                new Vector3(.14f, .004f, .14f), ColorGuiaNivelDos, false);
        }

        var barandal = barandalNivelDos ? barandalNivelDos.bounds : cama;
        Vector3 sitioAsa = new Vector3(cama.min.x - .09f, barandal.max.y + .015f, cama.center.z - .12f);
        asaNivelDos = CrearPiezaNivelDos("Asa del barandal", PrimitiveType.Cube, sitioAsa,
            new Vector3(.10f, .045f, .21f), new Color(.86f, .63f, .14f), true);
        if (barandalNivelDos)
        {
            poseBarandalNivelDos = barandalNivelDos.transform.localRotation;
            asaNivelDos.SetParent(barandalNivelDos.transform, true);
        }

        var salida = GameObject.Find("Panel_para_continuar");
        salidaNivelDos = salida ? salida.transform : CrearPiezaNivelDos("Continuar", PrimitiveType.Cube,
            new Vector3(0f, 1.3f, 3.5f), new Vector3(.8f, .2f, .08f), ColorListoNivelDos, true);
        textoSalidaNivelDos = GameObject.Find("Texto_de_salida")?.GetComponent<TextMesh>();
        if (textoSalidaNivelDos) textoSalidaNivelDos.gameObject.SetActive(false);
        salidaNivelDos.gameObject.SetActive(false);
        modoNivelDos = CrearPiezaNivelDos("Selector de práctica o reto", PrimitiveType.Cube,
            estado.transform.position + new Vector3(0f, -.19f, -.018f), new Vector3(.72f, .14f, .06f),
            new Color(.12f, .34f, .42f), true);
        textoModoNivelDos = TextoNivelDos("Modo", modoNivelDos.position + Vector3.back * .034f, .0085f);
        textoModoNivelDos.transform.SetParent(modoNivelDos, true);
        modoGiroNivelDos = Mathf.Clamp(PlayerPrefs.GetInt("Nivel2Giro", 0), 0, 2);
        selectorGiroNivelDos = CrearPiezaNivelDos("Selector de giro", PrimitiveType.Cube,
            modoNivelDos.position + Vector3.down * .16f, new Vector3(.72f, .125f, .06f), new Color(.12f, .34f, .42f), true);
        textoGiroNivelDos = TextoNivelDos("Giro", selectorGiroNivelDos.position + Vector3.back * .034f, .0085f);
        textoGiroNivelDos.transform.SetParent(selectorGiroNivelDos, true);
        PrepararPaletasNivelDos();
        if (pantallaNivelDos)
        {
            var pantalla = pantallaNivelDos.bounds;
            textoMonitorNivelDos = TextoNivelDos("Estado del paciente",
                new Vector3(pantalla.center.x, pantalla.center.y - pantalla.extents.y * .55f, pantalla.min.z - .009f), .006f);
        }
        ActualizarEscenaNivelDos();
    }

    // Implementa la operación MontarVisualElectrodoNivelDos de este componente.
void MontarVisualElectrodoNivelDos(Transform soporte, int numero)
    {
        var visual = Instantiate(electrodosCompartidosNivelDos, soporte);
        visual.name = "Visual_electrodo_compartido_" + numero;
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            if (!renderer.name.EndsWith(" " + numero)) renderer.gameObject.SetActive(false);
        foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        if (LimitesVisibles(visual.transform, out Bounds limites))
        {
            visual.transform.localScale *= .105f / Mathf.Max(limites.size.x, .001f);
            LimitesVisibles(visual.transform, out limites);
            visual.transform.position += soporte.position - limites.center + Vector3.up * .012f;
            soporte.GetComponent<Renderer>().enabled = false;
        }
    }

    // Construye objetos o elementos de la escena. (CrearPiezaNivelDos).
Transform CrearPiezaNivelDos(string nombre, PrimitiveType tipo, Vector3 posicion, Vector3 escala, Color color, bool interactiva)
    {
        var pieza = GameObject.CreatePrimitive(tipo);
        pieza.name = nombre;
        pieza.transform.SetParent(transform, false);
        pieza.transform.SetPositionAndRotation(posicion, Quaternion.identity);
        pieza.transform.localScale = escala;
        var colision = pieza.GetComponent<Collider>();
        colision.enabled = interactiva;
        if (interactiva) colision.isTrigger = true;
        AplicarColor(pieza, color);
        return pieza.transform;
    }

    // Implementa la operación TextoNivelDos de este componente.
TextMesh TextoNivelDos(string nombre, Vector3 posicion, float tamano)
    {
        var texto = new GameObject(nombre).AddComponent<TextMesh>();
        texto.transform.SetParent(transform, false);
        texto.transform.position = posicion;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        texto.fontSize = 56;
        texto.characterSize = tamano;
        texto.fontStyle = FontStyle.Bold;
        texto.color = Color.white;
        return texto;
    }

    // Rota la cámara, jugador u objeto. (GirarNivelDos).
void GirarNivelDos(float eje, float segundos)
    {
        float angulo;
        if (modoGiroNivelDos == 2)
        {
            if (Mathf.Abs(eje) < .30f) giroPorPasosListo = true;
            if (!giroPorPasosListo || Mathf.Abs(eje) < .70f) return;
            giroPorPasosListo = false;
            angulo = Mathf.Sign(eje) * 30f;
        }
        else
        {
            float entrada = Mathf.InverseLerp(.16f, 1f, Mathf.Abs(eje));
            float objetivo = Mathf.Sign(eje) * (modoGiroNivelDos == 1 ? 65f : 96f) * entrada;
            velocidadGiroNivelDos = Mathf.MoveTowards(velocidadGiroNivelDos, objetivo, 620f * segundos);
            angulo = velocidadGiroNivelDos * segundos;
        }
        if (Mathf.Abs(angulo) < .0001f) return;

        Quaternion giro = Quaternion.AngleAxis(angulo, Vector3.up);
        Vector3 pivote = camara.position;
        Vector3 compensacion = pivote + giro * (jugador.position - pivote) - jugador.position;
        jugador.rotation = giro * jugador.rotation;
        if (controladorJugador && compensacion.sqrMagnitude > .000001f) controladorJugador.Move(compensacion);
    }

    // Implementa la operación AlternarGiroNivelDos de este componente.
void AlternarGiroNivelDos()
    {
        modoGiroNivelDos = (modoGiroNivelDos + 1) % 3;
        velocidadGiroNivelDos = 0f;
        giroPorPasosListo = false;
        PlayerPrefs.SetInt("Nivel2Giro", modoGiroNivelDos);
        MostrarGiroNivelDos();
    }

    // Presenta información o activa la visualización indicada. (MostrarGiroNivelDos).
void MostrarGiroNivelDos()
    {
        textoGiroNivelDos.text = modoGiroNivelDos == 2 ? "GIRO · PASOS DE 30°" :
            modoGiroNivelDos == 1 ? "GIRO · SUAVE" : "GIRO · RÁPIDO";
    }

    // Refresca el estado o la representación en pantalla. (ActualizarDestinoEquipoNivelDos).
void ActualizarDestinoEquipoNivelDos(bool alAlcance)
    {
        if (marcaPaletaNivelDos)
        {
            marcaPaletaNivelDos.gameObject.SetActive(paso == 4 && objetoAgarrado);
            if (marcaPaletaNivelDos.gameObject.activeSelf)
                marcaPaletaNivelDos.position = PuntoPaletaNivelDos() - Vector3.up * .065f;
        }
        if (marcadorObjetivo)
            marcadorObjetivo.GetComponent<Renderer>().sharedMaterial.color = alAlcance ? ColorListoNivelDos : ColorGuiaNivelDos;
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararPaletasNivelDos).
void PrepararPaletasNivelDos()
    {
        if (!desfibrilador || !LimitesVisibles(desfibrilador, out Bounds caja)) return;
        Bounds cama = colchonNivelDos ? colchonNivelDos.bounds : caja;
        Vector3 centroBandeja = new Vector3(cama.max.x + .28f, cama.max.y - .065f, cama.center.z);
        var bandejaPaletas = CrearPiezaNivelDos("Bandeja_de_paletas", PrimitiveType.Cube,
            centroBandeja, new Vector3(.34f, .035f, .48f), new Color(.13f, .29f, .36f), false);
        CrearPiezaNivelDos("Soporte_de_paletas", PrimitiveType.Cube,
            new Vector3(centroBandeja.x, (centroBandeja.y + pisoNivelDos) * .5f, centroBandeja.z),
            new Vector3(.07f, centroBandeja.y - pisoNivelDos, .07f), new Color(.16f, .33f, .4f), false);
        var piezas = desfibrilador.GetComponentsInChildren<MeshRenderer>();
        foreach (var pieza in piezas)
        {
            if (!pieza.name.StartsWith("Paleta_de_desfibrilacion") || paletasNivelDos.Count == 2) continue;
            var paleta = new GameObject("Paleta " + (paletasNivelDos.Count + 1)).transform;
            paleta.SetParent(transform, false);
            paleta.position = pieza.bounds.center;
            pieza.transform.SetParent(paleta, true);
            foreach (var col in pieza.GetComponentsInChildren<Collider>()) col.enabled = false;
            var colision = paleta.gameObject.AddComponent<BoxCollider>();
            colision.size = Vector3.Max(pieza.bounds.size, new Vector3(.11f, .06f, .12f));
            paleta.position = new Vector3(centroBandeja.x,
                bandejaPaletas.GetComponent<Renderer>().bounds.max.y + colision.size.y * .5f + .01f,
                cama.center.z + (paletasNivelDos.Count == 0 ? -.16f : .16f));
            PrepararCuerpo(paleta, .30f);
            FijarEquipoEnMesa(paleta);
            paletasNivelDos.Add(paleta);
        }
        if (paletasNivelDos.Count > 0)
            marcaPaletaNivelDos = CrearPiezaNivelDos("Zona de la paleta", PrimitiveType.Cylinder, zonaDescarga.position,
                new Vector3(.20f, .005f, .20f), ColorGuiaNivelDos, false);
    }

    // Implementa la operación EquipoDescargaNivelDos de este componente.
Transform EquipoDescargaNivelDos() => paletasColocadasNivelDos < paletasNivelDos.Count ?
        paletasNivelDos[paletasColocadasNivelDos] : desfibrilador;

    // Implementa la operación PuntoPaletaNivelDos de este componente.
Vector3 PuntoPaletaNivelDos()
    {
        if (paletasNivelDos.Count == 0 || !torsoNivelDos) return zonaDescarga.position;
        int indice = Mathf.Clamp(paletasColocadasNivelDos, 0, destinosElectrodosNivelDos.Length - 1);
        return destinosElectrodosNivelDos[indice].position + Vector3.up * .035f;
    }

    // Construye objetos o elementos de la escena. (CrearBloqueoNivelDos).
void CrearBloqueoNivelDos(string nombre, Bounds limites, float altura)
    {
        var pieza = new GameObject(nombre);
        pieza.transform.SetParent(transform, false);
        pieza.transform.position = new Vector3(limites.center.x, (pisoNivelDos + altura) * .5f, limites.center.z);
        var caja = pieza.AddComponent<BoxCollider>();
        caja.size = new Vector3(limites.size.x, altura - pisoNivelDos, limites.size.z);
    }

    // Devuelve si el objeto o estado satisface la condición indicada. (EstabilizarMaterialesCamillaNivelDos).
void EstabilizarMaterialesCamillaNivelDos()
    {
        var camilla = GameObject.Find("Camilla_Emergencia");
        if (!camilla) return;
        var propiedades = new MaterialPropertyBlock();
        foreach (var render in camilla.GetComponentsInChildren<MeshRenderer>())
        {
            if (!render.enabled) continue;
            render.GetPropertyBlock(propiedades);
            propiedades.SetFloat("_Metallic", 0f);
            propiedades.SetFloat("_Smoothness", .12f);
            if (render == colchonNivelDos)
                propiedades.SetColor("_BaseColor", new Color(.23f, .45f, .51f));
            render.SetPropertyBlock(propiedades);
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = false;
        }
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararTransporteNivelDos).
void PrepararTransporteNivelDos(NodoFisicoVR nodo)
    {
        equipoTransportadoNivelDos = nodo.cuerpo;
        var cuerpo = equipoTransportadoNivelDos;
        bool tanque = nodo.transform == tanqueOxigeno;
        baseTanqueNivelDos = cuerpo.position.y;
        if (tanque)
        {
            Vector3 mano = jugador.InverseTransformPoint(posicionMandoDerecho);
            manoInicialTanqueNivelDos = mano.x;
            direccionTanqueNivelDos = jugador.InverseTransformPoint(cuerpo.position).x < -.35f ? -1f : 1f;
        }
        cuerpo.isKinematic = true;
        cuerpo.detectCollisions = false;
        cuerpo.useGravity = false;
        // No congelar Y: el tanque debe poder levantarse con la mano.
        cuerpo.constraints = RigidbodyConstraints.FreezeRotation;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        foreach (var col in nodo.GetComponentsInChildren<Collider>())
            if (col.enabled) Physics.IgnoreCollision(col, controladorJugador, true);
    }

    // Implementa la operación PosicionTransporteNivelDos de este componente.
Vector3 PosicionTransporteNivelDos(bool tanque)
    {
        Vector3 frente = Vector3.ProjectOnPlane(camara.forward, Vector3.up).normalized;
        Vector3 lateral = Vector3.Cross(Vector3.up, frente);
        if (tanque)
        {
            // El tanque debe seguir la mano en las tres dimensiones. Antes se
            // mantenía siempre a la altura inicial del piso y además se
            // bloqueaba su eje Y, por lo que parecía que solo se arrastraba.
            Vector3 objetivo = posicionMandoDerecho + rotacionMandoDerecho * Vector3.forward * .34f;

            // Evita que el cilindro atraviese el suelo si la mano se acerca
            // demasiado a él.
            if (LimitesVisibles(tanqueOxigeno, out Bounds limites))
                objetivo.y = Mathf.Max(objetivo.y, pisoNivelDos + limites.extents.y + .035f);
            else
                objetivo.y = Mathf.Max(objetivo.y, pisoNivelDos + .30f);

            return objetivo;
        }
        return modoPC && vistaNivelDos ? RayoNivelDos().GetPoint(.85f) :
            posicionMandoDerecho + rotacionMandoDerecho * Vector3.forward * .14f;
    }

    // Refresca el estado o la representación en pantalla. (ActualizarTransporteNivelDos).
void ActualizarTransporteNivelDos()
    {
        if (!equipoTransportadoNivelDos) return;
        var cuerpo = equipoTransportadoNivelDos;
        bool tanque = cuerpo.transform == tanqueOxigeno;
        Vector3 objetivo = PosicionTransporteNivelDos(tanque);
        cuerpo.position = objetivo;
    }

    // Implementa la operación LiberarTransporteNivelDos de este componente.
void LiberarTransporteNivelDos()
    {
        if (!equipoTransportadoNivelDos) return;
        var cuerpo = equipoTransportadoNivelDos;
        foreach (var col in cuerpo.GetComponentsInChildren<Collider>())
            if (col.enabled) Physics.IgnoreCollision(col, controladorJugador, false);
        cuerpo.velocity = Vector3.zero;
        cuerpo.useGravity = false;
        cuerpo.isKinematic = true;
        cuerpo.detectCollisions = true;
        cuerpo.constraints = RigidbodyConstraints.FreezeRotation;
        equipoTransportadoNivelDos = null;
    }

    // Implementa la operación RayoNivelDos de este componente.
Ray RayoNivelDos()
    {
        if (modoPC && vistaNivelDos) return vistaNivelDos.ScreenPointToRay(Input.mousePosition);
        return new Ray(posicionMandoDerecho, rotacionMandoDerecho * Vector3.forward);
    }

    // Actualiza la representación visual de la interacción. (DibujarRayoNivelDos).
void DibujarRayoNivelDos()
    {
        if (!rayo) return;
        rayo.enabled = !modoPC;
        if (!rayo.enabled) return;
        Ray guia = RayoNivelDos();
        rayo.SetPosition(0, guia.origin);
        rayo.SetPosition(1, guia.GetPoint(2f));
    }

    // Implementa la operación ObjetivoNivelDos de este componente.
Transform ObjetivoNivelDos()
    {
        if (tiempoAgotadoNivelDos) return puntoReinicio;
        switch (paso)
        {
            case 0: case 5: case 8: return pantallaNivelDos ? pantallaNivelDos.transform : monitorNivelDos;
            case 1: return objetoAgarrado ? zonaOxigeno : tanqueOxigeno;
            case 2: return perillaNivelDos;
            case 3: return gestoNivelDos == GestoNivelDos.Electrodo ?
                destinosElectrodosNivelDos[electrodosColocadosNivelDos] : electrodosNivelDos[electrodosColocadosNivelDos];
            case 4: return objetoAgarrado ? (marcaPaletaNivelDos ? marcaPaletaNivelDos : zonaDescarga) : EquipoDescargaNivelDos();
            case 6: case 7: return torsoNivelDos ? torsoNivelDos.transform : pechoPaciente;
            case 9: return perillaNivelDos;
            case 10: return asaNivelDos;
            case 11: return salidaNivelDos;
            default: return null;
        }
    }

    // Implementa la operación ApuntaNivelDos de este componente.
static bool ApuntaNivelDos(Ray punteria, Transform objeto, float alcance, float margen)
    {
        if (!objeto) return false;
        if (!LimitesVisibles(objeto, out var espacio))
        {
            var colision = objeto.GetComponent<Collider>();
            espacio = colision ? colision.bounds : new Bounds(objeto.position, Vector3.one * .12f);
        }
        espacio.Expand(margen * 2f);
        return espacio.IntersectRay(punteria, out float distancia) && distancia <= alcance;
    }

    // Procesa la acción del jugador sobre los objetivos. (InteractuarNivelDos).
void InteractuarNivelDos(Ray punteria)
    {
        if (tiempoAgotadoNivelDos)
        {
            if (modoPC || ApuntaNivelDos(punteria, puntoReinicio, 8f, .13f)) ReintentarNivelDos();
            return;
        }
        if (paso == 0 && ApuntaNivelDos(punteria, modoNivelDos, 7f, .035f))
        {
            AlternarModoNivelDos();
            return;
        }
        if (paso == 0 && ApuntaNivelDos(punteria, selectorGiroNivelDos, 7f, .025f))
        {
            AlternarGiroNivelDos();
            return;
        }
        if (paso == 1 || paso == 4)
        {
            if (!objetoAgarrado)
            {
                if (modoPC) IntentarTomarEquipoDirecto();
                else IntentarTomarEquipo();
            }
            return;
        }
        if (gestoNivelDos != GestoNivelDos.Ninguno) return;
        Transform objetivo = ObjetivoNivelDos();
        bool manipulable = paso == 2 || paso == 3 || paso == 10;
        float alcance = manipulable ? (modoPC ? 3.5f : 2.1f) : 7f;
        if (!ApuntaNivelDos(punteria, objetivo, alcance, manipulable ? .09f : .18f))
        {
            ActualizarEstado("Apunta a la esfera amarilla\n" + TextoFaseNivelDos());
            return;
        }
        switch (paso)
        {
            case 2: IniciarGestoNivelDos(GestoNivelDos.Perilla); break;
            case 3: IniciarGestoNivelDos(GestoNivelDos.Electrodo); break;
            case 10: IniciarGestoNivelDos(GestoNivelDos.Barandal); break;
            case 11:
                if (!string.IsNullOrEmpty(escenaSiguiente)) SceneManager.LoadScene(escenaSiguiente);
                break;
            default: AvanzarNivelDos(); break;
        }
    }

    // Implementa la operación IniciarGestoNivelDos de este componente.
void IniciarGestoNivelDos(GestoNivelDos gesto)
    {
        gestoNivelDos = gesto;
        inicioRotacionNivelDos = rotacionMandoDerecho;
        inicioManoNivelDos = jugador.InverseTransformPoint(posicionMandoDerecho);
        inicioMouseNivelDos = Input.mousePosition;
        flujoInicialNivelDos = flujoNivelDos;
        confirmacionFlujoNivelDos = 0f;
        if (gesto == GestoNivelDos.Electrodo)
            electrodosNivelDos[electrodosColocadosNivelDos].GetComponent<Collider>().enabled = false;
        ActualizarEscenaNivelDos();
    }

    // Refresca el estado o la representación en pantalla. (ActualizarGestosNivelDos).
void ActualizarGestosNivelDos(bool pulsado, float segundos)
    {
        if (gestoNivelDos == GestoNivelDos.Ninguno || tiempoAgotadoNivelDos) return;
        Vector3 deltaMouse = Input.mousePosition - inicioMouseNivelDos;
        Vector3 deltaMano = jugador.InverseTransformPoint(posicionMandoDerecho) - inicioManoNivelDos;
        Ray punteria = RayoNivelDos();
        switch (gestoNivelDos)
        {
            case GestoNivelDos.Perilla:
                if (!pulsado) { CancelarGestoNivelDos(); return; }
                Quaternion deltaRotacion = Quaternion.Inverse(inicioRotacionNivelDos) * rotacionMandoDerecho;
                Vector3 arriba = Vector3.ProjectOnPlane(deltaRotacion * Vector3.up, Vector3.forward);
                float giro = Vector3.SignedAngle(Vector3.up, arriba, Vector3.forward);
                float ajuste = modoPC ? deltaMouse.x / 230f : -giro / 105f;
                AjustarFlujoNivelDos(flujoInicialNivelDos + ajuste, segundos);
                break;
            case GestoNivelDos.Electrodo:
                if (!pulsado) { SoltarElectrodoNivelDos(punteria); return; }
                var marca = destinosElectrodosNivelDos[electrodosColocadosNivelDos];
                bool encaja = ApuntaNivelDos(punteria, marca, modoPC ? 3.5f : 2.1f, .11f);
                cuerposElectrodosNivelDos[electrodosColocadosNivelDos].position = encaja ?
                    marca.position + Vector3.up * .018f : punteria.GetPoint(modoPC ? .85f : .32f);
                marca.GetComponent<Renderer>().sharedMaterial.color = encaja ? ColorListoNivelDos : ColorGuiaNivelDos;
                break;
            case GestoNivelDos.Barandal:
                if (!pulsado) { CancelarGestoNivelDos(); return; }
                LevantarBarandalNivelDos(modoPC ? deltaMouse.y / 130f : deltaMano.y / .24f);
                break;
        }
    }

    // Corrige los valores para alcanzar el resultado deseado. (AjustarFlujoNivelDos).
void AjustarFlujoNivelDos(float valor, float segundos)
    {
        flujoNivelDos = Mathf.Clamp01(valor);
        bool verde = Mathf.RoundToInt(flujoNivelDos * 100f) >= 100;
        indicadorFlujoNivelDos.sharedMaterial.color = verde ? ColorListoNivelDos : ColorGuiaNivelDos;
        // La aguja representa el valor ficticio del juego.
        agujaNivelDos.localPosition = new Vector3(.26f * Mathf.Sin(flujoNivelDos * 4f),
            -.62f, .26f * Mathf.Cos(flujoNivelDos * 4f));
        ActualizarEstado("FASE 3/11 · Ajusta la perilla\nFlujo del juego " + Mathf.RoundToInt(flujoNivelDos * 100f) + "% · " +
            (verde ? "Flujo completo" : "Gira hasta el 100%"));
        if (verde) AvanzarNivelDos();
    }

    // Libera el objeto manipulado y restaura su comportamiento físico. (SoltarElectrodoNivelDos).
void SoltarElectrodoNivelDos(Ray punteria)
    {
        int indice = electrodosColocadosNivelDos;
        var marca = destinosElectrodosNivelDos[indice];
        if (!ApuntaNivelDos(punteria, marca, modoPC ? 3.5f : 2.1f, .11f))
        {
            CancelarGestoNivelDos();
            ActualizarEstado("Suelta el electrodo sobre su marca\nVuelve a tomarlo de la bandeja");
            return;
        }
        cuerposElectrodosNivelDos[indice].position = marca.position + Vector3.up * .011f;
        marca.GetComponent<Renderer>().sharedMaterial.color = ColorListoNivelDos;
        gestoNivelDos = GestoNivelDos.Ninguno;
        electrodosColocadosNivelDos++;
        if (electrodosColocadosNivelDos == electrodosNivelDos.Length) AvanzarNivelDos();
        else { ActualizarEscenaNivelDos(); ActualizarEstado(TextoFaseNivelDos()); }
    }

    // Implementa la operación LevantarBarandalNivelDos de este componente.
void LevantarBarandalNivelDos(float altura)
    {
        float progreso = Mathf.Clamp01(altura);
        if (barandalNivelDos)
            barandalNivelDos.transform.localRotation = Quaternion.AngleAxis(-85f * progreso, Vector3.right) * poseBarandalNivelDos;
        if (progreso >= 1f)
        {
            asaNivelDos.GetComponent<Renderer>().sharedMaterial.color = ColorListoNivelDos;
            AvanzarNivelDos();
        }
    }

    // Implementa la operación CancelarGestoNivelDos de este componente.
void CancelarGestoNivelDos()
    {
        if (gestoNivelDos == GestoNivelDos.Electrodo)
        {
            int indice = electrodosColocadosNivelDos;
            cuerposElectrodosNivelDos[indice].position = origenElectrodosNivelDos[indice];
            electrodosNivelDos[indice].GetComponent<Collider>().enabled = true;
            destinosElectrodosNivelDos[indice].GetComponent<Renderer>().sharedMaterial.color = ColorGuiaNivelDos;
        }
        if (gestoNivelDos == GestoNivelDos.Barandal && barandalNivelDos)
            barandalNivelDos.transform.localRotation = poseBarandalNivelDos;
        gestoNivelDos = GestoNivelDos.Ninguno;
        confirmacionFlujoNivelDos = 0f;
        ActualizarEscenaNivelDos();
    }

    // Implementa la operación AlternarModoNivelDos de este componente.
void AlternarModoNivelDos()
    {
        if (paso != 0) return;
        retoNivelDos = !retoNivelDos;
        ActualizarEscenaNivelDos();
        ActualizarEstado(TextoFaseNivelDos());
    }

    // Refresca el estado o la representación en pantalla. (ActualizarRelojNivelDos).
void ActualizarRelojNivelDos(float segundos)
    {
        if (!retoNivelDos || tiempoAgotadoNivelDos || paso == 0 || paso >= 11) return;
        tiempoRescate = Mathf.Max(0f, tiempoRescate - segundos);
        if (tiempoRescate <= 0f)
        {
            tiempoAgotadoNivelDos = true;
            CancelarGestoNivelDos();
            SoltarEquipo();
            cargaNivelDos = 0f;
            puntoReinicio.position = camara.position + camara.forward * 1.25f;
            puntoReinicio.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(camara.forward, Vector3.up).normalized);
            puntoReinicio.gameObject.SetActive(true);
            ActualizarEstado("Tiempo agotado · Fase " + (paso + 1) + "/11\nPulsa el botón rojo para reintentar la fase");
            return;
        }
        if (gestoNivelDos != GestoNivelDos.Ninguno || tiempo - tiempoCartel < .5f) return;
        tiempoCartel = tiempo;
        ActualizarEstado(TextoFaseNivelDos());
    }

    // Implementa la operación ReintentarNivelDos de este componente.
void ReintentarNivelDos()
    {
        tiempoAgotadoNivelDos = false;
        tiempoRescate = TiempoReintentoNivelDos;
        puntoReinicio.gameObject.SetActive(false);
        ActualizarEstado(TextoFaseNivelDos());
    }

    // Implementa la operación AvanzarNivelDos de este componente.
void AvanzarNivelDos()
    {
        if (tiempoAgotadoNivelDos) return;
        gestoNivelDos = GestoNivelDos.Ninguno;
        if (paso == 0) tiempoRescate = TiempoRetoNivelDos;
        paso++;
        ActualizarEscenaNivelDos();
        ActualizarEstado(TextoFaseNivelDos());
    }

    // Refresca el estado o la representación en pantalla. (ActualizarEscenaNivelDos).
void ActualizarEscenaNivelDos()
    {
        modoNivelDos.gameObject.SetActive(paso == 0);
        selectorGiroNivelDos.gameObject.SetActive(paso == 0);
        MostrarGiroNivelDos();
        textoModoNivelDos.text = retoNivelDos ? "RETO · 2:15" : "PRÁCTICA · SIN LÍMITE";
        perillaNivelDos.gameObject.SetActive(paso >= 2);
        indicadorFlujoNivelDos.gameObject.SetActive(paso >= 2);
        for (int i = 0; i < electrodosNivelDos.Length; i++)
        {
            electrodosNivelDos[i].gameObject.SetActive(paso >= 3);
            destinosElectrodosNivelDos[i].gameObject.SetActive(i < electrodosColocadosNivelDos ||
                paso == 3 && (!retoNivelDos || gestoNivelDos == GestoNivelDos.Electrodo && i == electrodosColocadosNivelDos));
        }
        salidaNivelDos.gameObject.SetActive(paso == 11);
        if (textoSalidaNivelDos) textoSalidaNivelDos.gameObject.SetActive(paso == 11);
        if (textoMonitorNivelDos)
        {
            textoMonitorNivelDos.text = paso >= 8 ? "ESTABLE" : paso >= 5 ? "EN OBSERVACIÓN" :
                paso >= 2 ? "ASISTENCIA ACTIVA" : "ALERTA";
            textoMonitorNivelDos.color = paso >= 8 ? ColorListoNivelDos : ColorGuiaNivelDos;
        }
    }

    // Implementa la operación TextoFaseNivelDos de este componente.
string TextoFaseNivelDos()
    {
        if (paso >= 11) return "Paciente estabilizado\nPulsa Continuar para abrir el Nivel 3";
        string titulo = "FASE " + (paso + 1) + "/11 · " + NombrePasoUrgencias();
        if (retoNivelDos && paso > 0)
        {
            int restante = Mathf.CeilToInt(tiempoRescate);
            titulo += $" · {restante / 60:00}:{restante % 60:00}";
        }
        switch (paso)
        {
            case 0: return titulo + "\nApunta al monitor · selecciona práctica o reto abajo";
            case 1: case 4: return titulo + (paso == 4 && paletasNivelDos.Count > 0 ? $" · {paletasColocadasNivelDos}/{paletasNivelDos.Count}" : "") + (objetoAgarrado ?
                (modoPC ? "\nLlévalo a la marca y mantén Espacio" : "\nLlévalo a la marca y mantén el gatillo") :
                (modoPC ? "\nPulsa U para tomar el equipo" : "\nApunta al equipo y aprieta el agarre"));
            case 2: return titulo + (modoPC ? "\nArrastra la perilla hacia la derecha" : "\nAgarra la perilla y gira la muñeca");
            case 3: return titulo + $" · {electrodosColocadosNivelDos}/2\nToma un electrodo y suéltalo en su marca";
            case 10: return titulo + (modoPC ? "\nArrastra el asa hacia arriba" : "\nAgarra el asa y sube la mano");
            default: return titulo + "\nApunta a la marca y confirma";
        }
    }
}
