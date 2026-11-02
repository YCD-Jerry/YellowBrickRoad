using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YBR.Core;
using YBR.Gameplay;

namespace YBR.UI
{
    /// <summary>
    /// A quiet two lines under the objective when something goes into the bag: what it is, and that B opens the bag.
    /// Made at run time from the objective's own text, so every chapter has it without rebuilding its scene.
    /// </summary>
    public class BagNotice : MonoBehaviour
    {
        const float k_In = 0.4f, k_Hold = 4f, k_Out = 0.8f;

        CanvasGroup m_Group;
        LocalizedTMP m_Name;
        LocalizedTMP m_Hint;
        readonly List<string> m_Known = new();
        Coroutine m_Showing;

        public void Bind(Hud hud)
        {
            var objective = hud.ObjectiveRect;
            var root = new GameObject("BagNotice", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(objective.parent, false);
            // Right above the objective in the draw order: under the fade and the pages.
            rect.SetSiblingIndex(objective.GetSiblingIndex() + 1);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(60f, -160f);
            rect.sizeDelta = new Vector2(760f, 84f);
            m_Group = root.AddComponent<CanvasGroup>();
            m_Group.blocksRaycasts = m_Group.interactable = false;
            m_Group.alpha = 0f;
            var source = hud.ObjectiveLabel.Text;
            m_Name = Line("Name", rect, source, 0f, 44f, 32f);
            m_Hint = Line("Hint", rect, source, -44f, 36f, 25f);
            m_Hint.Set(Loc.Get(Loc.UI, "bag_added"));
            m_Known.AddRange(Bag.Items);
            Bag.Changed += OnBagChanged;
        }

        void OnDestroy() => Bag.Changed -= OnBagChanged;

        static LocalizedTMP Line(string name, RectTransform parent, TMP_Text source, float top, float height, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, top);
            rect.sizeDelta = new Vector2(0f, height);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = source.font;
            text.fontSharedMaterial = source.fontSharedMaterial;
            text.fontSize = size;
            text.color = source.color;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return go.AddComponent<LocalizedTMP>();
        }

        void OnBagChanged()
        {
            string added = null;
            foreach (string id in Bag.Items)
                if (!m_Known.Contains(id))
                    added = id;
            m_Known.Clear();
            m_Known.AddRange(Bag.Items);
            if (added == null || !isActiveAndEnabled)
                return;
            m_Name.Set(Loc.Get(Loc.UI, "bag_" + added));
            if (m_Showing != null)
                StopCoroutine(m_Showing);
            m_Showing = StartCoroutine(Show());
        }

        IEnumerator Show()
        {
            for (float t = m_Group.alpha * k_In; t < k_In; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / k_In;
                m_Group.alpha = 1f - k * k * k;      // ease out
                yield return null;
            }
            m_Group.alpha = 1f;
            yield return new WaitForSecondsRealtime(k_Hold);
            for (float t = 0f; t < k_Out; t += Time.unscaledDeltaTime)
            {
                float k = t / k_Out;
                m_Group.alpha = 1f - k * k;
                yield return null;
            }
            m_Group.alpha = 0f;
            m_Showing = null;
        }
    }
}
