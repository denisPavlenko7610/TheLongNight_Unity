using System;
using TLN.Application.Editions;
using TLN.Application.Feedback;
using TLN.Gameplay.Inventory;
using TLN.Gameplay.Items;
using TLN.Gameplay.Player;
using TLN.Gameplay.Survival;
using TLN.Gameplay.Time;
using UnityEngine;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace TLN.Gameplay.Cheats
{
	public sealed class RuntimeCheatOverlayController : IInitializable, IDisposable
	{
		private const string SettingsResourcePath = "Cheats/CheatSettings";
		private const string OverlayName = "[TLN Runtime Cheat Overlay]";

		private readonly IGameTimeService _timeService;
		private readonly ISurvivalService _survivalService;
		private readonly IInventoryService _inventoryService;
		private readonly ItemCatalog _itemCatalog;
		private readonly IFeedbackService _feedbackService;
		private readonly IGameEditionService _editionService;

		private RuntimeCheatOverlay _overlay;

		public RuntimeCheatOverlayController(
			IGameTimeService timeService,
			ISurvivalService survivalService,
			IInventoryService inventoryService,
			ItemCatalog itemCatalog,
			IFeedbackService feedbackService,
			IGameEditionService editionService
		)
		{
			_timeService = timeService;
			_survivalService = survivalService;
			_inventoryService = inventoryService;
			_itemCatalog = itemCatalog;
			_feedbackService = feedbackService;
			_editionService = editionService;
		}

		public void Initialize()
		{
			// Cheats exist in the Editor and Development builds. Release player builds only get
			// them when the edition config explicitly allows it.
			bool isDevelopmentContext = UnityEngine.Application.isEditor || UnityEngine.Debug.isDebugBuild;

			if (!isDevelopmentContext && !(_editionService?.AllowCheatsInReleaseBuilds ?? false))
			{
				return;
			}

			CheatSettings settings = Resources.Load<CheatSettings>(SettingsResourcePath);
			if (settings == null)
			{
				return;
			}

			GameObject overlayObject = new GameObject(OverlayName);
			_overlay = overlayObject.AddComponent<RuntimeCheatOverlay>();
			_overlay.Initialize(
				settings,
				_timeService,
				_survivalService,
				_inventoryService,
				_itemCatalog,
				_feedbackService
			);
		}

		public void Dispose()
		{
			if (_overlay != null)
			{
				Object.Destroy(_overlay.gameObject);
			}
		}
	}
}
