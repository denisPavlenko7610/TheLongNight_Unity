namespace TLN.Application.Editions
{
	public enum ContentKind
	{
		Region = 0,
		Scenario = 1,
		GameMode = 2
	}

	/// <summary>
	/// Why a piece of content can or cannot be used right now.
	/// Separates the four questions from the DLC design:
	/// owned (NotOwned), compatible (Incompatible), installed (NotInstalled)
	/// and part of this edition (NotInEdition).
	/// </summary>
	public enum ContentAvailability
	{
		Available = 0,
		Unknown = 1,
		NotInEdition = 2,
		NotOwned = 3,
		NotInstalled = 4,
		Incompatible = 5
	}
}
