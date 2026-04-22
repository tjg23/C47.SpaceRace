using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SpaceRace.Physics;
using SpaceRace.Rendering;
using NumVec3 = System.Numerics.Vector3;
using NumQuat = System.Numerics.Quaternion;
using XnaVec3 = Microsoft.Xna.Framework.Vector3;
using XnaQuat = Microsoft.Xna.Framework.Quaternion;
using XnaMat = Microsoft.Xna.Framework.Matrix;
using Mesh = SpaceRace.Rendering.Mesh;
using System;
using System.Collections.Generic;

namespace SpaceRace.Course;

public sealed class Course : IDisposable
{
	private readonly List<Ring> _rings = [];
	private readonly Mesh _ringMesh;
	private readonly BasicEffect _effect;

	public IReadOnlyList<Ring> Rings => _rings;
	public int CurrentIndex { get; private set; }
	public int RingsHit { get; private set; }
	public int RingsMissed { get; private set; }
	public bool IsFinished => CurrentIndex >= _rings.Count;
	public Ring? CurrentRing => IsFinished ? null : _rings[CurrentIndex];

	public Course(PhysicsWorld physics, GraphicsDevice gd)
	{
		var positions = new NumVec3[]
		{
						new( 0f,  0f,  50f),
						new(20f,  6f, 110f),
						new(55f,  0f, 170f),
						new(85f, -6f, 210f),
						new(110f, 4f, 170f),
						new(120f, 8f, 100f),
						new( 90f, 0f,  40f),
		};

		for (int i = 0; i < positions.Length; i++)
		{
			NumVec3 lookTarget = i + 1 < positions.Length
					? positions[i + 1]
					: positions[i] + (positions[i] - positions[i - 1]);
			NumVec3 forward = NumVec3.Normalize(lookTarget - positions[i]);
			NumQuat orientation = ForwardToOrientation(forward);
			_rings.Add(new Ring(i, positions[i], orientation, physics));
		}

		_ringMesh = Primitives.BuildTorus(gd, Ring.MajorRadius, Ring.MinorRadius, 48, 16, Color.White);
		_effect = new BasicEffect(gd)
		{
			VertexColorEnabled = true,
			LightingEnabled = true,
			PreferPerPixelLighting = false,
		};
		_effect.EnableDefaultLighting();
	}

	private static NumQuat ForwardToOrientation(NumVec3 forward)
	{
		forward = NumVec3.Normalize(forward);
		NumVec3 worldUp = new(0, 1, 0);
		if (MathF.Abs(NumVec3.Dot(forward, worldUp)) > 0.95f)
			worldUp = new NumVec3(0, 0, 1);

		NumVec3 right = NumVec3.Normalize(NumVec3.Cross(worldUp, forward));
		NumVec3 up = NumVec3.Cross(forward, right);

		// Build rotation matrix with columns (right, up, forward) then convert to quaternion.
		var m = new XnaMat(
				right.X, right.Y, right.Z, 0,
				up.X, up.Y, up.Z, 0,
				forward.X, forward.Y, forward.Z, 0,
				0, 0, 0, 1);
		return XnaQuat.CreateFromRotationMatrix(m).ToNum();
	}

	public void Update(XnaVec3 shipPosition, PhysicsWorld physics)
	{
		foreach (var ring in _rings)
			ring.WasOverlappedThisStep = false;

		foreach (var overlap in physics.DrainOverlaps())
		{
			if (overlap.RingIndex >= 0 && overlap.RingIndex < _rings.Count)
				_rings[overlap.RingIndex].WasOverlappedThisStep = true;
		}

		if (IsFinished) return;

		NumVec3 shipNum = shipPosition.ToNum();

		while (!IsFinished)
		{
			var ring = _rings[CurrentIndex];
			float d = NumVec3.Dot(shipNum - ring.Position, ring.Forward);

			if (!ring.PrevSignedDistanceInitialized)
			{
				ring.PrevSignedDistance = d;
				ring.PrevSignedDistanceInitialized = true;
				break;
			}

			bool crossed = MathF.Sign(d) != MathF.Sign(ring.PrevSignedDistance) && ring.PrevSignedDistance != 0f;

			if (crossed)
			{
				if (ring.WasOverlappedThisStep)
					RingsHit++;
				else
					RingsMissed++;

				CurrentIndex++;
				continue;
			}

			ring.PrevSignedDistance = d;
			break;
		}
	}

	public void Draw(XnaMat view, XnaMat projection)
	{
		_effect.View = view;
		_effect.Projection = projection;

		for (int i = 0; i < _rings.Count; i++)
		{
			var ring = _rings[i];
			_effect.World = ring.WorldMatrix;

			bool isTarget = i == CurrentIndex;
			bool isPast = i < CurrentIndex;

			if (isTarget)
			{
				_effect.DiffuseColor = new XnaVec3(1.0f, 0.9f, 0.2f);
				_effect.EmissiveColor = new XnaVec3(0.6f, 0.5f, 0.0f);
			}
			else if (isPast)
			{
				_effect.DiffuseColor = new XnaVec3(0.15f, 0.3f, 0.15f);
				_effect.EmissiveColor = XnaVec3.Zero;
			}
			else
			{
				_effect.DiffuseColor = new XnaVec3(0.4f, 0.4f, 0.5f);
				_effect.EmissiveColor = XnaVec3.Zero;
			}

			_ringMesh.Draw(_effect.GraphicsDevice, _effect);
		}

		_effect.EmissiveColor = XnaVec3.Zero;
	}

	public void Dispose()
	{
		_ringMesh.Dispose();
		_effect.Dispose();
	}
}
