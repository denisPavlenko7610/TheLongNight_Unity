using TLN.Core.Logging;
using TLN.Gameplay.Placement;
using TLN.Gameplay.Player;
using TLN.Gameplay.Wildlife;
using UnityEngine;

namespace TLN.Bootstrap
{
	/// <summary>
	/// Spawns the player and hands it to the services that track the player root.
	/// </summary>
	public sealed class WorldPlayerSpawner
	{
		private readonly PlayerRoot _playerPrefab;
		private readonly Transform _spawnPoint;
		private readonly IPlayerFactory _playerFactory;
		private readonly PlacementService _placementService;
		private readonly WildlifeTargetService _wildlifeTargetService;

		public WorldPlayerSpawner(
			PlayerRoot playerPrefab,
			Transform spawnPoint,
			IPlayerFactory playerFactory,
			PlacementService placementService,
			WildlifeTargetService wildlifeTargetService
		)
		{
			_playerPrefab = playerPrefab;
			_spawnPoint = spawnPoint;
			_playerFactory = playerFactory;
			_placementService = placementService;
			_wildlifeTargetService = wildlifeTargetService;
		}

		public bool TrySpawn()
		{
			if (_playerPrefab == null || _spawnPoint == null)
			{
				TLNLogger.LogError("Player prefab and spawn point must be assigned in WorldLifetimeScope.");
				return false;
			}

			PlayerRoot player = _playerFactory.CreatePlayer(_playerPrefab, _spawnPoint);

			_placementService.SetPlayerRoot(player);
			_wildlifeTargetService.SetPlayerRoot(player);
			return true;
		}
	}
}
