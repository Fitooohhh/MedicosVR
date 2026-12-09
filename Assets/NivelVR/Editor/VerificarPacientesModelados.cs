using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class VerificarPacientesModelados
{
    static VerificarPacientesModelados(){EditorApplication.delayCall+=Verificar;}
    static void Verificar()
    {
        if(!File.Exists("Temp/verificar_pacientes.solicitud"))return;
        if(File.Exists("Temp/integrar_pacientes.solicitud")){EditorApplication.delayCall+=Verificar;return;}
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Verificar;return;}
        var informe=new StringBuilder();
        foreach(string nivel in new[]{"Nivel_1_Quirofano","Nivel_5_Estabilizacion"})
        {
            string ruta="Assets/NivelVR/Escenas/"+nivel+".unity";
            var original=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ruta);
            bool abierta=original.IsValid()&&original.isLoaded;
            if(!abierta)original=EditorSceneManager.OpenScene(ruta,OpenSceneMode.Additive);
            var s=EditorSceneManager.NewPreviewScene();
            foreach(var o in original.GetRootGameObjects())
            {
                var copia=Object.Instantiate(o);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copia,s);
            }
            if(!abierta)EditorSceneManager.CloseScene(original,true);
            try
            {
                var modelo=s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<PacienteModeladoVR>(true)).Single();
                var rs=modelo.GetComponentsInChildren<Renderer>();
                Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                informe.AppendLine(nivel+" tamano="+b.size+" centro="+b.center+" meshes="+rs.Length);
                foreach(var r in rs)foreach(var m in r.sharedMaterials)
                    if(!m||!m.shader||!m.shader.isSupported)informe.AppendLine("ERROR material: "+r.name);
                if(modelo.cubierta)informe.AppendLine("Tapa="+modelo.cubierta.GetComponent<Renderer>().bounds);
                if(modelo.objetivoCuello)informe.AppendLine("Cabeza separable="+modelo.objetivoCuello.childCount+" hijos");
                var go=new GameObject("Camara_revision");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,s);
                var cam=go.AddComponent<Camera>();cam.scene=s;cam.transform.position=new Vector3(2.1f,3.1f,-1.5f);cam.transform.LookAt(b.center);
                cam.nearClipPlane=.01f;cam.fieldOfView=48;
                // Keep preview buffers valid even when Unity reports a zero-sized
                // preview surface during asset import or headless verification.
                int ancho=Mathf.Max(1,1100); int alto=Mathf.Max(1,900);
                var rt=new RenderTexture(ancho,alto,24);rt.Create();cam.targetTexture=rt;cam.Render();
                var previa=RenderTexture.active;RenderTexture.active=rt;
                var tex=new Texture2D(ancho,alto,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,ancho,alto),0,0);tex.Apply();
                File.WriteAllBytes("../Modelado/Paciente/Unity_"+nivel+".png",tex.EncodeToPNG());
                RenderTexture.active=previa;cam.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);
            }
            finally{EditorSceneManager.ClosePreviewScene(s);}
        }
        File.WriteAllText("Temp/verificar_pacientes.resultado",informe.ToString());
        File.Delete("Temp/verificar_pacientes.solicitud");
    }
}
