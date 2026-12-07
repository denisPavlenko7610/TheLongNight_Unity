using System;
using System.IO;
using TLN.Application.Assets;
using TLN.Application.Audio;
using TLN.Application.Editions;
using TLN.Application.Feedback;
using TLN.Application.GameStates;
using TLN.Application.Input;
using TLN.Application.Notifications;
using TLN.Application.Saves;
using TLN.Application.Scenes;
using TLN.Application.Settings;
using TLN.Application.Time;
using TLN.Core.Validation;
using TLN.Infrastructure.Audio;
using TLN.Infrastructure.Assets;
using TLN.Infrastructure.Editions;
using TLN.Infrastructure.Feedback;
using TLN.Infrastructure.Input;
using TLN.Infrastructure.Saves;
using TLN.Infrastructure.Scenes;
using TLN.Infrastructure.Settings;
using TLN.Infrastructure.Time;
using TLN.UI.LoadingScreen;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace TLN.Bootstrap
{
	public sealed class ProjectLifetimeScope : LifetimeScope
	{
		[SerializeField] private GameObject _loadingScreenPrefab;
		[SerializeField, Required] private FeedbackCatalog _feedbackCatalog;
		[SerializeField] private AudioMixerConfig _audioMixerConfig;
		[SerializeField, Required] private GameContentCatalog _contentCatalog;

		protected override void Configure(IContainerBuilder builder)
		{
			RegisterEdition(builder, out GameEditionConfig editionConfig);

			builder.Register<IAudioMixerService>(
				_ => new UnityAudioMixerService(_audioMixerConfig),
				Lifetime.Singleton
			);

			builder.RegisterInstance(_feedbackCatalog);
			builder.Register<UnityFeedbackService>(Lifetime.Singleton).As<IFeedbackService>();
			builder.Register<IGameStateMachine, GameStateMachine>(Lifetime.Singleton);
			builder.Register<ISceneLoader>(
				container =>
					new SceneLoaderService(
						container.Resolve<IGameStateMachine>(),
						container.Resolve<IContentAccessService>(),
						container.Resolve<IGameEditionService>(),
						container.Resolve<SaveSessionService>(),
						container.Resolve<ISaveRepository>()
					),
				Lifetime.Singleton
			);
			builder.Register<ICursorService, CursorService>(Lifetime.Singleton);
			builder.Register<IInputModeService, InputModeService>(Lifetime.Singleton);
			builder.Register<IGamePauseService, UnityGamePauseService>(Lifetime.Singleton);

			builder.Register<NotificationService>(Lifetime.Singleton).As<INotificationService>();
			builder.Register<AddressableAssetService>(Lifetime.Singleton).As<IAddressableAssetService>();

			builder.RegisterEntryPoint<GameStateInputModeController>();
			builder.RegisterEntryPoint<GameStatePauseController>();
			builder.RegisterEntryPoint(
				container => new LoadingScreenController(
					container.Resolve<IGameStateMachine>(),
					_loadingScreenPrefab
				),
				Lifetime.Singleton
			);
			builder.RegisterEntryPoint<ProjectStartupEntryPoint>();

			// Demo and Full use different folders, so the Demo can never overwrite Full game saves.
			string saveRoot = UnityEngine.Application.persistentDataPath;

			builder.Register<ISaveRepository>(
				_ => new JsonSaveRepository(Path.Combine(saveRoot, editionConfig.SaveFolderName)),
				Lifetime.Singleton
			);
			builder.Register<SaveSessionService>(Lifetime.Singleton);
			builder.Register(
				container => new DemoSaveImportService(
					container.Resolve<IGameEditionService>(),
					container.Resolve<ISaveRepository>(),
					editionConfig.CanImportDemoSaves
						? Path.Combine(saveRoot, editionConfig.ImportableDemoSaveFolderName)
						: string.Empty
				),
				Lifetime.Singleton
			);
			builder.Register<GameSettingsService>(Lifetime.Singleton).As<IGameSettingsService>();
		}

		private void RegisterEdition(IContainerBuilder builder, out GameEditionConfig editionConfig)
		{
			if (_contentCatalog == null)
			{
				throw new InvalidOperationException(
					"ProjectLifetimeScope has no GameContentCatalog assigned. " +
					"Assign Assets/_Project/Config/Editions/GameContentCatalog.asset."
				);
			}

			GameEdition edition = GameEditionResolver.Resolve();

			if (!_contentCatalog.TryGetEdition(edition, out editionConfig))
			{
				throw new InvalidOperationException($"GameContentCatalog has no config for edition {edition}.");
			}

			builder.RegisterInstance(_contentCatalog);
			builder.RegisterInstance(new GameEditionService(editionConfig)).As<IGameEditionService>();
			builder.Register<LocalContentEntitlementService>(Lifetime.Singleton).As<IContentEntitlementService>();
			builder.Register<ContentAccessService>(Lifetime.Singleton).As<IContentAccessService>();
			builder.Register<StoreLinkService>(Lifetime.Singleton).As<IStoreLinkService>();
		}
	}
}
