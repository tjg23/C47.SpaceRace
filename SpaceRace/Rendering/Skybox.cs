using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SpaceRace.Rendering;

public sealed class Skybox : IDisposable
{
	private readonly BasicEffect _effect;
	private readonly Texture2D[] _faceTextures = new Texture2D[6];
	private readonly VertexBuffer _vertexBuffer;
	private readonly IndexBuffer _indexBuffer;

	private const float Half = 1f;

	public Skybox(GraphicsDevice gd)
	{
		_effect = new BasicEffect(gd)
		{
			TextureEnabled = true,
			VertexColorEnabled = false,
			LightingEnabled = false,
			FogEnabled = false,
		};

		// 6 faces, 4 vertices each, with inward-facing normals — drawn without depth,
		// centered on the camera each frame. CullNone on draw sidesteps winding concerns.
		var verts = new VertexPositionTexture[24];
		int v = 0;

		// +X (right): at x = +Half, faces inward (-X). UV stitched by visual orientation.
		Add(ref v, verts, new Vector3(Half, -Half, Half), new Vector2(0, 1));
		Add(ref v, verts, new Vector3(Half, -Half, -Half), new Vector2(1, 1));
		Add(ref v, verts, new Vector3(Half, Half, -Half), new Vector2(1, 0));
		Add(ref v, verts, new Vector3(Half, Half, Half), new Vector2(0, 0));
		// -X (left)
		Add(ref v, verts, new Vector3(-Half, -Half, -Half), new Vector2(0, 1));
		Add(ref v, verts, new Vector3(-Half, -Half, Half), new Vector2(1, 1));
		Add(ref v, verts, new Vector3(-Half, Half, Half), new Vector2(1, 0));
		Add(ref v, verts, new Vector3(-Half, Half, -Half), new Vector2(0, 0));
		// +Y (top)
		Add(ref v, verts, new Vector3(-Half, Half, Half), new Vector2(0, 1));
		Add(ref v, verts, new Vector3(Half, Half, Half), new Vector2(1, 1));
		Add(ref v, verts, new Vector3(Half, Half, -Half), new Vector2(1, 0));
		Add(ref v, verts, new Vector3(-Half, Half, -Half), new Vector2(0, 0));
		// -Y (bottom)
		Add(ref v, verts, new Vector3(-Half, -Half, -Half), new Vector2(0, 1));
		Add(ref v, verts, new Vector3(Half, -Half, -Half), new Vector2(1, 1));
		Add(ref v, verts, new Vector3(Half, -Half, Half), new Vector2(1, 0));
		Add(ref v, verts, new Vector3(-Half, -Half, Half), new Vector2(0, 0));
		// +Z (front)
		Add(ref v, verts, new Vector3(Half, -Half, Half), new Vector2(0, 1));
		Add(ref v, verts, new Vector3(-Half, -Half, Half), new Vector2(1, 1));
		Add(ref v, verts, new Vector3(-Half, Half, Half), new Vector2(1, 0));
		Add(ref v, verts, new Vector3(Half, Half, Half), new Vector2(0, 0));
		// -Z (back)
		Add(ref v, verts, new Vector3(-Half, -Half, -Half), new Vector2(0, 1));
		Add(ref v, verts, new Vector3(Half, -Half, -Half), new Vector2(1, 1));
		Add(ref v, verts, new Vector3(Half, Half, -Half), new Vector2(1, 0));
		Add(ref v, verts, new Vector3(-Half, Half, -Half), new Vector2(0, 0));

		// 2 triangles per face, both windings covered by CullNone.
		var idx = new short[36];
		for (int face = 0; face < 6; face++)
		{
			int baseV = face * 4;
			int baseI = face * 6;
			idx[baseI + 0] = (short)(baseV + 0);
			idx[baseI + 1] = (short)(baseV + 1);
			idx[baseI + 2] = (short)(baseV + 2);
			idx[baseI + 3] = (short)(baseV + 0);
			idx[baseI + 4] = (short)(baseV + 2);
			idx[baseI + 5] = (short)(baseV + 3);
		}

		_vertexBuffer = new VertexBuffer(gd, VertexPositionTexture.VertexDeclaration, verts.Length, BufferUsage.WriteOnly);
		_vertexBuffer.SetData(verts);
		_indexBuffer = new IndexBuffer(gd, IndexElementSize.SixteenBits, idx.Length, BufferUsage.WriteOnly);
		_indexBuffer.SetData(idx);

		for (int i = 0; i < 6; i++)
			_faceTextures[i] = GenerateStarfieldTexture(gd, size: 512, starsPerFace: 900, seed: 1337 + i);
	}

	private static void Add(ref int i, VertexPositionTexture[] arr, Vector3 p, Vector2 uv)
	{
		arr[i++] = new VertexPositionTexture(p, uv);
	}

	public void Draw(GraphicsDevice gd, Matrix view, Matrix projection, Vector3 cameraPosition)
	{
		var prevDepth = gd.DepthStencilState;
		var prevRast = gd.RasterizerState;
		var prevBlend = gd.BlendState;
		var prevSampler = gd.SamplerStates[0];

		gd.DepthStencilState = DepthStencilState.None;
		gd.RasterizerState = RasterizerState.CullNone;
		gd.BlendState = BlendState.Opaque;
		gd.SamplerStates[0] = SamplerState.LinearClamp;

		// Keep skybox fixed relative to camera so edges stay at infinity.
		_effect.World = Matrix.CreateScale(500f) * Matrix.CreateTranslation(cameraPosition);
		_effect.View = view;
		_effect.Projection = projection;

		gd.SetVertexBuffer(_vertexBuffer);
		gd.Indices = _indexBuffer;

		for (int face = 0; face < 6; face++)
		{
			_effect.Texture = _faceTextures[face];
			foreach (var pass in _effect.CurrentTechnique.Passes)
			{
				pass.Apply();
				gd.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, face * 6, 2);
			}
		}

		gd.DepthStencilState = prevDepth;
		gd.RasterizerState = prevRast;
		gd.BlendState = prevBlend;
		gd.SamplerStates[0] = prevSampler;
	}

	private static Texture2D GenerateStarfieldTexture(GraphicsDevice gd, int size, int starsPerFace, int seed)
	{
		var tex = new Texture2D(gd, size, size, false, SurfaceFormat.Color);
		var data = new Color[size * size];

		// Dark blue-violet base tinted slightly per-face.
		for (int i = 0; i < data.Length; i++) data[i] = new Color(3, 2, 10);

		var rng = new Random(seed);

		// A dim nebula: low-frequency blotches.
		for (int n = 0; n < 6; n++)
		{
			int cx = rng.Next(size), cy = rng.Next(size);
			int radius = rng.Next(size / 6, size / 3);
			byte rTint = (byte)rng.Next(4, 16);
			byte gTint = (byte)rng.Next(2, 10);
			byte bTint = (byte)rng.Next(10, 28);
			for (int y = Math.Max(0, cy - radius); y < Math.Min(size, cy + radius); y++)
				for (int x = Math.Max(0, cx - radius); x < Math.Min(size, cx + radius); x++)
				{
					float dx = x - cx, dy = y - cy;
					float d2 = dx * dx + dy * dy;
					float falloff = 1f - MathF.Min(1f, d2 / (radius * radius));
					falloff *= falloff;
					int idx = y * size + x;
					var c = data[idx];
					data[idx] = new Color(
							(byte)Math.Min(255, c.R + (int)(rTint * falloff)),
							(byte)Math.Min(255, c.G + (int)(gTint * falloff)),
							(byte)Math.Min(255, c.B + (int)(bTint * falloff)));
				}
		}

		// Stars with glow for brighter ones.
		for (int s = 0; s < starsPerFace; s++)
		{
			int x = rng.Next(size);
			int y = rng.Next(size);
			float bright = (float)Math.Pow(rng.NextDouble(), 4);
			int lum = (int)(80 + bright * 175);
			byte r = (byte)Math.Min(255, lum);
			byte g = (byte)Math.Min(255, (int)(lum * (0.85f + (float)rng.NextDouble() * 0.15f)));
			byte b = (byte)Math.Min(255, (int)(lum * (0.9f + (float)rng.NextDouble() * 0.1f)));
			data[y * size + x] = new Color(r, g, b);

			if (bright > 0.7f)
			{
				int glow = lum / 4;
				foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
				{
					int nx = x + dx, ny = y + dy;
					if (nx >= 0 && nx < size && ny >= 0 && ny < size)
					{
						var c = data[ny * size + nx];
						data[ny * size + nx] = new Color(
								(byte)Math.Min(255, c.R + glow),
								(byte)Math.Min(255, c.G + glow),
								(byte)Math.Min(255, c.B + glow));
					}
				}
			}
		}

		tex.SetData(data);
		return tex;
	}

	public void Dispose()
	{
		_effect.Dispose();
		_vertexBuffer.Dispose();
		_indexBuffer.Dispose();
		for (int i = 0; i < 6; i++) _faceTextures[i]?.Dispose();
	}
}
