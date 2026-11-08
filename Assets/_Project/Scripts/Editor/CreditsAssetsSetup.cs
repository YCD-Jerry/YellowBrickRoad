using UnityEditor;
using UnityEngine;
using YBR.UI;

namespace YBR.EditorTools
{
    /// <summary>Makes Resources/CreditsAssets.asset (N-270): the credits screen's tall picture and "The End" lettering, referenced from where they already are.</summary>
    public static class CreditsAssetsSetup
    {
        const string k_Asset = "Assets/_Project/Resources/CreditsAssets.asset";

        [MenuItem("YBR/Setup/Credits Assets")]
        public static void Make()
        {
            var assets = AssetDatabase.LoadAssetAtPath<CreditsAssets>(k_Asset);
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<CreditsAssets>();
                AssetDatabase.CreateAsset(assets, k_Asset);
            }
            assets.picture = AssetDatabase.LoadAssetAtPath<Texture>("Assets/_Project/Art/Narration/N8_Shoes_Tall.png");
            assets.endZh = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_the_end_zh.png");
            assets.endEn = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/Lettering/LT_the_end_en.png");
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
            Debug.Log($"[YBR] Credits assets: picture {(assets.picture != null)}, end zh {(assets.endZh != null)}, end en {(assets.endEn != null)}");
        }
    }
}
