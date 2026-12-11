// Explicación general del script del juego: documenta su papel y sus operaciones para facilitar el estudio.
using UnityEngine;
using UnityEngine.Rendering;

//Mejora visual ligera para Quest sin postprocesado costoso
[DisallowMultipleComponent]
public sealed class EstiloVisualQuest : MonoBehaviour
{
    // Permite cambiar propiedades visuales sin duplicar materiales por objeto.
    MaterialPropertyBlock bloque;

    // Punto de entrada de la configuración visual.
    // Crea o valida dependencias al activar el componente. (Awake).
void Awake()
    {
        bloque = new MaterialPropertyBlock();
        ConfigurarCalidad();
        ConfigurarAmbiente();
        MejorarMateriales();
        ConfigurarLuces();
    }

    // Ajusta calidad, sombras y filtrado para Meta Quest.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarCalidad).
void ConfigurarCalidad()
    {
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        QualitySettings.shadowDistance = 18f;
        QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.shadowCascades = 2;
        QualitySettings.pixelLightCount = 4;
    }

    // Define los colores de la iluminación ambiental.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarAmbiente).
void ConfigurarAmbiente()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.48f, .55f, .62f);
        RenderSettings.ambientEquatorColor = new Color(.24f, .29f, .34f);
        RenderSettings.ambientGroundColor = new Color(.09f, .11f, .13f);
        RenderSettings.ambientIntensity = .72f;
        RenderSettings.fog = false;
    }

    // Clasifica objetos por nombre y mejora color, metalizado, suavidad y emisión.
    // Implementa la operación MejorarMateriales de este componente.
void MejorarMateriales()
    {
        foreach (var render in FindObjectsOfType<Renderer>(true))
        {
            if (!render || render is LineRenderer || render.sharedMaterial == null) continue;
            if (render.GetComponentInParent<PacienteModeladoVR>()) continue;
            string nombre = Ruta(render.transform).ToLowerInvariant();
            Color color = ColorBase(render.sharedMaterial);
            float metal = 0f, suavidad = .28f;
            Color emision = Color.black;

            if (Contiene(nombre,"acero","metal","bisturi","pinza","hemostato","separador","instrumento"))
            { color = Color.Lerp(color,new Color(.56f,.63f,.66f),.72f);metal=.82f;suavidad=.68f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"higado")) { color=new Color(.34f,.075f,.055f);suavidad=.46f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"estomago")) { color=new Color(.66f,.29f,.31f);suavidad=.48f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"intestino","asa_intestinal")) { color=new Color(.68f,.34f,.27f);suavidad=.5f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"rinon")) { color=new Color(.38f,.075f,.085f);suavidad=.43f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"coagulo","hemorragia","sangrado")) { color=new Color(.26f,.008f,.015f);suavidad=.42f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"piel","cubierta_abdominal","paciente","pecho"))
            { color=Color.Lerp(color,new Color(.66f,.43f,.34f),.55f);suavidad=.3f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"gasa","sabana","almohada")) { color=Color.Lerp(color,new Color(.88f,.93f,.94f),.7f);suavidad=.18f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"pantalla_del_monitor"))
            { color=new Color(.015f,.035f,.05f);suavidad=.72f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"trazo_ecg"))
            { color=new Color(.02f,.65f,.34f);emision=new Color(.02f,1f,.42f)*1.8f;suavidad=.55f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"monitor"))
            { color=new Color(.08f,.12f,.15f);suavidad=.62f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"pared","techo")) { color=Color.Lerp(color,new Color(.68f,.75f,.76f),.35f);suavidad=.16f; }
            // Implementa la operación if de este componente.
else if (Contiene(nombre,"piso","suelo")) { color=Color.Lerp(color,new Color(.23f,.3f,.32f),.28f);suavidad=.34f; }

            render.GetPropertyBlock(bloque);
            bloque.SetColor("_BaseColor",color);bloque.SetColor("_Color",color);
            bloque.SetFloat("_Metallic",metal);bloque.SetFloat("_Smoothness",suavidad);bloque.SetFloat("_Glossiness",suavidad);
            if(emision.maxColorComponent>0){bloque.SetColor("_EmissionColor",emision);render.sharedMaterial.EnableKeyword("_EMISSION");}
            render.SetPropertyBlock(bloque);
        }
    }

    // Ajusta las luces existentes y añade luces de relleno.
    // Ajusta las propiedades necesarias para el componente. (ConfigurarLuces).
void ConfigurarLuces()
    {
        foreach(var luz in FindObjectsOfType<Light>(true))
        {
            if(luz.type==LightType.Directional)
            {
                luz.color=new Color(.86f,.92f,1f);luz.intensity=.75f;luz.shadows=LightShadows.Soft;
                luz.shadowStrength=.62f;luz.shadowBias=.075f;luz.shadowNormalBias=.35f;
            }
        }
        CrearLuzRelleno("Luz_Clinica_Suave",new Vector3(0f,2.75f,.35f),new Color(.78f,.9f,1f),1.15f,5.5f);
        CrearLuzRelleno("Luz_Ambiente_Quirurgica",new Vector3(-1.65f,2.15f,-.9f),new Color(.55f,.72f,1f),.55f,4.2f);
    }

    // Crea una luz puntual auxiliar si todavía no existe.
    // Construye objetos o elementos de la escena. (CrearLuzRelleno).
void CrearLuzRelleno(string nombre,Vector3 posicion,Color color,float intensidad,float alcance)
    {
        if(GameObject.Find(nombre))return;
        var objeto=new GameObject(nombre);objeto.transform.position=posicion;
        var luz=objeto.AddComponent<Light>();luz.type=LightType.Point;luz.color=color;luz.intensity=intensidad;luz.range=alcance;
        luz.shadows=LightShadows.None;luz.renderMode=LightRenderMode.ForcePixel;
    }

    // Comprueba si el texto contiene cualquiera de las palabras indicadas.
    // Implementa la operación Contiene de este componente.
static bool Contiene(string texto,params string[] palabras){foreach(var palabra in palabras)if(texto.Contains(palabra))return true;return false;}
    // Construye el camino jerárquico del objeto para clasificarlo por nombre.
    // Devuelve la ruta jerárquica del objeto. (Ruta).
static string Ruta(Transform t){string ruta=t.name;while(t.parent){t=t.parent;ruta=t.name+"/"+ruta;}return ruta;}
    // Lee el color base, independientemente del nombre usado por el shader.
    // Implementa la operación ColorBase de este componente.
static Color ColorBase(Material material)
    {
        if(material.HasProperty("_BaseColor"))return material.GetColor("_BaseColor");
        if(material.HasProperty("_Color"))return material.GetColor("_Color");
        return Color.white;
    }
}
