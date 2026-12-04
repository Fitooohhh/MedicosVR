using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR.Features.Interactions;

[RequireComponent(typeof(ControlNivelVR))]
public sealed partial class ControlRecuperacionNivel4 : MonoBehaviour
{
    const float Alcance = 5f;
    const string Escena = "Nivel_4_Recuperacion";
    static readonly string[] Fases = {
        "Revisa el monitor en alarma",
        "Evalúa los signos en el pulsioxímetro",
        "Eleva la cabecera con el mando de la camilla",
        "Coloca la mascarilla sobre el rostro",
        "Confirma el ajuste simulado en el regulador",
        "Coloca los electrodos sobre el pecho",
        "Cuelga la bolsa de suero en su soporte",
        "Lleva el vial azul al puerto de práctica",
        "Comprueba la estabilidad en el monitor",
        "Abre el informe en el panel de evaluación"
    };

    readonly List<XRInputSubsystem> subsistemas = new List<XRInputSubsystem>();
    ControlNivelVR baseNivel;
    Camera vista;
    Transform jugador, origenXR;
    CharacterController cuerpo;
    XRInputSubsystem xr;
    LineRenderer rayo;
    int fase, errores, ajusteFlujo;
    bool gatilloAnterior, agarreAnterior, giroAnterior, agarreAlternado, tomadoConMouse;
    float distancia;
    Vector3 posicionInicial;
    Quaternion rotacionInicial;
    Transform tomado;
    string resultado = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= Instalar;
        SceneManager.sceneLoaded += Instalar;
    }

    static void Instalar(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != Escena) return;
        foreach (var raiz in escena.GetRootGameObjects())
        {
            var anterior = raiz.GetComponent<ControlNivelVR>();
            if (!anterior) continue;
            anterior.enabled = false;
            if (!raiz.GetComponent<ControlRecuperacionNivel4>())
                raiz.AddComponent<ControlRecuperacionNivel4>();
            break;
        }
    }

    void Start()
    {
        baseNivel = GetComponent<ControlNivelVR>();
        vista = baseNivel.camara.GetComponent<Camera>();
        jugador = baseNivel.jugador;
        origenXR = new GameObject("Origen_XR_Recuperacion").transform;
        origenXR.SetParent(jugador, false);
        vista.transform.SetParent(origenXR, false);
        jugador.position = new Vector3(0, 0, -2.45f);
        cuerpo = jugador.gameObject.AddComponent<CharacterController>();
        cuerpo.height = 1.68f;
        cuerpo.radius = .23f;
        cuerpo.center = Vector3.up * .84f;
        baseNivel.manoIzquierda.gameObject.SetActive(false);
        baseNivel.manoDerecha.gameObject.SetActive(false);
        rayo = baseNivel.rayo;
        CrearSala();
        MostrarFase();
    }

    void Update()
    {
        ActualizarOrigen();
        var derecho = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        Mover(derecho);
        var mouse = vista.ScreenPointToRay(Input.mousePosition,
            vista.stereoEnabled ? Camera.MonoOrStereoscopicEye.Left : Camera.MonoOrStereoscopicEye.Mono);
        var apunta = RayoMando(derecho, mouse, out bool hayMando);
        bool raton = Input.GetMouseButtonDown(0);
        bool gatillo = hayMando && Boton(derecho, CommonUsages.triggerButton, CommonUsages.trigger);
        bool agarre = Input.GetMouseButton(1) ||
            hayMando && Boton(derecho, CommonUsages.gripButton, CommonUsages.grip);
        if (Input.GetMouseButton(1) || raton || tomado && tomadoConMouse) apunta = mouse;
        bool pulsacion = raton || gatillo && !gatilloAnterior;

        if (tomado) tomado.position = apunta.GetPoint(distancia);
        if (tomado && !agarreAlternado && !agarre && agarreAnterior)
            Soltar(apunta);
        else if (pulsacion && !agarre)
        {
            if (tomado) Soltar(apunta);
            else if (EsTraslado())
            {
                agarreAlternado = Tomar(apunta);
                tomadoConMouse = raton;
            }
            else Activar(apunta);
        }
        else if (agarre && !agarreAnterior && !tomado && EsTraslado())
            tomadoConMouse = Tomar(apunta) && Input.GetMouseButton(1);

        bool acierto = Impacto(apunta, out RaycastHit hit);
        rayo.enabled = hayMando;
        rayo.SetPosition(0, apunta.origin);
        rayo.SetPosition(1, acierto ? hit.point : apunta.GetPoint(Alcance));
        gatilloAnterior = gatillo;
        agarreAnterior = agarre;
        if (Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(Escena);
    }

    static bool Boton(InputDevice dispositivo, InputFeatureUsage<bool> boton, InputFeatureUsage<float> eje)
    {
        return dispositivo.TryGetFeatureValue(boton, out bool activo) && activo ||
               dispositivo.TryGetFeatureValue(eje, out float valor) && valor > .65f;
    }

    Ray RayoMando(InputDevice mando, Ray alternativo, out bool disponible)
    {
        disponible = mando.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 posicion);
        disponible &= mando.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotacion);
        if (!disponible) return alternativo;
        // La pose de apuntado de Touch coincide con el nivel 3 y con Meta XR Simulator.
        foreach (var dispositivo in UnityEngine.InputSystem.InputSystem.devices)
        {
            if (!(dispositivo is OculusTouchControllerProfile.OculusTouchController touch) ||
                !touch.usages.Contains(UnityEngine.InputSystem.CommonUsages.RightHand)) continue;
            var pose = touch.pointer.ReadValue();
            const InputTrackingState requerida = InputTrackingState.Position | InputTrackingState.Rotation;
            if (!pose.isTracked || (pose.trackingState & requerida) != requerida) continue;
            posicion = pose.position;
            rotacion = pose.rotation;
            break;
        }
        return new Ray(origenXR.TransformPoint(posicion), origenXR.rotation * rotacion * Vector3.forward);
    }

    void ActualizarOrigen()
    {
        if (xr == null || !xr.running)
        {
            SubsystemManager.GetSubsystems(subsistemas);
            xr = subsistemas.Find(s => s.running);
            if (xr != null && (xr.GetSupportedTrackingOriginModes() & TrackingOriginModeFlags.Floor) != 0)
                xr.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        }
        origenXR.localPosition = xr != null && xr.running &&
            xr.GetTrackingOriginMode() == TrackingOriginModeFlags.Device ? Vector3.up * 1.6f : Vector3.zero;
    }

    void Mover(InputDevice derecho)
    {
        var izquierdo = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        izquierdo.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 eje);
        eje.x += (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        eje.y += (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        eje = Vector2.ClampMagnitude(eje, 1f);
        Vector3 frente = Vector3.ProjectOnPlane(vista.transform.forward, Vector3.up).normalized;
        Vector3 movimiento = (frente * eje.y + Vector3.Cross(Vector3.up, frente) * eje.x) * (1.5f * Time.deltaTime);
        Vector3 siguiente = jugador.position + movimiento;
        siguiente.x = Mathf.Clamp(siguiente.x, -3.6f, 3.6f);
        siguiente.z = Mathf.Clamp(siguiente.z, -3.6f, 3.6f);
        cuerpo.Move(siguiente - jugador.position);

        derecho.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 giro);
        bool girando = Mathf.Abs(giro.x) > .72f;
        if (girando && !giroAnterior) Girar(Mathf.Sign(giro.x));
        if (Input.GetKeyDown(KeyCode.LeftArrow)) Girar(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow)) Girar(1);
        giroAnterior = girando;
    }

    void Girar(float direccion) => jugador.RotateAround(vista.transform.position, Vector3.up, direccion * 30f);

    bool EsTraslado() => fase < Fases.Length && fuentes[fase] != null;
    static bool Impacto(Ray ray, out RaycastHit hit) =>
        Physics.Raycast(ray, out hit, Alcance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

    bool ApuntaA(Ray ray, Collider destino, out float profundidad)
    {
        profundidad = 0;
        if (!destino || !Impacto(ray, out RaycastHit hit) || hit.collider != destino) return false;
        profundidad = hit.distance;
        return true;
    }

    bool Tomar(Ray ray)
    {
        if (!ApuntaA(ray, fuentes[fase], out float profundidad))
        {
            if (fase == 7 && ApuntaA(ray, medicamentoAmbar, out _))
                RegistrarError("La orden pide el vial azul.");
            return false;
        }
        tomado = fuentes[fase].transform;
        posicionInicial = tomado.position;
        rotacionInicial = tomado.rotation;
        distancia = Mathf.Clamp(profundidad, .25f, 1.1f);
        fuentes[fase].enabled = false;
        ActualizarIndicador();
        return true;
    }

    void Soltar(Ray ray)
    {
        Collider destino = destinos[fase];
        bool valido = ApuntaA(ray, destino, out _) ||
            (destino.ClosestPoint(tomado.position) - tomado.position).sqrMagnitude < .0121f;
        if (valido)
        {
            tomado.SetParent(colocaciones[fase], false);
            tomado.localPosition = Vector3.zero;
            tomado.localRotation = Quaternion.identity;
            tomado = null;
            agarreAlternado = false;
            CompletarFase();
            return;
        }

        tomado.SetPositionAndRotation(posicionInicial, rotacionInicial);
        fuentes[fase].enabled = true;
        tomado = null;
        agarreAlternado = false;
        RegistrarError("Vuelve a tomar el objeto y apunta al destino.");
        ActualizarIndicador();
    }

    void RegistrarError(string mensaje)
    {
        errores++;
        MostrarFase(mensaje);
    }

    void Activar(Ray ray)
    {
        if (fase == Fases.Length)
        {
            if (ApuntaA(ray, continuar, out _)) SceneManager.LoadScene(baseNivel.escenaSiguiente);
            return;
        }
        if (!ApuntaA(ray, destinos[fase], out _)) return;
        if (fase == 4)
        {
            ajusteFlujo++;
            selector.Rotate(0, 0, -45f);
            if (ajusteFlujo < 2)
            {
                MostrarFase("Ajuste 1/2 · Acciona el regulador una vez más.");
                return;
            }
        }
        CompletarFase();
    }

    void CompletarFase()
    {
        switch (fase)
        {
            case 0:
                alarma.SetActive(false);
                lectura.text = "REVISAR\nSIGNOS";
                break;
            case 1:
                resultado = "SIMULACIÓN · FC 112 · SpO₂ 89 %";
                lectura.text = "FC 112\nSpO₂ 89 %";
                break;
            case 2: cabecera.localRotation = Quaternion.Euler(-27f, 0, 0); break;
            case 3: DibujarCable(colocaciones[3].position, new Vector3(-.96f, .73f, -.15f), blanco); break;
            case 4: resultado = "OXÍGENO · Flujo simulado confirmado"; break;
            case 5: DibujarCable(colocaciones[5].position, new Vector3(-1.04f, 1.03f, .72f), verde); break;
            case 6: DibujarCable(colocaciones[6].position + Vector3.down * .22f, colocaciones[7].position, cian); break;
            case 7: resultado = "Medicación simulada registrada"; break;
            case 8:
                resultado = "ESTABLE · FC 84 · SpO₂ 97 %";
                lectura.text = "FC 84\nSpO₂ 97 %";
                break;
        }
        destinos[fase].enabled = false;
        fase++;
        if (fase < Fases.Length) destinos[fase].enabled = true;
        else continuar.gameObject.SetActive(true);
        if (EsTraslado()) fuentes[fase].enabled = true;
        MostrarFase();
        ActualizarIndicador();
    }

    void MostrarFase(string mensaje = "")
    {
        if (fase == Fases.Length)
        {
            texto.text = $"EVALUACIÓN FINAL\n10/10 fases completadas · Paciente estable\nIntentos a corregir: {errores}\nPulsa CONTINUAR para ir al nivel 5";
            return;
        }
        texto.text = $"NIVEL 4 · RECUPERACIÓN / UCI\nFASE {fase + 1}/10 · {Fases[fase]}\n" +
            (mensaje.Length > 0 ? mensaje : tomado ? "Apunta al destino marcado y suelta." :
             EsTraslado() ? "Toma el objeto marcado con el agarre o el gatillo." : resultado);
    }
}
