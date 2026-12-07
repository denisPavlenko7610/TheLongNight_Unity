using TLN.Application.Editions;
using UnityEngine;
using VContainer;

namespace TLN.Gameplay.World
{
	/// <summary>
	/// A physical passage into a region that ships in a content pack (DLC):
	/// a collapsed tunnel, an avalanche on a pass. While the region is not
	/// available the blocker stays; once the pack is owned and installed the
	/// blocker is removed and the open state (path, transition) is shown.
	/// </summary>
	public sealed class ContentGate : MonoBehaviour
	{
		[SerializeField] private string _regionId;
		[SerializeField] private GameObject _blocker;
		[SerializeField] private GameObject _openState;

		public string RegionId => _regionId ?? string.Empty;

		private void Awake()
		{
			Apply(false);
		}

		[Inject]
		public void Construct(IContentAccessService contentAccess)
		{
			bool isOpen = contentAccess != null &&
				!string.IsNullOrWhiteSpace(_regionId) &&
				contentAccess.GetRegionAvailability(_regionId) == ContentAvailability.Available;

			Apply(isOpen);
		}

		private void Apply(bool isOpen)
		{
			if (_blocker != null)
			{
				_blocker.SetActive(!isOpen);
			}

			if (_openState != null)
			{
				_openState.SetActive(isOpen);
			}
		}
	}
}
