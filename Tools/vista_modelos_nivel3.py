"""Renderiza en Blender una vista de los FBX usados por el Nivel 3."""

import sys
from pathlib import Path

import bpy
from mathutils import Vector

root = Path(__file__).resolve().parents[1]
output = Path(sys.argv[sys.argv.index("--") + 1])
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
items = (
    ("Bandeja", "Bandeja", (.48, .63, .75, 1)),
    ("Carrito", "Carrito auxiliar", (.16, .48, .62, 1)),
    ("Contenedor", "Contenedor de usados", (.34, .13, .12, 1)),
    ("Pano", "Paño", (.84, .22, .13, 1)),
    ("SoporteBisturi", "Soporte de bisturí", (.24, .52, .64, 1)),
    ("SoporteTijeras", "Soporte de tijeras", (.22, .49, .34, 1)),
    ("SoportePinza", "Soporte de pinza", (.49, .32, .55, 1)),
    ("Etiqueta", "Etiqueta", (.85, .69, .32, 1)),
)

def acabado(pieza, nombre, base):
    nombre = nombre.split(".")[0]
    if pieza == "Carrito":
        if nombre == "Rueda":
            return (.055, .065, .075, 1)
        if nombre in {"Columna", "Tirador", "Estante"}:
            return (.61, .67, .72, 1)
    if pieza == "Contenedor" and nombre in {"Tapa", "Boca"}:
        return (.92, .32, .15, 1) if nombre == "Tapa" else (.11, .055, .04, 1)
    if pieza == "Bandeja" and nombre == "Guia":
        return (.25, .37, .45, 1)
    if pieza.startswith("Soporte") and nombre == "Base":
        return (.12, .18, .23, 1)
    if pieza == "Pano" and nombre == "Trama":
        return (.98, .43, .31, 1)
    return base


for i, (filename, label, color) in enumerate(items):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(root / "Assets/Resources/Nivel3" / f"{filename}.fbx"))
    added = set(bpy.data.objects) - before
    meshes = [obj for obj in added if obj.type == "MESH"]
    if not meshes:
        raise RuntimeError(f"{filename} no contiene mallas")
    points = [obj.matrix_world @ Vector(v) for obj in meshes for v in obj.bound_box]
    lo = Vector(tuple(min(v[k] for v in points) for k in range(3)))
    hi = Vector(tuple(max(v[k] for v in points) for k in range(3)))
    center = (lo + hi) * .5
    scale = 1.95 / max(hi - lo)
    position = Vector(((i % 4 - 1.5) * 2.8, 0, (.5 - i // 4) * 3.05))
    for obj in meshes:
        matrix = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = matrix
        obj.location = (matrix.translation - center) * scale + position
        obj.scale *= scale
        obj.color = acabado(filename, obj.name, color)
    bpy.ops.object.text_add(location=position + Vector((0, -.9, -1.16)))
    title = bpy.context.object
    title.rotation_euler.x = 1.57079632679
    title.data.body = label
    title.data.align_x = "CENTER"
    title.data.size = .19
    title.color = (.86, .91, .96, 1)

bpy.ops.object.camera_add(location=(1.5, -18, 9))
camera = bpy.context.object
camera.rotation_euler = (-camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.type = "ORTHO"
camera.data.ortho_scale = 11.5
scene.camera = camera
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "OBJECT"
scene.display.shading.show_cavity = True
scene.display.shading.cavity_type = "BOTH"
scene.display.shading.background_type = "WORLD"
scene.world = bpy.data.worlds.new("Fondo")
scene.world.color = (.04, .05, .07)
scene.render.resolution_x = 1440
scene.render.resolution_y = 820
scene.render.resolution_percentage = 100
scene.render.filepath = str(output)
bpy.ops.render.render(write_still=True)
