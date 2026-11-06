using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YBR.Gameplay;
using YBR.Narrative;

namespace YBR.EditorTools
{
    /// <summary>Chapter 7's raids after the wolves: the crows, the bees and the straw, the Winkies, and the plain box person they and the castle's people are made of.</summary>
    public static partial class Ch0GrayboxBuilder
    {
        static UnityEngine.Localization.LocalizedString Ch7(string key) => Loc7(key);
        static UnityEngine.Localization.LocalizedString Loc7(string key) => YBR.Core.Loc.Get("Ch7", key);

        /// <summary>
        /// A box person for Tripo to replace: feet at the pivot, solid (capsule, kinematic, ignored layer, so not in the NavMesh), with leg pivots that Ch7Stride swings. The face turns to +z.
        /// </summary>
        /// <summary>A Tripo figure on the shared clips: feet at the pivot, solid (capsule, kinematic, ignored layer, so not in the NavMesh). Its model is `natural` metres tall as exported.</summary>
        static Transform Ch7Figure(string name, Transform parent, Vector3 feet, float yaw, float height, float natural, string model)
        {
            var root = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
            capsule.radius = height * 0.17f;
            capsule.height = height;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var asset = FigureModel($"{k_CharacterArt}/{model}.fbx") ?? throw new System.Exception($"Chapter 7: no {model}");
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            visual.name = "Visual";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            visual.transform.localScale = Vector3.one * (height / natural);
            ConfigureStoryFigureAnimation(root, visual);
            var skin = FigureMaterial(model);
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = skin;
            foreach (var child in visual.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return root.transform;
        }

        const float k_WinkieHeight = 1.65f, k_MonkeyHeight = 1.2f;

        static Transform Ch7Winkie(string name, Transform parent, Vector3 feet, float yaw, float height = k_WinkieHeight) =>
            Ch7Figure(name, parent, feet, yaw, height, k_WinkieHeight, "Winkie/SK_Winkie");

        /// <summary>
        /// N-198: one Tripo Winkie, so the yard's people are told apart by height and by their clothes' dye: the same texture under a tint, a material per look
        /// (Graybox/Materials/M_Winkie_{tag}).
        /// </summary>
        static void Ch7Dye(Transform figure, string tag, Color tint)
        {
            foreach (var skin in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var looks = skin.sharedMaterials;
                for (int i = 0; i < looks.Length; i++)
                {
                    if (looks[i] == null || !looks[i].name.StartsWith("M_Winkie"))
                        continue;
                    var dyed = Mat($"M_Winkie_{tag}", Color.white);
                    dyed.shader = looks[i].shader;
                    dyed.CopyPropertiesFromMaterial(looks[i]);
                    dyed.SetColor("_BaseColor", tint);
                    EditorUtility.SetDirty(dyed);
                    looks[i] = dyed;
                }
                skin.sharedMaterials = looks;
            }
        }

        static Transform Ch7Person(string name, Transform parent, Vector3 feet, float yaw, float height, string body, string head)
        {
            var root = new GameObject(name) { layer = k_IgnoreRaycastLayer };
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
            capsule.radius = height * 0.17f;
            capsule.height = height;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            float hips = height * 0.46f;
            Slab("Body", visual, new Vector3(0f, height * 0.66f, 0f), new Vector3(height * 0.26f, height * 0.42f, height * 0.17f), body);
            Slab("Head", visual, new Vector3(0f, height * 0.93f, 0f), new Vector3(height * 0.15f, height * 0.15f, height * 0.15f), head);
            Transform Leg(string legName, float x)
            {
                var leg = new GameObject(legName).transform;
                leg.SetParent(visual, false);
                leg.localPosition = new Vector3(x, hips, 0f);
                Slab("Bone", leg, new Vector3(0f, -hips * 0.5f, 0f), new Vector3(height * 0.08f, hips, height * 0.09f), body);
                return leg;
            }
            var left = Leg("LegL", -height * 0.07f);
            var right = Leg("LegR", height * 0.07f);
            root.AddComponent<Ch7Stride>().Configure(left, right, null, null);
            foreach (var child in root.GetComponentsInChildren<Transform>())
                child.gameObject.layer = k_IgnoreRaycastLayer;
            return root.transform;
        }

        /// <summary>Crows off Chapter 2's model, with a box wing each side to beat. Not solid; they settle on his clothes.</summary>
        static Ch7Crows BuildCh7Crows(Transform parent, Transform scarecrow)
        {
            Mat("Ch7_CrowWing", new Color(0.09f, 0.09f, 0.11f));
            var flock = new GameObject("Crows").transform;
            flock.SetParent(parent);
            var crows = new List<Transform>();
            for (int i = 0; i < 24; i++)
            {
                var crow = new GameObject($"Crow{i:00}") { layer = k_IgnoreRaycastLayer }.transform;
                crow.SetParent(flock);
                crow.position = new Vector3(0f, 30f, 0f);
                if (CrowModel(crow) == null)
                    Slab("Body", crow, new Vector3(0f, 0.04f, 0f), new Vector3(0.12f, 0.12f, 0.3f), "Ch7_CrowWing");
                foreach (var (wingName, side) in new[] { ("WingL", -1f), ("WingR", 1f) })
                {
                    var wing = new GameObject(wingName).transform;
                    wing.SetParent(crow, false);
                    wing.localPosition = new Vector3(side * 0.05f, 0.06f, 0f);
                    Slab("Feathers", wing, new Vector3(side * 0.13f, 0f, 0f), new Vector3(0.26f, 0.015f, 0.11f), "Ch7_CrowWing");
                }
                foreach (var child in crow.GetComponentsInChildren<Transform>())
                    child.gameObject.layer = k_IgnoreRaycastLayer;
                crow.gameObject.SetActive(false);
                crows.Add(crow);
            }
            var fight = flock.gameObject.AddComponent<Ch7Crows>();
            SetArray(fight, "m_Crows", crows.Cast<Object>().ToArray());
            Set(fight, "m_Scarecrow", scarecrow);
            return fight;
        }

        /// <summary>The black cloud: looping dark specks in a loose ball, moved by the director. No collider. A heap of straw is a box over whoever is under it: not solid, the person is meant to be inside.</summary>
        static ParticleSystem BuildCh7Bees(Transform parent)
        {
            var go = new GameObject("BeeCloud") { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(-72f, 3f, 0f);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 1.6f;
            main.startSpeed = 0.9f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.startColor = new Color(0.04f, 0.04f, 0.05f);
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = system.emission;
            emission.rateOverTime = 400f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.2f;
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 1.4f;
            noise.frequency = 1.2f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Mat("Ch7_Bee", new Color(0.04f, 0.04f, 0.05f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        static GameObject Ch7Heap(string name, Transform parent, Vector3 at, Vector3 size)
        {
            var heap = Box(name, parent, at + Vector3.up * size.y * 0.5f, size, "Ch7_Straw", false);
            heap.layer = k_IgnoreRaycastLayer;
            heap.SetActive(false);
            return heap;
        }

        /// <summary>Twelve Winkies in yellow, a spear each (not solid, in the hand; down on the ground when they run). Solid themselves.</summary>
        static Ch7Winkies BuildCh7Winkies(Transform parent, Transform lion)
        {
            Mat("Ch7_WinkieCloth", new Color(0.86f, 0.72f, 0.2f));
            Mat("Ch7_WinkieSkin", new Color(0.87f, 0.72f, 0.56f));
            Mat("Ch7_Spear", new Color(0.42f, 0.32f, 0.2f));
            var band = new GameObject("Winkies").transform;
            band.SetParent(parent);
            var people = new List<Transform>();
            for (int i = 0; i < 12; i++)
            {
                var winkie = Ch7Winkie($"Winkie{i:00}", band, new Vector3(-20f, 0f, i - 6f), 90f);
                // This object is his fist on the shaft: the spear's point along its +z, up and forward.
                var spear = new GameObject("Spear") { layer = k_IgnoreRaycastLayer };
                spear.transform.SetParent(winkie, false);
                spear.AddComponent<Ch7HeldSpear>().Configure(winkie.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand), winkie);
                Ch7Model("SM_WinkieSpear", spear.transform).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                people.Add(winkie);
            }
            var fight = band.gameObject.AddComponent<Ch7Winkies>();
            SetArray(fight, "m_Winkies", people.Cast<Object>().ToArray());
            Set(fight, "m_Lion", lion);
            return fight;
        }

        /// <summary>The second to fourth raids' things, wired onto the director.</summary>
        static void BuildCh7Raids(Ch7Director director, Transform parent, Transform player, Transform toto, Transform scarecrow, Transform lion)
        {
            Mat("Ch7_Straw", new Color(0.86f, 0.74f, 0.36f));
            Set(director, "m_Crows", BuildCh7Crows(parent, scarecrow));

            var bees = BuildCh7Bees(parent);
            Set(director, "m_BeeCloud", bees.transform);
            Set(director, "m_Bees", bees);
            var things = new GameObject("Straw").transform;
            things.SetParent(parent);
            Set(director, "m_TakeStraw", Spot("TakeStraw", things, Ch7Layout.Beside + Vector3.up, Ch7("ch7_prompt_take_straw"), 2.4f, null));
            Set(director, "m_CoverLion", Spot("CoverLion", things, Ch7Layout.Lion + Vector3.up, Ch7("ch7_prompt_cover_lion"), 3f, null));
            Set(director, "m_CoverToto", Spot("CoverToto", things, Ch7Layout.Toto + Vector3.up * 0.4f, Ch7("ch7_prompt_cover_toto"), 2.2f, null));
            Set(director, "m_CoverSelf", Spot("CoverSelf", things, Ch7Layout.Dorothy + Vector3.up, Ch7("ch7_prompt_cover_self"), 12f, null));
            Set(director, "m_StuffBack", Spot("StuffBack", things, Ch7Layout.Beside + Vector3.up, Ch7("ch7_prompt_stuff_back"), 2.6f, null));
            Set(director, "m_HeapLion", Ch7Heap("HeapLion", things, Ch7Layout.Lion, new Vector3(3.2f, 2.1f, 1.7f)));
            Set(director, "m_HeapToto", Ch7Heap("HeapToto", things, Ch7Layout.Toto, new Vector3(0.9f, 0.6f, 0.9f)));
            // Over her wherever she happens to be: the director moves it there.
            var self = Ch7Heap("HeapSelf", player, Vector3.zero, new Vector3(1f, 1.75f, 1f));
            self.transform.localPosition = new Vector3(0f, 0.875f, 0f);
            Set(director, "m_HeapSelf", self);
            var carried = Box("StrawCarried", player, Vector3.zero, new Vector3(0.5f, 0.32f, 0.3f), "Ch7_Straw", false);
            carried.transform.localPosition = new Vector3(0f, 0.95f, 0.36f);
            carried.transform.localRotation = Quaternion.identity;
            carried.layer = k_IgnoreRaycastLayer;
            carried.SetActive(false);
            Set(director, "m_StrawCarried", carried);

            Set(director, "m_Winkies", BuildCh7Winkies(parent, lion));
        }
    }
}
