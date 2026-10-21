using UnityEngine;

namespace Scrubble.World
{
    /// <summary>A capped cone (base at y = 0, tip at y = height) for placeholder props such as the party hat.</summary>
    public static class ConeMesh
    {
        public static Mesh Create(float radius, float height, int sectors = 24)
        {
            sectors = Mathf.Max(3, sectors);
            var vertices = new Vector3[sectors * 2 + 2];
            var triangles = new int[sectors * 6];

            // Side: one ring at the base plus a tip copy per sector (so each face gets its own smooth normal).
            for (int s = 0; s < sectors; s++)
            {
                float angle = s / (float)sectors * Mathf.PI * 2f;
                vertices[s] = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
                vertices[sectors + s] = new Vector3(0f, height, 0f);
            }
            int baseCentre = sectors * 2;
            vertices[baseCentre] = Vector3.zero;
            vertices[baseCentre + 1] = new Vector3(0f, height, 0f);

            for (int s = 0; s < sectors; s++)
            {
                int next = (s + 1) % sectors;
                int side = s * 6;
                // Clockwise seen from outside (Unity's front face): sides face out, the base faces down.
                triangles[side] = s;
                triangles[side + 1] = next;
                triangles[side + 2] = sectors + s;
                triangles[side + 3] = baseCentre;
                triangles[side + 4] = next;
                triangles[side + 5] = s;
            }

            var mesh = new Mesh { name = "Cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
