using TLN.Core.Lifetime;
using UnityEngine;

namespace TLN.Application.Scenes
{
	public interface ISceneLoader : IGameService
	{
		bool IsLoading { get; }

		/// <summary>Id of the region that is currently loaded (or the default region before the first load).</summary>
		string ActiveRegionId { get; }

		/// <summary>Outcome of the most recent region load, including refusals.</summary>
		RegionLoadResult LastRegionLoadResult { get; }

		Awaitable LoadMainMenu();

		/// <summary>
		/// Loads the world: the region of the requested save, or the default region for a new game.
		/// A refused load leaves the current scene and the save untouched; see LastRegionLoadResult.
		/// </summary>
		Awaitable LoadWorld();

		/// <summary>Loads a region by id. Never throws for unavailable regions: the result says why.</summary>
		Awaitable<RegionLoadResult> LoadRegion(string regionId);
	}
}
