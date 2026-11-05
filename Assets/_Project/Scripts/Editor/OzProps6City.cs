using System;
using System.Collections.Generic;
using UnityEditor;
using YBR.Gameplay;
using UnityEngine;
using Object = UnityEngine.Object;

namespace YBR.EditorTools
{
    /// <summary>
    /// The rebuilt Emerald City (the user, 2026-11-04, N-66): the skyline of ART-090, the palace, its great dome and portal,
    /// modelled by code in SourceArt/blender/build/ec_city and exported to Art/Environment/Ch6/City with a LOD chain.
    /// Everything stands where EC2_Layout.json says; the rooms inside the palace are OzProps6's, untouched.
    /// Colliders: only what she can reach, as boxes and capsules here (the portal's stepped piers, its towers, the wings' fronts).
    /// The rest of the skyline stands behind KeepToStreet and is not solid.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        const string k_City2Art = k_Ch6Art + "/City";
        /// <summary>The palace door in the new portal (ec_palace.py: DOOR_W, DOOR_TOP).</summary>
        const float k_City2DoorWidth = 4f, k_City2DoorHeight = 9.2f;

        [Serializable]
        class City2Item
        {
            public string part;
            public float x, y, yaw;
        }

        [Serializable]
        class City2Layout
        {
            public City2Item[] items;
        }

        static bool City2Ready => AssetDatabase.LoadAssetAtPath<TextAsset>(k_City2Art + "/EC2_Layout.json") != null;

        /// <summary>The modelled city gate (ec_gate.py). Without its file the Tripo gate and its patches are built as before.</summary>
        static bool City2GateIn => City2Ready && AssetDatabase.LoadAssetAtPath<GameObject>(k_City2Art + "/SM_EC2_GateFrame.fbx") != null;

        const float k_City2GateNotch = 6.5f;

        /// <summary>The door and corridor of the Throne Room, the screen, the chest and the spectacles (ec_door.py).</summary>
        static bool City2DoorIn => City2Ready && AssetDatabase.LoadAssetAtPath<GameObject>(k_City2Art + "/SM_EC2_ThroneDoor.fbx") != null;

        /// <summary>The Throne Room modelled (ec_throne.py). Without the file the Tripo bays and dome are placed as before.</summary>
        static bool City2ThroneIn => City2Ready && AssetDatabase.LoadAssetAtPath<GameObject>(k_City2Art + "/SM_EC2_ThroneRoom.fbx") != null;

        /// <summary>The palace's rooms modelled (ec_hall.py). Without the file the old boxes are drawn as before.</summary>
        static bool City2InsideIn => City2Ready && AssetDatabase.LoadAssetAtPath<GameObject>(k_City2Art + "/SM_EC2_Hall.fbx") != null;

        static Dictionary<string, Material> s_City2Materials;

        /// <summary>The kit's materials by FBX slot name, all on YBR/OzCityStone.</summary>
        static Material City2Material(string slot)
        {
            if (s_City2Materials == null)
            {
                s_City2Materials = new Dictionary<string, Material>();
                Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(name);
                Material Stone(string name, Texture2D map, Color tint, float tile, float smooth, float fade = 0f, float pale = 0f)
                {
                    var m = Mat("City_" + name, tint);
                    m.shader = Shader.Find("YBR/OzCityStone");
                    m.SetTexture("_BaseMap", map);
                    // These tints are the look-dev's, linear; a material's colour is sRGB, and left alone every dark green goes nearly black.
                    m.SetColor("_BaseColor", tint.gamma);
                    m.SetFloat("_TileSize", tile);
                    m.SetFloat("_Smoothness", smooth);
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Fade", fade);
                    m.SetFloat("_Pale", pale);
                    m.SetColor("_Emission", Color.black);
                    m.SetColor("_Glow", Color.black);
                    m.SetFloat("_FogAmount", 1f);
                    s_City2Materials[name] = m;
                    EditorUtility.SetDirty(m);
                    return m;
                }
                Material Glass(string name, Texture2D map, Color tint, float gradient, float innerTile, float depth, float gainBody, float gainInner, float reflect, float spec, float specPower, float rim, float through, float fog)
                {
                    var m = Mat("City_" + name, tint);
                    m.shader = Shader.Find("YBR/OzEmeraldGlass");
                    m.SetTexture("_BaseMap", map);
                    m.SetColor("_BaseColor", tint.gamma);
                    m.SetFloat("_Gradient", gradient);
                    m.SetTexture("_Inner", Art(k_City2Art + "/T_EC_Inner_BaseColor.png"));
                    m.SetFloat("_InnerTile", innerTile);
                    m.SetFloat("_Depth", depth);
                    m.SetFloat("_BodyGain", gainBody);
                    m.SetFloat("_InnerGain", gainInner);
                    m.SetFloat("_Reflect", reflect);
                    m.SetFloat("_Spec", spec);
                    m.SetFloat("_SpecPower", specPower);
                    m.SetFloat("_Rim", rim);
                    m.SetFloat("_Through", through);
                    m.SetFloat("_FogAmount", fog);
                    m.SetFloat("_Room", 0f);
                    m.SetColor("_Emission", Color.black);
                    m.SetColor("_Came", new Color(1f, 0.74f, 0.32f));
                    s_City2Materials[name] = m;
                    EditorUtility.SetDirty(m);
                    return m;
                }
                var ashlar = City2Texture(k_City2Art + "/T_EC_Ashlar_BaseColor.png", false, 2048);
                var ashlarBump = City2Texture(k_City2Art + "/T_EC_Ashlar_Normal.png", true, 2048);
                var marble = Stone("EC_Marble", ashlar, Color.white, 4.8f, 0.55f);
                marble.SetTexture("_BumpMap", ashlarBump);
                marble.SetFloat("_BumpScale", 1f);
                var veins = City2Texture(k_City2Art + "/T_EC_Veins_BaseColor.png", false, 2048);
                var jade = Stone("EC_Jade", ashlar, new Color(0.8f, 0.92f, 0.82f), 4.8f, 0.55f);
                jade.SetTexture("_BumpMap", ashlarBump);
                jade.SetFloat("_BumpScale", 1f);
                jade.SetColor("_Glow", new Color(0.03f, 0.16f, 0.08f));
                jade.SetFloat("_GlowPower", 2.4f);
                // Cream in the shade too: its lift is warm, not the city's green, or every moulding out of the sun went olive.
                Stone("EC_Trim", veins, new Color(1.04f, 0.99f, 0.86f), 3f, 0.6f).SetColor("_Lift", new Color(0.17f, 0.15f, 0.1f));
                var ivory = Stone("EC_Ivory", City2Texture(k_City2Art + "/T_EC_AshlarPale_BaseColor.png", false, 2048), Color.white, 4.8f, 0.62f);
                ivory.SetColor("_Lift", new Color(0.17f, 0.15f, 0.1f));
                ivory.SetTexture("_BumpMap", ashlarBump);
                ivory.SetFloat("_BumpScale", 1f);
                Stone("EC_Verde", veins, new Color(0.04f, 0.34f, 0.17f), 3f, 0.66f);
                Stone("EC_Deep", Texture2D.whiteTexture, new Color(0.025f, 0.1f, 0.07f), 0f, 0.4f);
                // Real metal now that the probes give it a sky to reflect, with a little warmth of its own in the shade.
                var gold = Stone("EC_Gold", Texture2D.whiteTexture, new Color(1f, 0.68f, 0.24f), 0f, 0.76f);
                gold.SetFloat("_Metallic", 0.85f);
                gold.SetColor("_Emission", new Color(0.08f, 0.05f, 0.012f));
                var quarries = City2Texture(k_City2Art + "/T_EC_Quarries_BaseColor.png", false, 1024);
                var glass = Glass("EC_Glass", quarries, Color.white, 0f, 12f, 0.5f, 0.9f, 0f, 1.5f, 2.5f, 500f, 0.1f, 0f, 1f);
                glass.SetTextureScale("_BaseMap", new Vector2(1.5f, 1.5f));
                glass.SetFloat("_Room", 1f);
                var emerald = Glass("EC_Emerald", Texture2D.whiteTexture, new Color(0.012f, 0.52f, 0.2f), 0f, 1.1f, 0.06f, 1.5f, 1.1f, 1.2f, 24f, 300f, 1.3f, 1.2f, 0.5f);
                emerald.SetColor("_Pale", new Color(0.46f, 1f, 0.66f).gamma);
                emerald.SetColor("_Emission", new Color(0.004f, 0.07f, 0.03f));
                Stone("EC_DomeTile", Art(k_City2Art + "/T_EC_DomeScale_BaseColor.png"), Color.white, 0f, 0.82f);
                var mosaic = Glass("EC_Mosaic", City2Texture(k_City2Art + "/T_EC_Mosaic_BaseColor.png", false, 4096), new Color(1.25f, 1.25f, 1.25f), 0f, 30f, 3.5f, 1.25f, 0.5f, 1.1f, 1.6f, 900f, 0.4f, 0.9f, 0.3f);
                mosaic.SetColor("_Pale", new Color(0.4f, 1f, 0.62f).gamma);
                mosaic.SetColor("_Emission", new Color(0.004f, 0.045f, 0.02f));
                var leaf = Stone("EC_Leaf", City2Texture(k_City2Art + "/T_EC_Leaf_BaseColor.png", false, 1024), Color.white, 0f, 0.28f);
                leaf.SetFloat("_Breakup", 0f);
                leaf.SetColor("_Lift", new Color(0.06f, 0.09f, 0.04f));
                // Green underfoot. A floor looks straight up at the whole sky's light, walls don't: it wants a far darker stone to read as the same green, and less of a mirror.
                Stone("EC_Inlay", veins, new Color(0.006f, 0.15f, 0.06f), 3f, 0.42f);
                Stone("EC_Wood", City2Texture(k_City2Art + "/T_EC_Wood_BaseColor.png", false, 1024), new Color(1.5f, 1.45f, 1.4f), 1.2f, 0.38f).SetFloat("_Breakup", 0.1f);
                Stone("EC_Sun", veins, new Color(1f, 1f, 0.92f), 3f, 0f).SetColor("_Emission", new Color(7f, 7f, 5.2f));
                var cloth = Stone("EC_Cloth", City2Texture(k_City2Art + "/T_EC_Cloth_BaseColor.png", false, 512), new Color(0.05f, 0.3f, 0.13f), 0.5f, 0.12f);
                cloth.SetFloat("_Breakup", 0f);
                // Silk: the bed's sheets and curtains' linings, the green curtain at the city's door.
                Stone("EC_Silk", Texture2D.whiteTexture, new Color(0.07f, 0.4f, 0.19f), 0f, 0.62f);
                var crystal = Glass("EC_Crystal", Texture2D.whiteTexture, Color.white, 1f, 26f, 3.5f, 1.25f, 1.1f, 0.7f, 5f, 600f, 0.45f, 0.9f, 0.14f);
                crystal.SetColor("_Deep", new Color(0.004f, 0.14f, 0.07f).gamma);
                crystal.SetColor("_Mid", new Color(0.012f, 0.38f, 0.18f).gamma);
                crystal.SetColor("_Pale", new Color(0.12f, 0.8f, 0.42f).gamma);
                crystal.SetColor("_Emission", new Color(0.004f, 0.04f, 0.02f));
                foreach (var m in s_City2Materials.Values)
                    EditorUtility.SetDirty(m);
            }
            return s_City2Materials.TryGetValue(slot, out var found) ? found : s_City2Materials["EC_Marble"];
        }

        /// <summary>
        /// A kit part under <paramref name="under"/> at the world position the kit drew it for: its materials by slot, its colliders
        /// gone, its layer the parent's, its LOD chain cut at sizes that suit a tall building (the detail goes when it is under
        /// half the screen, then under a tenth; it is never culled, being the skyline). Null when the file isn't in.
        /// </summary>
        static GameObject City2Model(Transform under, string part, Vector3 at, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{k_City2Art}/SM_{part}.fbx");
            if (asset == null)
                return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, under);
            go.name = part;
            // Kit x is the world's x and kit y the world's z; the FBX axes turn it 180 degrees about up, so this undoes that.
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f - yaw, 0f));
            go.transform.localScale = Vector3.one;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    slots[i] = City2Material(slots[i] != null ? slots[i].name : "EC_Marble");
                renderer.sharedMaterials = slots;
            }
            foreach (var collider in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            foreach (var child in go.GetComponentsInChildren<Transform>())
                child.gameObject.layer = under.gameObject.layer;
            if (go.TryGetComponent<LODGroup>(out var lods))
            {
                var levels = lods.GetLODs();
                float[] cut = levels.Length >= 3 ? new[] { 0.5f, 0.09f, 0.0005f } : new[] { levels.Length == 2 && part.StartsWith("EC2_Palace") ? 0.22f : 0.08f, 0.0005f };
                for (int i = 0; i < levels.Length && i < cut.Length; i++)
                    levels[i].screenRelativeTransitionHeight = cut[i];
                lods.SetLODs(levels);
            }
            return go;
        }

        /// <summary>
        /// One piece of the city wall, its outer face out of the city, stretched a little to fill its run. BuildCityWalls's yaw is the
        /// Tripo piece's (south wall 180, north 0, west -90, east 90); the kit's face looks south at 0. Null when the file isn't in.
        /// </summary>
        static GameObject City2Wall(Transform segment, Vector3 at, float yaw, float stretch)
        {
            if (!City2Ready)
                return null;
            var model = City2Model(segment, "EC2_WallPiece", at, Mathf.Abs(yaw) == 90f ? yaw : yaw + 180f);
            if (model != null)
                model.transform.localScale = new Vector3(stretch, 1f, 1f);
            return model;
        }

        /// <summary>
        /// Everything in the layout but the palace's own body (see <see cref="BuildCity2Palace"/>). Not solid: she can't reach it, except
        /// the towers on the stretch of wall outside the gate, each one capsule, the same stretch whose wall pieces are solid.
        /// </summary>
        [System.Serializable] class City2Star { public float x, y, z, size; }
        [System.Serializable] class City2Stars { public City2Star[] stars; }

        /// <summary>The star on the city's tip (ART-090), and a lesser one on each of the next three: a quad the shader turns to the camera. Not solid, casts nothing.</summary>
        static void BuildCity2Stars(Transform root)
        {
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(k_City2Art + "/EC2_Stars.json");
            if (data == null)
                return;
            var look = Mat("City_EC_Star", Color.white);
            look.shader = Shader.Find("YBR/OzStar");
            EditorUtility.SetDirty(look);
            foreach (var star in JsonUtility.FromJson<City2Stars>(data.text).stars)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "CityStar";
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(root, false);
                quad.transform.position = new Vector3(star.x, star.z, star.y);
                quad.transform.localScale = Vector3.one * star.size;
                quad.layer = k_IgnoreRaycastLayer;
                var drawn = quad.GetComponent<Renderer>();
                drawn.sharedMaterial = look;
                drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                drawn.receiveShadows = false;
            }
        }

        static void BuildCity2Skyline(Transform city)
        {
            var root = new GameObject("Skyline2") { layer = k_HouseLayer }.transform;
            root.SetParent(city);
            BuildCity2Stars(root);
            var layout = JsonUtility.FromJson<City2Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(k_City2Art + "/EC2_Layout.json").text);
            foreach (var item in layout.items)
                if (!item.part.StartsWith("EC2_Palace"))
                {
                    var model = City2Model(root, item.part, new Vector3(item.x, 0f, item.y), item.yaw);
                    if (model != null && item.part == "EC2_WallTower" && item.y < 1f && Mathf.Abs(item.x) <= 62f)
                    {
                        var capsule = model.AddComponent<CapsuleCollider>();
                        capsule.radius = 4.8f;
                        capsule.center = new Vector3(0f, 12f, 0f);
                        capsule.height = 24f + capsule.radius * 2f;
                    }
                }
        }

        /// <summary>
        /// The palace's outside. The body is named as the old Tripo shell was, because Ch6Director hides that name while the camera is
        /// inside the rooms. The portal stays drawn: she looks out at it through the open door. Solid: the portal's stepped reveal,
        /// its towers, the wing fronts; the hall's own walls behind them were already solid.
        /// </summary>
        static void BuildCity2Palace(Transform palace)
        {
            var body = City2Model(palace, "EC2_PalaceBody", Vector3.zero, 0f);
            body.name = "SM_EC_PalaceFacade_Frame";
            City2Model(palace, "EC2_PalacePortal", Vector3.zero, 0f);
            void Solid(string name, Vector3 centre, Vector3 size)
            {
                var box = Slab(name, palace, palace.InverseTransformPoint(centre), size, null, null, collider: true);
                box.GetComponent<Renderer>().enabled = false;
                box.layer = k_HouseLayer;
            }
            // The great arch steps in towards the door (ec_palace.portal: five rings over 5.7 m, half-widths 5.3 down to 2.65).
            const float faceZ = 66f, deep = 5.7f, half = 9.2f, height = 20f;
            const int rings = 5;
            for (int k = 0; k < rings; k++)
            {
                float inner = 5.3f * (1f - k * 0.5f / rings);
                float z0 = faceZ + deep * k / rings, z1 = faceZ + deep * (k + 1) / rings;
                foreach (float side in new[] { -1f, 1f })
                {
                    Solid("PortalPier", new Vector3(side * (inner + half) / 2f, height / 2f, (z0 + z1) / 2f), new Vector3(half - inner, height, z1 - z0));
                    // This ring's base and shaft, on its step (ec_palace.portal), down to the next ring's width.
                    float next = 5.3f * (1f - (k + 1) * 0.5f / rings) - 0.05f;
                    Solid("PortalBase", new Vector3(side * (inner + next) / 2f, 4f, z1 - 0.22f), new Vector3(inner - next, 8f, 0.44f));
                }
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Solid("WingFront", new Vector3(side * 17f, 8f, 71.5f), new Vector3(14f, 16f, 0.9f));
                foreach (var (x, z, radius) in new[] { (12.2f, 68.8f, 2.8f), (24f, 70.4f, 3.7f) })
                {
                    var tower = new GameObject("TowerFoot") { layer = k_HouseLayer };
                    tower.transform.SetParent(palace);
                    tower.transform.position = new Vector3(side * x, 0f, z);
                    var capsule = tower.AddComponent<CapsuleCollider>();
                    // The straight side starts at the ground: a capsule's round end would let her walk into the tower's foot.
                    capsule.center = new Vector3(0f, 5f, 0f);
                    capsule.radius = radius;
                    capsule.height = 10f + radius * 2f;
                }
            }
        }

        /// <summary>
        /// The house or shop for a plot: the kit's parts are built to these plots' sizes, front to +Z, and which look a house gets
        /// goes by where it stands, so neighbours differ and a rebuild gives the same street. Solid: one box round it, its front
        /// on the plot's front. Null when the name has no part or the file isn't in.
        /// </summary>
        static GameObject City2Building(Transform root, string name, Vector3 ground)
        {
            string part = name switch
            {
                "EC_Shop_Sweets" => "EC2_ShopSweets",
                "EC_Shop_Clothes" => "EC2_ShopClothes",
                "EC_House_A" => "EC2_HouseA",
                "EC_House_B" => "EC2_HouseB",
                "EC_House_C" => "EC2_HouseC",
                _ => null,
            };
            if (part == null)
                return null;
            if (name.StartsWith("EC_House"))
                part += Mathf.Abs(Mathf.RoundToInt(ground.z / 7.5f) + (ground.x > 0f ? 1 : 0)) % 3;
            var model = City2Model(root, part, root.position, 0f);
            if (model == null)
                return null;
            model.transform.localRotation = Quaternion.identity;
            var box = FitBox(root, model);
            box.size = new Vector3(box.size.x, box.size.y, box.size.z - 0.4f);
            return model;
        }

        /// <summary>A placeholder's boxes give way to a kit part at the same place; its colliders stay. False when the part isn't in.</summary>
        static bool City2Dress(Transform prop, string part)
        {
            if (!City2Ready)
                return false;
            var flat = prop.GetComponentsInChildren<Renderer>();
            var model = City2Model(prop, part, prop.position, 0f);
            if (model == null)
                return false;
            model.transform.localRotation = Quaternion.identity;
            foreach (var renderer in flat)
                renderer.enabled = false;
            return true;
        }

        /// <summary>
        /// The arch over the street's mouth. Wider than the boxes it replaces, so the street behind it frames the palace: the old
        /// pillars and lintel lose their colliders, and each new pier gets its own. Its leaves' line stays clear of the gate passage.
        /// </summary>
        static void City2StreetArch(Transform arch)
        {
            foreach (Transform child in arch)
            {
                if (child.TryGetComponent<Collider>(out var old))
                    Object.DestroyImmediate(old);
                if (child.TryGetComponent<Renderer>(out var box))
                    box.enabled = false;
            }
            var model = City2Model(arch, "EC2_StreetArch", arch.position, 0f);
            model.transform.localRotation = Quaternion.identity;
            foreach (float side in new[] { -1f, 1f })
                Slab("Pier", arch, new Vector3(side * 4.2f, 5f, 0f), new Vector3(1.4f, 10f, 1.5f), null, null, collider: true).GetComponent<Renderer>().enabled = false;
        }

        /// <summary>
        /// The modelled city gate (ec_gate.py, ART-151): same opening, hinges and leaf thickness as the Tripo gate, so the director's swing and the gate room don't change.
        /// Solid, boxes: each jamb and pillar back to the wall's inner face, each wing and its pier, the lintel; a capsule round each turret. The leaves as ever.
        /// Not solid: the bell and its rope.
        /// </summary>
        static GateParts BuildCity2Gate(Transform gate)
        {
            // It stands across the road's end on purpose: RoadClearance would move it off its leaves.
            RoadClearance.Allow(gate.gameObject);
            City2Model(gate, "EC2_GateFrame", Vector3.zero, 0f);
            void Solid(string name, Vector3 centre, Vector3 size)
            {
                var box = Slab(name, gate, centre, size, null, null, collider: true);
                box.GetComponent<Renderer>().enabled = false;
                box.layer = k_HouseLayer;
            }
            const float half = 2.15f, back = 0.99f, leafThick = 0.5f;
            var leaves = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Solid("GateJamb", new Vector3(side * 3.1f, 5f, 0.45f), new Vector3(1.9f, 10f, 3.3f));
                Solid("GateWing", new Vector3(side * 5.275f, 5f, 0.775f), new Vector3(2.45f, 10f, 2.65f));
                var foot = new GameObject("TowerFoot") { layer = k_HouseLayer };
                foot.transform.SetParent(gate);
                foot.transform.position = new Vector3(side * 8.6f, 0f, -2.1f);
                var capsule = foot.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 5f, 0f);
                capsule.radius = 2.5f;
                capsule.height = 10f + capsule.radius * 2f;
                var hinge = new GameObject("GateLeaf" + (i == 0 ? "_Left" : "_Right")) { layer = k_IgnoreRaycastLayer };
                hinge.transform.SetParent(gate);
                hinge.transform.position = new Vector3(side * half, 0f, back - leafThick);
                var leaf = City2Model(hinge.transform, i == 0 ? "EC2_GateLeafW" : "EC2_GateLeafE", hinge.transform.position, 0f);
                FitBox(hinge.transform, leaf);
                CarveLeaf(hinge.transform);
                leaves[i] = hinge.transform;
            }
            Solid("GateLintel", new Vector3(0f, 10.75f, 0.45f), new Vector3(half * 2f + 0.1f, 6.5f, 3.3f));
            // By itself so it can swing: its origin is the pivot on the bracket (ec_gate.BELL_AT).
            var bell = City2Model(gate, "EC2_GateBell", new Vector3(4.56f, 4.62f, -0.75f), 0f);
            var rope = City2Model(gate, "EC2_GateRope", new Vector3(4.56f, 4.43f, -0.75f), 0f);
            var ring = Spot("RingBell", gate, new Vector3(3.6f, 1.2f, -2.2f), Ch6("ch6_prompt_bell"), 3.5f, null);
            return new GateParts { Leaves = leaves, Bell = ring, BellRenderer = null, BellSwing = bell != null ? bell.transform : null, BellRope = rope != null ? rope.transform : null };
        }

        /// <summary>
        /// The ground's design (ec_pave.py): a runner from the gate to the palace, kerbs, wheels round the fountains, a border round the square. Flat and not solid; it casts no shadow worth drawing.
        /// </summary>
        static void DressCity2Pave(Transform floors)
        {
            var pave = City2Model(floors, "EC2_Pave", Vector3.zero, 0f);
            if (pave == null)
                return;
            RoadClearance.Allow(pave);
            foreach (var look in pave.GetComponentsInChildren<Renderer>())
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// The Throne Room's door (ec_door.py): the frame, two boxes for its solid jambs (a 4 m way through), and the leaves on hinges just inside the room, standing open as they always have.
        /// </summary>
        static void DressCity2ThroneDoor(Transform throneGate)
        {
            City2Model(throneGate, "EC2_ThroneDoor", Vector3.zero, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                var jamb = throneGate.gameObject.AddComponent<BoxCollider>();
                jamb.center = throneGate.InverseTransformPoint(new Vector3(side * 2.5f, 3.6f + k_StreetTop, 93.1f));
                jamb.size = new Vector3(1f, 7.2f, 0.6f);
                var hinge = new GameObject(side < 0f ? "ThroneDoorLeaf_Left" : "ThroneDoorLeaf_Right") { layer = k_HouseLayer };
                hinge.transform.SetParent(throneGate);
                hinge.transform.position = new Vector3(side * 2f, k_StreetTop, 93.42f);
                var leaf = City2Model(hinge.transform, side < 0f ? "EC2_ThroneLeafW" : "EC2_ThroneLeafE", hinge.transform.position, 0f);
                FitBox(hinge.transform, leaf, 0.95f);
                CarveLeaf(hinge.transform);
                hinge.transform.localRotation = Quaternion.Euler(0f, side * 100f, 0f);
            }
        }

        /// <summary>
        /// The Throne Room (book XI): walls, roof and floor set with large emeralds, a great light in the roof. What the old slabs drew goes; they stay solid and keep the sun out. The dais's
        /// steps stay solid. New and solid: a capsule round each crystal's plinth. The door and the screen are as they were. Not solid: the gems.
        /// </summary>
        static void DressCity2Throne(Transform room)
        {
            foreach (Transform part in room)
            {
                if (part.GetComponent<Renderer>() is not { } look)
                    continue;
                if (part.name is "Wall" or "Ceiling" or "DoorLintel" or "DoorTop")
                    look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                else if (part.name is "Emerald" or "Orb" or "DaisStep" or "DaisRim" or "Floor")
                    look.enabled = false;
            }
            City2Model(room, "EC2_ThroneRoom", Vector3.zero, 0f);
            const int bays = 16;
            const float reach = 11.31f;
            for (int k = 0; k < bays; k++)
            {
                if (k is bays / 2 or bays / 2 + 1)
                    continue;       // either side of the door: its frame's there
                float angle = 2f * Mathf.PI * (k - 0.5f) / bays;
                var foot = new GameObject("CrystalFoot") { layer = k_HouseLayer };
                foot.transform.SetParent(room);
                foot.transform.position = new Vector3(reach * Mathf.Sin(angle), 0f, 105f + reach * Mathf.Cos(angle));
                var capsule = foot.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 1.5f, 0f);
                capsule.radius = 0.54f;
                capsule.height = 3f + capsule.radius * 2f;
            }
        }

        /// <summary>
        /// The great hall (book XI: 'a big room with a green carpet and lovely green furniture set with emeralds'). What the old boxes drew goes; their colliders stay. New and
        /// solid: a capsule round each of the six columns (two of them new), a box on each urn. The carpet is now a runner, the marble floor either side of it. Not solid: the chandeliers.
        /// </summary>
        static void DressCity2Hall(Transform hall)
        {
            foreach (var part in hall.GetComponentsInChildren<Renderer>())
            {
                part.enabled = part.name == "Carpet" || part.transform.parent.name == "EC2_Doormat" || part.name == "EC2_Doormat" || part.name.StartsWith("Hall");
                if (part.name.StartsWith("Hall"))
                    part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            var carpet = hall.Find("Carpet");
            carpet.localScale = new Vector3(6f, carpet.localScale.y, carpet.localScale.z);
            carpet.GetComponent<Renderer>().sharedMaterial = City2Material("EC_Cloth");
            City2Model(hall, "EC2_Hall", Vector3.zero, 0f);
            // The vault stands above the old ceiling and draws only its inside: a box of shadow round it all, and round the front, or the sun comes through.
            void Shade(Vector3 centre, Vector3 size)
            {
                var slab = Slab("HallShade", hall, hall.InverseTransformPoint(centre), size, null);
                var look = slab.GetComponent<Renderer>();
                look.sharedMaterial = City2Material("EC_Verde");
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            Shade(new Vector3(0f, 12.2f, 82f), new Vector3(22f, 0.4f, 21.6f));
            foreach (float side in new[] { -1f, 1f })
            {
                Shade(new Vector3(side * 10.8f, 6f, 82f), new Vector3(0.4f, 12.4f, 21.6f));
                Shade(new Vector3(side * 6.4f, 6f, 72.3f), new Vector3(8.4f, 12.4f, 0.3f));
            }
            Shade(new Vector3(0f, 11f, 72.3f), new Vector3(4.6f, 2.6f, 0.3f));
            Shade(new Vector3(0f, 10f, 92f), new Vector3(22f, 4.6f, 0.3f));
            foreach (float z in new[] { 76f, 88f })
                RoomLight6("ChandelierLight", hall, new Vector3(0f, 6.4f, z), 15f, 1.7f, new Color(0.85f, 1f, 0.88f));
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { 76f, 82f, 88f })
                {
                    var foot = new GameObject("ColumnFoot") { layer = k_HouseLayer };
                    foot.transform.SetParent(hall);
                    foot.transform.position = new Vector3(side * 6f, 0f, z);
                    var capsule = foot.AddComponent<CapsuleCollider>();
                    capsule.center = new Vector3(0f, 3f, 0f);
                    capsule.radius = 0.72f;
                    capsule.height = 6f + capsule.radius * 2f;
                }
                // The settle on each side (furniture is solid; the review found them without one, A2): the maid and everyone else go round.
                // The box is the model's own, ec_hall._settle: 2 long from z 79. A longer one stood invisible before the west door, on her way to her room (N-142).
                var benchBox = Slab("BenchSolid", hall, hall.InverseTransformPoint(new Vector3(side * 8f, 0.6f, 80f)), new Vector3(0.7f, 1.2f, 2f), null, null, collider: true);
                benchBox.GetComponent<Renderer>().enabled = false;
                benchBox.layer = k_HouseLayer;
                foreach (float z in new[] { 73.7f, 90.3f })
                {
                    var urn = Slab("Urn", hall, hall.InverseTransformPoint(new Vector3(side * 8.6f, 1f, z)), new Vector3(0.9f, 2f, 0.9f), null, null, collider: true);
                    urn.GetComponent<Renderer>().enabled = false;
                    urn.layer = k_HouseLayer;
                }
            }
        }

        /// <summary>
        /// The guest room (book XI: the bed with its sheets of green silk and velvet counterpane, flowers in the window, a shelf of little green books, a wardrobe of green gowns).
        /// The fountain is Fountain6's own, small and green. What the old boxes drew goes; their colliders stay. New and solid: the wardrobe's open door, the little table. Not solid: the lamp, the flowers, the rug.
        /// </summary>
        static void DressCity2Guest(Transform room)
        {
            var fountain = room.Find("EC_PerfumeFountain");
            foreach (var part in room.GetComponentsInChildren<Renderer>())
                if (fountain == null || !part.transform.IsChildOf(fountain))
                {
                    // The walls and ceiling, unseen, still keep the sun out.
                    if (part.name.StartsWith("Room"))
                        part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                    else
                        part.enabled = false;
                }
            City2Model(room, "EC2_GuestRoom", Vector3.zero, 0f);
            // The boxes follow the model (ec_hall.BED_Y0, WARD_X0...): the bed clear of the north wall, the wardrobe clear of the window's frame. Solid, as the open door; not the curtains.
            var bed = room.Find("EC_GreenBed");
            if (bed != null)
                bed.position = new Vector3(bed.position.x, bed.position.y, 78.6f);
            var wardrobe = room.Find("EC_Wardrobe");
            if (wardrobe != null)
            {
                wardrobe.position = new Vector3(-17.1f, wardrobe.position.y, 75f);
                var body = wardrobe.Find("Body");
                body.localScale = new Vector3(1.24f, body.localScale.y, 0.68f);
            }
            // The door to the hall (the user, N-166): two leaves in the doorway (ec_hall: x -10.3, z 76 to 78, 2.26 high) that open by themselves into the room, whichever
            // side she comes from. Their own model when 建模 has made it; till then the gate room's leaves, brought to size. Each leaf solid, its box moving with it, on the ignored
            // layer so the mesh is baked through the doorway.
            var doorway = new GameObject("EC_GuestDoor") { layer = k_IgnoreRaycastLayer };
            doorway.transform.SetParent(room);
            doorway.transform.position = new Vector3(-10.3f, k_StreetTop, 77f);
            var doorLeaves = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float towardMiddle = i == 0 ? 1f : -1f;
                var hinge = new GameObject(i == 0 ? "GuestLeaf_South" : "GuestLeaf_North") { layer = k_IgnoreRaycastLayer };
                hinge.transform.SetParent(doorway.transform);
                hinge.transform.position = doorway.transform.position - Vector3.forward * towardMiddle;
                doorLeaves[i] = hinge.transform;
                var look = City2Model(hinge.transform, i == 0 ? "EC2_GuestDoorS" : "EC2_GuestDoorN", hinge.transform.position, 90f);
                if (look == null)
                {
                    look = City2Model(hinge.transform, i == 0 ? "EC2_RoomLeafW" : "EC2_RoomLeafE", hinge.transform.position, 90f);
                    if (look != null)
                        look.transform.localScale = new Vector3(1f / 1.5f, 2.26f / 4f, 0.6f);
                }
                var solid = hinge.AddComponent<BoxCollider>();
                solid.center = new Vector3(0f, 1.13f, towardMiddle * 0.5f);
                solid.size = new Vector3(0.14f, 2.26f, 1f);
            }
            doorway.AddComponent<AutoDoor>().Configure(doorLeaves, new[] { -92f, 92f }, 1f);
            var door = Slab("WardrobeDoor", room, room.InverseTransformPoint(new Vector3(-16.47f, 1.22f, 74.44f)), new Vector3(0.6f, 1.9f, 0.05f), null, null, collider: true);
            door.GetComponent<Renderer>().enabled = false;
            door.layer = k_HouseLayer;
            var table = new GameObject("BedsideTable") { layer = k_HouseLayer };
            table.transform.SetParent(room);
            table.transform.position = new Vector3(-14.95f, 0f, 79.25f);
            var capsule = table.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.6f, 0f);
            capsule.radius = 0.27f;
            capsule.height = 1.2f;
        }

        /// <summary>
        /// The room behind the gate, modelled (ec_gate.gate_room, ART-153), with its door's leaves. The old boxes stay as its walls, roof, table and leaves, solid and
        /// unseen. New and solid: each pilaster. Not solid: the lamp, the gems, the floor's inlay.
        /// </summary>
        static void DressCity2Room(Transform room, Transform[] leaves)
        {
            City2Model(room, "EC2_GateRoom", Vector3.zero, 0f);
            for (int i = 0; i < 2; i++)
            {
                foreach (var part in leaves[i].GetComponentsInChildren<Renderer>())
                    part.enabled = false;
                City2Model(leaves[i], i == 0 ? "EC2_RoomLeafW" : "EC2_RoomLeafE", leaves[i].position, 0f);
            }
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { 1.1f, 3.345f, 5.505f, 7.75f })
                {
                    var pier = Slab("RoomPilaster", room, room.InverseTransformPoint(new Vector3(side * 2.84f, 2.5f, z)), new Vector3(0.32f, 5f, 0.54f), null, null, collider: true);
                    pier.GetComponent<Renderer>().enabled = false;
                    pier.layer = k_HouseLayer;
                }
        }

        /// <summary>The palace door's two leaves on their hinges, solid, swung by the director as the old boxes were.</summary>
        static Transform[] City2PalaceLeaves(Transform under, Vector3 centreGround)
        {
            var leaves = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var hinge = new GameObject("PalaceLeaf" + (i == 0 ? "_Left" : "_Right")) { layer = k_IgnoreRaycastLayer };
                hinge.transform.SetParent(under);
                hinge.transform.position = centreGround + new Vector3(side * k_City2DoorWidth / 2f, 0f, 0f);
                var leaf = City2Model(hinge.transform, i == 0 ? "EC2_PalaceLeafW" : "EC2_PalaceLeafE", hinge.transform.position, 0f);
                FitBox(hinge.transform, leaf);
                CarveLeaf(hinge.transform);
                leaves[i] = hinge.transform;
            }
            return leaves;
        }

        /// <summary>The ground outside the walls past where she can walk, seen from the road: no collider, a coarse grid, a hair under the near ground's edge.</summary>
        static void BuildCh6FarGround(Transform parent, string material)
        {
            const int west = -260, east = 260, south = -200, north = 220, step = 5;
            int across = (east - west) / step, deep = (north - south) / step;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int j = 0; j <= deep; j++)
                for (int i = 0; i <= across; i++)
                {
                    float x = west + i * step, z = south + j * step;
                    bool inNear = Mathf.Abs(x) < 59f && z > -69f;
                    vertices.Add(OnGround6(x, z, inNear ? -0.25f : -0.03f));
                    // The same scale as the near ground's UVs, so the texture doesn't jump at the seam.
                    uvs.Add(new Vector2((x + 60f) / 120f, (z + 70f) / 200f));
                }
            for (int j = 0; j < deep; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * (across + 1) + i, c = a + across + 1;
                    triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                }
            var mesh = new Mesh { name = "Ch6_FarGround", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var ground = new GameObject("FarGround", typeof(MeshFilter), typeof(MeshRenderer));
            ground.transform.SetParent(parent);
            ground.layer = k_HouseLayer;
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<Renderer>().sharedMaterial = s_Materials[material];
        }
    }
}
