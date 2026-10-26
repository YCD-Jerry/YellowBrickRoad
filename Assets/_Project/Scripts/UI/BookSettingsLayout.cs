using UnityEngine;

namespace YBR.UI
{
    /// <summary>Keeps the complete book and its live controls on one undistorted design canvas.</summary>
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public class BookSettingsLayout : MonoBehaviour
    {
        public static readonly Vector2 DesignSize = new(1672f, 941f);

        void OnEnable() => Fit();
        void OnRectTransformDimensionsChange() => Fit();
        // CanvasScaler can settle after OnEnable without changing this fixed-size child rect.
        void LateUpdate() => Fit();

        void Fit()
        {
            var rect = (RectTransform)transform;
            if (rect.parent is not RectTransform parent)
                return;
            float scale = Mathf.Max(0.01f, Mathf.Min(
                (parent.rect.width - 64f) / DesignSize.x,
                (parent.rect.height - 64f) / DesignSize.y));
            var target = Vector3.one * scale;
            if ((rect.localScale - target).sqrMagnitude > 0.000001f)
                rect.localScale = target;
        }
    }
}
