// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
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

    ControlNivelVR baseNivel;
    Camera vista;
    Transform jugador, origenXR;
    CharacterController cuerpo;
    LineRenderer rayo;
    int fase, errores, ajusteFlujo;
    bool gatilloAnterior, agarreAnterior, agarreAlternado, tomadoConMouse, botonAAnterior, botonBAnterior;
    float distancia, velocidadGiro;
    Vector3 velocidadMovimiento;
    Vector3 posicionInicial;
    Quaternion rotacionInicial;
    Transform tomado;
    string resultado = "";

    // Inicializa el componente y prepara sus referencias y estado inicial. (Start).
void Start()
    {
        baseNivel = GetComponent<ControlNivelVR>();
        vista = baseNivel.camara.GetComponent<Camera>();
        jugador = baseNivel.jugador;
        origenXR = new GameObject("Origen_XR_Recuperacion").transform;
        origenXR.SetParent(jugador, false);
        vista.transform.SetParent(origenXR, false);
        jugador.position = new Vector3(0, 0, -2.45f);
        cuerpo = jugador.GetComponent<CharacterController>();
        if (!cuerpo) cuerpo = jugador.gameObject.AddComponent<CharacterController>();
        cuerpo.height = 1.75f;
        cuerpo.radius = .28f;
        cuerpo.center = Vector3.up * .875f;
        baseNivel.manoIzquierda.gameObject.SetActive(false);
        baseNivel.manoDerecha.gameObject.SetActive(false);
        rayo = baseNivel.rayo;
        // El controlador general también lee ambos joysticks; dejarlo activo
        // duplica el movimiento y el giro de esta escena.
        baseNivel.enabled = false;
        CrearSala();
        MostrarFase();
    }

    // Actualiza la lógica del componente en cada frame. (Update).
void Update()
    {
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
        // Implementa la operación if de este componente.
else if (pulsacion && !agarre)
        {
            if (tomado) Soltar(apunta);
            // Implementa la operación if de este componente.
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

    // Implementa la operación Boton de este componente.
static bool Boton(InputDevice dispositivo, InputFeatureUsage<bool> boton, InputFeatureUsage<float> eje)
    {
        return dispositivo.TryGetFeatureValue(boton, out bool activo) && activo ||
               dispositivo.TryGetFeatureValue(eje, out float valor) && valor > .65f;
    }

    // Implementa la operación RayoMando de este componente.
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

    // Desplaza el jugador u objeto según la entrada recibida. (Mover).
void Mover(InputDevice derecho)
    {
        bool botonA=OVRInput.Get(OVRInput.RawButton.A),botonB=OVRInput.Get(OVRInput.RawButton.B);
        if(derecho.isValid)
        {
            derecho.TryGetFeatureValue(CommonUsages.primaryButton,out bool a);
            derecho.TryGetFeatureValue(CommonUsages.secondaryButton,out bool b);
            botonA|=a;botonB|=b;
        }
        if(botonA&&!botonAAnterior)cuerpo.Move(Vector3.up*.22f);
        if(botonB&&!botonBAnterior)cuerpo.Move(Vector3.down*.22f);
        botonAAnterior=botonA;botonBAnterior=botonB;
        var izquierdo = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        izquierdo.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 eje);
        eje.x += (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        eje.y += (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        eje = Vector2.ClampMagnitude(eje, 1f);
        Vector3 frente = Vector3.ProjectOnPlane(vista.transform.forward, Vector3.up).normalized;
        Vector3 objetivo = (frente * eje.y + Vector3.Cross(Vector3.up, frente) * eje.x) * 2f;
        velocidadMovimiento = Vector3.MoveTowards(velocidadMovimiento, objetivo, 13f * Time.deltaTime);
        Vector3 siguiente = jugador.position + velocidadMovimiento * Time.deltaTime;
        siguiente.x = Mathf.Clamp(siguiente.x, -3.6f, 3.6f);
        siguiente.z = Mathf.Clamp(siguiente.z, -3.6f, 3.6f);
        cuerpo.Move(siguiente - jugador.position);

        derecho.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 giro);
        giro.x += (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        Girar(giro.x);
    }

    // Rota la cámara, jugador u objeto. (Girar).
void Girar(float eje)
    {
        float entrada = Mathf.InverseLerp(.16f, 1f, Mathf.Abs(eje));
        float objetivo = Mathf.Sign(eje) * 96f * entrada;
        velocidadGiro = Mathf.MoveTowards(velocidadGiro, objetivo, 620f * Time.deltaTime);
        float angulo = velocidadGiro * Time.deltaTime;
        if (Mathf.Abs(angulo) < .0001f) return;
        Quaternion giro = Quaternion.AngleAxis(angulo, Vector3.up);
        Vector3 pivote = vista.transform.position;
        Vector3 compensacion = pivote + giro * (jugador.position - pivote) - jugador.position;
        jugador.rotation = giro * jugador.rotation;
        if (compensacion.sqrMagnitude > .000001f) cuerpo.Move(compensacion);
    }

    // Devuelve si el objeto o estado satisface la condición indicada. (EsTraslado).
bool EsTraslado() => fase < Fases.Length && fuentes[fase] != null;
    // Implementa la operación Impacto de este componente.
static bool Impacto(Ray ray, out RaycastHit hit) =>
        Physics.Raycast(ray, out hit, Alcance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

    // Implementa la operación ApuntaA de este componente.
bool ApuntaA(Ray ray, Collider destino, out float profundidad)
    {
        profundidad = 0;
        if (!destino || !Impacto(ray, out RaycastHit hit) || hit.collider != destino) return false;
        profundidad = hit.distance;
        return true;
    }

    // Adjunta un objeto a la mano para permitir manipularlo. (Tomar).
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

    // Libera el objeto manipulado y restaura su comportamiento físico. (Soltar).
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

    // Registra el componente o evento para su uso posterior. (RegistrarError).
void RegistrarError(string mensaje)
    {
        errores++;
        MostrarFase(mensaje);
    }

    // Activa el objeto o estado señalado. (Activar).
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

    // Marca la operación indicada como completada. (CompletarFase).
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
            case 2: cabecera.localRotation = Quaternion.Euler(giroCabecera, 0, 0); break;
            case 3: DibujarCable(colocaciones[3].position, salidaOxigeno, blanco); break;
            case 4: resultado = "OXÍGENO · Flujo simulado confirmado"; break;
            case 5: DibujarCable(colocaciones[5].position, salidaMonitor, verde); break;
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

    // Presenta información o activa la visualización indicada. (MostrarFase).
void MostrarFase(string mensaje = "")
    {
        if (fase == Fases.Length)
        {
            MostrarTextoPanel($"EVALUACIÓN FINAL\n10/10 fases completadas · Paciente estable\nIntentos a corregir: {errores}\nPulsa CONTINUAR para ir al nivel 5");
            return;
        }
        MostrarTextoPanel($"NIVEL 4 · RECUPERACIÓN / UCI\nFASE {fase + 1}/10 · {Fases[fase]}\n" +
            (mensaje.Length > 0 ? mensaje : tomado ? "Apunta al destino marcado y suelta." :
             EsTraslado() ? "Toma el objeto marcado con el agarre o el gatillo." : resultado));
    }

    // Presenta información o activa la visualización indicada. (MostrarTextoPanel).
void MostrarTextoPanel(string contenido)
    {
        texto.characterSize = .015f;
        texto.text = contenido;
        var tamano = texto.GetComponent<Renderer>().bounds.size;
        texto.characterSize *= Mathf.Min(1f, 3.45f / Mathf.Max(.01f, tamano.x),
            .68f / Mathf.Max(.01f, tamano.y));
    }
}
