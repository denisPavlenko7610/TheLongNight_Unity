using System;
using TLN.Application.Editions;
using TLN.Application.GameStates;
using TLN.Application.Saves;
using TLN.Application.Scenes;
using TLN.Core.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TLN.Infrastructure.Scenes
{
	public sealed class SceneLoaderService : ISceneLoader
	{
		private readonly IGameStateMachine _gameStateMachine;
		private readonly IContentAccessService _contentAccess;
		private readonly IGameEditionService _editionService;
		private readonly SaveSessionService _saveSessionService;
		private readonly ISaveRepository _saveRepository;

		private bool _isLoading;

		public bool IsLoading => _isLoading;

		public string ActiveRegionId { get; private set; }

		public RegionLoadResult LastRegionLoadResult { get; private set; }

		public SceneLoaderService(
			IGameStateMachine gameStateMachine,
			IContentAccessService contentAccess,
			IGameEditionService editionService,
			SaveSessionService saveSessionService,
			ISaveRepository saveRepository
		)
		{
			_gameStateMachine = gameStateMachine ?? throw new ArgumentNullException(nameof(gameStateMachine));
			_contentAccess = contentAccess ?? throw new ArgumentNullException(nameof(contentAccess));
			_editionService = editionService ?? throw new ArgumentNullException(nameof(editionService));
			_saveSessionService = saveSessionService ?? throw new ArgumentNullException(nameof(saveSessionService));
			_saveRepository = saveRepository ?? throw new ArgumentNullException(nameof(saveRepository));

			ActiveRegionId = _contentAccess.DefaultRegionId;
		}

		public async Awaitable LoadMainMenu()
		{
			await LoadRegularScene(SceneNames.MainMenu, GameStateId.MainMenu);
		}

		public async Awaitable LoadWorld()
		{
			string regionId = _contentAccess.DefaultRegionId;

			if (_saveSessionService.RequestedSlotId is int slotId &&
				!TryResolveRegionFromRequestedSave(slotId, out regionId, out RegionLoadResult rejection))
			{
				// The request is consumed so that a refused slot cannot be loaded by accident later.
				_saveSessionService.ConsumeLoadRequest();
				LastRegionLoadResult = rejection;
				TLNLogger.LogWarning($"World was not loaded from the requested save: {rejection}.");

				return;
			}

			RegionLoadResult result = await LoadRegion(regionId);

			if (!result.IsSuccess)
			{
				_saveSessionService.ConsumeLoadRequest();
			}
		}

		public async Awaitable<RegionLoadResult> LoadRegion(string regionId)
		{
			RegionLoadResult result = await LoadRegionInternal(regionId);

			LastRegionLoadResult = result;

			if (!result.IsSuccess)
			{
				TLNLogger.LogWarning($"Region was not loaded: {result}.");
			}

			return result;
		}

		private async Awaitable<RegionLoadResult> LoadRegionInternal(string regionId)
		{
			if (_isLoading)
			{
				return new RegionLoadResult(RegionLoadStatus.Busy, ContentAvailability.Available, regionId);
			}

			if (!_contentAccess.TryGetRegion(regionId, out RegionDefinition region))
			{
				return new RegionLoadResult(RegionLoadStatus.UnknownRegion, ContentAvailability.Unknown, regionId);
			}

			ContentAvailability availability = _contentAccess.GetRegionAvailability(region.RegionId);

			if (availability != ContentAvailability.Available)
			{
				return new RegionLoadResult(RegionLoadStatus.Denied, availability, region.RegionId);
			}

			// Availability says the player may enter; this says the files are actually in the build.
			if (!UnityEngine.Application.CanStreamedLevelBeLoaded(region.SceneName))
			{
				return new RegionLoadResult(RegionLoadStatus.SceneMissing, availability, region.RegionId);
			}

			bool isLoaded = await LoadRegularScene(region.SceneName, GameStateId.Playing);

			if (!isLoaded)
			{
				return new RegionLoadResult(RegionLoadStatus.Failed, availability, region.RegionId);
			}

			ActiveRegionId = region.RegionId;

			return new RegionLoadResult(RegionLoadStatus.Loaded, availability, region.RegionId);
		}

		/// <summary>
		/// Decides which region a requested save needs. Returns false when the save must not be
		/// opened by this build; the save file itself is never modified here.
		/// </summary>
		private bool TryResolveRegionFromRequestedSave(int slotId, out string regionId, out RegionLoadResult rejection)
		{
			regionId = _contentAccess.DefaultRegionId;
			rejection = default;

			bool isLoaded = _saveRepository.TryLoad(
				slotId,
				out GameSaveData save,
				out _
			);

			if (!isLoaded)
			{
				rejection = new RegionLoadResult(
					RegionLoadStatus.SaveNotLoadable,
					ContentAvailability.Incompatible,
					regionId
				);

				return false;
			}

			SaveCompatibilityResult compatibility = SaveCompatibility.Evaluate(save, _editionService, _contentAccess);

			regionId = compatibility.RegionId;

			if (compatibility.IsCompatible)
			{
				return true;
			}

			rejection = new RegionLoadResult(
				compatibility.Status == SaveCompatibilityStatus.FullSaveInDemo
					? RegionLoadStatus.SaveNotLoadable
					: RegionLoadStatus.Denied,
				compatibility.RegionAvailability,
				compatibility.RegionId
			);

			return false;
		}

		private async Awaitable<bool> LoadRegularScene(
			string sceneName,
			GameStateId stateAfterLoading
		)
		{
			if (!TryBeginLoading(sceneName, out GameStateId previousState))
			{
				return false;
			}

			try
			{
				await SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
				ShaderPreloader.PrewarmSnowShaders();
				CompleteLoading(stateAfterLoading);

				return true;
			}
			catch (Exception exception)
			{
				FailLoading(sceneName, exception, previousState);

				return false;
			}
		}

		private bool TryBeginLoading(string sceneName, out GameStateId previousState)
		{
			previousState = _gameStateMachine.CurrentState;

			if (_isLoading)
			{
				TLNLogger.LogWarning(
					$"Cannot load {sceneName} because another scene is already loading."
				);

				return false;
			}

			_isLoading = true;
			_gameStateMachine.Enter(GameStateId.Loading);

			return true;
		}

		private void CompleteLoading(GameStateId stateAfterLoading)
		{
			ShaderPreloader.PrewarmSnowShaders();

			_isLoading = false;

			_gameStateMachine.Enter(stateAfterLoading);
		}

		private void FailLoading(string sceneName, Exception exception, GameStateId previousState)
		{
			TLNLogger.LogError($"Failed to load {sceneName}: {exception}");

			_isLoading = false;

			// Leave the Loading state, otherwise the loading screen would stay up forever.
			_gameStateMachine.Enter(
				previousState == GameStateId.None || previousState == GameStateId.Loading
					? GameStateId.MainMenu
					: previousState
			);
		}
	}
}
