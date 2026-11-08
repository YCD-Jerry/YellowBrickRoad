d = 'D:/GameDev/_wip/ch7/'


def patch(name, pairs):
    p = d + name
    s = open(p, encoding='utf8').read()
    for a, b in pairs:
        assert s.count(a) == 1, (name, a[:80])
        s = s.replace(a, b)
    open(p, 'w', encoding='utf8').write(s)


patch('Ch7Builder3.cs', [
    # N-263: the bread on the table is the project's bread (Chapter 1's SM_Bread, its own texture), both pieces.
    ('''            Dress(things.bread, "SM_Loaf", new Vector3(-205.5f, 0.8f, 10.6f));
            Dress(things.loaf, "SM_Loaf", new Vector3(-204.4f, 0.8f, 10.9f));''',
     '''            // N-263: the project's bread (Chapter 1's SM_Bread, origin at its foot), on the table top (0.8), under the grey boxes the story turns on and off.
            GameObject Bread(GameObject grey, Vector3 at, float yaw)
            {
                Unseen(grey);
                const string folder = "Assets/_Project/Art/Props";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/SM_Bread.fbx");
                if (model == null)
                    return Place("SM_Loaf", grey.transform, at);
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
            Bread(things.loaf, new Vector3(-204.4f, 0.8f, 10.9f), -20f);'''),
    # N-266: the pillar between the gate and the kitchen (-201, 1) blocked the view of the Winkies' talk: gone, its box too.
    ('''            foreach (var (x, z) in new[] { (-213f, -6f), (-207.5f, -1.5f), (-201f, 1f), (-210f, -11f), (-193f, -8f) })''',
     '''            // N-266: not the one at (-201, 1) any more (it stood between Dorothy and the Tin Woodman at the Winkies' talk); its stone is cut out of the yard model.
            foreach (var (x, z) in new[] { (-213f, -6f), (-207.5f, -1.5f), (-210f, -11f), (-193f, -8f) })'''),
    ('''            var yard = Place("SM_CastleYard", castle, new Vector3(-205f, 0f, 0f));''',
     '''            var yard = Place("SM_CastleYard", castle, new Vector3(-205f, 0f, 0f));
            DropPillar(Deep(yard.transform, "Pillars").GetComponent<MeshFilter>(), new Vector2(-201f, 1f));'''),
])

patch('Ch7BuilderMaze.cs', [
    ('''        /// <summary>Keeps the triangles whose middle is east (or west) of the cut, per sub-mesh, in a mesh saved beside the others.</summary>''',
     '''        /// <summary>N-266: the yard model's pillars are one mesh; this keeps every triangle whose middle is more than 0.9 m (across the ground) from the given spot, saved beside the sliced walls.</summary>
        static void DropPillar(MeshFilter filter, Vector2 spot)
        {
            var source = filter.sharedMesh;
            if (source == null)
                return;
            if (!AssetDatabase.IsValidFolder(k_SlicedDir))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Graybox", "Ch7Castle");
            var toWorld = filter.transform.localToWorldMatrix;
            var vertices = source.vertices;
            var mesh = Object.Instantiate(source);
            mesh.name = $"{source.name}_N266";
            int dropped = 0;
            for (int s = 0; s < source.subMeshCount; s++)
            {
                var triangles = source.GetTriangles(s);
                var kept = new List<int>(triangles.Length);
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    var middle = (toWorld.MultiplyPoint3x4(vertices[triangles[t]]) + toWorld.MultiplyPoint3x4(vertices[triangles[t + 1]]) + toWorld.MultiplyPoint3x4(vertices[triangles[t + 2]])) / 3f;
                    if (Vector2.Distance(new Vector2(middle.x, middle.z), spot) > 0.9f)
                        kept.AddRange(new[] { triangles[t], triangles[t + 1], triangles[t + 2] });
                    else
                        dropped++;
                }
                mesh.SetTriangles(kept, s);
            }
            mesh.RecalculateBounds();
            string path = $"{k_SlicedDir}/{filter.name}_N266.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            else
                AssetDatabase.CreateAsset(mesh, path);
            filter.sharedMesh = mesh;
            Debug.Log($"[YBR] Chapter 7: the pillar at {spot} cut from the yard ({dropped} triangles)");
        }

        /// <summary>Keeps the triangles whose middle is east (or west) of the cut, per sub-mesh, in a mesh saved beside the others.</summary>'''),
])
print('ok')
