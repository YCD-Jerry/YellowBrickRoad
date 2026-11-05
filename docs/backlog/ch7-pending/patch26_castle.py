W = 'D:/GameDev/_wip/ch7/'

def patch(name, pairs):
    p = W + name
    s = open(p, encoding='utf8', newline='').read()
    nl = '\r\n' if '\r\n' in s else '\n'
    for a, b in pairs:
        a = a.replace('\n', nl); b = b.replace('\n', nl)
        assert a in s, (name, a[:90])
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf8', newline='').write(s)

patch('Ch7Builder3.cs', [
('''            Ch7Prop("Kettle", castle, new Vector3(-199.6f, 0.9f, 12.6f), new Vector3(0.3f, 0.3f, 0.3f), "Ch7_Copper");''',
 '''            var kettle = Ch7Prop("Kettle", castle, new Vector3(-199.6f, 0.9f, 12.6f), new Vector3(0.3f, 0.3f, 0.3f), "Ch7_Copper");'''),
('''            Ch7Solid("PailAtDoor", castle, new Vector3(-203.2f, 0f, 4.3f), new Vector3(0.4f, 0.42f, 0.4f), "Ch7_Wood");
            Ch7Prop("PailWater", castle, new Vector3(-203.2f, 0.42f, 4.3f), new Vector3(0.34f, 0.01f, 0.34f), "Ch7_Water");''',
 '''            var pailAtDoor = Ch7Solid("PailAtDoor", castle, new Vector3(-203.2f, 0f, 4.3f), new Vector3(0.4f, 0.42f, 0.4f), "Ch7_Wood");
            var pailAtDoorWater = Ch7Prop("PailWater", castle, new Vector3(-203.2f, 0.42f, 4.3f), new Vector3(0.34f, 0.01f, 0.34f), "Ch7_Water");'''),
('''            var spots = new GameObject("CastleSpots").transform;''',
 '''            DressCh7Castle(director, castle, (grime, ash, fire), (pot, kettle, broom, table, cupboard, bed, bread, loaf, pailAtDoor, pailAtDoorWater));

            var spots = new GameObject("CastleSpots").transform;'''),
('''                Spot(name, spots, at, Ch7(prompt), radius, highlight != null ? highlight.GetComponent<Renderer>() : null);''',
 '''                Spot(name, spots, at, Ch7(prompt), radius, highlight != null ? highlight.GetComponentInChildren<Renderer>() : null);'''),
('''        const float k_TreeCut = 0.62f;
''', '''        const float k_TreeCut = 0.62f;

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
                return Place(model, grey.transform, at);
            }

            Place("SM_CastleWalls", castle, new Vector3(-205f, 0f, 0f));
            var yard = Place("SM_CastleYard", castle, new Vector3(-205f, 0f, 0f));
            var kitchen = Place("SM_CastleKitchen", castle, new Vector3(-205f, 0f, 0f));
            foreach (Transform grey in castle.Cast<Transform>().ToArray())
                if (grey.name == "YardFloor")
                    Object.DestroyImmediate(grey.gameObject);
                else if (grey.name is "WallNorth" or "WallSouth" or "WallWest" or "WallEastN" or "WallEastS" or "Gate" or "GateTop" or "Tower" or "Stove" or "Hearth" or "Pillar" || grey.name.StartsWith("Kitchen"))
                    Unseen(grey.gameObject);
            Solid(Deep(yard.transform, "WoodPile"));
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
                Deep(piles.transform, keep).position = at;
            }
            // The fire sits in the hearth now, back from its mouth, on the logs.
            jobs.fire.transform.position = new Vector3(-210.6f, 0.05f, 12.45f);
            Place("SM_HearthLogs", castle, new Vector3(-210.6f, 0f, 12.45f));
            foreach (var renderer in Place("SM_FirewoodBasket", castle, new Vector3(-208.9f, 0f, 12.6f)).GetComponentsInChildren<MeshRenderer>())
                Solid(renderer.transform);
            foreach (var renderer in Place("SM_WaterButt", castle, new Vector3(-209.6f, 0f, 5.9f)).GetComponentsInChildren<MeshRenderer>())
                Solid(renderer.transform);
            Dress(things.pail, "SM_Pail", new Vector3(-203.2f, 0f, 4.3f));
            Unseen(things.pailWater);
            Dress(things.bed, "SM_StrawPallet", new Vector3(-200.4f, 0f, 8.8f));
            Dress(things.bread, "SM_Loaf", new Vector3(-205.5f, 0.8f, 10.6f));
            Dress(things.loaf, "SM_Loaf", new Vector3(-204.4f, 0.8f, 10.9f));
        }
'''),
])

patch('Ch7DirectorCastle.cs', [
('''        [SerializeField] GameObject m_Cap;
''', '''        [SerializeField] GameObject m_Cap;
        [Tooltip("The cupboard's doors, north then south: shut as built, they swing open when she finds the Cap.")]
        [SerializeField] Transform[] m_CupboardDoors;
        Quaternion[] m_CupboardShut;
'''),
('''            m_Cap.SetActive(false);
''', '''            m_Cap.SetActive(false);
            OpenCupboard(false);
'''),
('''            m_Hud.ClearObjective();
            m_Cap.SetActive(true);
''', '''            m_Hud.ClearObjective();
            OpenCupboard(true);
            m_Cap.SetActive(true);
'''),
('''        void ClothesDown(bool down)''', '''        /// <summary>The north door turns one way on its hinge, the south the other (the 建模 session's model).</summary>
        void OpenCupboard(bool open)
        {
            if (m_CupboardDoors == null || m_CupboardDoors.Length < 2)
                return;
            m_CupboardShut ??= new[] { m_CupboardDoors[0].localRotation, m_CupboardDoors[1].localRotation };
            m_CupboardDoors[0].localRotation = m_CupboardShut[0] * Quaternion.Euler(0f, open ? -90f : 0f, 0f);
            m_CupboardDoors[1].localRotation = m_CupboardShut[1] * Quaternion.Euler(0f, open ? 90f : 0f, 0f);
        }

        void ClothesDown(bool down)'''),
])
print('ok')
