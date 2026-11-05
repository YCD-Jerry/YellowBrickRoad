"""MB to Blender objects, look-dev materials for the review renders, cameras and rendering. Blender only."""
import math
import os
import bpy
from ec_kit import MATERIALS, MB

ROOT = "D:/GameDev/YellowBrickRoad"
MARBLE = ROOT + "/Assets/_Project/Art/Environment/Ch6/T_EC_Marble_BaseColor.png"
ASHLAR = ROOT + "/SourceArt/blender/build/ec_city/out/T_EC_Ashlar_BaseColor.png"


def clean_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _uv_box(verts, face):
    """Metres on a box projection, by the face's dominant axis."""
    a = verts[face[0]]
    nx = ny = nz = 0.0
    n = len(face)
    for i in range(n):
        p, q = verts[face[i]], verts[face[(i + 1) % n]]
        nx += (p[1] - q[1]) * (p[2] + q[2])
        ny += (p[2] - q[2]) * (p[0] + q[0])
        nz += (p[0] - q[0]) * (p[1] + q[1])
    ax, ay, az = abs(nx), abs(ny), abs(nz)
    if az >= ax and az >= ay:
        return [(verts[i][0], verts[i][1]) for i in face]
    if ax >= ay:
        return [(verts[i][1], verts[i][2]) for i in face]
    return [(verts[i][0], verts[i][2]) for i in face]


def to_object(mb, materials, collection=None):
    me = bpy.data.meshes.new(mb.name)
    counts = [len(f) for f in mb.faces]
    loops = [i for f in mb.faces for i in f]
    me.vertices.add(len(mb.vx))
    me.vertices.foreach_set("co", [c for p in mb.vx for c in p])
    me.loops.add(len(loops))
    me.loops.foreach_set("vertex_index", loops)
    me.polygons.add(len(counts))
    starts = []
    s = 0
    for c in counts:
        starts.append(s)
        s += c
    me.polygons.foreach_set("loop_start", starts)
    me.polygons.foreach_set("material_index", mb.mats)
    me.polygons.foreach_set("use_smooth", mb.smooth)
    # Only the slots this part uses, so Unity's renderers carry no empty ones.
    used = sorted(set(mb.mats))
    remap = {old: i for i, old in enumerate(used)}
    me.polygons.foreach_set("material_index", [remap[m] for m in mb.mats])
    for old in used:
        me.materials.append(materials[old])
    uv = me.uv_layers.new(name="UVMap")
    flat = []
    for i, face in enumerate(mb.faces):
        given = mb.uvs.get(i)
        for u, v in (given if given else _uv_box(mb.vx, face)):
            flat += [u, v]
    uv.uv.foreach_set("vector", flat)
    me.update(calc_edges=True)
    me.validate(clean_customdata=False)
    ob = bpy.data.objects.new(mb.name, me)
    (collection or bpy.context.scene.collection).objects.link(ob)
    return ob


def _principled(mat):
    mat.use_nodes = True
    return next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")


def _stone(mat, image, tint, metres, rough, glow=None, glow_strength=0.0, pale=False):
    b = _principled(mat)
    t = mat.node_tree
    tex = t.nodes.new("ShaderNodeTexImage")
    tex.image = image
    coords = t.nodes.new("ShaderNodeTexCoord")
    mapping = t.nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1 / metres, 1 / metres, 1)
    t.links.new(coords.outputs["UV"], mapping.inputs["Vector"])
    t.links.new(mapping.outputs["Vector"], tex.inputs["Vector"])
    mix = t.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs[0].default_value = 1.0
    if pale:
        # Pale stone: the marble's veins only, none of its green, under the tint.
        bw = t.nodes.new("ShaderNodeRGBToBW")
        t.links.new(tex.outputs["Color"], bw.inputs["Color"])
        t.links.new(bw.outputs["Val"], mix.inputs[6])
    else:
        t.links.new(tex.outputs["Color"], mix.inputs[6])
    mix.inputs[7].default_value = (*tint, 1)
    t.links.new(mix.outputs[2], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = rough
    if glow:
        # Jade: light lives a little under the skin, more at grazing angles.
        lw = t.nodes.new("ShaderNodeLayerWeight")
        lw.inputs[0].default_value = 0.55
        ramp = t.nodes.new("ShaderNodeMath")
        ramp.operation = "MULTIPLY_ADD"
        ramp.inputs[1].default_value = glow_strength
        ramp.inputs[2].default_value = glow_strength * 0.35
        t.links.new(lw.outputs["Facing"], ramp.inputs[0])
        b.inputs["Emission Color"].default_value = (*glow, 1)
        t.links.new(ramp.outputs[0], b.inputs["Emission Strength"])


def look_materials():
    """Look-dev stand-ins for what Unity's OzCityStone and URP/Lit will show."""
    img = bpy.data.images.load(MARBLE)
    img.colorspace_settings.name = "sRGB"
    ash = bpy.data.images.load(ASHLAR)
    veins = bpy.data.images.load(ASHLAR.replace("Ashlar", "Veins"))
    out = []
    for name in MATERIALS:
        m = bpy.data.materials.new(name)
        if name == "EC_Marble":
            _stone(m, ash, (0.3, 0.68, 0.46), 4.8, 0.3)
        elif name == "EC_Jade":
            _stone(m, veins, (0.4, 0.88, 0.6), 7.0, 0.16, glow=(0.16, 0.85, 0.48), glow_strength=0.16)
        elif name == "EC_Trim":
            _stone(m, veins, (1.04, 1.05, 0.9), 3.0, 0.42)
        elif name == "EC_Ivory":
            _stone(m, ash, (0.98, 1.0, 0.86), 4.8, 0.36)
        elif name == "EC_Verde":
            _stone(m, veins, (0.07, 0.34, 0.2), 3.0, 0.14)
        elif name == "EC_Deep":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.02, 0.09, 0.06, 1)
            b.inputs["Roughness"].default_value = 0.5
        elif name == "EC_Gold":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (1.0, 0.72, 0.28, 1)
            b.inputs["Metallic"].default_value = 1.0
            b.inputs["Roughness"].default_value = 0.28
        elif name == "EC_Glass":
            q_img = ROOT + "/SourceArt/blender/build/ec_city/out/T_EC_Quarries_BaseColor.png"
            if os.path.exists(q_img):
                _stone(m, bpy.data.images.load(q_img), (0.8, 1.0, 0.85), 1.4, 0.08)
                b = _principled(m)
            else:
                b = _principled(m)
                b.inputs["Base Color"].default_value = (0.03, 0.34, 0.2, 1)
                b.inputs["Roughness"].default_value = 0.08
            b.inputs["Emission Color"].default_value = (0.3, 1.0, 0.55, 1)
            b.inputs["Emission Strength"].default_value = 0.08
        elif name == "EC_Emerald":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.0, 0.42, 0.14, 1)
            b.inputs["Roughness"].default_value = 0.05
            b.inputs["Emission Color"].default_value = (0.0, 0.7, 0.22, 1)
            b.inputs["Emission Strength"].default_value = 0.22
        elif name == "EC_Inlay":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.02, 0.17, 0.08, 1)
            b.inputs["Roughness"].default_value = 0.3
        elif name == "EC_Wood":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.2, 0.08, 0.035, 1)
            b.inputs["Roughness"].default_value = 0.55
        elif name == "EC_Sun":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (1, 1, 0.9, 1)
            b.inputs["Emission Color"].default_value = (1, 1, 0.85, 1)
            b.inputs["Emission Strength"].default_value = 30.0
        elif name == "EC_Cloth":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.03, 0.24, 0.11, 1)
            b.inputs["Roughness"].default_value = 0.85
        elif name == "EC_Silk":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.035, 0.3, 0.14, 1)
            b.inputs["Roughness"].default_value = 0.34
        elif name == "EC_Leaf":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.1, 0.35, 0.1, 1)
            b.inputs["Roughness"].default_value = 0.7
        elif name == "EC_Crystal":
            b = _principled(m)
            b.inputs["Base Color"].default_value = (0.05, 0.6, 0.3, 1)
            b.inputs["Roughness"].default_value = 0.08
            b.inputs["Emission Color"].default_value = (0.1, 0.9, 0.45, 1)
            b.inputs["Emission Strength"].default_value = 0.3
        elif name == "EC_Mosaic":
            mosaic = ROOT + "/SourceArt/blender/build/ec_city/out/T_EC_Mosaic_BaseColor.png"
            _stone(m, bpy.data.images.load(mosaic), (1, 1, 1), 1.0, 0.1)
            b = _principled(m)
            b.inputs["Emission Color"].default_value = (0.2, 0.95, 0.5, 1)
            b.inputs["Emission Strength"].default_value = 0.12
        elif name == "EC_DomeTile":
            scales = ROOT + "/SourceArt/blender/build/ec_city/out/T_EC_DomeScale_BaseColor.png"
            if os.path.exists(scales):
                _stone(m, bpy.data.images.load(scales), (1, 1, 1), 1.0, 0.24)
            else:
                b = _principled(m)
                b.inputs["Base Color"].default_value = (0.12, 0.58, 0.42, 1)
                b.inputs["Roughness"].default_value = 0.24
        out.append(m)
    return out


def sky_world(top=(0.74, 0.8, 0.86), horizon=(1.0, 0.86, 0.6), strength=1.0):
    w = bpy.data.worlds.new("Sky")
    bpy.context.scene.world = w
    w.use_nodes = True
    t = w.node_tree
    bg = next(n for n in t.nodes if n.type == "BACKGROUND")
    coord = t.nodes.new("ShaderNodeTexCoord")
    sep = t.nodes.new("ShaderNodeSeparateXYZ")
    ramp = t.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.0
    ramp.color_ramp.elements[0].color = (*horizon, 1)
    ramp.color_ramp.elements[1].position = 0.45
    ramp.color_ramp.elements[1].color = (*top, 1)
    t.links.new(coord.outputs["Generated"], sep.inputs[0])
    t.links.new(sep.outputs["Z"], ramp.inputs["Fac"])
    t.links.new(ramp.outputs["Color"], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = strength


def sun(azimuth_deg=210.0, elevation_deg=38.0, energy=3.2, color=(1.0, 0.93, 0.78), angle_deg=2.0):
    data = bpy.data.lights.new("Sun", "SUN")
    data.energy = energy
    data.color = color
    data.angle = math.radians(angle_deg)
    ob = bpy.data.objects.new("Sun", data)
    bpy.context.scene.collection.objects.link(ob)
    # Pointing down from where the sun is; azimuth from +y round to +x.
    az, el = math.radians(azimuth_deg), math.radians(elevation_deg)
    d = (math.sin(az) * math.cos(el), math.cos(az) * math.cos(el), math.sin(el))
    ob.rotation_mode = "QUATERNION"
    from mathutils import Vector
    ob.rotation_quaternion = Vector(d).to_track_quat("Z", "Y")
    return ob


def camera(eye, target, lens=50.0, name="Cam"):
    from mathutils import Vector
    data = bpy.data.cameras.new(name)
    data.lens = lens
    data.clip_start = 0.5
    data.clip_end = 8000.0
    ob = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = eye
    ob.rotation_mode = "QUATERNION"
    ob.rotation_quaternion = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y")
    bpy.context.scene.camera = ob
    return ob


def render(path, width=960, height=540, samples=48, cycles=True):
    sc = bpy.context.scene
    sc.render.resolution_x = width
    sc.render.resolution_y = height
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = "PNG"
    sc.render.filepath = path
    sc.render.film_transparent = False
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 5
    sc.cycles.use_adaptive_sampling = True
    bpy.ops.render.render(write_still=True)
