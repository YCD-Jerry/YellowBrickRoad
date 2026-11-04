using System;
using System.Collections.Generic;
using UnityEditor;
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
                var ashlar = Art(k_City2Art + "/T_EC_Ashlar_BaseColor.png");
                Stone("EC_Marble", ashlar, new Color(0.34f, 0.72f, 0.5f), 4.8f, 0.62f);
                var veins = Art(k_City2Art + "/T_EC_Veins_BaseColor.png");
                var jade = Stone("EC_Jade", veins, new Color(0.42f, 0.9f, 0.62f), 7f, 0.8f);
                jade.SetColor("_Glow", new Color(0.12f, 0.6f, 0.36f));
                jade.SetFloat("_GlowPower", 2.4f);
                Stone("EC_Trim", veins, new Color(1.02f, 1.04f, 0.88f), 3f, 0.55f);
                Stone("EC_Ivory", ashlar, new Color(1f, 1.02f, 0.9f), 4.8f, 0.6f);
                Stone("EC_Verde", Art(k_City2Art + "/T_EC_Veins_BaseColor.png"), new Color(0.08f, 0.36f, 0.21f), 3f, 0.86f);
                Stone("EC_Deep", Texture2D.whiteTexture, new Color(0.025f, 0.1f, 0.07f), 0f, 0.4f);
                // Not fully metal: with nothing bright to reflect, pure metal goes black against a deep sky.
                var gold = Stone("EC_Gold", Texture2D.whiteTexture, new Color(1f, 0.66f, 0.2f), 0f, 0.74f);
                gold.SetFloat("_Metallic", 0.55f);
                gold.SetColor("_Emission", new Color(0.2f, 0.13f, 0.03f));
                var glass = Stone("EC_Glass", Art(k_City2Art + "/T_EC_Quarries_BaseColor.png"), new Color(0.75f, 0.95f, 0.8f), 0f, 0.93f);
                glass.SetTextureScale("_BaseMap", new Vector2(0.7f, 0.7f));
                glass.SetColor("_Emission", new Color(0.03f, 0.13f, 0.08f));
                var emerald = Stone("EC_Emerald", Texture2D.whiteTexture, new Color(0.008f, 0.34f, 0.13f), 0f, 0.96f);
                emerald.SetColor("_Emission", new Color(0.01f, 0.2f, 0.08f));
                emerald.SetColor("_Glow", new Color(0.16f, 0.95f, 0.45f));
                emerald.SetFloat("_GlowPower", 2.6f);
                emerald.SetFloat("_FogAmount", 0.5f);
                emerald.SetFloat("_Ao", 0.3f);
                Stone("EC_DomeTile", Art(k_City2Art + "/T_EC_DomeScale_BaseColor.png"), Color.white, 0f, 0.82f);
                var mosaic = Stone("EC_Mosaic", Art(k_City2Art + "/T_EC_Mosaic_BaseColor.png"), Color.white, 0f, 0.68f);
                mosaic.SetColor("_Emission", new Color(0.02f, 0.16f, 0.09f));
                mosaic.SetColor("_Glow", new Color(0.14f, 0.75f, 0.42f));
                mosaic.SetFloat("_GlowPower", 2.2f);
                mosaic.SetFloat("_FogAmount", 0.35f);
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
        static void BuildCity2Skyline(Transform city)
        {
            var root = new GameObject("Skyline2") { layer = k_HouseLayer }.transform;
            root.SetParent(city);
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
                    Solid("PortalPier", new Vector3(side * (inner + half) / 2f, height / 2f, (z0 + z1) / 2f), new Vector3(half - inner, height, z1 - z0));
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
