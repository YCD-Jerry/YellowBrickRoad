using UnityEngine;

namespace YBR.Gameplay
{
    /// <summary>
    /// Where the poppies stand (PoppyField), sown by the chapter's builder on its own ground. A million plants as text would
    /// pass the project's 50 MB limit, so <see cref="Data"/> is a binary file: for each plant x, y, z (0..65535 across
    /// <see cref="Scale"/> from <see cref="Origin"/>), its rank, and its turn (bit 15: in bud), each two bytes little-endian;
    /// chunk by chunk (<see cref="ChunkSize"/> metres, buds apart), each chunk sorted by rank.
    /// </summary>
    public class PoppyBed : ScriptableObject
    {
        public const int k_RecordBytes = 10;

        public TextAsset Data;
        public Vector3 Origin;
        public Vector3 Scale;
        public int ChunkSize = 3;
    }
}
