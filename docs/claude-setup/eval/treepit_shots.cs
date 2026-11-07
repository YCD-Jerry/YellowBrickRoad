if (UnityEditor.EditorApplication.isPlaying) return "skipped: playing";
// SM_TreePit (建模, N-237) round the tall tree in Chapter 7's yard, in place of the flat pit and rim, at the flags' top. Look only:
// the flat pit's renderers are only not drawn for the shots, the yard's paving shows a copy of its mesh with the flags inside the
// pit taken out (as Chapter 7 will cut them), and everything made here is HideAndDontSave and destroyed; nothing saved, no Play.
var root = "D:/GameDev/_wip/treepit/unity/";
System.IO.Directory.CreateDirectory(root);
var info = "";
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Ch7_WickedWitch.unity");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var wasDirty = scene.isDirty;
var wasAsync = UnityEditor.ShaderUtil.allowAsyncCompilation;
UnityEditor.ShaderUtil.allowAsyncCompilation = false;
var made = new System.Collections.Generic.List<UnityEngine.Object>();
var camGo = new UnityEngine.GameObject("ReviewCamera") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
made.Add(camGo);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.nearClipPlane = 0.02f; cam.farClipPlane = 1500f;
UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
void Shot(string name, UnityEngine.Vector3 at, UnityEngine.Vector3 look, float fov) {
  cam.fieldOfView = fov; cam.transform.position = at; cam.transform.LookAt(look);
  var rt = new UnityEngine.RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
  UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1280, 720, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
  try { System.IO.File.WriteAllBytes(root + name + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); } catch (System.Exception e) { info += "SAVE " + name + ": " + e.Message + "\n"; }
  UnityEngine.RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(tex); }
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
try {
  var at = YBR.Narrative.Ch7Director.k_TreeAt;
  foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
    if (t.name == "TreePit" || t.name == "TreePitRim")
      foreach (var r in t.GetComponentsInChildren<UnityEngine.Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); }
  // The flags' top beside the pit.
  var probe = at + new UnityEngine.Vector3(1.9f, 1f, 0.3f);
  var flagTop = UnityEngine.Physics.Raycast(probe, UnityEngine.Vector3.down, out var hit, 3f) ? hit.point.y : 0.05f;
  info += "tree at " + at.ToString("F2") + " flags' top " + flagTop.ToString("F3") + " (hit " + (hit.collider ? hit.collider.name : "none") + ")\n";
  // The paving inside the pit taken out, on a copy of its mesh (only before SM_CastleYard had its own hole; now off).
  int cut = 0;
  const bool cutPaving = false;
  foreach (var mf in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsSortMode.None)) {
    if (!cutPaving || mf.sharedMesh == null || !(mf.name.StartsWith("Paving"))) continue;
    var r = mf.GetComponent<UnityEngine.Renderer>();
    if (r == null || !r.bounds.Intersects(new UnityEngine.Bounds(at, new UnityEngine.Vector3(3.2f, 2f, 3.2f)))) continue;
    // The yard's mesh is not readable; the editor still lets its data be read this way (nothing about the asset changes).
    var src = mf.sharedMesh;
    var data = UnityEngine.Mesh.AcquireReadOnlyMeshData(src);
    var copy = new UnityEngine.Mesh { hideFlags = UnityEngine.HideFlags.HideAndDontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
    made.Add(copy);
    try {
      var md = data[0];
      int n = md.vertexCount;
      var nv = new Unity.Collections.NativeArray<UnityEngine.Vector3>(n, Unity.Collections.Allocator.Temp);
      md.GetVertices(nv); var vs = nv.ToArray(); nv.Dispose();
      copy.vertices = vs;
      if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) { var a = new Unity.Collections.NativeArray<UnityEngine.Vector3>(n, Unity.Collections.Allocator.Temp); md.GetNormals(a); copy.normals = a.ToArray(); a.Dispose(); }
      if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)) { var a = new Unity.Collections.NativeArray<UnityEngine.Vector4>(n, Unity.Collections.Allocator.Temp); md.GetTangents(a); copy.tangents = a.ToArray(); a.Dispose(); }
      if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) { var a = new Unity.Collections.NativeArray<UnityEngine.Vector2>(n, Unity.Collections.Allocator.Temp); md.GetUVs(0, a); copy.uv = a.ToArray(); a.Dispose(); }
      if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) { var a = new Unity.Collections.NativeArray<UnityEngine.Color>(n, Unity.Collections.Allocator.Temp); md.GetColors(a); copy.colors = a.ToArray(); a.Dispose(); }
      var m4 = mf.transform.localToWorldMatrix;
      copy.subMeshCount = md.subMeshCount;
      for (int s = 0; s < md.subMeshCount; s++) {
        var ia = new Unity.Collections.NativeArray<int>(md.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp);
        md.GetIndices(ia, s); var tris = ia.ToArray(); ia.Dispose();
        var keep = new System.Collections.Generic.List<int>(tris.Length);
        for (int i = 0; i < tris.Length; i += 3) {
          var c = (m4.MultiplyPoint3x4(vs[tris[i]]) + m4.MultiplyPoint3x4(vs[tris[i + 1]]) + m4.MultiplyPoint3x4(vs[tris[i + 2]])) / 3f;
          var d = new UnityEngine.Vector2(c.x - at.x, c.z - at.z).magnitude;
          if (d < 1.45f) { cut++; continue; }
          keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
        }
        copy.SetTriangles(keep, s);
      }
      copy.RecalculateBounds();
    } finally { data.Dispose(); }
    // Drawn by a stand-in beside it, the paving itself only not drawn: nothing in the scene changes.
    var stand = new UnityEngine.GameObject("PavingCut") { hideFlags = UnityEngine.HideFlags.HideAndDontSave };
    made.Add(stand);
    stand.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
    stand.transform.localScale = mf.transform.lossyScale;
    stand.AddComponent<UnityEngine.MeshFilter>().sharedMesh = copy;
    stand.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials = r.sharedMaterials;
    r.forceRenderingOff = true;
    hidden.Add(r);
  }
  info += "paving triangles taken out " + cut + "\n";
  var pit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Art/Environment/Ch7/TreePit/SM_TreePit.fbx");
  var g = UnityEngine.Object.Instantiate(pit, new UnityEngine.Vector3(at.x, flagTop, at.z), UnityEngine.Quaternion.identity);
  foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
  made.Add(g);
  var c0 = new UnityEngine.Vector3(at.x, flagTop, at.z);
  foreach (var (n, dir, up, dist, fov, aimUp) in new[] {
      ("p_player", new UnityEngine.Vector3(0.2f, 0f, -1f), 1.5f, 4.2f, 50f, 0.3f), ("p_side", new UnityEngine.Vector3(1f, 0f, -0.35f), 1.3f, 3.4f, 50f, 0.2f),
      ("p_high", new UnityEngine.Vector3(-0.3f, 0f, -1f), 5.5f, 3.2f, 45f, 0f), ("p_close_rim", new UnityEngine.Vector3(0.8f, 0f, -1f), 0.55f, 2.0f, 45f, 0f),
      ("p_close_soil", new UnityEngine.Vector3(-0.6f, 0f, -1f), 0.95f, 1.3f, 45f, -0.05f) }) {
    var d = dir.normalized;
    var aim = c0 + UnityEngine.Vector3.up * aimUp + (n == "p_close_rim" ? d * 1.35f : n == "p_close_soil" ? d * 0.8f : UnityEngine.Vector3.zero);
    Shot(n, c0 + d * dist + UnityEngine.Vector3.up * up, aim, fov);
  }
} finally {
  foreach (var r in hidden) if (r) r.forceRenderingOff = false;
  foreach (var o in made) if (o) UnityEngine.Object.DestroyImmediate(o);
  UnityEditor.ShaderUtil.allowAsyncCompilation = wasAsync;
}
return info + "dirty before=" + wasDirty + " after=" + scene.isDirty;
