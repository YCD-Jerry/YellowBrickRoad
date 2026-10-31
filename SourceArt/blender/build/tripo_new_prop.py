"""New props from Tripo (HD Model H3.1, textured, no skeleton) that replace box placeholders: sized to a
given height, origin at the base centre, exported with the project's FBX settings (-Z forward, Y up) next
to a PNG base colour. Chapter builders pick them up by path (SM_<Name>.fbx + T_<Name>_BaseColor.png).

  blender -b --factory-startup --python SourceArt/blender/build/tripo_new_prop.py -- --root D:/GameDev/YellowBrickRoad --only Crow
  uv run --no-project --with pillow python SourceArt/blender/build/tripo_new_prop.py --to-png Assets/_Project/Art/Environment/Ch2
"""
import os
import shutil
import sys

try:
    import bpy
    from mathutils import Vector
except ImportError:   # --to-png runs outside Blender
    bpy = None

PROPS = {
    # name: (Tripo folder, file stem, height in metres, Unity folder under Assets/_Project/Art)
    "Crow": ("crow", "crow_tripo_h31_v1", 0.30, "Environment/Ch2"),            # ART-133, a plump crow standing
    "CornStalk": ("corn_stalk", "corn_stalk_tripo_h31_v1", 1.9, "Environment/Ch2"),   # ART-146
    "StoneWell": ("stone_well", "stone_well_tripo_h31_v1", 2.2, "Environment/Ch2"),   # ART-147
    "Haystack": ("haystack", "haystack_tripo_h31_v1", 0.8, "Environment/Ch2"),        # ART-148 (scaled 1.5-2.2x in scene)
    "OilCan": ("oil_can", "oil_can_tripo_h31_v1", 0.15, "Props"),                     # ART-135
    "TinAxe": ("tin_axe", "tin_axe_tripo_h31_v1", 0.9, "Props"),                      # ART-134 axe, haft upright
    # ART-135: the woodcutter's cottage shell for Chapter 3; sized by width (negative = width) to the builder's
    # 5.2 m box, door towards Unity +z (Blender -Y, the side Tripo's reference faced).
    "WoodcutterCottage": ("tin_cottage", "tin_cottage_tripo_h31_v1", -5.6, "Environment/Ch3"),
    # Chapter 4's beasts (Smart Mesh P2.0 multiview, quad 10000, no skeleton): static meshes that replace the
    # OzProps4 box placeholders, head towards Unity +z; heights from those placeholders (mane top / head top).
    "CowardlyLion": ("lion", "lion_tripo_p2_v1", 1.8, "Characters/CowardlyLion"),     # ART-140
    "Kalidah": ("kalidah", "kalidah_tripo_p2_v1", 1.6, "Characters/Kalidah"),         # ART-141
    "Poppy": ("poppy", "poppy_tripo_h31_v1", 0.6, "Environment/Ch5"),                 # ART-184, one plant, <= 800 tris
    # Emerald City big pieces (docs/EMERALD_CITY_ASSETS.md sizes; the Chapter 6 session wires them). Gate and
    # walls are sized by height, the palace facade and the gate room by width (negative = width).
    "EC_CityGate": ("ec_citygate", "ec_citygate_tripo_h31_v1", 9.0, "Environment/Ch6"),            # ART-151, 8 x 9
    "EC_WallSegment": ("ec_wallsegment", "ec_wallsegment_tripo_h31_v1", 8.0, "Environment/Ch6"),   # ART-152, 10 x 8 x 2
    "EC_GateRoom": ("ec_gateroom", "ec_gateroom_tripo_h31_v1", -7.0, "Environment/Ch6"),           # ART-153, 6 x 6 x 7 (outer ~7)
    "EC_PalaceFacade": ("ec_palacefacade", "ec_palacefacade_tripo_h31_v1", -40.0, "Environment/Ch6"),  # ART-160, 40 x 20 x 25
    "EC_PalaceGate": ("ec_palacegate", "ec_palacegate_tripo_h31_v1", 7.0, "Environment/Ch6"),      # ART-161, 5 x 7
    "EC_Throne": ("ec_throne", "ec_throne_tripo_h31_v1", 3.5, "Environment/Ch6"),                  # ART-163, 2 x 2 x 3.5
    "OZ_GreatHead": ("oz_greathead", "oz_greathead_tripo_h31_v1", 3.0, "Environment/Ch6"),         # ART-165, head 3 m
    # Chapter 6's opening street (2026-10-29, commander): two houses, the lemonade cart, the spectacle chest and the
    # spectacles; houses sized by height, the rest by their longest side (negative) or height.
    "EC_House_A": ("ec_house_a", "ec_house_a_tripo_h31_v1", 9.0, "Environment/Ch6"),              # ART-156, 8 x 8 x 9
    "EC_House_B": ("ec_house_b", "ec_house_b_tripo_h31_v1", 12.0, "Environment/Ch6"),             # ART-157, 8 x 8 x 12
    "EC_LemonadeCart": ("ec_lemonadecart", "ec_lemonadecart_tripo_h31_v1", -1.6, "Environment/Ch6"),  # ART-159, 1.6 long
    "EC_SpectacleChest": ("ec_spectaclechest", "ec_spectaclechest_tripo_h31_v1", -1.2, "Environment/Ch6"),  # ART-154, 1.2 long
    "EC_Spectacles": ("ec_spectacles", "ec_spectacles_tripo_h31_v1", -0.15, "Environment/Ch6"),   # ART-155, 0.15 wide
    # 2026-10-30 (user: "全做，我充值"): the sweet shop front and the throne room screen.
    "EC_Shop_Sweets": ("ec_shop_sweets", "ec_shop_sweets_tripo_h31_v1", 6.0, "Environment/Ch6"),   # ART-158, 6 x 5 x 6
    "EC_Screen": ("ec_screen", "ec_screen_tripo_h31_v1", 2.5, "Environment/Ch6"),                  # ART-164, 3 x 0.1 x 2.5
    # ART-202..207 (2026-10-30): the rest of Chapter 6's street, square and throne room.
    "EC_WallTower": ("ec_walltower", "ec_walltower_tripo_h31_v1", 12.0, "Environment/Ch6"),                # ART-202, 5 across x 12
    "EC_Fountain_Street": ("ec_fountain_street", "ec_fountain_street_tripo_h31_v1", -3.0, "Environment/Ch6"),  # ART-203, 3 across
    "EC_CourtyardFountain": ("ec_courtyardfountain", "ec_courtyardfountain_tripo_h31_v1", -6.0, "Environment/Ch6"),  # ART-204, 6 across
    "EC_Shop_Clothes": ("ec_shop_clothes", "ec_shop_clothes_tripo_h31_v1", 6.0, "Environment/Ch6"),        # ART-205, 6 x 5 x 6
    "EC_ThroneWallBay": ("ec_throne_wallbay", "ec_throne_wallbay_tripo_h31_v2", 12.0, "Environment/Ch6"),  # ART-206, 4.7 x 12, 16 round the hall
    # ART-207 v2 (2026-10-31): the whole closed dome from GPT's three-quarter view (v1 was half a domed hall, open on
    # one side). 24 across.
    "EC_ThroneDome": ("ec_throne_dome", "ec_throne_dome_tripo_h31_v2", -24.0, "Environment/Ch6"),
    # Chapter 5's creatures (docs/chapters/ch5_poppy_field.md placeholder sizes; the Chapter 5 session wires them).
    # Static SM_ versions from the P2.0 multiview exports; by length (negative = longest horizontal) for the mice.
    "MouseQueen": ("mouse_queen", "mouse_queen_tripo_p2_v1", -0.30, "Environment/Ch5"),   # ART-171 v2, a little bigger than a mouse
    "FieldMouse": ("field_mouse", "field_mouse_tripo_p2_v1", -0.22, "Environment/Ch5"),   # ART-171b, 0.22 m with tail
    "Stork": ("stork", "stork_tripo_p2_v1", 1.3, "Environment/Ch5"),                      # ART-173, 1.3 m tall standing
    # ART-194: Dorothy's silver shoes side by side, 22 cm long (a twelve-year-old's), origin between their soles.
    "SilverShoes": ("silver_shoes", "silver_shoes_tripo_h31_v1", -0.22, "Environment/Ch1"),
}


# Seen from inside as well (the throne room's dome): the faces are doubled with flipped normals, so it shows from
# below whatever the material's culling.
DOUBLE_SIDED = {"EC_ThroneDome"}

# Tripo closes a dome with a flat floor across its rim; from inside the hall that floor is all one would see. Faces
# low down (the bottom tenth) that look straight down are removed first, so the doubled inside shows instead.
OPEN_BOTTOM = {"EC_ThroneDome"}

# Base colours turned towards brushed silver: Tripo's light removal left ART-194's silver as ivory. Light, pale
# pixels (the uppers, the strap, the button) lose their warm cast; the brown soles, heels and linings stay.
SILVER = {"SilverShoes"}


def build(root, only=None):
    for name, (folder, stem, height, unity_folder) in PROPS.items():
        if only and name not in only:
            continue
        src = os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbx")
        if not os.path.isfile(src):
            print(f"[new_prop] {name}: no {src}, skipped")
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=src)
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        bpy.ops.object.select_all(action="DESELECT")
        for o in meshes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
        if len(meshes) > 1:
            bpy.ops.object.join()
        body = bpy.context.view_layer.objects.active
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        cs = [body.matrix_world @ v.co for v in body.data.vertices]
        lo = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
        hi = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        scale = height / (hi.z - lo.z) if height > 0 else -height / max(hi.x - lo.x, hi.y - lo.y)
        base = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        for v in body.data.vertices:
            v.co = (v.co - base) * scale
        bpy.ops.object.shade_smooth()
        if name in OPEN_BOTTOM:
            import bmesh
            bm = bmesh.new()
            bm.from_mesh(body.data)
            height_m = (hi.z - lo.z) * scale
            floor = [f for f in bm.faces if f.normal.z < -0.9 and f.calc_center_median().z < 0.1 * height_m]
            bmesh.ops.delete(bm, geom=floor, context="FACES")
            bm.to_mesh(body.data)
            bm.free()
            print(f"[new_prop] {name}: removed {len(floor)} floor faces")
        if name in DOUBLE_SIDED:
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.mesh.duplicate()
            bpy.ops.mesh.flip_normals()
            bpy.ops.object.mode_set(mode="OBJECT")
        body.name = body.data.name = f"SM_{name}"
        for m in body.data.materials:
            m.name = f"M_{name}"
        tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
        out = os.path.join(root, "Assets", "_Project", "Art", unity_folder)
        os.makedirs(out, exist_ok=True)
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(out, f"SM_{name}.fbx"), use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
            bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
        textures = os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbm")
        for f in os.listdir(textures):
            if "basecolor" in f.lower() or "base_color" in f.lower():
                # Copied as is; convert_textures() below turns a JPEG into the PNG the builders look for.
                shutil.copyfile(os.path.join(textures, f), os.path.join(out, f"T_{name}_BaseColor" + os.path.splitext(f)[1].lower()))
        size = (hi - lo) * scale
        print(f"[new_prop] {name}: {tris} tris, {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m (x, depth, height), "
              f"front {'-Y' if abs(lo.y) > abs(hi.y) else '+Y'} by extent -> {out}")


def silver(image):
    """Light, unsaturated pixels to a cool brushed silver; saturated or dark ones (leather, wood) as they were."""
    import numpy as np
    from PIL import Image
    rgb = np.asarray(image).astype(np.float32) / 255
    lum = rgb @ np.array([0.299, 0.587, 0.114], np.float32)
    sat = rgb.max(axis=2) - rgb.min(axis=2)
    weight = np.clip((lum - 0.45) / 0.2, 0, 1) * np.clip((0.35 - sat) / 0.15, 0, 1)
    grey = (lum * 0.92)[..., None] * np.array([0.97, 1.0, 1.04], np.float32)
    out = rgb * (1 - weight[..., None]) + grey * weight[..., None]
    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8))


def to_png(folder):
    """Outside Blender: every T_*_BaseColor.jpeg/.jpg in `folder` becomes a PNG (Unity's builders load the PNG)."""
    from PIL import Image
    for f in os.listdir(folder):
        low = f.lower()
        # Only this script's own exports (JPEG from Tripo); older props such as the basket keep their .jpg.
        if low.startswith("t_") and low.endswith((".jpeg", ".jpg")) and "basecolor" in low and f != "T_Basket_BaseColor.jpg":
            src = os.path.join(folder, f)
            image = Image.open(src).convert("RGB")
            if any(f == f"T_{name}_BaseColor{os.path.splitext(f)[1]}" for name in SILVER):
                image = silver(image)
            image.save(os.path.join(folder, os.path.splitext(f)[0] + ".png"))
            os.remove(src)
            print(f"[new_prop] {f} -> .png")


if __name__ == "__main__" and "--to-png" in sys.argv:
    to_png(sys.argv[sys.argv.index("--to-png") + 1])
elif __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    build(args[args.index("--root") + 1], only)
