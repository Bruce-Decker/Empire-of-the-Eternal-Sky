using System;
using UnityEngine;

namespace EternalSky.Simulation
{
    /// <summary>Axis-aligned playable rectangle on the ground plane, centred on the world origin.</summary>
    [Serializable]
    public readonly struct MapBounds
    {
        public readonly float HalfWidth;
        public readonly float HalfLength;

        public MapBounds(Vector2 sizeInMetres)
        {
            HalfWidth = Mathf.Max(0f, sizeInMetres.x * 0.5f);
            HalfLength = Mathf.Max(0f, sizeInMetres.y * 0.5f);
        }

        public bool Contains(Vector3 position) =>
            Mathf.Abs(position.x) <= HalfWidth && Mathf.Abs(position.z) <= HalfLength;

        /// <summary>Returns the nearest position inside the bounds; height is left unchanged.</summary>
        public Vector3 Clamp(Vector3 position) => new Vector3(
            Mathf.Clamp(position.x, -HalfWidth, HalfWidth),
            position.y,
            Mathf.Clamp(position.z, -HalfLength, HalfLength));
    }
}
