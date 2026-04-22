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
	public StaticHandle Handle { get; }
	public float PrevSignedDistance { get; set; }
	public bool PrevSignedDistanceInitialized { get; set; }
	public bool WasOverlappedThisStep { get; set; }

	public const float MajorRadius = 8f;
	public const float MinorRadius = 0.6f;
	public const float SensorThickness = 0.8f;

	public Ring(int index, NumVec3 position, NumQuat orientation, PhysicsWorld physics)
	{
		Index = index;
		Position = position;
		Orientation = orientation;
		Forward = NumVec3.Normalize(NumVec3.Transform(new NumVec3(0, 0, 1), orientation));

		// Cylinder axis is +Y. Rotate +Y to +Z (ring local forward), then orient with ring.
		var yToZ = NumQuat.CreateFromAxisAngle(new NumVec3(1, 0, 0), MathF.PI * 0.5f);
		var cylinderOrientation = NumQuat.Concatenate(yToZ, orientation);

		var cylinderShape = new Cylinder(MajorRadius, SensorThickness);
		var shapeIndex = physics.Simulation.Shapes.Add(cylinderShape);

		var desc = new StaticDescription(
				new RigidPose(position, cylinderOrientation),
				shapeIndex);
		Handle = physics.Simulation.Statics.Add(desc);

		physics.Tags.Allocate(Handle) = new RingTag(true, index);
	}

	public XnaMat WorldMatrix => MathHelpers.WorldMatrix(Position, Orientation);
}
