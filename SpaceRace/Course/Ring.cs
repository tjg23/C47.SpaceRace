using BepuPhysics;
using BepuPhysics.Collidables;
using SpaceRace.Physics;
using NumVec3 = System.Numerics.Vector3;
using NumQuat = System.Numerics.Quaternion;
using XnaMat = Microsoft.Xna.Framework.Matrix;
using System;

namespace SpaceRace.Course;

public sealed class Ring
{
	public int Index { get; }
	public NumVec3 Position { get; }
	public NumQuat Orientation { get; }
	public NumVec3 Forward { get; }
	public StaticHandle SensorHandle { get; }
	public StaticHandle TubeHandle { get; }
	public float PrevSignedDistance { get; set; }
	public bool PrevSignedDistanceInitialized { get; set; }
	public bool WasOverlappedThisStep { get; set; }

	public const float MajorRadius = 8f;
	public const float MinorRadius = 0.6f;
	public const float SensorThickness = 0.8f;
	public const int TubeSegments = 24;
	// The sensor disc is just inside the ring hole so it only fires on a clean pass-through.
	public const float SensorRadius = MajorRadius - MinorRadius - 0.2f;

	public Ring(int index, NumVec3 position, NumQuat orientation, PhysicsWorld physics)
	{
		Index = index;
		Position = position;
		Orientation = orientation;
		Forward = NumVec3.Normalize(NumVec3.Transform(new NumVec3(0, 0, 1), orientation));

		SensorHandle = CreateSensor(position, orientation, physics);
		TubeHandle = CreateTube(position, orientation, physics);

		physics.Tags.Allocate(SensorHandle) = new RingTag(RingKind.Sensor, index);
		physics.Tags.Allocate(TubeHandle) = new RingTag(RingKind.Tube, index);
	}

	private static StaticHandle CreateSensor(NumVec3 position, NumQuat orientation, PhysicsWorld physics)
	{
		// Cylinder axis is +Y; rotate +Y to +Z so the disc lies in the ring's XY plane.
		var yToZ = NumQuat.CreateFromAxisAngle(new NumVec3(1, 0, 0), MathF.PI * 0.5f);
		var sensorOrientation = NumQuat.Concatenate(yToZ, orientation);

		var shape = new Cylinder(SensorRadius, SensorThickness);
		var shapeIndex = physics.Simulation.Shapes.Add(shape);
		var desc = new StaticDescription(new RigidPose(position, sensorOrientation), shapeIndex);
		return physics.Simulation.Statics.Add(desc);
	}

	private static StaticHandle CreateTube(NumVec3 position, NumQuat orientation, PhysicsWorld physics)
	{
		// Build a compound of capsules arranged in a circle in the ring's local XY plane.
		// Capsule axis is +Y; we rotate each capsule around local +Z so its axis becomes the
		// tangent to the ring circle, producing a continuous closed tube.
		var pool = physics.Simulation.BufferPool;
		using var builder = new CompoundBuilder(pool, physics.Simulation.Shapes, TubeSegments);

		float arcLength = MathF.Tau * MajorRadius / TubeSegments;
		float capsuleLength = MathF.Max(0.01f, arcLength - 2f * MinorRadius);
		var capsule = new Capsule(MinorRadius, capsuleLength);

		for (int i = 0; i < TubeSegments; i++)
		{
			float a = i * MathF.Tau / TubeSegments;
			var localPos = new NumVec3(MajorRadius * MathF.Cos(a), MajorRadius * MathF.Sin(a), 0f);
			var localOri = NumQuat.CreateFromAxisAngle(new NumVec3(0, 0, 1), a);
			var localPose = new RigidPose(localPos, localOri);
			builder.AddForKinematic(in capsule, in localPose, 1f);
		}

		builder.BuildKinematicCompound(out var children);
		var compoundShapeIndex = physics.Simulation.Shapes.Add(new Compound(children));
		var desc = new StaticDescription(new RigidPose(position, orientation), compoundShapeIndex);
		return physics.Simulation.Statics.Add(desc);
	}

	public XnaMat WorldMatrix => MathHelpers.WorldMatrix(Position, Orientation);
}
