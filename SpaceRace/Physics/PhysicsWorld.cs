using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using BepuPhysics;
using BepuUtilities;
using BepuUtilities.Memory;

namespace SpaceRace.Physics;

public sealed class PhysicsWorld : IDisposable
{
	private readonly BufferPool _pool;
	private readonly ThreadDispatcher _dispatcher;
	private readonly ConcurrentQueue<RingOverlap> _overlapQueue;
	private float _accumulator;

	public Simulation Simulation { get; }
	public CollidableProperty<RingTag> Tags { get; }

	public const float FixedDt = 1f / 120f;

	public PhysicsWorld()
	{
		_pool = new BufferPool();
		_dispatcher = new ThreadDispatcher(Math.Max(1, Environment.ProcessorCount - 1));
		_overlapQueue = new ConcurrentQueue<RingOverlap>();
		Tags = new CollidableProperty<RingTag>();

		var narrow = new SpaceNarrowPhaseCallbacks(Tags, _overlapQueue);
		var pose = new SpacePoseIntegratorCallbacks(
				linearDampingPerSec: 0.18f,
				angularDampingPerSec: 0.6f);

		Simulation = Simulation.Create(_pool, narrow, pose, new SolveDescription(8, 1));
	}

	public void Step(float elapsedSeconds)
	{
		_accumulator += elapsedSeconds;
		// Cap to avoid spiral-of-death if a frame stalls.
		if (_accumulator > 0.25f) _accumulator = 0.25f;

		while (_accumulator >= FixedDt)
		{
			Simulation.Timestep(FixedDt, _dispatcher);
			_accumulator -= FixedDt;
		}
	}

	public IEnumerable<RingOverlap> DrainOverlaps()
	{
		while (_overlapQueue.TryDequeue(out var overlap))
		{
			yield return overlap;
		}
	}

	public void Dispose()
	{
		Simulation.Dispose();
		_dispatcher.Dispose();
		_pool.Clear();
	}
}
