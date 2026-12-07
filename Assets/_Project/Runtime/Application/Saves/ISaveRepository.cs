namespace TLN.Application.Saves
{
	public interface ISaveRepository
	{
		int SlotCount { get; }

		bool SaveExists(int slotId);
		bool TryGetMostRecentSlot(out int slotId);
		bool Delete(int slotId);

		void PrepareForBackgroundAccess();

		GameSaveData Load(int slotId);

		/// <summary>Like Load, but reports why a slot could not be loaded.</summary>
		bool TryLoad(int slotId, out GameSaveData data, out SaveLoadStatus status);
		void Save(GameSaveData data);
	}
}
