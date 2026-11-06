using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YBR.UI
{
    /// <summary>One placed thing on the map page: its centre in the page's design space (px from the top-left, y down), its box, and a scale.</summary>
    [Serializable]
    public class MapBox
    {
        public float x, y, w, h, scale = 1f;
    }

    /// <summary>A chapter's round stop: centre, diameter, and where its name hangs (the name's centre, px from the stop's centre, y down).</summary>
    [Serializable]
    public class MapStop
    {
        public float x, y, size = 135f, nameX, nameY = 99.5f, nameScale = 1f;
    }

    /// <summary>
    /// Where the paper is in the backdrop picture (UI_MapBackdrop.png, N-210), all as fractions of the picture, measured from its top-left:
    /// the paper block, and inside it the safe box the controls stay in. Measure them once the painted picture is in.
    /// </summary>
    [Serializable]
    public class MapBackdropData
    {
        /// <summary>The paper's block (16:9) in the picture.</summary>
        public float paperX = 0.07f, paperY = 0.137f, paperW = 0.86f, paperH = 0.726f;
        /// <summary>The box the controls live in, inside the paper block (fractions of the block).</summary>
        public float safeX0 = 0.0853f, safeY0 = 0.1211f, safeX1 = 0.9141f, safeY1 = 0.8838f;
        /// <summary>Room kept round the paper when the picture is wide enough to give it (fraction of the screen's limiting side).</summary>
        public float margin = 0.04f;
    }

    /// <summary>Everything the journey map page lays out (N-206). Read from Resources/MapLayout.json; MapLayoutDefault.json is the fallback.</summary>
    [Serializable]
    public class MapLayoutData
    {
        public float designW = 1343f, designH = 824f;
        public MapStop[] stops;
        /// <summary>How far each stretch of road bows to one side (px, signed), one per pair of stops.</summary>
        public float[] bends;
        public float roadGap = 82f, roadStep = 20f;
        public MapBox back, settings, header, number, name, ornament, line, go;
        public MapBackdropData backdrop = new MapBackdropData();
    }

    /// <summary>
    /// The map page's background (N-210): a 3:2 painted picture with the paper as a 16:9 block in its middle, laid over the screen so the
    /// paper is always whole. It fills the screen when the paper still fits, else the paper wins and a little night shows round the edge.
    /// It also puts the page's "Sheet" (the paper's block) and "Safe" (the controls' box) where the paper is, from MapLayout.json.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class MapBackdrop : MonoBehaviour
    {
        [SerializeField] RectTransform m_Image;
        [SerializeField] RectTransform m_Sheet;
        [SerializeField] RectTransform m_Safe;
        [SerializeField] Vector2 m_PictureSize = new(1536f, 1024f);
        MapBackdropData m_Data = new MapBackdropData();

        public void Setup(RectTransform image, RectTransform sheet, RectTransform safe, Vector2 pictureSize)
        {
            m_Image = image;
            m_Sheet = sheet;
            m_Safe = safe;
            m_PictureSize = pictureSize;
            Layout();
        }

        /// <summary>Takes the paper's place from the layout file.</summary>
        public void Configure(MapBackdropData data)
        {
            if (data != null)
                m_Data = data;
            Layout();
        }

        void OnEnable() => Layout();

        void OnRectTransformDimensionsChange() => Layout();

        public void Layout()
        {
            if (m_Image == null || m_Sheet == null || m_Safe == null || m_PictureSize.x <= 0f || m_PictureSize.y <= 0f)
                return;
            var room = ((RectTransform)transform).rect.size;
            if (room.x <= 0f || room.y <= 0f)
                return;
            var d = m_Data;
            float w = m_PictureSize.x, h = m_PictureSize.y;
            float paperW = Mathf.Max(0.05f, d.paperW) * w, paperH = Mathf.Max(0.05f, d.paperH) * h;
            float fit = Mathf.Min(room.x / paperW, room.y / paperH);          // the paper just fills the screen
            float cover = Mathf.Max(room.x / w, room.y / h);                  // the picture just fills the screen
            float scale = Mathf.Max(fit * (1f - Mathf.Clamp(d.margin, 0f, 0.4f)), Mathf.Min(cover, fit));

            m_Image.anchorMin = m_Image.anchorMax = m_Image.pivot = new Vector2(0.5f, 0.5f);
            m_Image.sizeDelta = new Vector2(w * scale, h * scale);
            float paperCx = d.paperX + d.paperW / 2f, paperCy = d.paperY + d.paperH / 2f;     // fractions, y from the top
            m_Image.anchoredPosition = new Vector2((0.5f - paperCx) * w * scale, (paperCy - 0.5f) * h * scale);

            m_Sheet.anchorMin = m_Sheet.anchorMax = m_Sheet.pivot = new Vector2(0.5f, 0.5f);
            m_Sheet.sizeDelta = new Vector2(paperW * scale, paperH * scale);
            m_Sheet.anchoredPosition = Vector2.zero;

            m_Safe.anchorMin = new Vector2(d.safeX0, 1f - d.safeY1);
            m_Safe.anchorMax = new Vector2(d.safeX1, 1f - d.safeY0);
            m_Safe.offsetMin = m_Safe.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Puts the map page's controls where MapLayout.json says (N-206), so the layout is changed by editing a file (tools/map_layout_editor),
    /// with no rebuild and no recompile: the page applies it each time it opens. Lives on the page's "Design" rect; finds its parts by name.
    /// </summary>
    public class MapLayoutApplier : MonoBehaviour
    {
        public const string LiveName = "MapLayout";
        public const string DefaultName = "MapLayoutDefault";
        const string k_LiveFile = "_Project/Resources/MapLayout.json";

        void OnEnable() => Apply();

        /// <summary>The layout on disk now (the live file in the editor, the packed copy in a build), else the default.</summary>
        public static MapLayoutData Load()
        {
            string json = null;
#if UNITY_EDITOR
            try
            {
                string path = System.IO.Path.Combine(Application.dataPath, k_LiveFile);
                if (System.IO.File.Exists(path))
                    json = System.IO.File.ReadAllText(path);
            }
            catch (Exception) { }
#endif
            var data = Parse(json);
            if (data == null)
                data = Parse(Resources.Load<TextAsset>(LiveName)?.text);
            if (data == null)
                data = Parse(Resources.Load<TextAsset>(DefaultName)?.text);
            return data;
        }

        static MapLayoutData Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                var data = JsonUtility.FromJson<MapLayoutData>(json);
                return data != null && data.stops != null && data.stops.Length > 0 && data.go != null && data.back != null ? data : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public void Apply()
        {
            var data = Load();
            if (data == null)
                return;
            var design = (RectTransform)transform;
            float height = data.designH;

            void Put(RectTransform rect, MapBox box)
            {
                if (rect == null || box == null)
                    return;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(box.x, height - box.y);
                rect.sizeDelta = new Vector2(box.w, box.h);
                rect.localScale = new Vector3(box.scale, box.scale, 1f);
            }

            Put(design.Find("Back") as RectTransform, data.back);
            Put(design.Find("Settings") as RectTransform, data.settings);
            var info = design.Find("Info");
            if (info != null)
            {
                Put(info.Find("Header") as RectTransform, data.header);
                Put(info.Find("Number") as RectTransform, data.number);
                Put(info.Find("Name") as RectTransform, data.name);
                Put(info.Find("Ornament") as RectTransform, data.ornament);
                Put(info.Find("Line") as RectTransform, data.line);
                Put(info.Find("Go") as RectTransform, data.go);
            }

            var road = design.Find("Road") as RectTransform;
            if (road == null)
                return;
            var centres = new List<Vector2>();
            for (int i = 0; i < data.stops.Length; i++)
            {
                var stop = road.Find("Stop " + i) as RectTransform;
                var s = data.stops[i];
                var centre = new Vector2(s.x, height - s.y);
                centres.Add(centre);
                if (stop == null)
                    continue;
                stop.anchorMin = stop.anchorMax = Vector2.zero;
                stop.pivot = new Vector2(0.5f, 0.5f);
                stop.anchoredPosition = centre;
                stop.sizeDelta = Vector2.one * s.size;
                var label = stop.Find("Name") as RectTransform;
                if (label != null)
                {
                    label.anchorMin = label.anchorMax = new Vector2(0.5f, 0.5f);
                    label.pivot = new Vector2(0.5f, 0.5f);
                    label.anchoredPosition = new Vector2(s.nameX, -s.nameY);
                    label.sizeDelta = new Vector2(170f, 36f);
                    label.localScale = new Vector3(s.nameScale, s.nameScale, 1f);
                }
            }
            DrawRoad(road.Find("Dots") as RectTransform, centres, data);
            var backdrop = GetComponentInParent<MapBackdrop>(true);
            if (backdrop != null)
                backdrop.Configure(data.backdrop);
        }

        /// <summary>Dots along a gentle curve between each pair of stops, like a road inked on a map (the same curve the builder once drew).</summary>
        static void DrawRoad(RectTransform dots, List<Vector2> stops, MapLayoutData data)
        {
            if (dots == null)
                return;
            RectTransform proto = dots.Find("Proto") as RectTransform;
            if (proto == null)
                return;
            proto.gameObject.SetActive(false);
            for (int i = dots.childCount - 1; i >= 0; i--)
            {
                var child = dots.GetChild(i);
                if (child == proto)
                    continue;
                child.gameObject.SetActive(false);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
            for (int i = 0; i + 1 < stops.Count; i++)
            {
                Vector2 a = stops[i], b = stops[i + 1];
                var mid = (a + b) / 2f;
                var normal = new Vector2(-(b - a).y, (b - a).x).normalized;
                float bend = data.bends != null && i < data.bends.Length ? data.bends[i] : (i % 2 == 0 ? 45f : -45f);
                var control = mid + normal * bend;
                int count = Mathf.RoundToInt(Vector2.Distance(a, b) / Mathf.Max(4f, data.roadStep));
                for (int d = 1; d < count; d++)
                {
                    float t = d / (float)count;
                    var p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b;
                    if (Vector2.Distance(p, a) < data.roadGap || Vector2.Distance(p, b) < data.roadGap)
                        continue;
                    var dot = Instantiate(proto, dots, false);
                    dot.name = "Dot";
                    dot.gameObject.SetActive(true);
                    dot.anchoredPosition = p;
                    dot.sizeDelta = Vector2.one * (d % 2 == 0 ? 11f : 8f);
                }
            }
        }
    }
}
