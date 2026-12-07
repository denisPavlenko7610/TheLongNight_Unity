using System;

namespace TLN.Application.Saves
{
	public sealed class SaveSessionService
	{
		private const int DefaultSlotId = 1;

		private readonly ISaveRepository _saveRepository;

		public int ActiveSlotId { get; private set; } = DefaultSlotId;

		public int? RequestedSlotId { get; private set; }
		public bool ShouldLoadActiveSlot => RequestedSlotId.HasValue;

		public SaveSessionService(ISaveRepository saveRepository)
		{
			_saveRepository = saveRepository ?? throw new ArgumentNullException(nameof(saveRepository));

			if (_saveRepository.SlotCount < DefaultSlotId)
			{
				throw new InvalidOperationException("Save repository must expose at least one slot.");
			}
		}

		public void StartNewGame(int slotId)
		{
			ActiveSlotId = ValidateSlot(slotId);
			ConsumeLoadRequest();
		}

		public void RequestLoadGame(int slotId)
		{
			RequestedSlotId = ValidateSlot(slotId);
		}

		public void ConsumeLoadRequest()
		{
			RequestedSlotId = null;
		}

		public void CompleteLoadRequest()
		{
			if (RequestedSlotId is int slotId)
			{
				ActiveSlotId = slotId;
				ConsumeLoadRequest();
			}
		}

		private int ValidateSlot(int slotId)
		{
			int slotCount = _saveRepository.SlotCount;

			return slotId < 1 || slotId > slotCount
				? throw new ArgumentOutOfRangeException(nameof(slotId), slotId, $"Save slot must be between 1 and {slotCount}.")
				: slotId;
		}
	}
}
