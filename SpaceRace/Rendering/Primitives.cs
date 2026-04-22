using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SpaceRace.Rendering;

public sealed class Mesh(VertexBuffer vb, IndexBuffer ib, int primitiveCount) : IDisposable
{
	public VertexBuffer Vertices { get; } = vb;
	public IndexBuffer Indices { get; } = ib;
	public int PrimitiveCount { get; } = primitiveCount;

	public void Draw(GraphicsDevice gd, Effect effect)
	{
		gd.SetVertexBuffer(Vertices);
		gd.Indices = Indices;
		foreach (var pass in effect.CurrentTechnique.Passes)
		{
			pass.Apply();
			gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, PrimitiveCount);
		}
	}

	public void Dispose()
	{
		Vertices?.Dispose();
		Indices?.Dispose();
	}
}

public static class Primitives
{
	public static Mesh BuildBox(GraphicsDevice gd, float w, float h, float d, Color color)
	{
		float hx = w * 0.5f, hy = h * 0.5f, hz = d * 0.5f;

		Vector3[] n = [
				new(0,0, 1), new(0,0,-1),
						new(1,0, 0), new(-1,0,0),
						new(0, 1,0), new(0,-1,0),
				];

		Vector3[][] faces = [
						[new Vector3(-hx,-hy, hz), new Vector3( hx,-hy, hz), new Vector3( hx, hy, hz), new Vector3(-hx, hy, hz)], // +Z
            [new Vector3( hx,-hy,-hz), new Vector3(-hx,-hy,-hz), new Vector3(-hx, hy,-hz), new Vector3( hx, hy,-hz)], // -Z
            [new Vector3( hx,-hy, hz), new Vector3( hx,-hy,-hz), new Vector3( hx, hy,-hz), new Vector3( hx, hy, hz)], // +X
            [new Vector3(-hx,-hy,-hz), new Vector3(-hx,-hy, hz), new Vector3(-hx, hy, hz), new Vector3(-hx, hy,-hz)], // -X
            [new Vector3(-hx, hy, hz), new Vector3( hx, hy, hz), new Vector3( hx, hy,-hz), new Vector3(-hx, hy,-hz)], // +Y
            [new Vector3(-hx,-hy,-hz), new Vector3( hx,-hy,-hz), new Vector3( hx,-hy, hz), new Vector3(-hx,-hy, hz)], // -Y
        ];

		var verts = new VertexPositionNormalColor[24];
		var idx = new short[36];
		for (int f = 0; f < 6; f++)
		{
			int v0 = f * 4;
			for (int k = 0; k < 4; k++)
				verts[v0 + k] = new VertexPositionNormalColor(faces[f][k], n[f], color);

			int i0 = f * 6;
			idx[i0 + 0] = (short)(v0 + 0);
			idx[i0 + 1] = (short)(v0 + 1);
			idx[i0 + 2] = (short)(v0 + 2);
			idx[i0 + 3] = (short)(v0 + 0);
			idx[i0 + 4] = (short)(v0 + 2);
			idx[i0 + 5] = (short)(v0 + 3);
		}

		var vb = new VertexBuffer(gd, VertexPositionNormalColor.Declaration, verts.Length, BufferUsage.WriteOnly);
		vb.SetData(verts);
		var ib = new IndexBuffer(gd, IndexElementSize.SixteenBits, idx.Length, BufferUsage.WriteOnly);
		ib.SetData(idx);
		return new Mesh(vb, ib, 12);
	}

	public static Mesh BuildTorus(GraphicsDevice gd, float majorRadius, float minorRadius, int majorSegments, int minorSegments, Color color)
	{
		int vcount = majorSegments * minorSegments;
		var verts = new VertexPositionNormalColor[vcount];
		var idx = new short[majorSegments * minorSegments * 6];

		for (int i = 0; i < majorSegments; i++)
		{
			float u = i / (float)majorSegments * MathHelper.TwoPi;
			float cu = MathF.Cos(u), su = MathF.Sin(u);
			// Ring axis is +Z (ring lies in the XY plane) — ship flies along +Z through it.
			Vector3 centerOfTube = new(majorRadius * cu, majorRadius * su, 0);
			Vector3 radialOut = new(cu, su, 0);

			for (int j = 0; j < minorSegments; j++)
			{
				float v = j / (float)minorSegments * MathHelper.TwoPi;
				float cv = MathF.Cos(v), sv = MathF.Sin(v);
				Vector3 normal = radialOut * cv + Vector3.UnitZ * sv;
				Vector3 position = centerOfTube + normal * minorRadius;
				verts[i * minorSegments + j] = new VertexPositionNormalColor(position, normal, color);
			}
		}

		int t = 0;
		for (int i = 0; i < majorSegments; i++)
		{
			int iNext = (i + 1) % majorSegments;
			for (int j = 0; j < minorSegments; j++)
			{
				int jNext = (j + 1) % minorSegments;
				short a = (short)(i * minorSegments + j);
				short b = (short)(iNext * minorSegments + j);
				short c = (short)(iNext * minorSegments + jNext);
				short d = (short)(i * minorSegments + jNext);
				idx[t++] = a; idx[t++] = b; idx[t++] = c;
				idx[t++] = a; idx[t++] = c; idx[t++] = d;
			}
		}

		var vb = new VertexBuffer(gd, VertexPositionNormalColor.Declaration, verts.Length, BufferUsage.WriteOnly);
		vb.SetData(verts);
		var ib = new IndexBuffer(gd, IndexElementSize.SixteenBits, idx.Length, BufferUsage.WriteOnly);
		ib.SetData(idx);
		return new Mesh(vb, ib, idx.Length / 3);
	}

	public static Mesh BuildCube(GraphicsDevice gd, float size)
	{
		float h = size * 0.5f;
		Vector3[] corners = [
				new(-h,-h,-h), new( h,-h,-h), new( h, h,-h), new(-h, h,-h),
						new(-h,-h, h), new( h,-h, h), new( h, h, h), new(-h, h, h),
				];
		short[] idx = [
				0,2,1, 0,3,2,
						4,5,6, 4,6,7,
						0,1,5, 0,5,4,
						2,3,7, 2,7,6,
						1,2,6, 1,6,5,
						0,4,7, 0,7,3,
				];
		var verts = corners.Select(c => new VertexPosition(c)).ToArray();
		var vb = new VertexBuffer(gd, VertexPosition.VertexDeclaration, verts.Length, BufferUsage.WriteOnly);
		vb.SetData(verts);
		var ib = new IndexBuffer(gd, IndexElementSize.SixteenBits, idx.Length, BufferUsage.WriteOnly);
		ib.SetData(idx);
		return new Mesh(vb, ib, 12);
	}
}

public struct VertexPositionNormalColor(Vector3 p, Vector3 n, Color c) : IVertexType
{
	public Vector3 Position = p;
	public Vector3 Normal = n;
	public Color Color = c;

	public static readonly VertexDeclaration Declaration = new(
			new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
			new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
			new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0)
	);

	readonly VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}
