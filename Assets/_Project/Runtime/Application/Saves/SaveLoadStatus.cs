namespace TLN.Application.Saves
{
	public enum SaveLoadStatus
	{
		/// <summary>Loaded as is.</summary>
		Loaded = 0,

		/// <summary>No save in the slot.</summary>
		Missing = 1,

		/// <summary>The slot (and its backup) could not be read. The original files are kept.</summary>
		Corrupted = 2,

		/// <summary>Written by a newer version of the game. Never loaded or overwritten by this build.</summary>
		NewerThanGame = 3
	}
}
