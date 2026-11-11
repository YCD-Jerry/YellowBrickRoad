using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>
    /// Chapter 7's graybox castle, the Monkeys, the rock and the tree, for the 建模 session and Tripo to replace (docs/chapters/ch7_assets.md).
    /// Colliders: walls, gate, towers, kitchen walls and roof, stove, hearth, table, cupboard, cage, well, pillars, pail, rock and tree trunk solid. The Witch, the Monkeys and the Winkies solid (capsule, kinematic, ignored layer). Bedroll, broom, pot, loaf, clothes, straw, puddle, beam and bar not solid.
    /// </summary>
    public static partial class Ch0GrayboxBuilder
    {
        static GameObject Ch7Solid(string name, Transform parent, Vector3 at, Vector3 size, string material) => Box(name, parent, at + Vector3.up * size.y * 0.5f, size, material);

        static GameObject Ch7Wall(string name, Transform parent, Vector3 at, Vector3 size, string material = "Ch7_Stone")
        {
            var wall = Ch7Solid(name, parent, at, size, material);
            wall.layer = k_HouseLayer;      // the camera stays this side of it
            return wall;
        }

        static GameObject Ch7Prop(string name, Transform parent, Vector3 at, Vector3 size, string material)
        {
            var prop = Box(name, parent, at + Vector3.up * size.y * 0.5f, size, material, false);
            prop.layer = k_IgnoreRaycastLayer;
            return prop;
        }

        /// <summary>One of the 建模 session's props (Ch7PropArt): an instance at the parent's own origin, on the ignored layer, with no colliders of its own.</summary>
        const float k_WellAcross = 1.76f, k_WellShaft = 1.2f;

        const float k_TreeCut = 0.62f;
        // N-192: never shorter than Dorothy (user, 2026-10-27); her crown 1.42 m against Dorothy's 1.38, still bent and thin.
        const float k_WitchHeight = 1.45f, k_WitchBuilt = 1.3f /* figure_build makes her 1.3 m */, k_WitchChestFront = 0.11f, k_WitchCrown = 0.1f, k_WitchEyeAbove = 0.07f;

        /// <summary>
        /// The 建模 session's castle, yard and kitchen (docs/reviews/ch7-castle/README.md), over the grey boxes: the boxes keep their colliders and lose their looks. Nothing changes until its models are in.
        /// Solid: the boxes as before (walls, towers, gate, kitchen walls, stove, hearth, pillars, table, cupboard, pail), the kitchen door, the woodpile, the firewood basket and the water butt a box each.
        /// Not solid: the paving, roofs, banners, embers, pot, kettle, broom, ash, pallet and bread.
        /// </summary>
        static void DressCh7Castle(Ch7Director director, Transform castle, (Transform grime, Transform ash, GameObject fire) jobs,
            (GameObject pot, GameObject kettle, GameObject broom, GameObject table, GameObject cupboard, GameObject bed, GameObject bread, GameObject loaf, GameObject pail, GameObject pailWater) things)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch7PropArt.Dir}/Castle/SM_CastleWalls.fbx") == null)
                return;
            void Unseen(GameObject grey)
            {
                if (grey.TryGetComponent<MeshRenderer>(out var renderer))
                    Object.DestroyImmediate(renderer);
                if (grey.TryGetComponent<MeshFilter>(out var filter))
                    Object.DestroyImmediate(filter);
            }
            Transform Deep(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new System.Exception($"Chapter 7: no {name} in {root.name}");
            void Solid(Transform part)
            {
                part.gameObject.layer = 0;
                part.gameObject.AddComponent<BoxCollider>();
            }
            void WalkOn(MeshFilter floor)
            {
                var probe = floor.gameObject.AddComponent<MeshCollider>();
                probe.sharedMesh = floor.sharedMesh;
                var box = floor.GetComponent<MeshRenderer>().bounds;
                var tops = new List<float>();
                for (int i = 0; i < 15; i++)
                    for (int j = 0; j < 15; j++)
                    {
                        var at = new Vector3(Mathf.Lerp(box.min.x, box.max.x, (i + 0.5f) / 15f), box.max.y + 1f, Mathf.Lerp(box.min.z, box.max.z, (j + 0.5f) / 15f));
                        if (probe.Raycast(new Ray(at, Vector3.down), out var hit, 3f))
                            tops.Add(hit.point.y);
                    }
                Object.DestroyImmediate(probe);
                if (tops.Count == 0)
                    return;
                tops.Sort();
                float top = tops[tops.Count / 2];
                var slab = new GameObject(floor.name + "Walk").transform;
                slab.SetParent(floor.transform.parent, true);
                slab.position = new Vector3(box.center.x, top - 0.05f, box.center.z);
                var solid = slab.gameObject.AddComponent<BoxCollider>();
                var scale = slab.lossyScale;
                solid.size = new Vector3(box.size.x / scale.x, 0.1f / scale.y, box.size.z / scale.z);
                Debug.Log($"[YBR] Chapter 7: {floor.name} walked on at {top:F3} m ({tops.Count} rays)");
            }
            GameObject Place(string model, Transform parent, Vector3 at)
            {
                var holder = new GameObject(model).transform;
                holder.SetParent(parent, false);
                holder.SetPositionAndRotation(at, Quaternion.identity);
                var scale = parent.lossyScale;
                holder.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                var instance = Ch7Model($"Castle/{model}", holder);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                return instance;
            }
            // The grey box stays for its collider and what the story turns on and off; the model goes under it.
            GameObject Dress(GameObject grey, string model, Vector3 at)
            {
                Unseen(grey);
                // Whatever stands on the floor stands on the flagstones' slab (N-192); the ray starts inside the grey box, so it doesn't see it.
                if (at.y == 0f)
                {
                    Physics.SyncTransforms();
                    if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out var hit, 1f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        at.y = hit.point.y;
                }
                return Place(model, grey.transform, at);
            }

            // N-195/N-213: 30 m more to the west for the maze: 建模's walls already 60 m long and the west half's paving (in the yard, so it is walked on below);
            // the two sliced copies of the old walls only while those are missing.
            bool longWalls = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch7PropArt.Dir}/Castle/SM_CastleWalls_v2.fbx") != null;
            var castleWalls = Place(longWalls ? "SM_CastleWalls_v2" : "SM_CastleWalls", castle, new Vector3(-205f, 0f, 0f));
            var yard = Place("SM_CastleYard", castle, new Vector3(-205f, 0f, 0f));
            DropPillar(Deep(yard.transform, "Pillars").GetComponent<MeshFilter>(), new Vector2(-201f, 1f));
            if (longWalls)
                Place("SM_CastleYardWest", castle, new Vector3(-205f, 0f, 0f)).transform.SetParent(yard.transform, true);
            else
                Ch7CastleWest(castle, castleWalls, yard);
            var kitchen = Place("SM_CastleKitchen", castle, new Vector3(-205f, 0f, 0f));
            foreach (Transform grey in castle.Cast<Transform>().ToArray())
                if (grey.name == "YardFloor")
                    Object.DestroyImmediate(grey.gameObject);
                else if (grey.name is "WallNorth" or "WallSouth" or "WallWest" or "WallEastN" or "WallEastS" or "Gate" or "GateTop" or "Tower" or "Stove" or "Hearth" or "Pillar" || grey.name.StartsWith("Kitchen"))
                    Unseen(grey.gameObject);
            Solid(Deep(yard.transform, "WoodPile"));
            // N-192: the flagstones stand 4 to 7 cm proud of the waste's ground, and she walked on the ground, feet in the stone. A thin solid slab under each
            // floor, its top where most of the stones' tops are (the median of a grid of rays), so the controller and the NavMesh stand on the stone.
            foreach (var floor in yard.GetComponentsInChildren<MeshFilter>(true).Concat(kitchen.GetComponentsInChildren<MeshFilter>(true))
                         .Where(f => f.name.Contains("Paving") || f.name.Contains("Floor")))
                WalkOn(floor);
            // The kitchen door stands open against the wall inside, solid.
            var door = Deep(kitchen.transform, "KitchenDoor");
            door.localRotation *= Quaternion.Euler(0f, -85f, 0f);
            Solid(door);

            var cupboard = Dress(things.cupboard, "SM_KitchenCupboard", new Vector3(-211.5f, 0f, 7f));
            var doors = new[] { Deep(cupboard.transform, "DoorR"), Deep(cupboard.transform, "DoorL") };
            SetArray(director, "m_CupboardDoors", doors.Cast<Object>().ToArray());
            Dress(things.table, "SM_KitchenTable", new Vector3(-205f, 0f, 10.6f));
            var pot = Dress(things.pot, "SM_KitchenPot", new Vector3(-200.3f, 0.91f, 12.6f));
            var kettle = Dress(things.kettle, "SM_KitchenKettle", new Vector3(-199.6f, 0.91f, 12.6f));
            // The grime is the pot's and kettle's own dirty skin, under the one switch the scrubbing turns off.
            foreach (Transform old in jobs.grime.Cast<Transform>().ToArray())
                Object.DestroyImmediate(old.gameObject);
            Deep(pot.transform, "PotGrime").SetParent(jobs.grime, true);
            Deep(kettle.transform, "KettleGrime").SetParent(jobs.grime, true);
            Dress(things.broom, "SM_Broom", new Vector3(-199f, 0f, 5.6f));
            // The ash, a pile where each grey patch was, the three in turn.
            int pile = 0;
            foreach (Transform patch in jobs.ash.Cast<Transform>().ToArray())
            {
                var at = new Vector3(patch.position.x, 0f, patch.position.z);
                var piles = Dress(patch.gameObject, "SM_AshPiles", at);
                string keep = "Ash" + "ABC"[pile++ % 3];
                foreach (var one in piles.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Ash") && t.name != keep).ToArray())
                    Object.DestroyImmediate(one.gameObject);
                Deep(piles.transform, keep).position = piles.transform.parent.position;   // "at", on the slab
            }
            // The fire sits in the hearth now, back from its mouth, on the logs: the embers glow there, so the box is not seen; how high it burns is the hearth's light, brought to the hearth's mouth.
            jobs.fire.transform.position = new Vector3(-210.6f, 0.05f, 12.45f);
            Unseen(jobs.fire);
            castle.Find("HearthLight").position = new Vector3(-210.6f, 0.7f, 11.6f);
            // Flames on the logs, small and many in added light (as the Head of Oz's fire, ch. 6): low and thin till she feeds it.
            var flame = WitchSmoke(castle, "Ch7_HearthFlame");
            flame.name = "HearthFlame";
            flame.transform.position = new Vector3(-210.6f, 0.12f, 12.45f);
            var main = flame.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.6f, 0.62f, 0.1f, 1f), new Color(1.3f, 0.3f, 0.04f, 1f));
            main.gravityModifier = -0.1f;
            main.maxParticles = 300;
            var rate = flame.emission;
            rate.SetBursts(new ParticleSystem.Burst[0]);
            rate.rateOverTime = 90f;
            var shape = flame.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.6f, 0.3f, 0.05f);
            shape.rotation = new Vector3(-90f, 0f, 0f);     // a box shape sends them along its +z: up
            shape.position = Vector3.zero;
            var noise = flame.noise;
            noise.strength = 0.12f;
            var fade = flame.colorOverLifetime;
            var keys = new Gradient();
            keys.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.62f, 0.32f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = keys;
            var look = flame.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            look.SetFloat("_Blend", 2f);
            look.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            look.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            look.SetInt("_DstBlendAlpha", (int)UnityEngine.Rendering.BlendMode.One);     // what Unity's own check writes, so the file stops changing between rebuilds
            EditorUtility.SetDirty(look);
            Set(director, "m_Flame", flame);
            Place("SM_HearthLogs", castle, new Vector3(-210.6f, 0f, 12.45f));
            foreach (var renderer in Place("SM_FirewoodBasket", castle, new Vector3(-208.9f, 0f, 12.6f)).GetComponentsInChildren<MeshRenderer>())
                Solid(renderer.transform);
            foreach (var renderer in Place("SM_WaterButt", castle, new Vector3(-209.6f, 0f, 5.9f)).GetComponentsInChildren<MeshRenderer>())
                Solid(renderer.transform);
            Dress(things.pail, "SM_Pail", new Vector3(-203.2f, 0f, 4.3f));
            Unseen(things.pailWater);
            Dress(things.bed, "SM_StrawPallet", new Vector3(-200.4f, 0f, 8.8f));
            // N-263: the project's bread (Chapter 1's SM_Bread, origin at its foot), on the table top (0.8), under the grey boxes the story turns on and off.
            GameObject Bread(GameObject grey, Vector3 at, float yaw)
            {
                Unseen(grey);
                const string folder = "Assets/_Project/Art/Props";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/SM_Bread.fbx");
                if (model == null)
                    return Place("SM_Loaf", grey.transform, at);
                // On whatever is on the table there (the kitchen model's chopping board): a ray down onto any model under the spot, through a collider made for it.
                float top = at.y;
                foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    if (f.sharedMesh == null || !f.TryGetComponent<MeshRenderer>(out var shown) || f.transform.IsChildOf(grey.transform))
                        continue;
                    var b = shown.bounds;
                    if (at.x < b.min.x || at.x > b.max.x || at.z < b.min.z || at.z > b.max.z || b.min.y > at.y + 0.3f || b.max.y < at.y)
                        continue;
                    var probe = f.gameObject.AddComponent<MeshCollider>();
                    probe.sharedMesh = f.sharedMesh;
                    if (probe.Raycast(new Ray(new Vector3(at.x, at.y + 0.3f, at.z), Vector3.down), out var hit, 0.35f))
                        top = Mathf.Max(top, hit.point.y);
                    Object.DestroyImmediate(probe);
                }
                at.y = top;
                var holder = new GameObject("SM_Bread").transform;
                holder.SetParent(grey.transform, false);
                holder.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                var scale = grey.transform.lossyScale;
                holder.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                var bread = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
                PrefabUtility.UnpackPrefabInstance(bread, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "/M_Bread.mat");
                foreach (var renderer in bread.GetComponentsInChildren<Renderer>())
                {
                    if (material != null)
                        renderer.sharedMaterial = material;
                    renderer.gameObject.layer = grey.layer;
                }
                foreach (var c in bread.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                return bread;
            }
            Bread(things.bread, new Vector3(-205.5f, 0.8f, 10.6f), 12f);
            Bread(things.loaf, new Vector3(-204.4f, 0.8f, 10.9f), -20f);
        }

        static GameObject Ch7Model(string model, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch7PropArt.Dir}/{model}.fbx");
            if (asset == null)
                throw new System.Exception($"Chapter 7: no {model}");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = k_IgnoreRaycastLayer;
                foreach (var c in t.GetComponents<Collider>())
                    Object.DestroyImmediate(c);
            }
            return instance;
        }

        /// <summary>Round water, or a rope: a cylinder without its collider, upright at this world point.</summary>
        static GameObject Ch7Round(string name, Transform parent, Vector3 at, float across, float high, string material)
        {
            var round = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            round.name = name;
            Object.DestroyImmediate(round.GetComponent<Collider>());
            round.layer = k_IgnoreRaycastLayer;
            round.transform.SetParent(parent, false);
            round.transform.SetPositionAndRotation(at, Quaternion.identity);
            round.transform.localScale = new Vector3(across, high * 0.5f, across);     // the cylinder is 2 high
            round.GetComponent<Renderer>().sharedMaterial = Mat(material, Color.white);
            return round;
        }

        /// <summary>
        /// The Winkies' gifts (book XIII) on the people they were given to, shown by the director after the gift page. None solid.
        /// The collars are already turned for their wearers: on the bone, in the model's frame at its rest pose.
        /// </summary>
        static void BuildCh7Gifts(Ch7Director director, Transform player, Transform toto, Transform scarecrow, Transform tin, Transform lion)
        {
            var gifts = new List<Object>();
            Animator Rig(Transform figure) => figure.GetComponentInChildren<Animator>(true);
            Transform Named(Transform figure, string part) => figure.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.ToLowerInvariant().Contains(part) && !t.name.ToLowerInvariant().EndsWith("_end"))
                .OrderBy(t => t.GetComponentsInParent<Transform>(true).Length).FirstOrDefault() ?? throw new System.Exception($"Chapter 7: {figure.name} has no bone {part}");
            void On(string model, Transform bone, Vector3 world, Quaternion rotation)
            {
                var mount = BoneMount(model + "Mount", bone, world, rotation);
                Ch7Model(model, mount);
                mount.gameObject.SetActive(false);
                gifts.Add(mount.gameObject);
            }

            var lionHead = Named(lion, "head_1");
            On("SM_GiftCollarLion", lionHead, lionHead.position, Rig(lion).transform.rotation);
            var totoNeck = Named(toto, "neck");
            On("SM_GiftCollarToto", totoNeck, totoNeck.position, Rig(toto).transform.rotation);
            totoNeck.Find("SM_GiftCollarTotoMount").localPosition = new Vector3(0f, -0.0107f, -0.016f);

            var wrist = Rig(player).GetBoneTransform(HumanBodyBones.LeftHand);
            On("SM_GiftBracelet", wrist, wrist.position, wrist.rotation);
            var bracelet = wrist.Find("SM_GiftBraceletMount");
            bracelet.SetLocalPositionAndRotation(new Vector3(0.0624f, -2.1475f, -0.1169f), Quaternion.Euler(359.18f, 270.51f, 177.92f));

            // The silver axe in the fist where the old one was: the same frame.
            var grip = Named(tin, "axegrip");
            var oldAxe = grip.Find("SM_TinAxe") ?? throw new System.Exception("Chapter 7: no SM_TinAxe in his fist");
            var newAxe = Ch7Model("SM_GiftAxe", grip);
            // Turned about the haft: the old axe has two blades, this has one, and sampled through the chop its edge has to lead the blow.
            newAxe.transform.SetLocalPositionAndRotation(oldAxe.localPosition, oldAxe.localRotation * Quaternion.Euler(0f, 180f, 0f));
            newAxe.SetActive(false);
            gifts.Add(newAxe);
            Set(director, "m_OldAxe", oldAxe.gameObject);
            // The oil-can by its handle in his free hand; the handle is 9 cm to the can's -x and 12 cm up its foot.
            var canHand = Rig(tin).GetBoneTransform(HumanBodyBones.LeftHand);
            var fist = canHand.position + (canHand.position - Rig(tin).GetBoneTransform(HumanBodyBones.LeftLowerArm).position).normalized * 0.08f;
            On("SM_GiftOilCan", canHand, fist + tin.rotation * new Vector3(0.09f, -0.12f, 0f), tin.rotation);

            var stick = Ch7Model("SM_GiftStick", scarecrow);
            stick.AddComponent<Ch7HeldUpright>().Configure(Rig(scarecrow).GetBoneTransform(HumanBodyBones.RightHand), scarecrow);
            stick.SetActive(false);
            gifts.Add(stick);
            SetArray(director, "m_Gifts", gifts.ToArray());
        }

        static GameObject Ch7Air(string name, Transform parent, Vector3 at, string clip, bool active)
        {
            var voice = new GameObject(name);
            voice.transform.SetParent(parent);
            voice.transform.position = at;
            var source = voice.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioArt.Ch7Folder}/{clip}.ogg");
            if (source.clip == null)
                throw new System.Exception($"Chapter 7: no {clip}");
            source.loop = true;
            source.playOnAwake = true;      // it comes and goes with the time of day: playing again each time it wakes
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 26f;
            source.maxDistance = 60f;
            source.dopplerLevel = 0f;
            voice.AddComponent<YBR.Audio.AmbientLoop>().Configure(0.8f);
            voice.SetActive(active);
            return voice;
        }

        static void BuildCh7Castle(Ch7Director director, Transform parent, CameraLookDriver look, Transform player)
        {
            // The castle's air and the night yard, heard from the castle only (AMB-70, AMB-71).
            var yardMiddle = new Vector3(-205f, 3f, 0f);
            Set(director, "m_CastleAir", Ch7Air("CastleAir", parent, yardMiddle, "AMB-70_castle_a", true));
            Set(director, "m_NightAir", Ch7Air("NightAir", parent, yardMiddle, "AMB-71_night_yard_a", false));
            // The Yellow Castle (book XII): a handsome yellow palace, not a black tower.
            Mat("Ch7_Stone", new Color(0.84f, 0.67f, 0.28f));
            Mat("Ch7_StoneDark", new Color(0.76f, 0.56f, 0.2f));
            Mat("Ch7_Floor", new Color(0.72f, 0.62f, 0.42f));
            Mat("Ch7_Wood", new Color(0.4f, 0.28f, 0.17f));
            Mat("Ch7_Iron", new Color(0.15f, 0.15f, 0.17f));
            Mat("Ch7_Bread", new Color(0.72f, 0.5f, 0.24f));
            Mat("Ch7_Black", new Color(0.05f, 0.05f, 0.06f));
            Mat("Ch7_Pale", new Color(0.78f, 0.74f, 0.66f));
            Mat("Ch7_Monkey", new Color(0.32f, 0.22f, 0.14f));
            Mat("Ch7_MonkeyWing", new Color(0.2f, 0.16f, 0.13f));
            Mat("Ch7_Gold", new Color(0.95f, 0.72f, 0.2f));
            Mat("Ch7_Water", new Color(0.32f, 0.5f, 0.68f));
            Mat("Ch7_Mess", new Color(0.2f, 0.16f, 0.14f));
            Mat("Ch7_Clothes", new Color(0.3f, 0.42f, 0.56f));
            var glow = Mat("Ch7_Glow", new Color(1f, 0.88f, 0.5f));
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            glow.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.4f) * 3f);
            EditorUtility.SetDirty(glow);

            var castle = new GameObject("WitchCastle").transform;
            castle.SetParent(parent);

            // ---- The yard: x -250 to -190 since N-195 (the maze's half west of -222), z -14 to 14; the gate in the east wall stays shut ----
            Box("YardFloor", castle, new Vector3(-205f, 0.01f, 0f), new Vector3(30f, 0.02f, 28f), "Ch7_Floor", false);
            Ch7Wall("WallNorth", castle, new Vector3(-220f, 0f, 14.5f), new Vector3(61f, 7f, 1f));
            Ch7Wall("WallSouth", castle, new Vector3(-220f, 0f, -14.5f), new Vector3(61f, 7f, 1f));
            Ch7Wall("WallWest", castle, new Vector3(-250.5f, 0f, 0f), new Vector3(1f, 7f, 30f));
            Ch7Wall("WallEastN", castle, new Vector3(-189.5f, 0f, 8.25f), new Vector3(1f, 7f, 12.5f));
            Ch7Wall("WallEastS", castle, new Vector3(-189.5f, 0f, -8.25f), new Vector3(1f, 7f, 12.5f));
            Ch7Wall("Gate", castle, new Vector3(-189.5f, 0f, 0f), new Vector3(0.8f, 5f, 4f), "Ch7_Wood");
            Ch7Wall("GateTop", castle, new Vector3(-189.5f, 5f, 0f), new Vector3(1f, 2f, 4f));
            // The towers: the four corners; the sliced stand-in also keeps the old west pair halfway along (N-213: 建模's long walls have only the corners).
            bool midTowers = AssetDatabase.LoadAssetAtPath<GameObject>($"{Ch7PropArt.Dir}/Castle/SM_CastleWalls_v2.fbx") == null;
            foreach (var (x, z) in new[] { (-189.5f, 14.5f), (-189.5f, -14.5f), (-220.5f, 14.5f), (-220.5f, -14.5f), (-250.5f, 14.5f), (-250.5f, -14.5f) })
                if (midTowers || x != -220.5f)
                    Ch7Wall("Tower", castle, new Vector3(x, 0f, z), new Vector3(4f, 11f, 4f), "Ch7_StoneDark");

            // ---- The kitchen, against the north wall, with a door in its south side ----
            Ch7Wall("KitchenWest", castle, new Vector3(-212f, 0f, 9.5f), new Vector3(0.4f, 3.2f, 9f));
            Ch7Wall("KitchenEast", castle, new Vector3(-198f, 0f, 9.5f), new Vector3(0.4f, 3.2f, 9f));
            Ch7Wall("KitchenSouthW", castle, new Vector3(-209f, 0f, 5f), new Vector3(6.2f, 3.2f, 0.4f));
            Ch7Wall("KitchenSouthE", castle, new Vector3(-201f, 0f, 5f), new Vector3(6.2f, 3.2f, 0.4f));
            Ch7Wall("KitchenLintel", castle, new Vector3(-205f, 2.5f, 5f), new Vector3(1.8f, 0.7f, 0.4f));
            Ch7Wall("KitchenRoof", castle, new Vector3(-205f, 3.2f, 9.5f), new Vector3(14.4f, 0.3f, 9.4f), "Ch7_StoneDark");
            RoomZone6("KitchenZone", castle, new Vector3(-205f, 1.6f, 9.5f), new Vector3(13.6f, 3.2f, 8.6f), look, 2.6f, 25f);

            var stove = Ch7Solid("Stove", castle, new Vector3(-200f, 0f, 12.6f), new Vector3(1.6f, 0.9f, 1f), "Ch7_Iron");
            Mat("Ch7_Ash", new Color(0.2f, 0.18f, 0.17f));
            // The jobs show when they're done (N-168): grime off the pot and kettle, the ash off the floor, the fire up.
            Mat("Ch7_Copper", new Color(0.82f, 0.48f, 0.26f)).SetFloat("_Smoothness", 0.8f);
            var pot = Ch7Prop("Pot", castle, new Vector3(-200.3f, 0.9f, 12.6f), new Vector3(0.5f, 0.35f, 0.5f), "Ch7_Copper");
            var kettle = Ch7Prop("Kettle", castle, new Vector3(-199.6f, 0.9f, 12.6f), new Vector3(0.3f, 0.3f, 0.3f), "Ch7_Copper");
            var grime = new GameObject("Grime").transform;
            grime.SetParent(castle);
            Ch7Prop("OnPot", grime, new Vector3(-200.3f, 0.895f, 12.6f), new Vector3(0.52f, 0.37f, 0.52f), "Ch7_Ash");
            Ch7Prop("OnKettle", grime, new Vector3(-199.6f, 0.895f, 12.6f), new Vector3(0.32f, 0.32f, 0.32f), "Ch7_Ash");
            Set(director, "m_Grime", grime.gameObject);
            var ash = new GameObject("FloorAsh").transform;
            ash.SetParent(castle);
            foreach (var (x, z, wide) in new[] { (-201.5f, 7.5f, 0.9f), (-203.6f, 8.8f, 0.6f), (-205.2f, 7f, 1.1f), (-207.4f, 8.4f, 0.7f), (-202.6f, 10.4f, 0.5f), (-208.6f, 6.4f, 0.8f), (-206.3f, 5.6f, 0.5f) })
                Ch7Prop("Ash", ash, new Vector3(x, 0.01f, z), new Vector3(wide, 0.012f, wide * 0.7f), "Ch7_Ash");
            Set(director, "m_FloorAsh", ash.gameObject);
            var hearth = Ch7Solid("Hearth", castle, new Vector3(-210.6f, 0f, 12.6f), new Vector3(1.8f, 1.5f, 1f), "Ch7_StoneDark");
            var fire = Ch7Prop("Fire", castle, new Vector3(-210.6f, 0.05f, 11.9f), new Vector3(0.7f, 0.35f, 0.4f), "Ch7_Glow");
            Set(director, "m_Fire", fire.transform);
            var hearthLight = new GameObject("HearthLight").AddComponent<Light>();
            hearthLight.transform.SetParent(castle);
            hearthLight.transform.position = new Vector3(-208.6f, 1.2f, 10.4f);
            hearthLight.type = LightType.Point;
            hearthLight.color = new Color(1f, 0.62f, 0.3f);
            hearthLight.range = 13f;
            hearthLight.intensity = 3f;
            var table = Ch7Solid("Table", castle, new Vector3(-205f, 0f, 10.6f), new Vector3(2.2f, 0.8f, 1f), "Ch7_Wood");
            var bread = Ch7Prop("BreadForLion", castle, new Vector3(-205.5f, 0.8f, 10.6f), new Vector3(0.32f, 0.14f, 0.18f), "Ch7_Bread");
            var loaf = Ch7Prop("LoafToKeep", castle, new Vector3(-204.4f, 0.8f, 10.9f), new Vector3(0.26f, 0.13f, 0.16f), "Ch7_Bread");
            var cupboard = Ch7Solid("Cupboard", castle, new Vector3(-211.2f, 0f, 7f), new Vector3(0.8f, 2f, 1.6f), "Ch7_Wood");
            var broom = Ch7Prop("Broom", castle, new Vector3(-199f, 0f, 6.2f), new Vector3(0.1f, 1.5f, 0.1f), "Ch7_Wood");
            var bed = Ch7Prop("Bedroll", castle, new Vector3(-200.4f, 0f, 8.8f), new Vector3(1.6f, 0.12f, 0.8f), "Ch7_Pale");
            // The pail that always stands by the kitchen door: she is afraid of water, and it is there (the outline).
            var pailAtDoor = Ch7Solid("PailAtDoor", castle, new Vector3(-203.2f, 0f, 4.3f), new Vector3(0.4f, 0.42f, 0.4f), "Ch7_Wood");
            var pailAtDoorWater = Ch7Prop("PailWater", castle, new Vector3(-203.2f, 0.42f, 4.3f), new Vector3(0.34f, 0.01f, 0.34f), "Ch7_Water");

            // Cover from her eye.
            // N-266: not the one at (-201, 1) any more (it stood between Dorothy and the Tin Woodman at the Winkies' talk); its stone is cut out of the yard model.
            foreach (var (x, z) in new[] { (-213f, -6f), (-207.5f, -1.5f), (-210f, -11f), (-193f, -8f) })
                Ch7Solid("Pillar", castle, new Vector3(x, 0f, z), new Vector3(0.9f, 4f, 0.9f), "Ch7_Stone");

            // ---- The cage, in the yard, its door to the yard's middle (+z). SM_LionCage's origin is on the ground at its middle ----
            var cage = new GameObject("Cage").transform;
            cage.SetParent(castle);
            var cageAt = Ch7Director.k_Cage;
            cage.position = cageAt;
            Ch7Model("SM_LionCage", cage);
            var harness = new GameObject("Harness").transform;
            harness.SetParent(cage);
            harness.SetPositionAndRotation(cageAt + new Vector3(2.8f, 0f, 2.6f), Quaternion.Euler(0f, 200f, 0f));
            Ch7Model("SM_LionHarness", harness);
            // One box of air per side of bars, so nobody walks through them.
            Box("CageFloor", cage, cageAt + Vector3.up * 0.11f, new Vector3(4.2f, 0.22f, 3.2f), null, true, false);
            Box("CageSolidW", cage, cageAt + new Vector3(-2.18f, 1.45f, 0f), new Vector3(0.2f, 2.9f, 3.54f), null, true, false);
            Box("CageSolidE", cage, cageAt + new Vector3(2.18f, 1.45f, 0f), new Vector3(0.2f, 2.9f, 3.54f), null, true, false);
            Box("CageSolidS", cage, cageAt + new Vector3(0f, 1.45f, -1.68f), new Vector3(4.54f, 2.9f, 0.2f), null, true, false);
            Box("CageSolidNW", cage, cageAt + new Vector3(-1.5f, 1.45f, 1.68f), new Vector3(1.56f, 2.9f, 0.2f), null, true, false);
            Box("CageSolidNE", cage, cageAt + new Vector3(1.5f, 1.45f, 1.68f), new Vector3(1.56f, 2.9f, 0.2f), null, true, false);
            // The leaf hangs on its hinge line at the sill and runs along -x. Solid in both states; it moves, so it stays on the ignored layer.
            var door = Ch7Model("SM_LionCageDoor", cage);
            door.name = "CageDoor";
            door.transform.localPosition = new Vector3(0.72f, 0.25f, 1.6f);
            var doorSolid = door.AddComponent<BoxCollider>();
            doorSolid.center = new Vector3(-0.72f, 1.05f, 0f);
            doorSolid.size = new Vector3(1.44f, 2.1f, 0.12f);
            var padlock = Ch7Model("SM_LionCageLock", cage);
            padlock.name = "CageLock";
            padlock.transform.localPosition = new Vector3(-0.74f, 1.24f, 1.675f);
            var doorPicture = door.GetComponentInChildren<Renderer>().gameObject;

            // ---- The well in the yard: F in the castle's days draws a pail for the bag (WellDraw); in the fight the director's long way ----
            var well = new GameObject("Well").transform;
            well.SetParent(castle);
            well.position = Ch7Director.k_Well;
            var wellModel = Ch7Model("SM_CastleWell", well).transform;
            var wellBody = wellModel.Find("Well").gameObject;
            Box("WellSolid", well, Ch7Director.k_Well + Vector3.up * 0.45f, new Vector3(k_WellAcross, 0.9f, k_WellAcross), null, true, false);
            var deepWater = Mat("Ch7_WellWater", new Color(0.07f, 0.17f, 0.2f));
            deepWater.SetFloat("_Smoothness", 0.96f);
            EditorUtility.SetDirty(deepWater);
            Ch7Round("WellWater", well, Ch7Director.k_Well + Vector3.up * 0.62f, k_WellShaft, 0.01f, "Ch7_WellWater");
            // Pail and rope work in the model's space: the model stands at the well, upright, unscaled.
            var pail = wellModel.Find("WellBucket");
            var pailWater = Ch7Round("Filled", pail, pail.position + Vector3.down * 0.27f, 0.27f, 0.01f, "Ch7_WellWater");
            pailWater.SetActive(false);
            Mat("Ch7_Rope", new Color(0.44f, 0.34f, 0.19f));
            var rope = Ch7Round("Rope", wellModel, Ch7Director.k_Well + Vector3.up * 1.4f, 0.022f, 0.2f, "Ch7_Rope").transform;
            Set(director, "m_WellDrum", wellModel.Find("WellDrum"));
            var drawSpot = Spot("DrawWater", well, Ch7Director.k_Well + Vector3.up, Ch7("ch7_prompt_draw"), 2.4f, wellBody.GetComponent<Renderer>());
            var wellDraw = well.gameObject.AddComponent<WellDraw>();
            wellDraw.KeepsItsPail = true;
            wellDraw.Configure(drawSpot, pail, rope, pailWater, new Vector3(0f, 1.53f, 0f), YBR.Core.Loc.Get(YBR.Core.Loc.UI, "bag_full"), YBR.Core.Loc.Get(YBR.Core.Loc.UI, "ach_draw_water"));

            DressCh7Castle(director, castle, (grime, ash, fire), (pot, kettle, broom, table, cupboard, bed, bread, loaf, pailAtDoor, pailAtDoorWater));
            Ch7Night(director, castle, new Vector3(-205f, 0f, 0f));
            Ch7MazeBuild(director, castle);
            Ch7ChoreArt(director);

            var spots = new GameObject("CastleSpots").transform;
            spots.SetParent(castle);
            Interactable S(string name, Vector3 at, string prompt, float radius, GameObject highlight) =>
                Spot(name, spots, at, Ch7(prompt), radius, highlight != null ? highlight.GetComponentInChildren<Renderer>() : null);
            Set(director, "m_ScrubPot", S("ScrubPot", pot.transform.position, "ch7_prompt_scrub", 2.2f, pot));
            Set(director, "m_Sweep", S("Sweep", broom.transform.position, "ch7_prompt_sweep", 2.2f, broom));
            Set(director, "m_FeedFire", S("FeedFire", fire.transform.position, "ch7_prompt_fire", 2.4f, fire));
            Set(director, "m_TakeBread", S("TakeBread", bread.transform.position, "ch7_prompt_bread", 2.2f, bread));
            Set(director, "m_BreadForLion", bread);
            Set(director, "m_KeepBread", S("KeepBread", loaf.transform.position, "ch7_prompt_keep", 2f, loaf));
            Set(director, "m_LoafKept", loaf);
            Set(director, "m_FeedLion", S("FeedLion", cageAt + new Vector3(0f, 1f, 2.2f), "ch7_prompt_feed", 2.6f, null));
            Set(director, "m_Sleep", S("Sleep", bed.transform.position, "ch7_prompt_sleep", 2.2f, bed));
            Set(director, "m_ReleaseLion", S("ReleaseLion", cageAt + new Vector3(0f, 1f, 2.2f), "ch7_prompt_release", 2.6f, doorPicture));
            Set(director, "m_Cupboard", S("Cupboard", cupboard.transform.position + Vector3.up, "ch7_prompt_cupboard", 2.4f, cupboard));
            Set(director, "m_DrawSpot", drawSpot);
            Set(director, "m_WellDraw", wellDraw);
            Set(director, "m_CageDoor", door);
            Set(director, "m_CageLock", padlock);
            Set(director, "m_Hearth", hearthLight);

            // One hat at a time (N-175): with the Cap on she has the bare-headed body (建模, docs/reviews/dorothy-barehead), the Cap on its hair at the 建模 session's numbers, in the bone's own units.
            var capHead = player.GetComponentInChildren<Animator>(true).GetBoneTransform(HumanBodyBones.Head);
            var capMount = BoneMount("CapOnHead", capHead, capHead.position, capHead.rotation);
            capMount.SetLocalPositionAndRotation(new Vector3(1.4008f, 9.9816f, 0.3023f), Quaternion.Euler(341.91f, 257.91f, 0f));
            capMount.localScale *= 0.64f;
            var cap = Ch7Model("SM_GoldenCap", capMount);
            cap.name = "GoldenCap";
            cap.SetActive(false);
            var body = player.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(skin => AssetDatabase.GetAssetPath(skin.sharedMesh) == $"{k_CharacterArt}/Dorothy/SK_Dorothy.fbx");
            var bareHead = AssetDatabase.LoadAllAssetsAtPath($"{k_CharacterArt}/Dorothy/SK_DorothyBareHead.fbx").OfType<Mesh>().First();
            var hair = AssetDatabase.LoadAssetAtPath<Material>($"{k_CharacterArt}/Dorothy/Materials/M_DorothyHairCap.mat");
            var hats = player.gameObject.AddComponent<DorothyCap>();
            hats.Configure(body, bareHead, hair, cap);
            Set(director, "m_Hats", hats);
            // N-196: if she gives the Witch the silver shoes, she goes on in her stockings till she has them back.
            Mesh BodyOf(string file) => AssetDatabase.LoadAllAssetsAtPath($"{k_CharacterArt}/Dorothy/{file}.fbx").OfType<Mesh>().First();
            SetArray(director, "m_ShoeBodies", new Object[] { body.sharedMesh, bareHead });
            SetArray(director, "m_StockingBodies", new Object[] { BodyOf("SK_DorothyStockings"), BodyOf("SK_DorothyStockingsBareHead") });
            var kiss = Ch7Prop("KissGlow", player, Vector3.zero, new Vector3(0.05f, 0.05f, 0.015f), "Ch7_Glow");
            kiss.transform.SetLocalPositionAndRotation(new Vector3(0f, 1.27f, 0.09f), Quaternion.identity);
            var kissLight = new GameObject("KissLight").AddComponent<Light>();
            kissLight.transform.SetParent(kiss.transform, false);
            kissLight.type = LightType.Point;
            kissLight.range = 3f;
            kissLight.intensity = 2.5f;
            kissLight.color = new Color(1f, 0.9f, 0.6f);
            Set(director, "m_KissGlow", kiss);

            // ---- The people of the yard ----
            var yardPeople = new List<Transform>();
            // N-198: six who don't look alike: their heights, and the yellow of their clothes from lemon to ochre and rust (the first three are the tinsmiths of the repair page).
            var yardLooks = new[]
            {
                (1.62f, "Lemon", new Color(1f, 1f, 0.82f)), (1.74f, "Ochre", new Color(0.95f, 0.78f, 0.55f)), (1.55f, "Moss", new Color(0.72f, 0.84f, 0.5f)),
                (1.68f, "Rust", new Color(1f, 0.74f, 0.6f)), (1.58f, "Pale", new Color(1f, 1f, 1f)), (1.71f, "Dust", new Color(0.85f, 0.82f, 0.74f)),
            };
            int yardIndex = 0;
            foreach (var (x, z, yaw) in new[] { (-214f, 2f, 90f), (-214f, -2f, 90f), (-209f, -9f, 0f), (-192f, 8f, 270f), (-194f, 10.5f, 200f), (-216f, -9f, 60f) })
            {
                var (height, tag, tint) = yardLooks[yardIndex++];
                var yardWinkie = Ch7Winkie("YardWinkie", castle, new Vector3(x, 0f, z), yaw, height);
                Ch7Dye(yardWinkie, tag, tint);
                yardPeople.Add(yardWinkie);
            }
            SetArray(director, "m_YardWinkies", yardPeople.Cast<Object>().ToArray());

            // ---- The Witch (Tripo, 1.3 m): small, an umbrella, one good eye (her right is painted blind) ----
            var witch = Ch7Figure("Witch", castle, new Vector3(-188f, 0f, 3.5f), 90f, k_WitchHeight, k_WitchBuilt, "WickedWitch/SK_WickedWitch");
            var witchRig = witch.GetComponentInChildren<Animator>();
            var umbrella = new GameObject("Umbrella").transform;
            umbrella.SetParent(witch, false);
            // This object is her fist: Ch7WitchBody keeps it in her right hand; WitchBoss turns it. Ferrule along its +z, down and forward at rest.
            umbrella.SetLocalPositionAndRotation(witch.InverseTransformPoint(witchRig.GetBoneTransform(HumanBodyBones.RightHand).position), Quaternion.Euler(60f, 0f, 0f));
            Ch7Model("SM_WitchUmbrella", umbrella).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            // The silver whistle hangs on her chest; the Cap on her head when she has it.
            var witchChest = witchRig.GetBoneTransform(HumanBodyBones.UpperChest) ?? witchRig.GetBoneTransform(HumanBodyBones.Chest);
            Ch7Model("SM_SilverWhistle", BoneMount("WhistleMount", witchChest, witchChest.position + witch.forward * (k_WitchChestFront * k_WitchHeight / k_WitchBuilt), witch.rotation));
            var witchHead = witchRig.GetBoneTransform(HumanBodyBones.Head);
            var witchCap = Ch7Model("SM_GoldenCap", BoneMount("CapMount", witchHead, witchHead.position + Vector3.up * (k_WitchCrown * k_WitchHeight / k_WitchBuilt), witch.rotation));
            witchCap.SetActive(false);
            Set(director, "m_WitchCap", witchCap);
            foreach (var child in witch.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            Set(director, "m_Witch", witch);

            var bar = Box("BarGlow", castle, new Vector3(-205f, 0.03f, 0f), new Vector3(0.05f, 0.02f, 7f), "Ch7_Glow", false);
            bar.layer = k_IgnoreRaycastLayer;
            bar.SetActive(false);
            var beam = Ch7EyeBeam(castle, out var beamSpot);
            var boss = witch.gameObject.AddComponent<WitchBoss>();
            Set(boss, "m_Bar", bar.transform);
            Set(boss, "m_Beam", beam.transform);
            Set(boss, "m_BeamSpot", beamSpot.transform);
            // N-234: her good eye (the one with a pupil, on her left), on her head bone so it turns with her head; measured on the model's face.
            var goodEye = new GameObject("GoodEye").transform;
            goodEye.SetParent(witchHead, false);
            goodEye.localPosition = new Vector3(-0.034f, 0.0833f, -0.0318f);
            Set(boss, "m_Eye", goodEye);
            Set(boss, "m_EyeFlare", Ch7EyeFlare(castle).transform);
            Set(boss, "m_Umbrella", umbrella);
            // Her bolt (N-195): a green glow, no collider, ignored by rays.
            var boltGlow = Mat("Ch7_BoltGlow", new Color(0.2f, 0.9f, 0.35f));
            boltGlow.EnableKeyword("_EMISSION");
            boltGlow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            boltGlow.SetColor("_EmissionColor", new Color(0.3f, 1f, 0.45f) * 4f);
            EditorUtility.SetDirty(boltGlow);
            var bolt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bolt.GetComponent<Collider>());
            bolt.name = "WitchBolt";
            bolt.layer = k_IgnoreRaycastLayer;
            bolt.transform.SetParent(castle, false);
            bolt.GetComponent<Renderer>().sharedMaterial = boltGlow;
            bolt.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var boltLight = bolt.AddComponent<Light>();
            boltLight.type = LightType.Point;
            boltLight.color = new Color(0.4f, 1f, 0.5f);
            boltLight.range = 3f;
            boltLight.intensity = 2f;
            bolt.SetActive(false);
            Set(boss, "m_Bolt", bolt.transform);
            // Her eye, for the beam: a little above her head bone's root, where the face is.
            SetFloat(boss, "m_EyeHeight", witchHead.position.y - witch.position.y + k_WitchEyeAbove * k_WitchHeight / k_WitchBuilt);
            witch.gameObject.AddComponent<Ch7WitchBody>().Configure(boss, witchRig, umbrella);
            Set(director, "m_Boss", boss);
            // The GPT hearts (ART-285), full and empty, as sprites.
            Sprite HeartArt(string which)
            {
                string at = $"Assets/_Project/Art/UI/UI_Heart_{which}.png";
                if (AssetImporter.GetAtPath(at) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(at) ?? throw new System.Exception($"Chapter 7: no heart {which}");
            }
            var hearts = castle.gameObject.AddComponent<BattleHearts>();
            hearts.Configure(HeartArt("Full"), HeartArt("Empty"));
            Set(director, "m_Hearts", hearts);
            Texture2D Page(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Narration/{name}.png") ?? throw new System.Exception($"Chapter 7: no page {name}");
            Set(director, "m_SoldierArt", Page("N7_Soldier"));
            Set(director, "m_WalkedArt", Page("N7_Walked"));
            Set(director, "m_EyeArt", Page("N7_Eye"));
            Set(director, "m_SmithArt", Page("N7_Smith"));
            Set(director, "m_LostArt", Page("N7_Lost"));
            // N-238: GPT's pages for the Monkeys coming and the flight; until they come, the director shows N7_Lost for them.
            Set(director, "m_MonkeysComeArt", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Narration/N7_MonkeysCome.png"));
            Set(director, "m_FlyArt", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Narration/N7_Fly.png"));
            SetArray(director, "m_KingArt", Enumerable.Range(1, 4).Select(i => (Object)Page($"N7_Monkey_{i}")).ToArray());

            // The water she melts into: a round sheet that spreads (the director scales it), not a slab.
            var puddle = Ch7Round("Puddle", castle, Vector3.zero, 1f, 0.02f, "Ch7_Water");
            puddle.layer = k_IgnoreRaycastLayer;
            puddle.SetActive(false);
            Set(director, "m_Puddle", puddle);
            // 建模's SM_WitchMelted (af717387): her dress, shawl and umbrella in a brown wet patch, origin on the ground where she stood. No collider.
            var witchClothes = Ch7Model("SM_WitchMelted", castle);
            witchClothes.name = "WitchClothes";
            witchClothes.layer = k_IgnoreRaycastLayer;
            witchClothes.SetActive(false);
            Set(director, "m_WitchClothes", witchClothes);
            // N-197: the silver shoes she was given, left lying by her clothes (建模's SM_SilverShoe is a left shoe; the right is its mirror). On their sides,
            // as if just out of the water: rolled 90 degrees, lifted half their width. Shown only if Dorothy gave them; no collider (picked up with F).
            var witchShoes = new GameObject("WitchShoes");
            witchShoes.transform.SetParent(castle, false);
            foreach (var (side, x, yaw) in new[] { (1f, 0.44f, 20f), (-1f, 0.64f, -15f) })
            {
                var shoe = Ch7Model("SM_SilverShoe", witchShoes.transform);
                shoe.name = side > 0f ? "ShoeLeft" : "ShoeRight";
                shoe.transform.localPosition = new Vector3(x, 0.047f, side > 0f ? 0.1f : -0.14f);
                shoe.transform.localRotation = Quaternion.Euler(0f, yaw, 90f * side);
                shoe.transform.localScale = new Vector3(side, 1f, 1f);
            }
            witchShoes.layer = k_IgnoreRaycastLayer;
            witchShoes.SetActive(false);
            Set(director, "m_WitchShoes", witchShoes);
            Set(director, "m_PickShoe", S("PickShoe", Vector3.zero, "ch7_prompt_shoe", 2.4f, witchShoes));
            Set(director, "m_SweepOut", S("SweepOut", Vector3.zero, "ch7_prompt_sweep_out", 2.4f, witchClothes));
            Set(director, "m_Splash", Burst("Splash", castle, Mat("Ch7_Water", Color.white), Color.white, 0.04f, 0.12f, 0.4f, 0.9f, 7f, 1f));

            // ---- The Monkeys: ten and their King. Up in the air they trouble nobody ----
            var flock = new GameObject("Monkeys").transform;
            flock.SetParent(parent);
            // The Tripo Monkey: its wings beat by themselves (WingBeat, 建模), its body leans and rises with them (Ch7Flyer). Nothing walks: they fly or stand.
            Transform Monkey(string name, float height)
            {
                var monkey = Ch7Figure(name, flock, new Vector3(-120f, 20f, 0f), 90f, height, k_MonkeyHeight, "WingedMonkey/SK_WingedMonkey");
                var rig = monkey.GetComponentInChildren<Animator>();
                Object.DestroyImmediate(monkey.GetComponent<HumanoidAnimator>());
                if (rig.TryGetComponent<FootGrounder>(out var grounder))
                    Object.DestroyImmediate(grounder);
                monkey.gameObject.AddComponent<Ch7Flyer>().Configure(monkey.Find("Visual"), height * 0.55f);
                monkey.gameObject.SetActive(false);
                return monkey;
            }
            var monkeys = new List<Transform>();
            for (int i = 0; i < 10; i++)
                monkeys.Add(Monkey($"Monkey{i:00}", k_MonkeyHeight));
            SetArray(director, "m_Monkeys", monkeys.Cast<Object>().ToArray());
            var king = Monkey("MonkeyKing", 1.5f);
            // His chain and ruff on his chest bone (Spine2), at the root of his neck in the rest pose: the 建模 session's numbers, made for a 1.5 m King.
            var kingChest = king.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.UpperChest) ?? king.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Chest);
            foreach (var thing in new[] { "SM_MonkeyKingChain", "SM_MonkeyKingRuff" })
                Ch7Model(thing, BoneMount(thing + "Mount", kingChest, king.position + king.rotation * new Vector3(-0.003f, 1.14f, 0.09f), king.rotation));
            Set(director, "m_King", king);

            // ---- The rock he was thrown on, the tree the clothes hang in (SM_DeadTree can come in here) ----
            var far = new GameObject("WhereTheyWereThrown").transform;
            far.SetParent(parent);
            // "A place where the rocks were sharp" (建模, Waste/SM_SharpField): the great shard where the grey rock was, a ring of them open toward the tree, nothing within 1.5 m of him.
            // Solid: the great shard and every shard over 0.5 m, a box round each; the bed, the rubble and the low ones not.
            var field = new GameObject("SharpField").transform;
            field.SetParent(far);
            field.position = Ch7Director.k_RockSide;
            foreach (var renderer in Ch7Model("Waste/SM_SharpField", field).GetComponentsInChildren<Renderer>())
                if (renderer.name.StartsWith("Shard") && renderer.bounds.size.y > 0.5f)
                {
                    renderer.gameObject.layer = 0;
                    renderer.gameObject.AddComponent<BoxCollider>();
                }
            var sharp = new System.Random(77);
            // Where he lies, dented, from the Monkeys till the Winkies carry him home: no bones; solid like any figure, on the ignored layer.
            var wrecked = new GameObject("TinWrecked").transform;
            wrecked.SetParent(far);
            wrecked.SetPositionAndRotation(Ch7Director.k_RockSide, Quaternion.Euler(0f, 40f, 0f));
            Ch7Model("Wrecks/SM_TinWoodmanWrecked", wrecked);
            var wreckedBox = wrecked.gameObject.AddComponent<BoxCollider>();
            var wreckedBounds = new Bounds(wrecked.position, Vector3.zero);
            foreach (var renderer in wrecked.GetComponentsInChildren<Renderer>())
                wreckedBounds.Encapsulate(renderer.bounds);
            wreckedBox.center = wrecked.InverseTransformPoint(wreckedBounds.center);
            wreckedBox.size = Quaternion.Inverse(wrecked.rotation) * wreckedBounds.size;
            wreckedBox.size = new Vector3(Mathf.Abs(wreckedBox.size.x), Mathf.Abs(wreckedBox.size.y), Mathf.Abs(wreckedBox.size.z));
            wrecked.gameObject.layer = k_IgnoreRaycastLayer;
            wrecked.gameObject.SetActive(false);
            Set(director, "m_TinWrecked", wrecked.gameObject);
            // The waste is rough and full of hills (book XII), far off either side of the way. Not solid: nobody gets there.
            var hills = new GameObject("Hills").transform;
            hills.SetParent(far);
            Mat("Ch7_Hill", new Color(0.66f, 0.56f, 0.31f));
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var size = new Vector3(26f + (float)sharp.NextDouble() * 34f, 3f + (float)sharp.NextDouble() * 6f, 16f + (float)sharp.NextDouble() * 18f);
                var hill = Box("Hill", hills, new Vector3(-190f + i * 20f, size.y * 0.25f, side * (62f + (float)sharp.NextDouble() * 30f)), size, "Ch7_Hill", false);
                hill.transform.rotation = Quaternion.Euler(side * 3f, (float)sharp.NextDouble() * 50f - 25f, side * 4f);
            }
            // The only tree in the chapter, and tall (book XII: "a tall tree"; 建模, Tree/SM_TallTree). The stump stays; trunk and leaves turn about the cut, 0.62 m up, and fall to -x,
            // so the branch with the clothes on it, at +x, ends on top. Solid: the stump, and the trunk while it stands; the leaves not.
            var treeModel = Ch7Model("Tree/SM_TallTree", far);
            treeModel.transform.position = Ch7Director.k_TreeAt;
            // N-237 (建模, TreePit/SM_TreePit): it grows out of earth, not out of the flagstones: a ring of worn kerb stones 8-12 cm proud, dark soil 3 cm below the paving
            // inside (the yard's paving has its hole cut under the stones). Its origin is the paving's top there, 0.048 m. Solid: the kerb, as a ring of boxes; the soil not.
            var pitModel = Ch7Model("TreePit/SM_TreePit", far);
            pitModel.transform.position = Ch7Director.k_TreeAt + Vector3.up * 0.048f;
            var kerb = new GameObject("TreePitKerb").transform;
            kerb.SetParent(far);
            kerb.position = pitModel.transform.position;
            const int kerbStones = 16;
            const float kerbMiddle = 1.4f, kerbThick = 0.26f, kerbHigh = 0.22f;
            for (int i = 0; i < kerbStones; i++)
            {
                float turn = i * 360f / kerbStones;
                var piece = new GameObject("Kerb").AddComponent<BoxCollider>();
                piece.transform.SetParent(kerb, false);
                piece.transform.SetLocalPositionAndRotation(Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, kerbHigh * 0.5f - 0.1f, kerbMiddle), Quaternion.Euler(0f, turn, 0f));
                piece.size = new Vector3(2f * Mathf.PI * kerbMiddle / kerbStones + 0.06f, kerbHigh, kerbThick);
            }
            PrefabUtility.UnpackPrefabInstance(treeModel, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var stump = treeModel.transform.Find("Stump");
            stump.gameObject.layer = 0;
            stump.gameObject.AddComponent<BoxCollider>();
            var tree = new GameObject("TheTree").transform;
            tree.SetParent(far);
            tree.position = Ch7Director.k_TreeAt + Vector3.up * k_TreeCut;
            var trunk = treeModel.transform.Find("Trunk");
            var leaves = treeModel.transform.Find("Leaves");
            trunk.SetParent(tree, true);
            leaves.SetParent(tree, true);
            var trunkSolid = new GameObject("TrunkSolid").AddComponent<CapsuleCollider>();
            trunkSolid.transform.SetParent(tree, false);
            float across = stump.GetComponent<Renderer>().bounds.size.x;
            trunkSolid.radius = across * 0.4f;
            trunkSolid.height = 8f;
            trunkSolid.center = Vector3.up * 4f;
            Set(director, "m_Tree", tree);
            Set(director, "m_TreeSolid", trunkSolid);
            SetArray(director, "m_TreeSway", new Object[] { trunk.GetComponent<Renderer>(), leaves.GetComponent<Renderer>() });
            // His clothes folded over the branch, not hanging by the neck; on the ground once the tree is down. Not solid.
            var clothes = new GameObject("Clothes");
            clothes.layer = k_IgnoreRaycastLayer;
            clothes.transform.SetParent(far);
            clothes.transform.position = Ch7Director.k_TreeAt + new Vector3(1.4f, 3.1f, 0f);
            var hung = Ch7Model("Wrecks/SM_ScarecrowEmptyHung", clothes.transform);
            hung.transform.localPosition = new Vector3(-0.125f, 0.502f, 0.03f);
            var lying = Ch7Model("Wrecks/SM_ScarecrowEmptyGround", clothes.transform);
            lying.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            lying.SetActive(false);
            Set(director, "m_Clothes", clothes);
            Set(director, "m_ClothesHung", hung);
            Set(director, "m_ClothesDown", lying);
            var straw = new GameObject("StrawPile");
            straw.transform.SetParent(far);
            straw.transform.position = Ch7Director.k_TreeAt + new Vector3(0.7f, 0f, -1.9f);       // on the paving, clear of the pit's kerb
            Ch7Model("SM_StrawSpill", straw.transform);
// N-277: the hidden emerald is in the tree's crown, a child of what falls, and comes down with it into the thick of the leaves: (-226.5, 0.7, 13.2) once fallen, a place on the paving she
            // can walk to (the fallen tree isn't solid, the maze is down by then). Worked back through the fall so it lands there. Not solid (HideEmerald). The director lets it be taken and
            // starts its glint only when the tree is down; both start off here.
            var emeraldFallen = new Vector3(-226.5f, 0.7f, 13.2f);
            var emerald = HideEmerald(tree, tree.position + Quaternion.Inverse(Quaternion.Euler(0f, 0f, 88f)) * (emeraldFallen - tree.position), 7, order: 9);
            var emeraldSpot = emerald.GetComponent<Interactable>();
            emeraldSpot.enabled = false;
            Set(director, "m_TreeEmerald", emeraldSpot);
            var glint = new GameObject("Glint") { layer = k_IgnoreRaycastLayer };
            glint.transform.SetParent(emerald.transform, false);
            var sparks = glint.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sparksMain = sparks.main;
            sparksMain.loop = true;
            sparksMain.playOnAwake = true;
            sparksMain.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            sparksMain.startSpeed = 0.05f;
            sparksMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            sparksMain.startColor = new Color(0.8f, 1f, 0.88f, 1f);
            sparksMain.maxParticles = 12;
            var sparksRate = sparks.emission;
            sparksRate.rateOverTime = 9f;
            var sparksShape = sparks.shape;
            sparksShape.shapeType = ParticleSystemShapeType.Sphere;
            sparksShape.radius = 0.2f;
            var sparksFade = sparks.colorOverLifetime;
            sparksFade.enabled = true;
            var sparksCurve = new Gradient();
            sparksCurve.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            sparksFade.color = sparksCurve;
            var sparksLook = glint.GetComponent<ParticleSystemRenderer>();
            sparksLook.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{k_BeamDir}/Materials/Ch7_EyeBeamDust.mat");
            sparksLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glint.SetActive(false);
            Set(director, "m_TreeEmeraldGlint", glint);
            Set(director, "m_StrawPile", straw);
            Set(director, "m_ChopDeadTree", Spot("ChopTree", far, Ch7Director.k_TreeAt + Vector3.up, Ch7("ch7_prompt_chop"), 2.6f, trunk.GetComponent<Renderer>()));
            Set(director, "m_StuffClothes", Spot("StuffClothes", far, Ch7Director.k_TreeAt + Vector3.up, Ch7("ch7_prompt_stuff_clothes"), 2.6f, lying.GetComponentInChildren<Renderer>(true)));
        }
    }
}
