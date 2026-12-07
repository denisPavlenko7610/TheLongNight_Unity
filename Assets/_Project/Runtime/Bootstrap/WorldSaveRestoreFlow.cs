using System;
using TLN.Application.Saves;
using TLN.Gameplay.World;
using TLN.Gameplay.World.Streaming;

namespace TLN.Bootstrap
{
	/// <summary>
	/// Loads the requested save slot, then spawns random world objects for a fresh world.
	/// Save restore must wait until every KeepLoaded streamed location exists,
	/// otherwise saved sub-scene entities (containers, campfires) are missing.
	/// </summary>
	public sealed class WorldSaveRestoreFlow : IDisposable
	{
		private readonly IGameSaveService _gameSaveService;
		private readonly RandomWorldSpawnerSet _randomWorldSpawnerSet;
		private readonly WorldStreamingController _worldStreamingController;

		private bool _started;
		private bool _waitingForStreaming;

		public WorldSaveRestoreFlow(
			IGameSaveService gameSaveService,
			RandomWorldSpawnerSet randomWorldSpawnerSet,
			WorldStreamingController worldStreamingController
		)
		{
			_gameSaveService = gameSaveService;
			_randomWorldSpawnerSet = randomWorldSpawnerSet;
			_worldStreamingController = worldStreamingController;
		}

		public void Begin()
		{
			if (_started || _waitingForStreaming)
			{
				return;
			}

			if (_worldStreamingController == null || _worldStreamingController.AllKeepLoadedLoaded)
			{
				Run();
				return;
			}

			_waitingForStreaming = true;
			_worldStreamingController.KeepLoadedScenesReady += OnKeepLoadedScenesReady;
		}

		public void Dispose()
		{
			StopWaiting();
		}

		private void OnKeepLoadedScenesReady()
		{
			StopWaiting();
			Run();
		}

		private void StopWaiting()
		{
			if (!_waitingForStreaming)
			{
				return;
			}

			_waitingForStreaming = false;

			if (_worldStreamingController != null)
			{
				_worldStreamingController.KeepLoadedScenesReady -= OnKeepLoadedScenesReady;
			}
		}

		private void Run()
		{
			if (_started)
			{
				return;
			}

			_started = true;

			bool wasSaveLoaded = _gameSaveService.LoadActiveSlotIfRequested();
			_randomWorldSpawnerSet.TrySpawnForWorldStart(wasSaveLoaded);
		}
	}
}
