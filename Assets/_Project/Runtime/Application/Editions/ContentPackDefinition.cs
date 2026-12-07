using UnityEngine;

namespace TLN.Application.Editions
{
	/// <summary>
	/// Manifest of one optional content pack (a future DLC). The base game is the implicit
	/// pack "base" and needs no asset. Holds ids and versions only.
	/// </summary>
	[CreateAssetMenu(fileName = "Pack_", menuName = "TLN/Editions/Content Pack")]
	public sealed class ContentPackDefinition : ScriptableObject
	{
		[SerializeField] private string _packId;
		[Tooltip("Steam DLC app id. 0 = not configured.")]
		[SerializeField] private uint _dlcAppId;
		[SerializeField] private int _contentVersion = 1;
		[Tooltip("Minimum GameContentApi.Version the pack needs. Higher than the game supports = Incompatible.")]
		[SerializeField] private int _requiredContentApi = GameContentApi.Version;

		public string PackId => _packId ?? string.Empty;
		public uint DlcAppId => _dlcAppId;
		public int ContentVersion => _contentVersion;
		public int RequiredContentApi => _requiredContentApi;
	}
}
