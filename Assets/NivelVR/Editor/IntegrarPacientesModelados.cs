using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Migracion local de los modelos. La solicitud se consume una sola vez.
[InitializeOnLoad]
public static class IntegrarPacientesModelados
{
    const string Solicitud = "Temp/integrar_pacientes.solicitud";
    const string Carpeta = "Assets/Modelos_MEDIVR/FBX_Para_Unity/";
    static IntegrarPacientesModelados() { EditorApplication.delayCall += Procesar; }
    static Transform Buscar(Scene escena, string nombre) => escena.GetRootGameObjects()
        .SelectMany(o => o.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == nombre);
    static T Componente<T>(Scene escena) where T : Component => escena.GetRootGameObjects()
        .SelectMany(o => o.GetComponentsInChildren<T>(true)).FirstOrDefault();
    static Transform Hijo(Transform raiz, string nombre) => raiz.GetComponentsInChildren<Transform>(true).First(t => t.name == nombre);

    public static void Procesar()
    {
        if (!File.Exists(Solicitud)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.delayCall += Procesar; return; }
        try
        {
            // No guardar ni cerrar cambios de escena que pertenezcan al usuario.
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("Hay una escena con cambios sin guardar. Guardala antes de integrar.");
            string[] niveles = {"Nivel_1_Quirofano", "Nivel_2_Urgencias", "Nivel_3_Preparacion", "Nivel_4_Recuperacion", "Nivel_5_Estabilizacion"};
            var activa = SceneManager.GetActiveScene();
            foreach (string nivel in niveles)
            {
                string ruta="Assets/NivelVR/Escenas/"+nivel+".unity";
                string backup="../Modelado/Paciente/Respaldo_escenas/"+nivel+".unity";
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                if (!File.Exists(backup)) File.Copy(ruta,backup);
                var escena=SceneManager.GetSceneByPath(ruta);
                bool abierta=escena.IsValid() && escena.isLoaded;
                if (!abierta) escena=EditorSceneManager.OpenScene(ruta,OpenSceneMode.Additive);
                try
                {
                    if (!Buscar(escena,"Modelo_paciente_integrado")) Integrar(escena,nivel.EndsWith("Estabilizacion"));
                    AjustarImportacion(escena);
                    EditorSceneManager.MarkSceneDirty(escena);
                    EditorSceneManager.SaveScene(escena);
                }
                finally { if (!abierta) EditorSceneManager.CloseScene(escena,true); }
            }
            SceneManager.SetActiveScene(activa);
            AssetDatabase.SaveAssets();
            File.Delete(Solicitud);
            File.WriteAllText("Temp/integrar_pacientes.resultado","OK: pacientes integrados en cinco escenas; nivel final conserva su estado desactivado en Build Settings.");
            Debug.Log("Pacientes modelados integrados correctamente.");
        }
        catch (Exception e) { File.WriteAllText("Temp/integrar_pacientes.resultado",e.ToString()); Debug.LogException(e); }
    }

    static void AjustarImportacion(Scene escena)
    {
        var modelo=Componente<PacienteModeladoVR>(escena);
        if(modelo.revisionImportacion>=2)return;
        if(modelo.objetivoCuello)
        {
            var rs=modelo.GetComponentsInChildren<Renderer>();
            Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            // Algunos FBX guardan la conversion centimetros/metros en la raiz.
            if(b.size.z<.1f)modelo.transform.localScale*=100f;
        }
        if(modelo.revisionImportacion<1&&!Componente<NivelCirugiaVR>(escena))modelo.transform.position+=Vector3.up*.22f;
        var cirugia=Componente<NivelCirugiaVR>(escena);
        if(cirugia)
        {
            if(!cirugia.rinones)
            {
                var campo=Buscar(escena,"Campo_quirurgico_adaptado");
                var grupo=new GameObject("Rinones_modelados").transform;
                grupo.SetParent(campo,false);
                foreach(string nombre in new[]{"Rinon_izquierdo","Rinon_derecho"})
                {
                    var t=Buscar(escena,nombre);if(!t)continue;
                    t.position=campo.TransformPoint(t.position-new Vector3(0,1.268f,.73f));
                    t.localScale*=cirugia.escalaCampoModelado;
                    t.SetParent(grupo,true);
                }
                cirugia.rinones=grupo;
            }
            foreach(var t in new[]{cirugia.higado,cirugia.estomago,cirugia.intestino,cirugia.rinones,cirugia.coagulo,cirugia.cavidadAbdominal,cirugia.bordeIzquierdo,cirugia.bordeDerecho,cirugia.zonaIncision,cirugia.zonaRetraccion,cirugia.zonaHerida,cirugia.zonaSangrado,cirugia.marcadorHemorragia})
                if(t)t.gameObject.SetActive(false);
        }
        modelo.revisionImportacion=2;
    }

    static void Integrar(Scene escena,bool mujer)
    {
        string archivo=Carpeta+(mujer?"Paciente_Mujer_LowPoly.fbx":"Paciente_LowPoly.fbx");
        AssetDatabase.ImportAsset(archivo,ImportAssetOptions.ForceSynchronousImport);
        var modelo=AssetDatabase.LoadAssetAtPath<GameObject>(archivo);
        if (!modelo) throw new Exception("No se pudo importar "+archivo);
        var instancia=(GameObject)PrefabUtility.InstantiatePrefab(modelo,escena);
        PrefabUtility.UnpackPrefabInstance(instancia,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        instancia.name="Modelo_paciente_integrado";
        var raiz=instancia.transform;
        // FBX: Y vertical, cabeza hacia -Z. Posicion de espalda sobre el colchon.
        raiz.position=new Vector3(0,.85f,.65f);
        raiz.localScale=new Vector3(1.25f,1.25f,1.05f);
        var marca=instancia.AddComponent<PacienteModeladoVR>();
        var cirugia=Componente<NivelCirugiaVR>(escena);
        var control=Componente<ControlNivelVR>(escena);
        string[] antiguos={"Torso_del_paciente","Cuerpo_del_paciente","Cabeza_del_paciente","Hombro_izquierdo","Hombro_derecho","Brazo_izquierdo","Brazo_derecho","Campo_quirurgico","Cobija"};
        foreach (string nombre in antiguos)
        {
            var t=Buscar(escena,nombre);
            if (!t || t.IsChildOf(raiz)) continue;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
            // El collider del torso conserva la barrera suave del jugador.
            if (nombre!="Torso_del_paciente" && nombre!="Cuerpo_del_paciente")
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled=false;
        }
        // Conservar colores propios: pelo, piel, sabana y polera usan materiales distintos.
        if (cirugia)
        {
            var tapa=Hijo(raiz,"Abdomen_cerrado");
            var bounds=tapa.GetComponent<Renderer>().bounds;
            Vector3 anterior=cirugia.cubiertaAbdominal.position;
            Vector3 nuevo=new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);
            float factor=Mathf.Clamp(bounds.size.x/.63f,.3f,1f);
            var grupo=new GameObject("Campo_quirurgico_adaptado").transform;
            SceneManager.MoveGameObjectToScene(grupo.gameObject,escena);
            grupo.position=anterior;
            Transform[] piezas={cirugia.cavidadAbdominal,cirugia.bordeIzquierdo,cirugia.bordeDerecho,cirugia.zonaIncision,cirugia.zonaRetraccion,cirugia.zonaHerida,cirugia.zonaSangrado,cirugia.marcadorHemorragia,cirugia.higado,cirugia.estomago,cirugia.intestino,cirugia.rinones,cirugia.coagulo};
            foreach(var t in piezas.Where(t=>t).Distinct()) t.SetParent(grupo,true);
            grupo.localScale=Vector3.one*factor;
            grupo.position=nuevo;
            // La incision es visible sobre la tapa; la cavidad queda debajo al abrirla.
            if(cirugia.zonaIncision) cirugia.zonaIncision.position=new Vector3(nuevo.x,nuevo.y+.006f,nuevo.z);
            cirugia.cubiertaAbdominal.gameObject.SetActive(false);
            cirugia.cubiertaAbdominal=tapa;
            marca.cubierta=tapa;
            cirugia.escalaCampoModelado=factor;
            if(cirugia.cavidadAbdominal) cirugia.cavidadAbdominal.position-=Vector3.up*(.08f*factor);
        }
        if(mujer)
        {
            marca.objetivoCuello=Hijo(raiz,"Cabeza_objetivo_extirpacion");
            // Una sola pieza agarrable para llevar tambien pelo, ojos y boca.
            var cuerpo=marca.objetivoCuello.gameObject.AddComponent<Rigidbody>();
            cuerpo.isKinematic=true; cuerpo.useGravity=false;
            var caja=marca.objetivoCuello.gameObject.AddComponent<BoxCollider>();
            var renders=marca.objetivoCuello.GetComponentsInChildren<Renderer>();
            Bounds b=renders[0].bounds; foreach(var r in renders) b.Encapsulate(r.bounds);
            caja.center=marca.objetivoCuello.InverseTransformPoint(b.center);
            caja.size=new Vector3(b.size.x/raiz.lossyScale.x,b.size.y/raiz.lossyScale.y,b.size.z/raiz.lossyScale.z);
            marca.objetivoCuello.gameObject.AddComponent<NodoFisicoVR>().completarColliders=false;
        }
    }
}
