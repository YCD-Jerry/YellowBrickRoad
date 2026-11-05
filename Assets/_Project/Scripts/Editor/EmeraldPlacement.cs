using UnityEditor;
using UnityEngine;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.EditorTools
{
    public static partial class Ch0GrayboxBuilder
    {
        const string k_EmeraldLook = "Assets/_Project/Art/Graybox/Materials/WorldEmerald.mat";

        /// <summary>
        /// A hidden emerald (N-90), one a chapter: <paramref name="at"/> is the middle of the stone, a little above what it lies on.
        /// No objective, no marker, nothing on the map: F only from <paramref name="reach"/> metres. Not solid.
        /// A chapter's second has a <paramref name="suffix"/> and its own <paramref name="order"/> (UI key emerald_order_N).
        /// </summary>
        public static WorldEmerald HideEmerald(Transform parent, Vector3 at, int chapter, float reach = 1.3f, string suffix = "", int order = 0)
        {
            var look = AssetDatabase.LoadAssetAtPath<Material>(k_EmeraldLook);
            if (look == null)
            {
                // Once: its file and id stay from build to build, so a scene built earlier still finds it.
                look = new Material(Shader.Find("YBR/OzEmeraldGem"));
                AssetDatabase.CreateAsset(look, k_EmeraldLook);
            }
            var go = new GameObject("WorldEmerald") { layer = k_IgnoreRaycastLayer };
            go.transform.SetParent(parent);
            go.transform.position = at;
            go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Interactable>().Configure(Loc.Get(Loc.UI, "emerald_prompt"), InteractionKind.Press, reach, null);
            var emerald = go.AddComponent<WorldEmerald>();
            emerald.Configure(chapter, suffix, order);
            return emerald;
        }
    }
}
