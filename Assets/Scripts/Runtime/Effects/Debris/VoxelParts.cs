using System;
using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// The pieces of a model that is more than one mesh, so that the materialising effect can build it from all of them
    /// (Cylinder Shooter > Enemies > Set Up Spawn-In Effect). Not needed for a model in one piece.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VoxelParts : MonoBehaviour
    {
        [Serializable]
        public struct Part
        {
            [Tooltip("This piece's own *_Voxels.json.")]
            public TextAsset Voxels;
            [Tooltip("The piece itself, inside this object.")]
            public Transform Transform;
        }

        [SerializeField] private Part[] _parts = Array.Empty<Part>();

        public IReadOnlyList<Part> Parts => _parts;
    }
}
