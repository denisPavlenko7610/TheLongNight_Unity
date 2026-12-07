using System;
using System.IO;
using NUnit.Framework;
using TLN.Application.Editions;
using TLN.Application.Saves;
using TLN.Infrastructure.Saves;

namespace TLN.Tests.EditMode
{
	public sealed class DemoSaveImportServiceTests
	{
		private string _root;
		private string _demoDirectory;
		private string _fullDirectory;
		private EditionTestFactory.Fixture _fixture;
		private JsonSaveRepository _demoRepository;
		private JsonSaveRepository _fullRepository;

		[SetUp]
		public void SetUp()
		{
			_root = Path.Combine(Path.GetTempPath(), "tln_import_" + Guid.NewGuid().ToString("N"));
			_demoDirectory = Path.Combine(_root, "Saves_Demo");
			_fullDirectory = Path.Combine(_root, "Saves");
			_demoRepository = new JsonSaveRepository(_demoDirectory);
			_fullRepository = new JsonSaveRepository(_fullDirectory);
			_fixture = EditionTestFactory.CreateFixture();
		}

		[TearDown]
		public void TearDown()
		{
			_fixture.Destroy();

			if (Directory.Exists(_root))
			{
				Directory.Delete(_root, true);
			}
		}

		private DemoSaveImportService CreateService(GameEditionConfig edition, string demoDirectory)
		{
			return new DemoSaveImportService(new GameEditionService(edition), _fullRepository, demoDirectory);
		}

		private void SaveDemoSlot(int slot, string reason)
		{
			_demoRepository.Save(new GameSaveData
			{
				slotId = slot,
				saveReason = reason,
				edition = GameEdition.Demo.ToString(),
				regionId = RegionIds.DefaultWorld
			});
		}

		[Test]
		public void Import_CopiesDemoSaveIntoFreeFullSlot_AndLeavesDemoSaveUntouched()
		{
			SaveDemoSlot(1, "demo progress");
			string demoFile = Path.Combine(_demoDirectory, "slot_1.json");
			string before = File.ReadAllText(demoFile);
			DemoSaveImportService service = CreateService(_fixture.Full, _demoDirectory);

			Assert.That(service.GetImportableDemoSlots(), Is.EqualTo(new[] { 1 }));
			Assert.That(service.Import(1, 2), Is.EqualTo(DemoSaveImportStatus.Imported));

			GameSaveData imported = _fullRepository.Load(2);
			Assert.That(imported.slotId, Is.EqualTo(2));
			Assert.That(imported.edition, Is.EqualTo("Full"));
			Assert.That(imported.saveReason, Is.EqualTo("ImportedFromDemo"));
			Assert.That(File.ReadAllText(demoFile), Is.EqualTo(before));
		}

		[Test]
		public void Import_NeverOverwritesExistingFullSave()
		{
			SaveDemoSlot(1, "demo progress");
			_fullRepository.Save(new GameSaveData { slotId = 1, saveReason = "real full game progress" });
			DemoSaveImportService service = CreateService(_fixture.Full, _demoDirectory);

			Assert.That(service.Import(1, 1), Is.EqualTo(DemoSaveImportStatus.TargetOccupied));
			Assert.That(_fullRepository.Load(1).saveReason, Is.EqualTo("real full game progress"));
		}

		[Test]
		public void Import_IsNotAvailableInDemo()
		{
			SaveDemoSlot(1, "demo progress");
			DemoSaveImportService service = CreateService(_fixture.Demo, _demoDirectory);

			Assert.That(service.IsImportAllowed, Is.False);
			Assert.That(service.GetImportableDemoSlots(), Is.Empty);
			Assert.That(service.Import(1, 2), Is.EqualTo(DemoSaveImportStatus.NotAvailable));
			Assert.That(_fullRepository.SaveExists(2), Is.False);
		}

		[Test]
		public void Import_WithoutDemoSave_ReportsNoSource()
		{
			DemoSaveImportService service = CreateService(_fixture.Full, _demoDirectory);

			Assert.That(service.GetImportableDemoSlots(), Is.Empty);
			Assert.That(service.Import(1, 1), Is.EqualTo(DemoSaveImportStatus.NoSourceSave));
		}

		[Test]
		public void Import_RejectsInvalidSlots()
		{
			SaveDemoSlot(1, "demo progress");
			DemoSaveImportService service = CreateService(_fixture.Full, _demoDirectory);

			Assert.That(service.Import(0, 1), Is.EqualTo(DemoSaveImportStatus.InvalidSlot));
			Assert.That(service.Import(1, 99), Is.EqualTo(DemoSaveImportStatus.InvalidSlot));
		}

		[Test]
		public void Import_WithoutConfiguredDemoFolder_IsNotAvailable()
		{
			DemoSaveImportService service = CreateService(_fixture.Full, string.Empty);

			Assert.That(service.IsImportAllowed, Is.False);
			Assert.That(service.Import(1, 1), Is.EqualTo(DemoSaveImportStatus.NotAvailable));
		}
	}
}
