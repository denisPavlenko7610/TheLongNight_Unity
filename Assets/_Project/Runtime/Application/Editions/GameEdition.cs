namespace TLN.Application.Editions
{
	/// <summary>
	/// Distribution edition of the game. DLC is not an edition: it is optional content
	/// of the Full edition (see ContentPackDefinition).
	/// Full is 0 so that default(GameEdition) and legacy data map to the full game.
	/// </summary>
	public enum GameEdition
	{
		Full = 0,
		Demo = 1
	}
}
