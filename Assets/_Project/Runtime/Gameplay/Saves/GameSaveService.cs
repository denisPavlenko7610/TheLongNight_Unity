using System;
using System.Collections.Generic;
using TLN.Application.Editions;
using TLN.Application.Localization;
using TLN.Application.Notifications;
using TLN.Application.Saves;
using TLN.Application.Scenes;
using TLN.Core.Logging;
using TLN.Gameplay.Inventory;
using TLN.Gameplay.Equipment;
using TLN.Gameplay.Items;
using TLN.Gameplay.Placement;
using TLN.Gameplay.Survival;
using TLN.Gameplay.Time;
using UnityEngine;

namespace TLN.Gameplay.Saves
{
	public sealed class GameSaveService : IGameSaveService
	{
		private readonly ISaveRepository _saveRepository;
		private readonly SaveSessionService _saveSessionService;
		private readonly IInventoryService _inventoryService;
		private readonly ISurvivalService _survivalService;
		private readonly IGameTimeService _gameTimeService;
		private readonly PlacementService _placementService;
		private readonly ItemCatalog _itemCatalog;
		private readonly INotificationService _notificationService;
		private readonly WorldSaveRegistry _worldSaveRegistry;
		private readonly IPlayerEquipmentService _equipmentService;
		private readonly ISceneLoader _sceneLoader;
		private readonly IGameEditionService _editionService;

		// Content this build cannot resolve (e.g. DLC items). Kept so that saving does not erase it.
		private readonly List<InventoryItemSaveData> _unresolvedInventoryItems = new();
		private readonly List<string> _unresolvedEquippedItemIds = new();
		// Until restore succeeds, a checkpoint could replace an existing slot with a partially restored world.
		private bool _restoreFailed;

		public bool CanSaveManually => false;

		public GameSaveService(
			ISaveRepository saveRepository,
			SaveSessionService saveSessionService,
			IInventoryService inventoryService,
			ISurvivalService survivalService,
			IGameTimeService gameTimeService,
			PlacementService placementService,
			ItemCatalog itemCatalog,
			INotificationService notificationService,
			WorldSaveRegistry worldSaveRegistry,
			IPlayerEquipmentService equipmentService,
			ISceneLoader sceneLoader,
			IGameEditionService editionService
		)
		{
			_saveRepository = saveRepository;
			_saveSessionService = saveSessionService;
			_inventoryService = inventoryService;
			_survivalService = survivalService;
			_gameTimeService = gameTimeService;
			_placementService = placementService;
			_itemCatalog = itemCatalog;
			_notificationService = notificationService;
			_worldSaveRegistry = worldSaveRegistry;
			_equipmentService = equipmentService;
			_sceneLoader = sceneLoader;
			_editionService = editionService;
		}

		public async Awaitable<bool> SaveManual()
		{
			if (!CanSaveManually)
			{
				_notificationService?.Show(Loc.ManualUnavailable);

				return false;
			}

			return await SaveCheckpoint(SaveTrigger.Manual);
		}

		public async Awaitable<bool> SaveCheckpoint(SaveTrigger trigger)
		{
			if (_restoreFailed || _saveSessionService.ShouldLoadActiveSlot || _sceneLoader?.IsLoading == true)
			{
				return false;
			}

			GameSaveData data = CreateSaveData(trigger);
			_saveRepository.PrepareForBackgroundAccess();

			try
			{
				await Awaitable.BackgroundThreadAsync();
				_saveRepository.Save(data);
				await Awaitable.MainThreadAsync();
			}
			catch (Exception exception)
			{
				await Awaitable.MainThreadAsync();
				TLNLogger.LogError($"Failed to save checkpoint. {exception}");
				_notificationService?.Show(Loc.Failed);
				return false;
			}

			_notificationService?.Show(Loc.Saved);

			return true;
		}

		public bool LoadActiveSlotIfRequested()
		{
			if (_saveSessionService.RequestedSlotId is not int slotId)
			{
				return false;
			}

			_restoreFailed = true;
			try
			{
				if (!_saveRepository.TryLoad(slotId, out GameSaveData data, out SaveLoadStatus status))
				{
					_notificationService?.Show(
						status == SaveLoadStatus.Corrupted ? Loc.SlotCorrupted(slotId)
						: status == SaveLoadStatus.NewerThanGame ? Loc.SlotNewerVersion(slotId)
						: Loc.SlotEmpty(slotId)
					);

					return false;
				}

				ApplySaveData(data);
				_saveSessionService.CompleteLoadRequest();
				_restoreFailed = false;
			}
			finally
			{
				if (_restoreFailed)
				{
					_saveSessionService.ConsumeLoadRequest();
				}
			}

			_notificationService?.Show(Loc.Loaded);

			return true;
		}

		private GameSaveData CreateSaveData(SaveTrigger trigger)
		{
			GameSaveData data = new GameSaveData
			{
				version = GameSaveData.CurrentVersion,
				slotId = _saveSessionService.ActiveSlotId,
				savedAtUtc = DateTime.UtcNow.ToString("O"),
				sceneName = SceneNames.World,
				saveReason = trigger.ToString(),
				regionId = _sceneLoader?.ActiveRegionId ?? string.Empty,
				edition = _editionService?.Edition.ToString() ?? string.Empty,
				gameVersion = UnityEngine.Application.version
			};

			CapturePlayer(data.player);
			CaptureTime(data.time);
			CaptureSurvival(data.survival);
			CaptureInventory(data.inventory);
			foreach (ClothingItemDefinition item in _equipmentService.EquippedItems)
				data.equippedItemIds.Add(item.Id);
			data.equippedItemIds.AddRange(_unresolvedEquippedItemIds);
			_worldSaveRegistry?.Capture(data.world);

			return data;
		}

		private void CapturePlayer(PlayerSaveData data)
		{
			if (data == null)
			{
				return;
			}

			Transform playerTransform = _placementService.PlayerRoot?.transform;

			if (playerTransform == null)
			{
				return;
			}

			data.position = Vector3SaveData.FromVector3(playerTransform.position);
			data.rotation = QuaternionSaveData.FromQuaternion(playerTransform.rotation);
		}

		private void CaptureTime(GameTimeSaveData data)
		{
			if (data == null || _gameTimeService == null)
			{
				return;
			}

			data.totalMinutes = _gameTimeService.TotalMinutes;
		}

		private void CaptureSurvival(SurvivalSaveData data)
		{
			if (data == null || _survivalService == null)
			{
				return;
			}

			data.hunger = _survivalService.Hunger.Value;
			data.thirst = _survivalService.Thirst.Value;
			data.fatigue = _survivalService.Fatigue.Value;
			data.cold = _survivalService.Cold.Value;
			data.condition = _survivalService.Condition.Value;
		}

		private void CaptureInventory(InventorySaveData data)
		{
			if (data == null || _inventoryService == null)
			{
				return;
			}

			data.items.Clear();

			IReadOnlyList<ItemStack> items = _inventoryService.Items;

			for (int i = 0; i < items.Count; i++)
			{
				ItemStack stack = items[i];

				if (stack.Definition == null)
				{
					continue;
				}

				if (string.IsNullOrWhiteSpace(stack.Definition.Id))
				{
					continue;
				}

				if (stack.Amount <= 0)
				{
					continue;
				}

				data.items.Add(
					new InventoryItemSaveData
					{
						itemId = stack.Definition.Id,
						amount = stack.Amount
					}
				);
			}

			for (int i = 0; i < _unresolvedInventoryItems.Count; i++)
			{
				InventoryItemSaveData unresolved = _unresolvedInventoryItems[i];

				data.items.Add(
					new InventoryItemSaveData
					{
						itemId = unresolved.itemId,
						amount = unresolved.amount
					}
				);
			}
		}

		private void ApplySaveData(GameSaveData data)
		{
			if (data == null)
			{
				return;
			}

			_unresolvedInventoryItems.Clear();
			_unresolvedEquippedItemIds.Clear();

			ApplyPlayer(data.player);
			ApplyTime(data.time);
			ApplySurvival(data.survival);
			ApplyInventory(data.inventory);
			List<ClothingItemDefinition> equipment = new();
			if (data.equippedItemIds != null)
			{
				foreach (string id in data.equippedItemIds)
				{
					if (_itemCatalog.TryGetItem(id, out ItemDefinition item))
					{
						if (item is ClothingItemDefinition clothing)
							equipment.Add(clothing);
					}
					else if (!string.IsNullOrWhiteSpace(id))
					{
						_unresolvedEquippedItemIds.Add(id);
					}
				}
			}
			_equipmentService.RestoreEquipment(equipment);
			_worldSaveRegistry?.Restore(data.world);
		}

		private void ApplyPlayer(PlayerSaveData data)
		{
			if (data == null)
			{
				return;
			}

			if (_placementService.PlayerRoot == null)
			{
				return;
			}

			GameObject playerObject =
				_placementService.PlayerRoot.gameObject;

			CharacterController characterController = playerObject.GetComponent<CharacterController>();

			bool hadController = characterController != null && characterController.enabled;

			if (hadController)
			{
				characterController.enabled = false;
			}

			playerObject.transform.SetPositionAndRotation(data.position.ToVector3(), data.rotation.ToQuaternion());
			if (hadController)
			{
				characterController.enabled = true;
			}
		}

		private void ApplyTime(GameTimeSaveData data)
		{
			if (data == null || _gameTimeService == null)
			{
				return;
			}

			_gameTimeService.SetTotalMinutes(data.totalMinutes);
		}

		private void ApplySurvival(SurvivalSaveData data)
		{
			if (data == null || _survivalService == null)
			{
				return;
			}

			_survivalService.SetValues(data.hunger, data.thirst, data.fatigue, data.cold, data.condition);
		}

		private void ApplyInventory(InventorySaveData data)
		{
			List<ItemStack> restoredItems = new();

			if (data != null && data.items != null)
			{
				for (int i = 0; i < data.items.Count; i++)
				{
					InventoryItemSaveData savedItem = data.items[i];

					if (savedItem == null)
					{
						continue;
					}

					if (savedItem.amount <= 0)
					{
						continue;
					}

					if (!_itemCatalog.TryGetItem(savedItem.itemId, out ItemDefinition definition))
					{
						TLNLogger.LogWarning($"Cannot restore item. Unknown id: {savedItem.itemId}. It is kept in the save.");
						_unresolvedInventoryItems.Add(savedItem);

						continue;
					}

					restoredItems.Add(new ItemStack(definition, savedItem.amount));
				}
			}

			_inventoryService.ReplaceItems(restoredItems);
		}
	}
}
