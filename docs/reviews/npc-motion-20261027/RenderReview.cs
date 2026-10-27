if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
if (UnityEditor.AnimationMode.InAnimationMode()) throw new System.Exception("Close existing animation preview first");
var folder="D:/GameDev/YellowBrickRoad/docs/reviews/npc-motion-20261027";
System.IO.Directory.CreateDirectory(folder);
var sourceScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var sb=new System.Text.StringBuilder();
try {
 var lightGo=new UnityEngine.GameObject("ReviewKey");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo,scene);
 var light=lightGo.AddComponent<UnityEngine.Light>();light.type=UnityEngine.LightType.Directional;light.intensity=2f;light.color=new UnityEngine.Color(1f,.96f,.9f);light.transform.rotation=UnityEngine.Quaternion.Euler(35,-25,0);
 var camGo=new UnityEngine.GameObject("ReviewCamera");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo,scene);
 var cam=camGo.AddComponent<UnityEngine.Camera>();cam.scene=scene;cam.clearFlags=UnityEngine.CameraClearFlags.SolidColor;cam.backgroundColor=new UnityEngine.Color(.22f,.25f,.27f);cam.fieldOfView=35;
 cam.transform.position=new UnityEngine.Vector3(1.6f,1.05f,2.8f);cam.transform.LookAt(new UnityEngine.Vector3(0,.68f,0));
 foreach(var name in new[]{"WitchOfTheNorth","Munchkin1"}) {
  var source=UnityEngine.GameObject.Find(name);if(source==null)throw new System.Exception("Missing "+name);
  var copy=UnityEngine.Object.Instantiate(source);copy.name="Review_"+name;UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(copy,scene);
  copy.transform.SetPositionAndRotation(new UnityEngine.Vector3(0,.62f,0),UnityEngine.Quaternion.identity);copy.SetActive(true);
  var visual=copy.transform.Find("Visual").gameObject;var animator=visual.GetComponent<UnityEngine.Animator>();animator.Rebind();
  sb.AppendLine(name+" avatar="+animator.avatar.isValid+" ctrl="+animator.runtimeAnimatorController.name+" rootMotion="+animator.applyRootMotion);
  var skins=copy.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true);
  foreach(var clipName in new[]{"Idle","Walk"}) {
   var path=clipName=="Idle"?"Assets/_Project/Art/Characters/Dorothy/SK_Dorothy.fbx":"Assets/_Project/Art/Characters/Dorothy/Animations/A_Dorothy_Walk.fbx";
   UnityEngine.AnimationClip clip=null;foreach(var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))if(asset is UnityEngine.AnimationClip ac&&ac.name==clipName)clip=ac;
   foreach(var time in new[]{0f,.25f,.85f,clip.length-1f/60f}) {
    UnityEditor.AnimationMode.StartAnimationMode();
    try {
     UnityEditor.AnimationMode.BeginSampling();UnityEditor.AnimationMode.SampleAnimationClip(visual,clip,time);UnityEditor.AnimationMode.EndSampling();
     foreach(var held in copy.GetComponentsInChildren<YBR.Gameplay.HandHeldSlate>(true)) held.RefreshPose();
     var bakedObjects=new System.Collections.Generic.List<UnityEngine.GameObject>();
     foreach(var skin in skins){var mesh=new UnityEngine.Mesh();skin.BakeMesh(mesh);var go=new UnityEngine.GameObject("BakedPose");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);go.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);go.transform.localScale=UnityEngine.Vector3.one;go.AddComponent<UnityEngine.MeshFilter>().sharedMesh=mesh;go.AddComponent<UnityEngine.MeshRenderer>().sharedMaterials=skin.sharedMaterials;skin.enabled=false;bakedObjects.Add(go);}
     var slate=copy.GetComponentsInChildren<UnityEngine.Transform>(true);foreach(var t in slate)if(t.name=="Slate") {t.gameObject.SetActive(clipName=="Idle");sb.AppendLine(clipName+" "+time+" Slate parent="+t.parent.name+" worldScale="+t.lossyScale);}
     var rt=new UnityEngine.RenderTexture(960,960,24);cam.targetTexture=rt;cam.Render();cam.Render();var old=UnityEngine.RenderTexture.active;UnityEngine.RenderTexture.active=rt;var tex=new UnityEngine.Texture2D(960,960,UnityEngine.TextureFormat.RGB24,false);tex.ReadPixels(new UnityEngine.Rect(0,0,960,960),0,0);tex.Apply();System.IO.File.WriteAllBytes(folder+"/"+name+"_"+clipName+"_"+time.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)+".png",UnityEngine.ImageConversion.EncodeToPNG(tex));UnityEngine.RenderTexture.active=old;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
     foreach(var go in bakedObjects){UnityEngine.Object.DestroyImmediate(go.GetComponent<UnityEngine.MeshFilter>().sharedMesh);UnityEngine.Object.DestroyImmediate(go);}foreach(var skin in skins)skin.enabled=true;
    }finally{UnityEditor.AnimationMode.StopAnimationMode();}
   }
  }
  UnityEngine.Object.DestroyImmediate(copy);
 }
}finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
System.IO.File.WriteAllText(folder+"/data.txt",sb.ToString());return sb.ToString();

