using System;
using System.Collections.Generic;
using TLN.Application.Localization;
using UnityEngine;
using UnityEngine.Localization;

namespace TLN.Application.Editions
{
	/// <summary>
	/// A playable region: a main world scene plus the additive scenes it streams.
	/// Scenes are referenced by name only (never by asset reference) so that this asset,
	/// which is part of every build, does not pull any scene into a build by itself.
	/// </summary>
	[CreateAssetMenu(fileName = "Region_", menuName = "TLN/Editions/Region Definition")]
	public sealed class RegionDefinition : ScriptableObject
	{
		[SerializeField] private string _regionId;
		[SerializeField] private string _packId = ContentPackIds.Base;
		[SerializeField] private string _sceneName;
		[Tooltip("Streamed sub-scenes of this region. Used to compute the build scene list.")]
		[SerializeField] private string[] _additiveSceneNames = Array.Empty<string>();
		[SerializeField] private LocalizedString _displayName;
		[SerializeField] private string _fallbackDisplayName;

		public string RegionId => _regionId ?? string.Empty;
		public string PackId => string.IsNullOrWhiteSpace(_packId) ? ContentPackIds.Base : _packId;
		public string SceneName => _sceneName ?? string.Empty;
		public IReadOnlyList<string> AdditiveSceneNames => _additiveSceneNames ?? Array.Empty<string>();

		public string DisplayName => Loc.GetLocalizedStringOrFallback(
			_displayName,
			string.IsNullOrWhiteSpace(_fallbackDisplayName) ? RegionId : _fallbackDisplayName
		);
	}
}
