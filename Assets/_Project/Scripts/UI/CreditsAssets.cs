using UnityEngine;

namespace YBR.UI
{
    /// <summary>
    /// What the credits screen shows (N-270): the ending's tall picture and the "The End" lettering. They sit outside Resources, so this asset (Resources/CreditsAssets.asset,
    /// made by YBR/Setup/Credits Assets) holds the references and the build packs them once.
    /// </summary>
    public class CreditsAssets : ScriptableObject
    {
        public Texture picture;
        public Texture2D endZh, endEn;
    }
}
