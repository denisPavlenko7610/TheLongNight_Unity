using System;
using System.Collections.Generic;
using UnityEngine;

namespace TLN.Application.Editions
{
	/// <summary>
	/// Data-only description of one edition (Demo or Full).
	/// Gameplay systems must not read this asset directly: use IGameEditionService
	/// for edition questions and IContentAccessService for content questions.
	/// The asset holds ids and flags only, never hard references to scenes or heavy
	/// assets, so referencing it from shared code cannot pull edition content into a build.
	/// </summary>
	[CreateAssetMenu(fileName = "Edition_", menuName = "TLN/Editions/Game Edition Config")]
	public sealed class GameEditionConfig : ScriptableObject
	{
		[Header("Identity")]
		[SerializeField] private GameEdition _edition = GameEdition.Full;
		[SerializeField] private string _displayName = "The Long Night";

		[Header("Content (stable ids)")]
		[Tooltip("Base-pack regions playable in this edition. DLC regions are governed by ownership.")]
		[SerializeField] private string[] _regionIds = Array.Empty<string>();
		[SerializeField] private string[] _scenarioIds = Array.Empty<string>();
		[SerializeField] private string[] _gameModeIds = Array.Empty<string>();
		[SerializeField] private bool _supportsDlc;
		[Tooltip("Editor and Development builds only: DLC packs treated as owned without Steam.")]
		[SerializeField] private string[] _developmentOwnedPackIds = Array.Empty<string>();

		[Header("Steam (0 = not configured)")]
		[SerializeField] private uint _steamAppId;
		[Tooltip("App id of the full game store page. Used by the Demo to open the store page.")]
		[SerializeField] private uint _fullGameSteamAppId;
		[Tooltip("Steam depot id of the Windows build of this edition (SteamPipe). Not the app id. 0 = not configured.")]
		[SerializeField] private uint _steamWindowsDepotId;

		[Header("Saves")]
		[Tooltip("Folder under persistentDataPath. Must differ between Demo and Full.")]
		[SerializeField] private string _saveFolderName = "Saves";
		[SerializeField] private bool _canImportDemoSaves;
		[SerializeField] private string _importableDemoSaveFolderName = string.Empty;

		[Header("Features")]
		[SerializeField] private bool _showDemoUi;
		[Tooltip("Developer cheats are always available in the Editor and Development builds. " +
			"Release player builds only get them when this is enabled.")]
		[SerializeField] private bool _allowCheatsInReleaseBuilds;

		public GameEdition Edition => _edition;
		public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? "The Long Night" : _displayName;

		public IReadOnlyList<string> RegionIds => _regionIds ?? Array.Empty<string>();
		public IReadOnlyList<string> ScenarioIds => _scenarioIds ?? Array.Empty<string>();
		public IReadOnlyList<string> GameModeIds => _gameModeIds ?? Array.Empty<string>();
		public IReadOnlyList<string> DevelopmentOwnedPackIds => _developmentOwnedPackIds ?? Array.Empty<string>();
		public bool SupportsDlc => _supportsDlc;

		public uint SteamAppId => _steamAppId;
		public uint FullGameSteamAppId => _fullGameSteamAppId;
		public uint SteamWindowsDepotId => _steamWindowsDepotId;

		public string SaveFolderName => string.IsNullOrWhiteSpace(_saveFolderName) ? "Saves" : _saveFolderName.Trim();
		public bool CanImportDemoSaves => _canImportDemoSaves && !string.IsNullOrWhiteSpace(_importableDemoSaveFolderName);
		public string ImportableDemoSaveFolderName => _importableDemoSaveFolderName?.Trim() ?? string.Empty;

		public bool ShowDemoUi => _showDemoUi;
		public bool AllowCheatsInReleaseBuilds => _allowCheatsInReleaseBuilds;

		public bool ContainsRegion(string regionId)
		{
			return Contains(_regionIds, regionId);
		}

		public bool ContainsScenario(string scenarioId)
		{
			return Contains(_scenarioIds, scenarioId);
		}

		public bool ContainsGameMode(string gameModeId)
		{
			return Contains(_gameModeIds, gameModeId);
		}

		public bool IsDevelopmentOwned(string packId)
		{
			return Contains(_developmentOwnedPackIds, packId);
		}

		private static bool Contains(string[] values, string id)
		{
			if (values == null || string.IsNullOrWhiteSpace(id))
			{
				return false;
			}

			for (int i = 0; i < values.Length; i++)
			{
				if (string.Equals(values[i], id, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}
	}
}
