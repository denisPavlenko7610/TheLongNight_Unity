using System;
using System.Collections.Generic;
using TLN.Core.Logging;
using TLN.Application.Feedback;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace TLN.Infrastructure.Feedback
{
	public sealed class PooledVfxPlayer : IDisposable
	{
		private const int DefaultCapacity = 4;
		private const int MaxInstancesPerPrefab = 32;
		private const int WarnInstancesThreshold = 12;

		private readonly Transform _root;
		private readonly Dictionary<GameObject, ObjectPool<PooledVfxInstance>> _poolsByPrefab = new();
		private readonly Dictionary<GameObject, int> _createdCountByPrefab = new();
		private readonly HashSet<PooledVfxInstance> _activeInstances = new();

		private bool _isDisposed;

		public PooledVfxPlayer(Transform root)
		{
			_root = root != null ? root : throw new ArgumentNullException(nameof(root));
		}

		public void Play(FeedbackDefinition definition, Vector3 position)
		{
			if (_isDisposed)
			{
				return;
			}

			if (definition == null || !definition.HasEffect)
			{
				return;
			}

			GameObject prefab = definition.EffectPrefab;
			ObjectPool<PooledVfxInstance> pool = GetPool(prefab);
			PooledVfxInstance instance = pool.Get();

			instance.Initialize(pool);
			_activeInstances.Add(instance);

			Transform instanceTransform = instance.transform;
			instanceTransform.SetParent(_root, false);
			instanceTransform.SetPositionAndRotation(position, Quaternion.identity);

			ParticleSystem[] particleSystems = instance.ParticleSystems;
			RestartParticleSystems(particleSystems);

			_ = ReleaseWhenFinished(instance, instance.Version, particleSystems);
		}

		public void Dispose()
		{
			if (_isDisposed)
			{
				return;
			}

			_isDisposed = true;

			foreach (PooledVfxInstance instance in _activeInstances)
			{
				if (instance != null)
				{
					Object.Destroy(instance.gameObject);
				}
			}

			_activeInstances.Clear();

			foreach (ObjectPool<PooledVfxInstance> pool in _poolsByPrefab.Values)
			{
				pool.Clear();
			}

			_poolsByPrefab.Clear();
		}

		private ObjectPool<PooledVfxInstance> GetPool(GameObject prefab)
		{
			if (_poolsByPrefab.TryGetValue(prefab, out ObjectPool<PooledVfxInstance> pool))
			{
				return pool;
			}

			pool = new ObjectPool<PooledVfxInstance>(
				createFunc: () => CreateInstance(prefab),
				actionOnGet: OnGetInstance,
				actionOnRelease: OnReleaseInstance,
				actionOnDestroy: OnDestroyInstance,
	#if UNITY_EDITOR
				collectionCheck: true,
	#else
				collectionCheck: false,
	#endif
				defaultCapacity: DefaultCapacity,
				maxSize: MaxInstancesPerPrefab
			);

			_poolsByPrefab[prefab] = pool;

			return pool;
		}

		private PooledVfxInstance CreateInstance(GameObject prefab)
		{
			GameObject instanceObject = Object.Instantiate(prefab, _root);
			instanceObject.name = $"{prefab.name} (Pooled)";
			instanceObject.SetActive(false);

			PooledVfxInstance instance = instanceObject.GetComponent<PooledVfxInstance>();

			if (instance == null)
			{
				instance = instanceObject.AddComponent<PooledVfxInstance>();
			}

			instance.CacheParticleSystems();

			_createdCountByPrefab.TryGetValue(prefab, out int createdCount);
			createdCount++;
			_createdCountByPrefab[prefab] = createdCount;

			if (createdCount == WarnInstancesThreshold)
			{
				TLNLogger.LogWarning(
					$"VFX pool created {createdCount} instances of '{prefab.name}'. " +
					"Effects are probably not being released (e.g. looping particles).",
					prefab
				);
			}

			return instance;
		}

		private static void OnGetInstance(PooledVfxInstance instance)
		{
			if (instance != null)
			{
				instance.gameObject.SetActive(true);
			}
		}

		private void OnReleaseInstance(PooledVfxInstance instance)
		{
			if (instance == null)
			{
				return;
			}

			_activeInstances.Remove(instance);
			StopParticleSystems(instance.ParticleSystems);
			instance.gameObject.SetActive(false);
		}

		private void OnDestroyInstance(PooledVfxInstance instance)
		{
			if (instance != null)
			{
				_activeInstances.Remove(instance);
				Object.Destroy(instance.gameObject);
			}
		}

		private async Awaitable ReleaseWhenFinished(PooledVfxInstance instance, uint expectedVersion,
			ParticleSystem[] particleSystems)
		{
			while (!_isDisposed
				&& instance != null
				&& instance.Version == expectedVersion
				&& IsAnyParticleSystemAlive(particleSystems))
			{
				await Awaitable.NextFrameAsync();
			}

			if (!_isDisposed && instance != null && instance.Version == expectedVersion)
			{
				instance.Release();
			}
		}

		private static bool IsAnyParticleSystemAlive(ParticleSystem[] particleSystems)
		{
			for (int i = 0; i < particleSystems.Length; i++)
			{
				ParticleSystem particleSystem = particleSystems[i];
				if (particleSystem == null)
				{
					continue;
				}

				if (particleSystem.IsAlive(true))
				{
					return true;
				}
			}

			return false;
		}

		private static void RestartParticleSystems(ParticleSystem[] particleSystems)
		{
			for (int i = 0; i < particleSystems.Length; i++)
			{
				ParticleSystem particleSystem = particleSystems[i];
				if (particleSystem == null)
				{
					continue;
				}

				particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
				particleSystem.Play(true);
			}
		}

		private static void StopParticleSystems(ParticleSystem[] particleSystems)
		{
			for (int i = 0; i < particleSystems.Length; i++)
			{
				ParticleSystem particleSystem = particleSystems[i];

				if (particleSystem == null)
				{
					continue;
				}

				particleSystem.Stop(
					true,
					ParticleSystemStopBehavior.StopEmittingAndClear
				);
			}
		}
	}
}
