using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>Where the poppies stand (PoppyField): x, y, z and a turn in degrees, one a plant (a turn of 360 or more: a plant in bud, 360 less). Sown by the chapter's builder on its own ground.</summary>
    public class PoppyBed : ScriptableObject
    {
        public Vector4[] Plants = System.Array.Empty<Vector4>();
    }
}
