using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TLN.Application.Editions;
using TLN.Application.GameStates;
using TLN.Application.Saves;
using TLN.Application.Scenes;
using TLN.Gameplay.Equipment;
using TLN.Gameplay.Inventory;
using TLN.Gameplay.Placement;
using TLN.Gameplay.Saves;
using TLN.Infrastructure.Saves;
using TLN.Infrastructure.Scenes;
using TLN.UI.MainMenu;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TLN.Tests.EditMode
{
	public sealed class SaveTransitionTests
	{
		private string _directory;
		private JsonSaveRepository _repository;
		private SaveSessionService _session;
		private GameEditionConfig _edition;
		private RegionDefinition _region;
		private GameContentCatalog _catalog;
		private GameStateMachine _states;
		private SceneLoaderService _loader;

		[SetUp]
		public void SetUp()
		{
			_directory = Path.Combine(Path.GetTempPath(), "tln_transitions_" + Guid.NewGuid().ToString("N"));
			_repository = new JsonSaveRepository(_directory);
			_session = new SaveSessionService(_repository);
			_edition = EditionTestFactory.CreateEdition(GameEdition.Demo, new[] { RegionIds.DefaultWorld }, false, "Saves_Demo");
			_region = EditionTestFactory.CreateRegion(RegionIds.DefaultWorld, ContentPackIds.Base, "MissingSaveTransitionTestScene");
			_catalog = EditionTestFactory.CreateCatalog(new[] { _edition }, new[] { _region }, Array.Empty<ContentPackDefinition>(), RegionIds.DefaultWorld);
			GameEditionService editionService = new(_edition);
			ContentAccessService access = new(_catalog, editionService, new EditionTestFactory.FakeEntitlements());
			_states = new GameStateMachine();
			_loader = new SceneLoaderService(_states, access, editionService, _session, _repository);
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(_catalog);
			Object.DestroyImmediate(_region);
			Object.DestroyImmediate(_edition);
			if (Directory.Exists(_directory))
			{
				Directory.Delete(_directory, true);
			}
		}

		[UnityTest]
		public IEnumerator RejectedLoadFromPause_NextCheckpointWritesToOriginalSlot()
		{
			_states.Enter(GameStateId.Paused);
			_repository.Save(new GameSaveData { slotId = 1, saveReason = "Before pause" });
			_repository.Save(new GameSaveData { slotId = 2, edition = GameEdition.Full.ToString() });
			string path = Path.Combine(_directory, "slot_2.json");
			string incompatibleSave = File.ReadAllText(path);

			_session.RequestLoadGame(2);
			_loader.LoadWorld().GetAwaiter().GetResult();

			Assert.That(_loader.LastRegionLoadResult.Status, Is.EqualTo(RegionLoadStatus.SaveNotLoadable));
			Assert.That(_states.CurrentState, Is.EqualTo(GameStateId.Paused));
			Assert.That(_session.ActiveSlotId, Is.EqualTo(1));
			Assert.That(_session.RequestedSlotId, Is.Null);

			InventoryConfig config = TestAssetFactory.CreateInventoryConfig(30f);
			try
			{
				InventoryService inventory = new(config);
				using PlayerEquipmentService equipment = new(inventory);
				GameSaveService saves = new(_repository, _session, inventory, null, null,
					new PlacementService(null), null, null, null, equipment, _loader, null);

				var checkpoint = saves.SaveCheckpoint(SaveTrigger.Sleep).GetAwaiter();
				while (!checkpoint.IsCompleted)
				{
					yield return null;
				}

				Assert.That(checkpoint.GetResult(), Is.True);
				Assert.That(_repository.Load(1).saveReason, Is.EqualTo(nameof(SaveTrigger.Sleep)));
				Assert.That(File.ReadAllText(path), Is.EqualTo(incompatibleSave));
			}
			finally
			{
				Object.DestroyImmediate(config);
			}
		}

		[Test]
		public void StartingNewGameInOccupiedSlot_WhenWorldIsMissing_PreservesSaveAndBackup()
		{
			_states.Enter(GameStateId.MainMenu);
			_repository.Save(new GameSaveData { slotId = 2, saveReason = "Backup" });
			_repository.Save(new GameSaveData { slotId = 2, saveReason = "Existing run" });
			string path = Path.Combine(_directory, "slot_2.json");
			string existingSave = File.ReadAllText(path);
			string existingBackup = File.ReadAllText(path + ".bak");
			bool cursorWasVisible = Cursor.visible;
			GameObject menuObject = new("Inactive save transition test menu");
			menuObject.SetActive(false);
			try
			{
				MainMenuView menu = menuObject.AddComponent<MainMenuView>();
				menu.Construct(_loader, _repository, _session, null);
				typeof(MainMenuView).GetMethod("OnNewGameSlotSelected", BindingFlags.Instance | BindingFlags.NonPublic)
					.Invoke(menu, new object[] { 2 });

				Assert.That(_loader.LastRegionLoadResult.Status, Is.EqualTo(RegionLoadStatus.SceneMissing));
				Assert.That(_states.CurrentState, Is.EqualTo(GameStateId.MainMenu));
				Assert.That(File.ReadAllText(path), Is.EqualTo(existingSave));
				Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo(existingBackup));
			}
			finally
			{
				Object.DestroyImmediate(menuObject);
				Cursor.visible = cursorWasVisible;
			}
		}
	}
}
