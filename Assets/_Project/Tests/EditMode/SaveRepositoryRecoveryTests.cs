using System;
using System.IO;
using NUnit.Framework;
using TLN.Application.Editions;
using TLN.Application.Saves;
using TLN.Infrastructure.Saves;
using UnityEngine.TestTools;

namespace TLN.Tests.EditMode
{
	public sealed class SaveRepositoryRecoveryTests
	{
		private string _directory;
		private JsonSaveRepository _repository;

		[SetUp]
		public void SetUp()
		{
			_directory = Path.Combine(Path.GetTempPath(), "tln_recovery_" + Guid.NewGuid().ToString("N"));
			_repository = new JsonSaveRepository(_directory);
		}

		[TearDown]
		public void TearDown()
		{
			LogAssert.ignoreFailingMessages = false;

			if (Directory.Exists(_directory))
			{
				Directory.Delete(_directory, true);
			}
		}

		[Test]
		public void TryLoad_EmptySlot_ReportsMissing()
		{
			bool loaded = _repository.TryLoad(1, out GameSaveData data, out SaveLoadStatus status);

			Assert.That(loaded, Is.False);
			Assert.That(data, Is.Null);
			Assert.That(status, Is.EqualTo(SaveLoadStatus.Missing));
		}

		[Test]
		public void RegionAndEdition_SurviveSaveAndLoad()
		{
			_repository.Save(new GameSaveData
			{
				slotId = 1,
				regionId = RegionIds.DefaultWorld,
				edition = GameEdition.Full.ToString(),
				gameVersion = "0.1.0"
			});

			Assert.That(_repository.TryLoad(1, out GameSaveData data, out SaveLoadStatus status), Is.True);
			Assert.That(status, Is.EqualTo(SaveLoadStatus.Loaded));
			Assert.That(data.regionId, Is.EqualTo(RegionIds.DefaultWorld));
			Assert.That(data.edition, Is.EqualTo("Full"));
			Assert.That(data.gameVersion, Is.EqualTo("0.1.0"));
		}

		[Test]
		public void CorruptSave_IsReportedAndKeptAsCopy_NotDeleted()
		{
			LogAssert.ignoreFailingMessages = true;
			Directory.CreateDirectory(_directory);
			string path = Path.Combine(_directory, "slot_1.json");
			File.WriteAllText(path, "{ this is not json");

			bool loaded = _repository.TryLoad(1, out GameSaveData data, out SaveLoadStatus status);

			Assert.That(loaded, Is.False);
			Assert.That(data, Is.Null);
			Assert.That(status, Is.EqualTo(SaveLoadStatus.Corrupted));
			Assert.That(File.Exists(path), Is.True, "The original file must stay.");
			Assert.That(File.Exists(path + ".corrupt"), Is.True, "A copy must be preserved.");
		}

		[Test]
		public void CorruptPrimary_FallsBackToBackup()
		{
			LogAssert.ignoreFailingMessages = true;
			_repository.Save(new GameSaveData { slotId = 1, saveReason = "first" });
			_repository.Save(new GameSaveData { slotId = 1, saveReason = "second" });
			File.WriteAllText(Path.Combine(_directory, "slot_1.json"), "garbage");

			bool loaded = _repository.TryLoad(1, out GameSaveData data, out SaveLoadStatus status);

			Assert.That(loaded, Is.True);
			Assert.That(status, Is.EqualTo(SaveLoadStatus.Loaded));
			Assert.That(data.saveReason, Is.EqualTo("first"));
		}

		[Test]
		public void SaveFromNewerGame_IsRejectedAndNeverReplacedByBackup()
		{
			LogAssert.ignoreFailingMessages = true;
			_repository.Save(new GameSaveData { slotId = 1, saveReason = "old backup source" });
			_repository.Save(new GameSaveData { slotId = 1, saveReason = "current" });
			string path = Path.Combine(_directory, "slot_1.json");
			string newer = "{\"version\":" + (GameSaveData.CurrentVersion + 1) + ",\"slotId\":1,\"saveReason\":\"from the future\"}";
			File.WriteAllText(path, newer);

			bool loaded = _repository.TryLoad(1, out GameSaveData data, out SaveLoadStatus status);

			Assert.That(loaded, Is.False);
			Assert.That(status, Is.EqualTo(SaveLoadStatus.NewerThanGame));
			Assert.That(File.ReadAllText(path), Is.EqualTo(newer), "The newer save must not be modified.");
		}
	}
}
