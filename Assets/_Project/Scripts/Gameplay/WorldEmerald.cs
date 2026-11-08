using System.Collections.Generic;
using UnityEngine;
using YBR.Core;
using YBR.UI;

namespace YBR.Gameplay
{
    /// <summary>
    /// An emerald hidden in the world (N-90, the user: 「全程没有任何提示」): no objective, no marker, nothing on the map, only the
    /// F prompt when she is very close. One a chapter, numbered in the order they come; gone for good once found, whichever
    /// scene or tile holds it. The stone is the loading screen's (<see cref="LoadingCrystal"/>): its hexagon and colours, cut in
    /// the round, made here at run time, so no scene holds a mesh a later build can break. Placed by
    /// Ch0GrayboxBuilder.HideEmerald. Not solid; ignored layer.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(Interactable))]
    public class WorldEmerald : MonoBehaviour
    {
        const float k_Scale = 0.14f, k_Depth = 0.32f, k_TurnPerSecond = 28f, k_Bob = 0.025f;

        [Tooltip("The chapter it lies in: its id, and its number among all of them (the prologue's is the first).")]
        [SerializeField] int m_Chapter;
        [Tooltip("Told apart from the chapter's other emerald (N-118: Chapter 6's behind the screen); empty for the first.")]
        [SerializeField] string m_Suffix = "";
        [Tooltip("Its number when found, when it isn't the chapter's first (0: the chapter's).")]
        [SerializeField] int m_Order;

        static Mesh s_Mesh;
        Vector3 m_Rest;

        public string Id => string.IsNullOrEmpty(m_Suffix) ? "ch" + m_Chapter : "ch" + m_Chapter + "_" + m_Suffix;

        public void Configure(int chapter, string suffix = "", int order = 0)
        {
            m_Chapter = chapter;
            m_Suffix = suffix;
            m_Order = order;
        }

        void Awake()
        {
            if (Emeralds.IsFound(Id))
            {
                gameObject.SetActive(false);
                return;
            }
            GetComponent<MeshFilter>().sharedMesh = StoneMesh();
            m_Rest = transform.localPosition;
            GetComponent<Interactable>().Interacted += OnPicked;
        }

        void Update()
        {
            transform.Rotate(0f, k_TurnPerSecond * Time.deltaTime, 0f, Space.World);
            transform.localPosition = m_Rest + Vector3.up * (k_Bob * Mathf.Sin(Time.time * 1.3f));
        }

        void OnPicked(Interactable _)
        {
            if (Emeralds.Find(Id))
            {
                var hud = FindAnyObjectByType<Hud>();
                if (hud != null)
                    hud.Notify(Loc.Get(Loc.UI, "emerald_found"), Loc.Get(Loc.UI, "emerald_order_" + Number()), 4f, null, "UI-02");
            }
            gameObject.SetActive(false);
        }

        /// <summary>Its place in the count: its index in <see cref="Emeralds.Hidden"/> (the list is the one truth), else the order set, else the chapter's.</summary>
        int Number()
        {
            int index = System.Array.IndexOf(Emeralds.Hidden, Id);
            return index >= 0 ? index + 1 : (m_Order > 0 ? m_Order : m_Chapter + 1);
        }

        /// <summary>The loading crystal's outline, a crown to a table on both sides. Faces apart, so each catches the light as it turns.</summary>
        static Mesh StoneMesh()
        {
            if (s_Mesh != null)
                return s_Mesh;
            var corners = LoadingCrystal.Corners();
            var vertices = new List<Vector3>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            void Face(Color colourA, Color colourB, params Vector3[] points)
            {
                int start = vertices.Count;
                for (int i = 0; i < points.Length; i++)
                {
                    vertices.Add(points[i] * k_Scale);
                    colours.Add(i < 2 ? colourA : colourB);
                }
                for (int i = 1; i + 1 < points.Length; i++)
                {
                    triangles.Add(start);
                    triangles.Add(start + i);
                    triangles.Add(start + i + 1);
                }
            }
            foreach (float side in new[] { 1f, -1f })
                for (int i = 0; i < 6; i++)
                {
                    int j = (i + 1) % 6;
                    Vector3 a = corners[side > 0f ? j : i], b = corners[side > 0f ? i : j];
                    var ta = new Vector3(a.x * 0.5f, a.y * 0.5f, side * k_Depth);
                    var tb = new Vector3(b.x * 0.5f, b.y * 0.5f, side * k_Depth);
                    Face(LoadingCrystal.Mid, LoadingCrystal.Bright, a, b, tb, ta);
                    Face(LoadingCrystal.Core, LoadingCrystal.Bright, new Vector3(0f, 0f, side * k_Depth), ta, tb);
                }
            var mesh = new Mesh { name = "WorldEmerald" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return s_Mesh = mesh;
        }
    }
}
