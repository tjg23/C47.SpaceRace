using System;
using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.CollisionDetection;
using BepuPhysics.Constraints;
using BepuUtilities;

namespace SpaceRace.Physics;

public record struct RingTag(bool IsRing, int RingIndex);

public record struct RingOverlap(int RingIndex, BodyHandle ShipHandle);

public struct SpaceNarrowPhaseCallbacks(CollidableProperty<RingTag> tags, ConcurrentQueue<RingOverlap> overlaps) : INarrowPhaseCallbacks
{
	public CollidableProperty<RingTag> Tags = tags;
	public ConcurrentQueue<RingOverlap> Overlaps = overlaps;

	public readonly void Initialize(Simulation simulation)
	{
		Tags.Initialize(simulation);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool AllowContactGeneration(int workerIndex, CollidableReference a, CollidableReference b, ref float speculativeMargin)
	{
		return true;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool AllowContactGeneration(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB)
	{
		return true;
	}

	public bool ConfigureContactManifold<TManifold>(int workerIndex, CollidablePair pair, ref TManifold manifold, out PairMaterialProperties pairMaterial)
			where TManifold : unmanaged, IContactManifold<TManifold>
	{
		RingTag tagA = Tags[pair.A];
		RingTag tagB = Tags[pair.B];

		if (tagA.IsRing || tagB.IsRing)
		{
			if (manifold.Count > 0)
			{
				int ringIndex = tagA.IsRing ? tagA.RingIndex : tagB.RingIndex;
				CollidableReference ship = tagA.IsRing ? pair.B : pair.A;
				if (ship.Mobility == CollidableMobility.Dynamic)
				{
					Overlaps.Enqueue(new RingOverlap(ringIndex, ship.BodyHandle));
				}
			}
			pairMaterial = default;
			return false;
		}

		pairMaterial = new PairMaterialProperties
		{
			FrictionCoefficient = 0.5f,
			MaximumRecoveryVelocity = 16f,
			SpringSettings = new SpringSettings(30f, 3f)
		};
		return true;
	}

	public readonly bool ConfigureContactManifold(int workerIndex, CollidablePair pair, int childIndexA, int childIndexB, ref ConvexContactManifold manifold)
	{
		return true;
	}

	public readonly void Dispose()
	{
		Tags.Dispose();
	}
}

public struct SpacePoseIntegratorCallbacks(float linearDampingPerSec, float angularDampingPerSec) : IPoseIntegratorCallbacks
{
	public readonly AngularIntegrationMode AngularIntegrationMode => AngularIntegrationMode.Nonconserving;
	public readonly bool AllowSubstepsForUnconstrainedBodies => false;
	public readonly bool IntegrateVelocityForKinematics => false;

	private readonly float _linearDampingPerSec = linearDampingPerSec;
	private readonly float _angularDampingPerSec = angularDampingPerSec;
	private Vector<float> _linearScaleWide = default;
	private Vector<float> _angularScaleWide = default;

	public readonly void Initialize(Simulation simulation) { }

	public void PrepareForIntegration(float dt)
	{
		// retain fraction = (1 - dampingPerSec)^dt
		float linear = MathF.Pow(MathF.Max(0f, 1f - _linearDampingPerSec), dt);
		float angular = MathF.Pow(MathF.Max(0f, 1f - _angularDampingPerSec), dt);
		_linearScaleWide = new Vector<float>(linear);
		_angularScaleWide = new Vector<float>(angular);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void IntegrateVelocity(Vector<int> bodyIndices, Vector3Wide position, QuaternionWide orientation, BodyInertiaWide localInertia, Vector<int> integrationMask, int workerIndex, Vector<float> dt, ref BodyVelocityWide velocity)
	{
		velocity.Linear *= _linearScaleWide;
		velocity.Angular *= _angularScaleWide;
	}
}
