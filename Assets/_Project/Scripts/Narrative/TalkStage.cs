using System;
using System.Collections.Generic;
using UnityEngine;
using YBR.Gameplay;

namespace YBR.Narrative
{
    /// <summary>
    /// Who looks at whom during a conversation (N-61) and who comes over to hear it (N-51). The speaker and the one spoken to
    /// face each other, body and head; everyone else near turns to the speaker, the head at once and the body only when it is
    /// well off. The companions walk over to within 3-5 m of the talk (<see cref="CompanionFollower.TalkGather"/>), unless the
    /// player is walking, when the party just strolls with her as ever. Nothing here takes the camera or the walk.
    /// </summary>
    public sealed class TalkStage
    {
        const float k_InRange = 12f;            // m: farther than this and he isn't in this conversation
        const float k_NearestListener = 8f;     // m: a lone line is said to whoever is this near, or to nobody
        const float k_Bystander = 40f;          // degrees off before a bystander's body comes round

        readonly Transform[] m_Lines;
        readonly Transform m_Dorothy;
        readonly Func<Transform, bool> m_MayTurn;
        readonly List<TalkFacing> m_Looking = new();
        readonly List<CompanionFollower> m_Gathered = new();

        /// <param name="lineBodies">Each line's speaker's body; null for narration or a voice with nobody there.</param>
        /// <param name="mayTurn">Whether this body may be turned now (not Dorothy or whoever the player steers while they can walk).</param>
        public TalkStage(Transform[] lineBodies, Transform dorothy, Func<Transform, bool> mayTurn, bool gather)
        {
            m_Lines = lineBodies;
            m_Dorothy = dorothy;
            m_MayTurn = mayTurn;
            if (gather)
                Gather();
        }

        /// <summary>The talk's middle: the speakers near the first of them.</summary>
        Vector3? Hub()
        {
            Transform first = null;
            var sum = Vector3.zero;
            var seen = new HashSet<Transform>();
            foreach (var body in m_Lines)
            {
                if (body == null || !body.gameObject.activeInHierarchy || !seen.Add(body))
                    continue;
                first ??= body;
                if (Vector3.Distance(first.position, body.position) > 10f)
                    continue;
                sum += body.position;
            }
            if (first == null)
                return null;
            int near = 0;
            foreach (var body in seen)
                if (Vector3.Distance(first.position, body.position) <= 10f)
                    near++;
            return sum / near;
        }

        void Gather()
        {
            var hub = Hub();
            if (hub == null)
                return;
            var taken = new List<Vector3>();
            foreach (var body in m_Lines)
                if (body != null && body.gameObject.activeInHierarchy)
                    taken.Add(body.position);
            if (m_Dorothy != null)
                taken.Add(m_Dorothy.position);
            foreach (var one in CompanionFollower.Party)
                if (one.IsCompanion && Array.IndexOf(m_Lines, one.transform) < 0 && one.TalkGather(hub.Value, taken))
                    m_Gathered.Add(one);
            // A speaker a long way off walks over too; one already by the talk stays where the scene put him.
            foreach (var one in CompanionFollower.Party)
                if (one.IsCompanion && Array.IndexOf(m_Lines, one.transform) >= 0
                    && Vector3.ProjectOnPlane(one.transform.position - hub.Value, Vector3.up).magnitude > CompanionFollower.k_TalkFar && one.TalkGather(hub.Value, taken))
                    m_Gathered.Add(one);
        }

        /// <summary>Line <paramref name="index"/> is being said.</summary>
        public void Line(int index)
        {
            var speaker = m_Lines[index];
            if (speaker == null || !speaker.gameObject.activeInHierarchy)
                return;
            var listener = ListenerOf(index);
            Set(speaker, listener, 12f);
            if (listener != null)
                Set(listener, speaker, 12f);
            foreach (var other in Others())
                if (other != speaker && other != listener && Vector3.Distance(other.position, speaker.position) <= k_InRange)
                    Set(other, speaker, k_Bystander);
        }

        /// <summary>Everyone looks at <paramref name="thing"/> instead (a conversation about something in front of them).</summary>
        public void AllLookAt(Transform thing)
        {
            foreach (var other in Others())
                if (Vector3.Distance(other.position, thing.position) <= k_InRange * 3f)
                    Set(other, thing, k_Bystander);
        }

        IEnumerable<Transform> Others()
        {
            if (m_Dorothy != null)
                yield return m_Dorothy;
            foreach (var one in CompanionFollower.Party)
                yield return one.transform;
            foreach (var body in m_Lines)
                if (body != null && body.gameObject.activeInHierarchy)
                    yield return body;
        }

        /// <summary>The last one who spoke; else the next who will; else Dorothy; else whoever is near.</summary>
        Transform ListenerOf(int index)
        {
            var speaker = m_Lines[index];
            for (int i = index - 1; i >= 0; i--)
                if (Usable(m_Lines[i], speaker))
                    return m_Lines[i];
            for (int i = index + 1; i < m_Lines.Length; i++)
                if (Usable(m_Lines[i], speaker))
                    return m_Lines[i];
            if (Usable(m_Dorothy, speaker) && Vector3.Distance(m_Dorothy.position, speaker.position) <= k_NearestListener)
                return m_Dorothy;
            Transform nearest = null;
            float best = k_NearestListener;
            foreach (var one in CompanionFollower.Party)
            {
                float there = Vector3.Distance(one.transform.position, speaker.position);
                if (one.transform != speaker && there < best)
                {
                    best = there;
                    nearest = one.transform;
                }
            }
            return nearest;
        }

        static bool Usable(Transform body, Transform speaker) => body != null && body != speaker && body.gameObject.activeInHierarchy;

        void Set(Transform who, Transform at, float turnFrom)
        {
            var facing = TalkFacing.Of(who);
            if (!facing.IsFigure)
                return;
            if (!m_Looking.Contains(facing))
                m_Looking.Add(facing);
            if (at == null)
                facing.Stop();
            else
            {
                TalkFacing.Of(at);
                facing.Look(at, m_MayTurn(who), turnFrom);
            }
        }

        /// <summary>The conversation is over: heads back, the companions go on as they were.</summary>
        public void End()
        {
            foreach (var facing in m_Looking)
                if (facing != null)
                    facing.Stop();
            foreach (var one in m_Gathered)
                if (one != null)
                    one.TalkRelease();
        }
    }
}
