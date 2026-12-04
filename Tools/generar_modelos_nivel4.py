"""Genera la biblioteca editable y los FBX del nivel de recuperación."""

from pathlib import Path
from math import pi, sin, cos
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / "Assets/Resources/Nivel4"
DEST.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.length_unit = "METERS"

def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Roughness"].default_value = .72
    return mat

steel = material("Acero", (.38, .52, .58))
dark = material("Petroleo", (.035, .092, .116))
rubber = material("Goma", (.025, .037, .044))
white = material("Marfil", (.83, .89, .89))
mint = material("Verde clinico", (.10, .66, .52))
blue = material("Azul clinico", (.12, .48, .70))
skin = material("Piel", (.67, .37, .26))
amber = material("Ambar", (.91, .43, .10))
red = material("Coral", (.90, .16, .18))

def begin(name):
    global collection
    collection = bpy.data.collections.new(name)
    scene.collection.children.link(collection)

def piece(name, size, position, mat, shape="box"):
    if shape == "sphere":
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8)
    elif shape == "cylinder":
        bpy.ops.mesh.primitive_cylinder_add(vertices=12)
    else:
        bpy.ops.mesh.primitive_cube_add()
    obj = bpy.context.object
    obj.name = name
    obj.location = position
    obj.dimensions = size
    obj.data.materials.append(mat)
    for owner in list(obj.users_collection):
        owner.objects.unlink(obj)
    collection.objects.link(obj)
    return obj

def rod(name, a, b, diameter, mat):
    a, b = Vector(a), Vector(b)
    delta = b-a
    obj = piece(name, (diameter, diameter, delta.length), (a+b)/2, mat, "cylinder")
    obj.rotation_euler = delta.to_track_quat("Z", "Y").to_euler()

begin("Camilla_Base")
piece("Bastidor", (.77, 2.04, .12), (0, 0, .66), steel)
piece("Columna", (.44, .95, .55), (0, 0, .36), dark)
piece("Apoyo", (.70, 1.42, .13), (0, 0, .17), steel)
piece("Colchon fijo", (.72, 1.16, .13), (0, -.44, .78), mint)
for x in (-.34, .34):
    for y in (-.73, .73):
        wheel = piece("Rueda", (.14, .14, .075), (x, y, .07), rubber, "cylinder")
        wheel.rotation_euler.y = pi/2

begin("Camilla_Cabecera")
piece("Colchon reclinable", (.72, .88, .13), (0, .44, 0), mint)
piece("Almohada", (.49, .31, .09), (0, .67, .09), white, "sphere")

begin("Paciente_Torso")
piece("Torso con bata", (.46, .53, .22), (0, .22, .14), blue, "sphere")
piece("Cuello", (.13, .17, .14), (0, .46, .16), skin, "sphere")
piece("Cabeza", (.20, .26, .21), (0, .61, .20), skin, "sphere")
piece("Cabello", (.20, .12, .17), (0, .69, .21), dark, "sphere")
piece("Nariz", (.045, .055, .035), (0, .58, .303), skin, "sphere")
for x in (-.045, .045):
    piece("Ojo cerrado", (.032, .007, .007), (x, .62, .300), dark)
for x in (-.23, .23):
    piece("Brazo", (.10, .45, .105), (x, .20, .105), skin, "sphere")

begin("Paciente_Piernas")
piece("Manta", (.51, 1.05, .17), (0, -.52, .15), blue)
for x in (-.11, .11):
    piece("Pie cubierto", (.15, .22, .16), (x, -.94, .19), blue, "sphere")

begin("Monitor")
piece("Chasis", (.44, .16, .31), (0, 0, .20), dark)
piece("Pantalla", (.37, .015, .225), (0, -.083, .22), rubber)
piece("Pedestal", (.25, .16, .065), (0, 0, .033), steel)
piece("Indicador", (.025, .022, .024), (.17, -.09, .082), mint)

begin("Mascarilla")
piece("Copa", (.115, .095, .05), (0, 0, .015), mint, "sphere")
piece("Borde", (.123, .102, .016), (0, 0, -.006), white, "sphere")
piece("Puerto", (.033, .033, .036), (0, -.018, .042), white, "cylinder")

begin("Tanque")
piece("Cilindro", (.19, .19, .61), (0, 0, .345), white, "cylinder")
piece("Hombro", (.19, .19, .14), (0, 0, .63), mint, "sphere")
piece("Base", (.21, .21, .055), (0, 0, .028), rubber, "cylinder")
piece("Válvula", (.12, .10, .077), (0, 0, .73), steel)
piece("Regulador", (.082, .082, .04), (0, -.065, .73), mint, "cylinder").rotation_euler.x = pi/2

begin("Soporte_Suero")
rod("Poste", (0,0,.06), (0,0,1.85), .035, steel)
rod("Brazo", (-.18,0,1.83), (.18,0,1.83), .028, steel)
for i in range(4):
    x, y = .26*cos(i*pi/2), .26*sin(i*pi/2)
    rod("Pata", (0,0,.07), (x,y,.07), .042, steel)
    piece("Rueda", (.068,.068,.065), (x,y,.037), rubber, "sphere")

begin("Bolsa_Suero")
piece("Bolsa", (.15,.058,.24), (0,0,-.13), white, "sphere")
piece("Etiqueta", (.092,.008,.074), (0,-.03,-.13), blue)
piece("Puerto", (.028,.028,.06), (0,0,-.25), mint, "cylinder")

begin("Electrodos")
for x in (-.055,.055):
    piece("Parche", (.062,.062,.013), (x,0,0), white, "cylinder")
    piece("Broche", (.021,.021,.013), (x,0,.012), amber, "cylinder")
    rod("Cable", (x,0,.013), (0,-.13,.018), .012, dark)

begin("Bandeja")
piece("Fondo", (.36,.26,.016), (0,0,.008), steel)
for x in (-.175,.175):
    piece("Borde lateral", (.014,.26,.04), (x,0,.026), steel)
for y in (-.125,.125):
    piece("Borde longitudinal", (.36,.014,.04), (0,y,.026), steel)

begin("Medicamento_Azul")
piece("Vial", (.052,.052,.085), (0,0,.043), blue, "cylinder")
piece("Etiqueta", (.053,.053,.036), (0,0,.046), white, "cylinder")
piece("Tapa", (.037,.037,.022), (0,0,.094), blue, "cylinder")

begin("Medicamento_Ambar")
piece("Envase", (.078,.039,.105), (0,0,.0525), amber)
piece("Etiqueta", (.055,.004,.05), (0,-.020,.055), white)
piece("Tapa", (.054,.039,.014), (0,0,.112), amber)

begin("Alarma")
piece("Caja", (.28,.09,.13), (0,0,0), dark)
piece("Indicador", (.16,.10,.067), (0,-.018,0), red)

begin("Carro_Auxiliar")
for z in (.22,.83):
    piece("Repisa", (.61,.46,.047), (0,0,z), steel)
for x in (-.27,.27):
    for y in (-.19,.19):
        rod("Soporte", (x,y,.08), (x,y,.84), .033, dark)
        piece("Rueda", (.068,.068,.075), (x,y,.039), rubber, "sphere")

# La cuadrícula permite inspeccionar y mover los objetos por sus pivotes.
library = ROOT / "Tools/Modelos_Recuperacion.blend"
collections = list(scene.collection.children)
pivots = []
for index, assets in enumerate(collections):
    objects = list(assets.objects)
    pivot = bpy.data.objects.new(assets.name + "_Pivote", None)
    pivot.empty_display_size = .1
    assets.objects.link(pivot)
    for obj in objects:
        obj.parent = pivot
    pivot.location = ((index % 4) * 2.1, (index // 4) * 2.4, 0)
    pivots.append(pivot)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            area.spaces.active.shading.color_type = "MATERIAL"
            area.spaces.active.region_3d.view_location = (3.1, 3.5, .3)
            area.spaces.active.region_3d.view_distance = 13
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(library), compress=True)
for assets, pivot in zip(collections, pivots):
    for obj in list(pivot.children):
        obj.parent = None
    bpy.data.objects.remove(pivot, do_unlink=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in assets.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = next(iter(assets.objects))
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = assets.name
    scene.cursor.location = (0,0,0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.export_scene.fbx(
        filepath=str(DEST / (assets.name + ".fbx")), use_selection=True,
        object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, bake_anim=False, bake_space_transform=True,
    )
