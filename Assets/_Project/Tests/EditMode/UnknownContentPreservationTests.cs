using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TLN.Application.Editions;
using TLN.Application.Saves;
using TLN.Gameplay.Equipment;
using TLN.Gameplay.Inventory;
using TLN.Gameplay.Items;
using TLN.Gameplay.Placement;
using TLN.Gameplay.Saves;
using TLN.Infrastructure.Saves;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TLN.Tests.EditMode
{
	/// <summary>
	/// A save that references content this build does not have (for example DLC items or
	/// objects) must keep that data when the player saves again.
	/// </summary>
	public sealed class UnknownContentPreservationTests
	{
		private const string UnknownItemId = "dlc.test.rare_item";
		private const string UnknownClothingId = "dlc.test.rare_coat";
		private const string UnknownPrefabId = "dlc.test.rare_prefab";

		[Test]
		public void UnknownInventoryAndEquippedIds_SurviveLoadAndResave()
		{
			LogAssert.ignoreFailingMessages = true;
			string directory = Path.Combine(Path.GetTempPath(), "tln_unknown_" + Guid.NewGuid().ToString("N"));
			InventoryConfig config = TestAssetFactory.CreateInventoryConfig(30f);
			ClothingItemDefinition coat = TestAssetFactory.CreateItem<ClothingItemDefinition>("coat");
			TestAssetFactory.SetPrivateField(coat, "_slot", ClothingSlotId.OuterTorso);
			ItemCatalog catalog = ScriptableObject.CreateInstance<ItemCatalog>();
			catalog.EditorSetItems(new ItemDefinition[] { coat });
			EditionTestFactory.Fixture fixture = EditionTestFactory.CreateFixture();

			try
			{
				JsonSaveRepository repository = new(directory);
				GameSaveData data = new() { slotId = 1 };
				data.inventory.items.Add(new() { itemId = coat.Id, amount = 1 });
				data.inventory.items.Add(new() { itemId = UnknownItemId, amount = 2 });
				data.equippedItemIds.Add(coat.Id);
				data.equippedItemIds.Add(UnknownClothingId);
				repository.Save(data);

				SaveSessionService session = new(repository);
				InventoryService inventory = new(config);
				using PlayerEquipmentService equipment = new(inventory);
				GameSaveService saves = new(repository, session, inventory, null, null,
					new PlacementService(null), catalog, null, null, equipment, null,
					new GameEditionService(fixture.Full));

				session.RequestLoadGame(1);
				Assert.That(saves.LoadActiveSlotIfRequested(), Is.True);

				MethodInfo create = typeof(GameSaveService).GetMethod(
					"CreateSaveData", BindingFlags.NonPublic | BindingFlags.Instance);
				GameSaveData resaved = (GameSaveData)create.Invoke(saves, new object[] { SaveTrigger.Manual });

				Assert.That(resaved.inventory.items.Exists(i => i.itemId == UnknownItemId && i.amount == 2),
					Is.True, "Unknown inventory item must be written back.");
				Assert.That(resaved.inventory.items.Exists(i => i.itemId == coat.Id), Is.True);
				Assert.That(resaved.equippedItemIds, Does.Contain(UnknownClothingId));
				Assert.That(resaved.equippedItemIds, Does.Contain(coat.Id));
				Assert.That(resaved.edition, Is.EqualTo("Full"));
			}
			finally
			{
				LogAssert.ignoreFailingMessages = false;
				fixture.Destroy();
				Object.DestroyImmediate(catalog);
				Object.DestroyImmediate(coat);

				if (Directory.Exists(directory))
				{
					Directory.Delete(directory, true);
				}
			}
		}

		[Test]
		public void WorldEntityWithUnknownPrefab_IsKeptAcrossCheckpoints()
		{
			LogAssert.ignoreFailingMessages = true;
			WorldPrefabCatalog prefabs = ScriptableObject.CreateInstance<WorldPrefabCatalog>();
			WorldSaveRegistry registry = new(null, prefabs);
			UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();

			try
			{
				// An unnamed preview scene matches entities saved without a scene name (runtime objects).
				scene.name = string.Empty;

				WorldSaveData world = new();
				world.entities.Add(new WorldEntitySaveData
				{
					id = "dlc-object-1",
					prefabId = UnknownPrefabId,
					sceneName = string.Empty,
					isSceneObject = false
				});

				registry.Restore(world);
				registry.RestoreScene(scene);
				registry.CaptureScene(scene);

				WorldSaveData resaved = new();
				registry.Capture(resaved);

				Assert.That(resaved.entities.Exists(e => e.id == "dlc-object-1" && e.prefabId == UnknownPrefabId),
					Is.True, "An entity this build cannot create must stay in the save.");
			}
			finally
			{
				LogAssert.ignoreFailingMessages = false;
				UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
				Object.DestroyImmediate(prefabs);
			}
		}
	}
}
