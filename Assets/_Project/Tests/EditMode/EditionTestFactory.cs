using System.Collections.Generic;
using TLN.Application.Editions;
using UnityEngine;

namespace TLN.Tests.EditMode
{
	/// <summary>Builds edition, region, pack and catalog assets in memory for tests.</summary>
	public static class EditionTestFactory
	{
		public const string DlcPackId = "dlc.test";
		public const string DlcRegionId = "dlc.test.region";

		public static GameEditionConfig CreateEdition(
			GameEdition edition,
			string[] regionIds,
			bool supportsDlc,
			string saveFolder,
			string[] developmentOwnedPacks = null,
			bool canImportDemoSaves = false,
			string importFolder = ""
		)
		{
			GameEditionConfig config = ScriptableObject.CreateInstance<GameEditionConfig>();

			TestAssetFactory.SetPrivateField(config, "_edition", edition);
			TestAssetFactory.SetPrivateField(config, "_regionIds", regionIds);
			TestAssetFactory.SetPrivateField(config, "_supportsDlc", supportsDlc);
			TestAssetFactory.SetPrivateField(config, "_saveFolderName", saveFolder);
			TestAssetFactory.SetPrivateField(config, "_developmentOwnedPackIds", developmentOwnedPacks ?? new string[0]);
			TestAssetFactory.SetPrivateField(config, "_canImportDemoSaves", canImportDemoSaves);
			TestAssetFactory.SetPrivateField(config, "_importableDemoSaveFolderName", importFolder);

			return config;
		}

		public static RegionDefinition CreateRegion(string regionId, string packId, string sceneName)
		{
			RegionDefinition region = ScriptableObject.CreateInstance<RegionDefinition>();

			TestAssetFactory.SetPrivateField(region, "_regionId", regionId);
			TestAssetFactory.SetPrivateField(region, "_packId", packId);
			TestAssetFactory.SetPrivateField(region, "_sceneName", sceneName);

			return region;
		}

		public static ContentPackDefinition CreatePack(string packId, int requiredContentApi = 1, uint dlcAppId = 0)
		{
			ContentPackDefinition pack = ScriptableObject.CreateInstance<ContentPackDefinition>();

			TestAssetFactory.SetPrivateField(pack, "_packId", packId);
			TestAssetFactory.SetPrivateField(pack, "_requiredContentApi", requiredContentApi);
			TestAssetFactory.SetPrivateField(pack, "_dlcAppId", dlcAppId);

			return pack;
		}

		public static GameContentCatalog CreateCatalog(
			GameEditionConfig[] editions,
			RegionDefinition[] regions,
			ContentPackDefinition[] packs,
			string defaultRegionId
		)
		{
			GameContentCatalog catalog = ScriptableObject.CreateInstance<GameContentCatalog>();

			TestAssetFactory.SetPrivateField(catalog, "_editions", editions);
			TestAssetFactory.SetPrivateField(catalog, "_regions", regions);
			TestAssetFactory.SetPrivateField(catalog, "_packs", packs);
			TestAssetFactory.SetPrivateField(catalog, "_defaultRegionId", defaultRegionId);

			return catalog;
		}

		public sealed class FakeEntitlements : IContentEntitlementService
		{
			public readonly HashSet<string> Owned = new();
			public readonly HashSet<string> Installed = new();

			public bool IsPackOwned(ContentPackDefinition pack) => Owned.Contains(pack.PackId);

			public bool IsPackInstalled(ContentPackDefinition pack) => Installed.Contains(pack.PackId);
		}

		/// <summary>Base world in both editions, plus one DLC region that only the Full edition could ever unlock.</summary>
		public sealed class Fixture
		{
			public GameEditionConfig Demo;
			public GameEditionConfig Full;
			public GameContentCatalog Catalog;
			public ContentPackDefinition Pack;
			public FakeEntitlements Entitlements = new();

			public ContentAccessService CreateAccess(GameEditionConfig edition)
			{
				return new ContentAccessService(Catalog, new GameEditionService(edition), Entitlements);
			}

			public void Destroy()
			{
				Object.DestroyImmediate(Demo);
				Object.DestroyImmediate(Full);
				Object.DestroyImmediate(Catalog);
				Object.DestroyImmediate(Pack);
			}
		}

		public static Fixture CreateFixture(int packRequiredContentApi = 1)
		{
			Fixture fixture = new();

			fixture.Demo = CreateEdition(GameEdition.Demo, new[] { RegionIds.DefaultWorld }, false, "Saves_Demo");
			fixture.Full = CreateEdition(
				GameEdition.Full,
				new[] { RegionIds.DefaultWorld },
				true,
				"Saves",
				canImportDemoSaves: true,
				importFolder: "Saves_Demo"
			);
			fixture.Pack = CreatePack(DlcPackId, packRequiredContentApi);

			RegionDefinition world = CreateRegion(RegionIds.DefaultWorld, ContentPackIds.Base, "World");
			RegionDefinition dlcRegion = CreateRegion(DlcRegionId, DlcPackId, "DlcTestRegion");

			fixture.Catalog = CreateCatalog(
				new[] { fixture.Demo, fixture.Full },
				new[] { world, dlcRegion },
				new[] { fixture.Pack },
				RegionIds.DefaultWorld
			);

			return fixture;
		}
	}
}
