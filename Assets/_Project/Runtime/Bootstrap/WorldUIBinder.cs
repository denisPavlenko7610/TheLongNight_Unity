using TLN.Application.GameStates;
using TLN.Application.Notifications;
using TLN.Application.Scenes;
using TLN.Gameplay.Survival;
using TLN.Gameplay.Time;
using TLN.Gameplay.World.Streaming;
using TLN.UI;
using TLN.UI.GameOver;

namespace TLN.Bootstrap
{
	/// <summary>
	/// Wires World UI views that are constructed manually rather than injected.
	/// </summary>
	public sealed class WorldUIBinder
	{
		private readonly WorldUIRoot _uiRoot;
		private readonly INotificationService _notificationService;
		private readonly ISurvivalService _survivalService;
		private readonly IGameTimeService _gameTimeService;
		private readonly ILocationTitleService _locationTitleService;
		private readonly IGameStateMachine _gameStateMachine;
		private readonly ISceneLoader _sceneLoader;

		public WorldUIBinder(
			WorldUIRoot uiRoot,
			INotificationService notificationService,
			ISurvivalService survivalService,
			IGameTimeService gameTimeService,
			ILocationTitleService locationTitleService,
			IGameStateMachine gameStateMachine,
			ISceneLoader sceneLoader
		)
		{
			_uiRoot = uiRoot;
			_notificationService = notificationService;
			_survivalService = survivalService;
			_gameTimeService = gameTimeService;
			_locationTitleService = locationTitleService;
			_gameStateMachine = gameStateMachine;
			_sceneLoader = sceneLoader;
		}

		public void Bind()
		{
			_notificationService.SetView(_uiRoot.HUD);
			_uiRoot.HUD.Construct(_survivalService, _gameTimeService, _locationTitleService);

			if (_uiRoot.HUD.TryGetComponent(out GameOverView gameOverView))
			{
				gameOverView.Construct(_gameStateMachine, _sceneLoader, _gameTimeService);
			}
		}
	}
}
