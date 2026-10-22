using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Builds one combined, vertex-coloured mesh out of soft cartoon primitives (rounded boxes, cylinders, spheres, tori and
    /// free-form grids). Editor-only: the theater's seats, curtains, light rigs and trims are made with this and saved as mesh
    /// assets, so the whole look is regenerated from code and tweakable without a modelling tool.
    /// </summary>
    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Vector2> uvs = new();
        private readonly List<Color32> colors = new();
        private readonly List<int> triangles = new();

        public int VertexCount => vertices.Count;

        /// <summary>A box with rounded edges and corners. UVs are planar in metres (per dominant face axis), so tiling textures stay square.</summary>
        public void RoundedBox(Vector3 center, Vector3 size, float radius, Color32 color, int segments = 3, Quaternion? rotation = null)
        {
            Matrix4x4 transform = Matrix4x4.TRS(center, rotation ?? Quaternion.identity, Vector3.one);
            Vector3 half = size * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));
            Vector3 inner = half - Vector3.one * r;

            float[] xs = AxisSamples(half.x, inner.x, segments, r);
            float[] ys = AxisSamples(half.y, inner.y, segments, r);
            float[] zs = AxisSamples(half.z, inner.z, segments, r);

            // Six faces: (fixed axis, sign), the other two axes vary.
            AddFace(transform, half, inner, r, color, 0, 1f, ys, zs);
            AddFace(transform, half, inner, r, color, 0, -1f, ys, zs);
            AddFace(transform, half, inner, r, color, 1, 1f, zs, xs);
            AddFace(transform, half, inner, r, color, 1, -1f, zs, xs);
            AddFace(transform, half, inner, r, color, 2, 1f, xs, ys);
            AddFace(transform, half, inner, r, color, 2, -1f, xs, ys);
        }

        private static float[] AxisSamples(float half, float inner, int segments, float radius)
        {
            if (radius <= 0.0001f)
                return new[] { -half, half };

            var samples = new List<float>();
            for (int i = 0; i <= segments; i++)
                samples.Add(-half + radius * i / segments);
            for (int i = 0; i <= segments; i++)
                samples.Add(inner + radius * i / segments);
            return samples.ToArray();
        }

        private void AddFace(Matrix4x4 transform, Vector3 half, Vector3 inner, float radius, Color32 color, int fixedAxis, float sign, float[] aSamples, float[] bSamples)
        {
            int axisA = (fixedAxis + 1) % 3;
            int axisB = (fixedAxis + 2) % 3;
            int baseIndex = vertices.Count;

            for (int b = 0; b < bSamples.Length; b++)
            {
                for (int a = 0; a < aSamples.Length; a++)
                {
                    Vector3 onBox = Vector3.zero;
                    onBox[fixedAxis] = sign * half[fixedAxis];
                    onBox[axisA] = aSamples[a];
                    onBox[axisB] = bSamples[b];

                    Vector3 clamped = new(
                        Mathf.Clamp(onBox.x, -inner.x, inner.x), Mathf.Clamp(onBox.y, -inner.y, inner.y), Mathf.Clamp(onBox.z, -inner.z, inner.z));
                    Vector3 direction = onBox - clamped;
                    Vector3 normal = direction.sqrMagnitude > 1e-10f ? direction.normalized : Axis(fixedAxis, sign);
                    Vector3 position = radius > 0.0001f ? clamped + normal * radius : onBox;

                    vertices.Add(transform.MultiplyPoint3x4(position));
                    normals.Add(transform.MultiplyVector(normal).normalized);
                    // Walls and tops tile in metres with u horizontal: x faces use z, y faces use x and z, z faces use x.
                    uvs.Add(fixedAxis == 0 ? new Vector2(position.z, position.y) : fixedAxis == 1 ? new Vector2(position.x, position.z) : new Vector2(position.x, position.y));
                    colors.Add(color);
                }
            }

            // Unity treats clockwise triangles as front-facing: the (A, B) grid order is clockwise seen from the positive side.
            bool flip = sign < 0f;
            int stride = aSamples.Length;
            for (int b = 0; b < bSamples.Length - 1; b++)
            {
                for (int a = 0; a < aSamples.Length - 1; a++)
                {
                    int i0 = baseIndex + b * stride + a;
                    AddQuad(i0, i0 + 1, i0 + stride + 1, i0 + stride, flip);
                }
            }
        }

        private static Vector3 Axis(int axis, float sign)
        {
            Vector3 v = Vector3.zero;
            v[axis] = sign;
            return v;
        }

        /// <summary>A quad whose corners a, b, c, d run clockwise as seen from the front (reversed when <paramref name="flip"/>).</summary>
        private void AddQuad(int a, int b, int c, int d, bool flip)
        {
            if (!flip)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }
            else
            {
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(a); triangles.Add(d); triangles.Add(c);
            }
        }

        /// <summary>An upright (Y axis) cylinder or cone frustum; <paramref name="topRadius"/> below zero means the same as the bottom.</summary>
        public void Cylinder(Vector3 center, float radius, float height, int sides, Color32 color, Quaternion? rotation = null, float topRadius = -1f, bool caps = true)
        {
            Matrix4x4 transform = Matrix4x4.TRS(center, rotation ?? Quaternion.identity, Vector3.one);
            float top = topRadius < 0f ? radius : topRadius;
            float halfHeight = height * 0.5f;
            float slope = (radius - top) / Mathf.Max(0.0001f, height);

            int baseIndex = vertices.Count;
            for (int ring = 0; ring < 2; ring++)
            {
                float y = ring == 0 ? -halfHeight : halfHeight;
                float ringRadius = ring == 0 ? radius : top;
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i / (float)sides * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    vertices.Add(transform.MultiplyPoint3x4(new Vector3(cos * ringRadius, y, sin * ringRadius)));
                    normals.Add(transform.MultiplyVector(new Vector3(cos, slope, sin).normalized).normalized);
                    uvs.Add(new Vector2(i / (float)sides * radius * Mathf.PI * 2f, y + halfHeight));
                    colors.Add(color);
                }
            }
            int stride = sides + 1;
            for (int i = 0; i < sides; i++)
            {
                int i0 = baseIndex + i;
                AddQuad(i0, i0 + 1, i0 + stride + 1, i0 + stride, flip: true);
            }

            if (!caps)
                return;
            Cap(transform, -halfHeight, radius, sides, color, down: true);
            Cap(transform, halfHeight, top, sides, color, down: false);
        }

        private void Cap(Matrix4x4 transform, float y, float radius, int sides, Color32 color, bool down)
        {
            if (radius <= 0.0001f)
                return;
            int centerIndex = vertices.Count;
            Vector3 normal = transform.MultiplyVector(down ? Vector3.down : Vector3.up).normalized;
            vertices.Add(transform.MultiplyPoint3x4(new Vector3(0f, y, 0f)));
            normals.Add(normal); uvs.Add(Vector2.zero); colors.Add(color);
            for (int i = 0; i <= sides; i++)
            {
                float angle = i / (float)sides * Mathf.PI * 2f;
                Vector3 p = new(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                vertices.Add(transform.MultiplyPoint3x4(p));
                normals.Add(normal); uvs.Add(new Vector2(p.x, p.z)); colors.Add(color);
            }
            for (int i = 0; i < sides; i++)
            {
                if (down)
                {
                    triangles.Add(centerIndex); triangles.Add(centerIndex + i + 1); triangles.Add(centerIndex + i + 2);
                }
                else
                {
                    triangles.Add(centerIndex); triangles.Add(centerIndex + i + 2); triangles.Add(centerIndex + i + 1);
                }
            }
        }

        /// <summary>A (possibly squashed) sphere.</summary>
        public void Sphere(Vector3 center, Vector3 radii, Color32 color, int latitudes = 8, int longitudes = 14, Quaternion? rotation = null)
        {
            Matrix4x4 transform = Matrix4x4.TRS(center, rotation ?? Quaternion.identity, Vector3.one);
            int baseIndex = vertices.Count;
            for (int lat = 0; lat <= latitudes; lat++)
            {
                float theta = lat / (float)latitudes * Mathf.PI;
                for (int lon = 0; lon <= longitudes; lon++)
                {
                    float phi = lon / (float)longitudes * Mathf.PI * 2f;
                    Vector3 unit = new(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    vertices.Add(transform.MultiplyPoint3x4(Vector3.Scale(unit, radii)));
                    Vector3 normal = new(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z);
                    normals.Add(transform.MultiplyVector(normal.normalized).normalized);
                    uvs.Add(new Vector2(lon / (float)longitudes, lat / (float)latitudes));
                    colors.Add(color);
                }
            }
            int stride = longitudes + 1;
            for (int lat = 0; lat < latitudes; lat++)
            {
                for (int lon = 0; lon < longitudes; lon++)
                {
                    int i0 = baseIndex + lat * stride + lon;
                    AddQuad(i0, i0 + 1, i0 + stride + 1, i0 + stride, flip: false);
                }
            }
        }

        /// <summary>A ring (torus) lying in the XZ plane.</summary>
        public void Torus(Vector3 center, float majorRadius, float minorRadius, Color32 color, int majorSegments = 28, int minorSegments = 8, Quaternion? rotation = null)
        {
            Matrix4x4 transform = Matrix4x4.TRS(center, rotation ?? Quaternion.identity, Vector3.one);
            int baseIndex = vertices.Count;
            for (int i = 0; i <= majorSegments; i++)
            {
                float u = i / (float)majorSegments * Mathf.PI * 2f;
                Vector3 ringCenter = new(Mathf.Cos(u) * majorRadius, 0f, Mathf.Sin(u) * majorRadius);
                Vector3 radial = new(Mathf.Cos(u), 0f, Mathf.Sin(u));
                for (int j = 0; j <= minorSegments; j++)
                {
                    float v = j / (float)minorSegments * Mathf.PI * 2f;
                    Vector3 normal = radial * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                    vertices.Add(transform.MultiplyPoint3x4(ringCenter + normal * minorRadius));
                    normals.Add(transform.MultiplyVector(normal).normalized);
                    uvs.Add(new Vector2(i / (float)majorSegments, j / (float)minorSegments));
                    colors.Add(color);
                }
            }
            int stride = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int i0 = baseIndex + i * stride + j;
                    AddQuad(i0, i0 + 1, i0 + stride + 1, i0 + stride, flip: false);
                }
            }
        }

        /// <summary>
        /// A free-form surface over a (<paramref name="columns"/> + 1) x (<paramref name="rows"/> + 1) grid, with smooth normals.
        /// Render it with a double-sided material (curtains, cloth, banners).
        /// </summary>
        public void Grid(int columns, int rows, Func<float, float, Vector3> position, Func<float, float, Color32> color, Func<float, float, Vector2> uv = null)
        {
            int baseIndex = vertices.Count;
            int stride = columns + 1;
            var positions = new Vector3[(columns + 1) * (rows + 1)];
            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                    positions[row * stride + column] = position(column / (float)columns, row / (float)rows);
            }

            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    float u = column / (float)columns;
                    float v = row / (float)rows;
                    Vector3 left = positions[row * stride + Mathf.Max(0, column - 1)];
                    Vector3 right = positions[row * stride + Mathf.Min(columns, column + 1)];
                    Vector3 down = positions[Mathf.Max(0, row - 1) * stride + column];
                    Vector3 up = positions[Mathf.Min(rows, row + 1) * stride + column];
                    Vector3 normal = Vector3.Cross(right - left, up - down).normalized;

                    vertices.Add(positions[row * stride + column]);
                    normals.Add(normal);
                    uvs.Add(uv != null ? uv(u, v) : new Vector2(u, v));
                    colors.Add(color(u, v));
                }
            }

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int i0 = baseIndex + row * stride + column;
                    AddQuad(i0, i0 + 1, i0 + stride + 1, i0 + stride, flip: false);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
