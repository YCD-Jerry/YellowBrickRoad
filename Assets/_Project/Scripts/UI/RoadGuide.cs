using UnityEngine;
using YBR.Gameplay;

namespace YBR.UI
{
    /// <summary>
    /// The guide on the road (N-279; the user: 「当玩家靠得越来越近的时候，那个引导点就会再往后跳一段」): the white way-marker with its metres left
    /// (<see cref="ObjectiveMarkers"/>), not on a fixed place but on a spot that hops on up the road as she comes near. It goes with the
    /// top-left line (N-161): a director calls <see cref="Follow(RoadPath, Transform)"/> right after setting a line that asks her to walk the
    /// road, and the next set or cleared line ends it, so a road step marks nothing else. The spot is an empty object with no collider, so
    /// the camera, feet and NavMesh never know of it, and it is made in code on every Hud, so no scene needs rebuilding. How it moves is in
    /// <see cref="RoadGuideWalk"/>.
    /// </summary>
    public class RoadGuide : MonoBehaviour
    {
        Hud m_Hud;
        RoadPath m_Road;
        RoadGuideWalk m_Walk;
        int m_Step = -1;
        Transform m_Spot;
        bool m_Marked;

        public void Bind(Hud hud) => m_Hud = hud;

        /// <summary>For the line just set: along this road to this place. With no road given, the road nearest the place.</summary>
        public void Follow(RoadPath road, Transform end)
        {
            if (end == null)
                return;
            road = road != null ? road : Nearest(end.position);
            if (road != null)
                Follow(road, road.Locate(end.position, out _));
        }

        public void Follow(RoadPath road, float endAlong)
        {
            var player = m_Hud != null ? m_Hud.PlayerTransform : null;
            if (road == null || player == null)
                return;
            m_Road = road;
            m_Walk = new RoadGuideWalk(road.Locate(player.position, out _), Mathf.Clamp(endAlong, 0f, road.Length));
            m_Step = m_Hud.ObjectiveStep;
        }

        static RoadPath Nearest(Vector3 place)
        {
            RoadPath best = null;
            float least = float.MaxValue;
            foreach (var road in RoadPath.All)
            {
                road.Locate(place, out float across);
                if (across < least)
                {
                    least = across;
                    best = road;
                }
            }
            return best;
        }

        void LateUpdate()
        {
            if (m_Walk == null)
                return;
            var player = m_Hud.PlayerTransform;
            if (m_Road == null || !m_Road.isActiveAndEnabled || player == null || m_Hud.ObjectiveStep != m_Step)
            {
                m_Walk = null;
                Mark(false);
                return;
            }
            bool free = m_Hud.PlayerHasControl && !m_Hud.NarrationShowing && m_Hud.FadeAlpha < 0.5f && !LoadingScreen.Showing && !Hud.SceneSkipping;
            var at = m_Road.PointAt(m_Walk.Along);
            float near = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(player.position.x, player.position.z));
            m_Walk.Step(Time.deltaTime, m_Road.Locate(player.position, out _), near, free);
            m_Walk.Pose(out float along, out float height, out _);
            if (m_Spot == null)
            {
                m_Spot = new GameObject("RoadGuideSpot").transform;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(m_Spot.gameObject, gameObject.scene);
            }
            m_Spot.position = m_Road.PointAt(along) + Vector3.up * height;
            Mark(m_Walk.Seen > 0.5f);
        }

        void Mark(bool on)
        {
            var markers = m_Hud.Markers;
            if (markers == null || m_Marked == on)
                return;
            m_Marked = on;
            markers.Roving = m_Spot;
            if (on)
                markers.Show(m_Spot);
            else
                markers.Hide(m_Spot);
        }

        void OnDestroy()
        {
            if (m_Spot != null)
                Destroy(m_Spot.gameObject);
        }
    }
}
