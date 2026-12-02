"""Exporta los modelos existentes del Nivel 3 a FBX para Unity."""

from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[1]
ORIGEN = ROOT / "Assets/Modelos_Companero"
DESTINO = ROOT / "Assets/Resources/Nivel3"
MODELOS = {
    "Bandeja": "Nivel 3/01 Bandeja organizadora.blend",
    "SoporteBisturi": "Nivel 3/02 Soporte para bisturi.blend",
    "SoporteTijeras": "Nivel 3/03 Soporte para tijeras.blend",
    "SoportePinza": "Nivel 3/04 Soporte para pinza.blend",
    "Contenedor": "Nivel 3/06 Contenedor de instrumentos usados.blend",
    "Pano": "Nivel 3/07 Pano quirurgico.blend",
    "Etiqueta": "Nivel 3/11 Etiquetas de instrumentos.blend",
    "Carrito": "Generales/07 Carrito auxiliar.blend",
}

DESTINO.mkdir(parents=True, exist_ok=True)
for nombre, archivo in MODELOS.items():
    bpy.ops.wm.open_mainfile(filepath=str(ORIGEN / archivo), load_ui=False, use_scripts=False)
    if not any(obj.type == "MESH" for obj in bpy.context.scene.objects):
        raise RuntimeError(f"{archivo} no contiene mallas")
    resultado = bpy.ops.export_scene.fbx(
        filepath=str(DESTINO / f"{nombre}.fbx"),
        object_types={"MESH"},
        bake_anim=False,
        axis_forward="-Z",
        axis_up="Y",
    )
    if "FINISHED" not in resultado:
        raise RuntimeError(f"No se pudo exportar {archivo}")
