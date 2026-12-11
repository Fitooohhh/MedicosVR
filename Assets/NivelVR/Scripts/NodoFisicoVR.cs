// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.Serialization;

// Nodo para herramientas y piezas agarrables en VR
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class NodoFisicoVR : MonoBehaviour, IInteractuableVR
{
    // Rigidbody principal del objeto agarrable.
    [FormerlySerializedAs("cuerpo")]
    [SerializeField] Rigidbody cuerpoSerializado;
    public Rigidbody cuerpo
    {
        get => cuerpoSerializado;
        set => cuerpoSerializado = value;
    }
    [Tooltip("Crea colliders compuestos en las piezas visibles que no tengan uno propio.")]
    [FormerlySerializedAs("completarColliders")]
    [SerializeField] bool completarCollidersSerializado = true;
    public bool completarColliders
    {
        get => completarCollidersSerializado;
        set => completarCollidersSerializado = value;
    }
    // Se puede leer desde otros scripts, pero solo esta clase puede modificarlo.
    public bool estaAgarrado { get; private set; }
    public string Identificador => gameObject ? gameObject.name : string.Empty;
    public bool EstaDisponible => enabled && cuerpo;

    // Desactiva el objeto o estado señalado. (DesactivarCollidersAutomaticos).
public void DesactivarCollidersAutomaticos()
    {
        completarColliders = false;
    }
    // Referencia de seguimiento mientras el objeto está en una mano o en la pinza.
    // Se usa seguimiento directo para evitar que una unión física se quede anclada
    // a la mesa cuando el bisturí se toma rápidamente.
    Rigidbody cuerpoConectado;
    Vector3 desplazamientoAgarre;
    Quaternion rotacionAgarre;
    // Pose inicial utilizada para devolver el objeto a la mesa.
    Vector3 posicionSegura;
    Quaternion rotacionSegura;

    // Guarda la pose inicial y prepara los parámetros físicos.
    // Crea o valida dependencias al activar el componente. (Awake).
void Awake()
    {
        if (!cuerpo) cuerpo = GetComponent<Rigidbody>();
        posicionSegura = transform.position;
        rotacionSegura = transform.rotation;
        if (completarColliders) AsegurarCollidersCompuestos();
        cuerpo.mass = Mathf.Max(.05f, cuerpo.mass);
        cuerpo.drag = .08f;
        cuerpo.angularDrag = .12f;
        cuerpo.maxAngularVelocity = 18f;
        cuerpo.solverIterations = 12;
        cuerpo.solverVelocityIterations = 6;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        cuerpo.collisionDetectionMode = cuerpo.isKinematic ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.ContinuousDynamic;
    }

    // Recupera herramientas que hayan caído accidentalmente debajo del escenario.
    // Actualiza la lógica física en el ciclo fijo de Unity. (FixedUpdate).
void FixedUpdate()
    {
        if (estaAgarrado && cuerpoConectado && cuerpo)
        {
            Vector3 posicion = cuerpoConectado.transform.TransformPoint(desplazamientoAgarre);
            Quaternion rotacion = cuerpoConectado.rotation * rotacionAgarre;
            cuerpo.position = posicion;
            cuerpo.rotation = rotacion;
            cuerpo.velocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            return;
        }

        // Si una pieza atraviesa accidentalmente el suelo, vuelve cerca de su mesa
        // para que el jugador siempre pueda recuperarla.
        if (!estaAgarrado && transform.position.y < -1.5f)
        {
            cuerpo.velocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            cuerpo.position = posicionSegura + Vector3.up * .18f;
            cuerpo.rotation = rotacionSegura;
        }
    }

    // Crea colliders sencillos en las piezas visibles que no tengan uno.
    // Implementa la operación AsegurarCollidersCompuestos de este componente.
void AsegurarCollidersCompuestos()
    {
        foreach (var filtro in GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filtro.sharedMesh || filtro.GetComponent<Collider>()) continue;
            Bounds limites = filtro.sharedMesh.bounds;
            if (limites.size.sqrMagnitude < .000001f) continue;
            var caja = filtro.gameObject.AddComponent<BoxCollider>();
            caja.center = limites.center;
            caja.size = limites.size;
        }

        foreach (var malla in GetComponentsInChildren<MeshCollider>(true))
        {
            if (!malla.enabled || !malla.sharedMesh || malla.convex) continue;
            malla.convex = true;
        }

        // Un objeto agarrable siempre necesita al menos una forma de colision.
        if (!GetComponentInChildren<Collider>(true))
        {
            var caja = gameObject.AddComponent<BoxCollider>();
            var renderizadores = GetComponentsInChildren<Renderer>(true);
            if (renderizadores.Length == 0) return;
            Bounds mundo = renderizadores[0].bounds;
            for (int i = 1; i < renderizadores.Length; i++) mundo.Encapsulate(renderizadores[i].bounds);
            caja.center = transform.InverseTransformPoint(mundo.center);
            Vector3 escala = transform.lossyScale;
            caja.size = new Vector3(
                mundo.size.x / Mathf.Max(Mathf.Abs(escala.x), .0001f),
                mundo.size.y / Mathf.Max(Mathf.Abs(escala.y), .0001f),
                mundo.size.z / Mathf.Max(Mathf.Abs(escala.z), .0001f));
        }
    }

    // Sobrecarga que usa la posición actual de la mano como punto de agarre.
    // Adjunta un objeto a la mano para permitir manipularlo. (Agarrar).
public bool Agarrar(Rigidbody cuerpoDeMano) => Agarrar(cuerpoDeMano, cuerpoDeMano ? cuerpoDeMano.position : transform.position);

    // Une el objeto a la mano mediante seguimiento directo estable.
    // Adjunta un objeto a la mano para permitir manipularlo. (Agarrar).
public bool Agarrar(Rigidbody cuerpoDeMano, Vector3 puntoDeAgarre)
    {
        if (!cuerpoDeMano || !cuerpo) return false;
        // Para herramientas y órganos, el punto de agarre es la propia mano.
        // El coágulo es una excepción: conserva su posición relativa a la punta
        // de la pinza.
        bool agarradoPorMano = !cuerpoDeMano.GetComponent<NodoFisicoVR>();
        if (agarradoPorMano)
        {
            cuerpo.position = cuerpoDeMano.position;
            cuerpo.velocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
            puntoDeAgarre = cuerpoDeMano.position;
        }

        cuerpoConectado = cuerpoDeMano;
        desplazamientoAgarre = cuerpoDeMano.transform.InverseTransformPoint(cuerpo.position);
        rotacionAgarre = Quaternion.Inverse(cuerpoDeMano.rotation) * cuerpo.rotation;
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.detectCollisions = false;
        cuerpo.velocity = Vector3.zero;
        cuerpo.angularVelocity = Vector3.zero;
        estaAgarrado = true;
        return true;
    }

    // Variante para herramientas cuyo mango no coincide con el pivote del
    // modelo. Permite colocar el bisturí delante de la mano y conservar esa
    // pose mientras el controlador se mueve.
    // Adjunta un objeto a la mano para permitir manipularlo. (AgarrarConPose).
public bool AgarrarConPose(Rigidbody cuerpoDeMano, Vector3 posicionInicial, Quaternion rotacionInicial)
    {
        if (!cuerpoDeMano || !cuerpo) return false;
        bool agarradoPorMano = !cuerpoDeMano.GetComponent<NodoFisicoVR>();
        if (!agarradoPorMano) return Agarrar(cuerpoDeMano, cuerpoDeMano.position);

        cuerpo.position = posicionInicial;
        cuerpo.rotation = rotacionInicial;
        cuerpo.velocity = Vector3.zero;
        cuerpo.angularVelocity = Vector3.zero;
        cuerpoConectado = cuerpoDeMano;
        desplazamientoAgarre = cuerpoDeMano.transform.InverseTransformPoint(cuerpo.position);
        rotacionAgarre = Quaternion.Inverse(cuerpoDeMano.rotation) * cuerpo.rotation;
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.detectCollisions = false;
        estaAgarrado = true;
        return true;
    }

    // Libera el objeto y reactiva gravedad y colisiones.
    // Libera el objeto manipulado y restaura su comportamiento físico. (Soltar).
public void Soltar()
    {
        cuerpoConectado = null;
        if (cuerpo)
        {
            cuerpo.detectCollisions = true;
            cuerpo.useGravity = true;
            cuerpo.isKinematic = false;
            cuerpo.WakeUp();
        }
        estaAgarrado = false;
    }

    // Devuelve el objeto a la pose inicial y lo deja fijo en la mesa.
    // Implementa la operación RegresarAPosicionSegura de este componente.
public void RegresarAPosicionSegura()
    {
        cuerpoConectado = null;
        estaAgarrado = false;
        if (!cuerpo) return;
        cuerpo.velocity = Vector3.zero;
        cuerpo.angularVelocity = Vector3.zero;
        cuerpo.position = posicionSegura;
        cuerpo.rotation = rotacionSegura;
        cuerpo.detectCollisions = true;
        cuerpo.useGravity = false;
        cuerpo.isKinematic = true;
    }

    // Actualiza la pose de retorno cuando el nivel recoloca un objeto en runtime.
    // Esto evita que una herramienta o pieza vuelva a una posición antigua de la escena.
    // Refresca el estado o la representación en pantalla. (ActualizarPosicionSegura).
public void ActualizarPosicionSegura(Vector3 posicion, Quaternion rotacion)
    {
        posicionSegura = posicion;
        rotacionSegura = rotacion;
        RegresarAPosicionSegura();
    }

    // Congela el objeto en su posición actual, por ejemplo sobre el paciente.
    // Implementa la operación GuardarEnCampo de este componente.
public void GuardarEnCampo()
    {
        cuerpoConectado = null;
        estaAgarrado = false;
        if (cuerpo)
        {
            cuerpo.detectCollisions = false;
            cuerpo.useGravity = false;
            cuerpo.isKinematic = true;
            cuerpo.velocity = Vector3.zero;
            cuerpo.angularVelocity = Vector3.zero;
        }
    }
}
