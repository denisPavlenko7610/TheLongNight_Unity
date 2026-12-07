using System.Collections.Generic;
using NUnit.Framework;
using TLN.Application.Editions;
using UnityEditor;

namespace TLN.Tests.EditMode
{
	/// <summary>Checks the real edition assets the game ships with.</summary>
	public sealed class EditionConfigAssetTests
	{
		private static GameContentCatalog LoadCatalog()
		{
			string[] guids = AssetDatabase.FindAssets("t:GameContentCatalog");

			Assert.That(guids, Has.Length.EqualTo(1), "Exactly one GameContentCatalog must exist.");

			return AssetDatabase.LoadAssetAtPath<GameContentCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
		}

		[Test]
		public void Catalog_HasExactlyOneDemoAndOneFullEdition()
		{
			GameContentCatalog catalog = LoadCatalog();

			Assert.That(catalog.TryGetEdition(GameEdition.Demo, out GameEditionConfig demo), Is.True);
			Assert.That(catalog.TryGetEdition(GameEdition.Full, out GameEditionConfig full), Is.True);
			Assert.That(demo.Edition, Is.EqualTo(GameEdition.Demo));
			Assert.That(full.Edition, Is.EqualTo(GameEdition.Full));
			Assert.That(catalog.Editions.Count, Is.EqualTo(2));
		}

		[Test]
		public void DemoAndFull_NeverShareASaveFolder()
		{
			GameContentCatalog catalog = LoadCatalog();
			catalog.TryGetEdition(GameEdition.Demo, out GameEditionConfig demo);
			catalog.TryGetEdition(GameEdition.Full, out GameEditionConfig full);

			Assert.That(demo.SaveFolderName, Is.Not.EqualTo(full.SaveFolderName));
			Assert.That(full.ImportableDemoSaveFolderName, Is.EqualTo(demo.SaveFolderName));
		}

		[Test]
		public void Demo_DoesNotSupportDlc_AndFullDoes()
		{
			GameContentCatalog catalog = LoadCatalog();
			catalog.TryGetEdition(GameEdition.Demo, out GameEditionConfig demo);
			catalog.TryGetEdition(GameEdition.Full, out GameEditionConfig full);

			Assert.That(demo.SupportsDlc, Is.False);
			Assert.That(full.SupportsDlc, Is.True);
		}

		[Test]
		public void SteamTestAppId_IsNeverUsed()
		{
			GameContentCatalog catalog = LoadCatalog();

			foreach (GameEditionConfig edition in catalog.Editions)
			{
				Assert.That(edition.SteamAppId, Is.Not.EqualTo(480u), edition.name);
				Assert.That(edition.FullGameSteamAppId, Is.Not.EqualTo(480u), edition.name);
			}
		}

		[Test]
		public void SteamDepotIds_DifferFromAppIdsAndBetweenEditions()
		{
			GameContentCatalog catalog = LoadCatalog();
			catalog.TryGetEdition(GameEdition.Demo, out GameEditionConfig demo);
			catalog.TryGetEdition(GameEdition.Full, out GameEditionConfig full);

			foreach (GameEditionConfig edition in new[] { demo, full })
			{
				if (edition.SteamWindowsDepotId != 0)
				{
					Assert.That(edition.SteamWindowsDepotId, Is.Not.EqualTo(edition.SteamAppId), edition.name);
				}
			}

			if (demo.SteamWindowsDepotId != 0)
			{
				Assert.That(demo.SteamWindowsDepotId, Is.Not.EqualTo(full.SteamWindowsDepotId));
			}
		}

		[Test]
		public void EveryEditionRegion_ExistsInCatalog_AndDefaultRegionIsAvailableInBoth()
		{
			GameContentCatalog catalog = LoadCatalog();

			foreach (GameEditionConfig edition in catalog.Editions)
			{
				foreach (string regionId in edition.RegionIds)
				{
					Assert.That(catalog.TryGetRegion(regionId, out _), Is.True, $"{edition.Edition}: {regionId}");
				}

				Assert.That(edition.ContainsRegion(catalog.DefaultRegionId), Is.True, edition.Edition.ToString());
			}
		}

		[Test]
		public void RegionAndPackIds_AreUniqueAndNotEmpty()
		{
			GameContentCatalog catalog = LoadCatalog();
			HashSet<string> seen = new();

			foreach (RegionDefinition region in catalog.Regions)
			{
				Assert.That(region, Is.Not.Null);
				Assert.That(region.RegionId, Is.Not.Empty);
				Assert.That(seen.Add("region:" + region.RegionId), Is.True, "Duplicate region " + region.RegionId);
			}

			foreach (ContentPackDefinition pack in catalog.Packs)
			{
				Assert.That(pack, Is.Not.Null);
				Assert.That(ContentPackIds.IsBase(pack.PackId), Is.False);
				Assert.That(seen.Add("pack:" + pack.PackId), Is.True, "Duplicate pack " + pack.PackId);
			}
		}
	}
}
