// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using System;
using System.Linq;
using UnityEngine;

public sealed partial class ControlRecuperacionNivel4
{
    [SerializeField] Transform mesaCompartida, pacienteCompartido, monitorCompartido, tanqueCompartido;
    [SerializeField] GameObject carritoCompartido, bandejaCompartida, mascaraCompartida, electrodosCompartidos,
        bolsaCompartida, soporteCompartido, vialCompartido, jeringaCompartida, pulsioximetroCompartido, alarmaCompartida;

    // Se usa también para dejar la escena de edición con el paciente apoyado.
    // Corrige la posición u orientación para que coincida con el objetivo. (AlinearModelos).
void AlinearModelos()
    {
        var mesa = Limites(mesaCompartida);
        mesaCompartida.position += new Vector3(-mesa.center.x, -mesa.min.y, .45f - mesa.center.z);
        var colchon = Pieza(mesaCompartida, "Colchon_segmentado").bounds;
        var paciente = Limites(pacienteCompartido);
        pacienteCompartido.localScale *= Mathf.Min(1f, (colchon.size.z - .035f) / paciente.size.z);
        paciente = Limites(pacienteCompartido);
        pacienteCompartido.position += new Vector3(colchon.center.x - paciente.center.x,
            colchon.max.y - paciente.min.y - .004f, colchon.center.z - paciente.center.z);
        Apoyar(monitorCompartido, new Vector3(-1.33f, 0, .69f));
        Apoyar(tanqueCompartido, new Vector3(-.98f, 0, -.25f));
    }

    // Configura los objetos antes de iniciar la mecánica. (PrepararCamillaCompartida).
void PrepararCamillaCompartida()
    {
        var colchon = Pieza(mesaCompartida, "Colchon_segmentado").bounds;
        var rostro = Pieza(pacienteCompartido, "Cabeza").bounds;
        var pecho = Pieza(pacienteCompartido, "Torso_base").bounds;
        float ladoCabeza = Mathf.Sign(rostro.center.z - colchon.center.z);
        giroCabecera = -ladoCabeza * 27f;
        cabecera = Punto("Bisagra", sala, new Vector3(colchon.center.x, colchon.max.y - .07f,
            colchon.center.z - ladoCabeza * colchon.extents.z * .65f));
        foreach (string nombre in new[] { "Colchon_segmentado", "Seccion_de_cabeza", "Seccion_de_piernas", "Bastidor_superior" })
            Pieza(mesaCompartida, nombre).transform.SetParent(cabecera, true);
        pacienteCompartido.SetParent(cabecera, true);
        var nariz = Pieza(pacienteCompartido, "Nariz").bounds;
        colocaciones[3] = Punto("Ajuste_mascarilla", cabecera,
            cabecera.InverseTransformPoint(new Vector3(nariz.center.x, nariz.max.y + .008f, nariz.center.z)));
        colocaciones[5] = Punto("Ajuste_electrodos", cabecera,
            cabecera.InverseTransformPoint(new Vector3(pecho.center.x, pecho.max.y + .013f, pecho.center.z)));
        Caja("Colision_camilla", sala, new Vector3(colchon.center.x, (colchon.max.y - .13f) * .5f, colchon.center.z),
            new Vector3(colchon.size.x, colchon.max.y - .13f, colchon.size.z), null);
        var mando = new Vector3(colchon.max.x + .085f, colchon.max.y, colchon.center.z);
        Caja("Mando_de_cabecera", sala, mando, new Vector3(.095f, .105f, .1f), verde)
            .GetComponent<Collider>().enabled = false;
        destinos[2] = Objetivo("Control_de_camilla", sala, mando, new Vector3(.14f, .17f, .16f));
    }

    // Implementa la operación Pieza de este componente.
static Renderer Pieza(Transform modelo, string nombre) =>
        modelo.GetComponentsInChildren<Renderer>(true).First(pieza => pieza.name == nombre);

    // Implementa la operación Limites de este componente.
static Bounds Limites(Transform modelo)
    {
        var piezas = modelo.GetComponentsInChildren<Renderer>(true).Where(pieza => pieza.enabled).ToArray();
        var limites = piezas[0].bounds;
        foreach (var pieza in piezas) limites.Encapsulate(pieza.bounds);
        return limites;
    }

    // Implementa la operación Apoyar de este componente.
static void Apoyar(Transform modelo, Vector3 posicion)
    {
        var limites = Limites(modelo);
        modelo.position += posicion - new Vector3(limites.center.x, limites.min.y, limites.center.z);
    }

    // Implementa la operación Prop de este componente.
Transform Prop(GameObject original, string nombre, Vector3 posicion, Vector3 dimensiones, Vector3 anclaje,
        bool acostado = false)
    {
        var pivote = Punto(nombre, sala, posicion);
        var ajuste = Punto("Ajuste_visual", pivote, Vector3.zero);
        var malla = Instantiate(original, ajuste).transform;
        malla.localPosition = Vector3.zero;
        malla.localRotation = acostado ? Quaternion.Euler(90f, 0, 0) : Quaternion.identity;
        var tamano = Limites(malla).size;
        ajuste.localScale = new Vector3(dimensiones.x / tamano.x, dimensiones.y / tamano.y, dimensiones.z / tamano.z);
        var limites = Limites(malla);
        malla.position += pivote.position + anclaje - limites.center;
        foreach (var renderer in malla.GetComponentsInChildren<Renderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                var material = slots[i];
                if (!material || material.shader.name.StartsWith("Universal Render Pipeline/")) continue;
                slots[i] = MaterialDe("Compartido_" + material.name, material.HasProperty("_Color") ? material.color : blanco.color);
            }
            renderer.sharedMaterials = slots;
        }
        foreach (var collider in malla.GetComponentsInChildren<Collider>()) collider.enabled = false;
        return pivote;
    }
}
