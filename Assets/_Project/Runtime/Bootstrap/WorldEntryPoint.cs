using TLN.Application.GameStates;
using TLN.Core.Logging;
using TLN.UI;
using VContainer.Unity;

namespace TLN.Bootstrap
{
	/// <summary>
	/// Starts the World scene in a fixed order: UI → player → save restore → Playing state.
	/// </summary>
	public sealed class WorldEntryPoint : IStartable
	{
		private readonly WorldUIRoot _uiRoot;
		private readonly WorldUIBinder _uiBinder;
		private readonly WorldPlayerSpawner _playerSpawner;
		private readonly WorldSaveRestoreFlow _saveRestoreFlow;
		private readonly IGameStateMachine _gameStateMachine;

		public WorldEntryPoint(
			WorldUIRoot uiRoot,
			WorldUIBinder uiBinder,
			WorldPlayerSpawner playerSpawner,
			WorldSaveRestoreFlow saveRestoreFlow,
			IGameStateMachine gameStateMachine
		)
		{
			_uiRoot = uiRoot;
			_uiBinder = uiBinder;
			_playerSpawner = playerSpawner;
			_saveRestoreFlow = saveRestoreFlow;
			_gameStateMachine = gameStateMachine;
		}

		public void Start()
		{
			if (!_uiRoot.HasAllRequiredReferences())
			{
				TLNLogger.LogError("Some UI references in WorldUIRoot are missing.", _uiRoot);
				return;
			}

			_uiBinder.Bind();

			if (!_playerSpawner.TrySpawn())
			{
				return;
			}

			_saveRestoreFlow.Begin();
			EnterPlayingState();
		}

		private void EnterPlayingState()
		{
			if (!_gameStateMachine.IsCurrent(GameStateId.Playing))
			{
				_gameStateMachine.Enter(GameStateId.Playing);
			}
		}
	}
}
