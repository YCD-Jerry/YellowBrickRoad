using System.Collections.Generic;
using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// A four-legged Tripo beast's body language, laid on its bones after the animation (it has only a walk cycle): the story sets how far it has
    /// crouched, how its fore and hind legs reach, each swung about the beast's own side axis, knee or elbow bending against it, and how far chest
    /// and head dip. A leg is the four-bone chain Tripo's rig names n_Left_Limb_0..; 0 the fore legs, 1 the hind.
    /// Each turn starts from the pose it last animated, never from last frame's turn, whether or not a held Animator (speed 0) is writing the bones
    /// that frame (BeastGait has met it not doing so), and goes back to that pose when the story lets go.
    /// </summary>
    public class BeastLeapPose : MonoBehaviour
    {
        [SerializeField] Transform[] m_ForeUpper, m_ForeLower, m_HindUpper, m_HindLower;
        [SerializeField] Transform m_Head;
        [SerializeField] Transform[] m_Chest, m_Shoulders;

        /// <summary>0 standing, 1 full crouch: the body sinks (the story lowers it) and the legs fold under it.</summary>
        public float Crouch { get; set; }
        /// <summary>Degrees the fore legs swing forward.</summary>
        public float ForeReach { get; set; }
        /// <summary>Degrees one fore leg swings forward beyond the other: a blow of the paw.</summary>
        public float PawStrike { get; set; }
        /// <summary>Degrees the hind legs swing forward (negative: thrust out behind).</summary>
        public float HindReach { get; set; }

        /// <summary>Degrees the head nods down from where the body has taken it (rearing, it stays on its prey).</summary>
        public float HeadNod { get; set; }

        /// <summary>Degrees the chest bows down in front (negative: it lifts), the shoulders turning back so the legs still stand.</summary>
        public float ChestDip { get; set; }

        class Layer
        {
            public Transform Bone;
            public Quaternion Animated, Written;
            public bool Touched;
        }

        Layer[] m_ForeUp, m_ForeLow, m_HindUp, m_HindLow, m_ChestLayers, m_ShoulderLayers;
        Layer m_HeadLayer;
        readonly List<Layer> m_All = new();
        bool m_Dirty;

        public void ConfigureHead(Transform head) => m_Head = head;

        public void ConfigureChest(Transform[] chest, Transform[] shoulders)
        {
            m_Chest = chest;
            m_Shoulders = shoulders;
        }

        public void Configure(Transform[] foreUpper, Transform[] foreLower, Transform[] hindUpper, Transform[] hindLower)
        {
            m_ForeUpper = foreUpper;
            m_ForeLower = foreLower;
            m_HindUpper = hindUpper;
            m_HindLower = hindLower;
        }

        Layer[] Layers(Transform[] bones)
        {
            var layers = new List<Layer>();
            if (bones != null)
                foreach (var bone in bones)
                    if (bone != null)
                        layers.Add(new Layer { Bone = bone });
            m_All.AddRange(layers);
            return layers.ToArray();
        }

        void LateUpdate()
        {
            if (m_ForeUp == null)
            {
                m_ChestLayers = Layers(m_Chest);
                m_ShoulderLayers = Layers(m_Shoulders);
                m_ForeUp = Layers(m_ForeUpper);
                m_ForeLow = Layers(m_ForeLower);
                m_HindUp = Layers(m_HindUpper);
                m_HindLow = Layers(m_HindLower);
                if (m_Head != null)
                    m_HeadLayer = Layers(new[] { m_Head })[0];
            }
            if (Crouch == 0f && ForeReach == 0f && PawStrike == 0f && HindReach == 0f && HeadNod == 0f && ChestDip == 0f)
            {
                // Back to the pose it last animated, if the Animator is not writing it again anyway.
                if (m_Dirty)
                    foreach (var layer in m_All)
                    {
                        if (layer.Touched && layer.Bone.localRotation == layer.Written)
                            layer.Bone.localRotation = layer.Animated;
                        layer.Touched = false;
                    }
                m_Dirty = false;
                return;
            }
            m_Dirty = true;
            var side = transform.right;
            // Down the chain: a child's turn starts from where its parent has just gone.
            foreach (var layer in m_ChestLayers)
                Turn(layer, side, ChestDip);
            Swing(m_ShoulderLayers, side, -ChestDip);
            // Unity's left-handed turn about +x swings a hanging leg backward, so forward is the negative angle.
            for (int i = 0; i < m_ForeUp.Length; i++)
                Turn(m_ForeUp[i], side, -ForeReach + Crouch * 22f - (i == 0 ? PawStrike : 0f));
            Swing(m_ForeLow, side, -Crouch * 44f + Mathf.Max(0f, ForeReach) * 0.25f);
            Swing(m_HindUp, side, -HindReach - Crouch * 38f);
            Swing(m_HindLow, side, Crouch * 70f + Mathf.Max(0f, HindReach) * 0.8f);
            if (m_HeadLayer != null)
                Turn(m_HeadLayer, side, HeadNod);
        }

        static void Swing(Layer[] layers, Vector3 axis, float degrees)
        {
            foreach (var layer in layers)
                Turn(layer, axis, degrees);
        }

        static void Turn(Layer layer, Vector3 axis, float degrees)
        {
            var bone = layer.Bone;
            var local = bone.localRotation;
            if (layer.Touched && local == layer.Written)
                local = layer.Animated;
            else
                layer.Animated = local;
            var parent = bone.parent != null ? bone.parent.rotation : Quaternion.identity;
            bone.rotation = Quaternion.AngleAxis(degrees, axis) * (parent * local);
            layer.Written = bone.localRotation;
            layer.Touched = true;
        }
    }
}
