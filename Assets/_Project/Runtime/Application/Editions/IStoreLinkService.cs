using TLN.Core.Lifetime;

namespace TLN.Application.Editions
{
	/// <summary>
	/// Integration point for "Buy / Wishlist" buttons of the Demo UI.
	/// Needs no Steamworks SDK: it only opens the store page.
	/// </summary>
	public interface IStoreLinkService : IGameService
	{
		bool CanOpenFullGamePage { get; }

		bool OpenFullGamePage();
	}
}
