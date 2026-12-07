using System.Collections.Generic;
using TLN.Application.Editions;
using TLN.Application.Saves;
using TLN.Core.Logging;

namespace TLN.Infrastructure.Saves
{
	public enum DemoSaveImportStatus
	{
		Imported = 0,
		NotAvailable = 1,
		NoSourceSave = 2,
		TargetOccupied = 3,
		InvalidSlot = 4,
		Failed = 5
	}

	/// <summary>
	/// Controlled, explicit copy of a Demo save into a Full game slot. Never overwrites an
	/// existing Full slot and never modifies or deletes the Demo save.
	/// </summary>
	public sealed class DemoSaveImportService
	{
		private readonly IGameEditionService _edition;
		private readonly ISaveRepository _targetRepository;
		private readonly ISaveRepository _sourceRepository;

		public DemoSaveImportService(
			IGameEditionService edition,
			ISaveRepository targetRepository,
			string demoSaveDirectory
		)
		{
			_edition = edition;
			_targetRepository = targetRepository;
			_sourceRepository = string.IsNullOrWhiteSpace(demoSaveDirectory)
				? null
				: new JsonSaveRepository(demoSaveDirectory);
		}

		public bool IsImportAllowed =>
			_sourceRepository != null && !_edition.IsDemo && _edition.Config.CanImportDemoSaves;

		public IReadOnlyList<int> GetImportableDemoSlots()
		{
			List<int> slots = new();

			if (!IsImportAllowed)
			{
				return slots;
			}

			for (int slot = 1; slot <= _sourceRepository.SlotCount; slot++)
			{
				if (_sourceRepository.SaveExists(slot))
				{
					slots.Add(slot);
				}
			}

			return slots;
		}

		public DemoSaveImportStatus Import(int demoSlotId, int targetSlotId)
		{
			if (!IsImportAllowed)
			{
				return DemoSaveImportStatus.NotAvailable;
			}

			if (demoSlotId < 1 || demoSlotId > _sourceRepository.SlotCount ||
				targetSlotId < 1 || targetSlotId > _targetRepository.SlotCount)
			{
				return DemoSaveImportStatus.InvalidSlot;
			}

			if (_targetRepository.SaveExists(targetSlotId))
			{
				return DemoSaveImportStatus.TargetOccupied;
			}

			if (!_sourceRepository.TryLoad(demoSlotId, out GameSaveData data, out _))
			{
				return DemoSaveImportStatus.NoSourceSave;
			}

			try
			{
				data.slotId = targetSlotId;
				data.version = GameSaveData.CurrentVersion;
				data.edition = GameEdition.Full.ToString();
				data.saveReason = "ImportedFromDemo";
				_targetRepository.Save(data);

				return DemoSaveImportStatus.Imported;
			}
			catch (System.Exception exception)
			{
				TLNLogger.LogError($"Failed to import Demo save slot {demoSlotId}. {exception}");

				return DemoSaveImportStatus.Failed;
			}
		}
	}
}
