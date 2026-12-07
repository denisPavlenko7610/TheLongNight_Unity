using System.Globalization;
using TLN.Application.Editions;

namespace TLN.Infrastructure.Editions
{
	public sealed class StoreLinkService : IStoreLinkService
	{
		private const string StorePageUrlFormat = "https://store.steampowered.com/app/{0}";

		private readonly IGameEditionService _edition;

		public StoreLinkService(IGameEditionService edition)
		{
			_edition = edition;
		}

		public bool CanOpenFullGamePage => _edition.IsDemo && _edition.Config.FullGameSteamAppId != 0;

		public bool OpenFullGamePage()
		{
			if (!CanOpenFullGamePage)
			{
				return false;
			}

			string url = string.Format(
				CultureInfo.InvariantCulture,
				StorePageUrlFormat,
				_edition.Config.FullGameSteamAppId
			);

			UnityEngine.Application.OpenURL(url);

			return true;
		}
	}
}
