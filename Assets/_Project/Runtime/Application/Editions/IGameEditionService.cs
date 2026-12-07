using System;
using TLN.Core.Lifetime;

namespace TLN.Application.Editions
{
	/// <summary>
	/// The edition this build runs as. UI and bootstrap code may ask it questions;
	/// gameplay mechanics (inventory, weather, temperature, crafting) must not.
	/// </summary>
	public interface IGameEditionService : IGameService
	{
		GameEdition Edition { get; }
		bool IsDemo { get; }
		string DisplayName { get; }
		bool ShowDemoUi { get; }
		bool AllowCheatsInReleaseBuilds { get; }
		GameEditionConfig Config { get; }
	}

	public sealed class GameEditionService : IGameEditionService
	{
		public GameEditionConfig Config { get; }

		public GameEdition Edition => Config.Edition;
		public bool IsDemo => Config.Edition == GameEdition.Demo;
		public string DisplayName => Config.DisplayName;
		public bool ShowDemoUi => IsDemo && Config.ShowDemoUi;
		public bool AllowCheatsInReleaseBuilds => Config.AllowCheatsInReleaseBuilds;

		public GameEditionService(GameEditionConfig config)
		{
			Config = config != null ? config : throw new ArgumentNullException(nameof(config));
		}
	}
}
