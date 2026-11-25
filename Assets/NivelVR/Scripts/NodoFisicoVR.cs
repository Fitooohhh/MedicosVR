using UnityEngine;

// Nodo para herramientas y piezas agarrables en VR
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class NodoFisicoVR : MonoBehaviour
{
    // Rigidbody principal del objeto agarrable.
    public Rigidbody cuerpo;
    [Tooltip("Crea colliders compuestos en las piezas visibles que no tengan uno propio.")]
    public bool completarColliders = true;
    // Se puede leer desde otros scripts, pero solo esta clase puede modificarlo.
    public bool estaAgarrado { get; private set; }
    // Unión física temporal entre la herramienta y la mano.
    FixedJoint unionActual;
    // Pose inicial utilizada para devolver el objeto a la mesa.
    Vector3 posicionSegura;
    Quaternion rotacionSegura;

    // Guarda la pose inicial y prepara los parámetros físicos.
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
    void FixedUpdate()
    {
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
            if (!malla.sharedMesh || malla.convex) continue;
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
    public bool Agarrar(Rigidbody cuerpoDeMano) => Agarrar(cuerpoDeMano, cuerpoDeMano ? cuerpoDeMano.position : transform.position);

    // Une el objeto a la mano mediante un FixedJoint.
    public bool Agarrar(Rigidbody cuerpoDeMano, Vector3 puntoDeAgarre)
    {
        if (!cuerpoDeMano || !cuerpo) return false;
        if (unionActual) Destroy(unionActual);
        cuerpo.isKinematic = false;
        cuerpo.useGravity = false;
        cuerpo.detectCollisions = false;
        cuerpo.WakeUp();
        unionActual = gameObject.AddComponent<FixedJoint>();
        unionActual.connectedBody = cuerpoDeMano;
        unionActual.autoConfigureConnectedAnchor = false;
        unionActual.anchor = transform.InverseTransformPoint(puntoDeAgarre);
        unionActual.connectedAnchor = cuerpoDeMano.transform.InverseTransformPoint(puntoDeAgarre);
        unionActual.enableCollision = false;
        unionActual.breakForce = Mathf.Infinity;
        unionActual.breakTorque = Mathf.Infinity;
        estaAgarrado = true;
        return true;
    }

    // Libera el objeto y reactiva gravedad y colisiones.
    public void Soltar()
    {
        if (unionActual)
        {
            Destroy(unionActual);
            unionActual = null;
        }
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
    public void RegresarAPosicionSegura()
    {
        if (unionActual)
        {
            Destroy(unionActual);
            unionActual = null;
        }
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

    // Congela el objeto en su posición actual, por ejemplo sobre el paciente.
    public void GuardarEnCampo()
    {
        if (unionActual)
        {
            Destroy(unionActual);
            unionActual = null;
        }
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
