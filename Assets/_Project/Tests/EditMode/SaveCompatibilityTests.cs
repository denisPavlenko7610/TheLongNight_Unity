using NUnit.Framework;
using TLN.Application.Editions;
using TLN.Application.Saves;

namespace TLN.Tests.EditMode
{
	public sealed class SaveCompatibilityTests
	{
		private EditionTestFactory.Fixture _fixture;

		[SetUp]
		public void SetUp()
		{
			_fixture = EditionTestFactory.CreateFixture();
		}

		[TearDown]
		public void TearDown()
		{
			_fixture.Destroy();
		}

		private SaveCompatibilityResult Evaluate(GameSaveData data, GameEditionConfig edition)
		{
			return SaveCompatibility.Evaluate(data, new GameEditionService(edition), _fixture.CreateAccess(edition));
		}

		[Test]
		public void SaveWithoutRegion_BelongsToDefaultRegion()
		{
			GameSaveData data = new();
			data.NormalizeAfterLoad();

			Assert.That(SaveCompatibility.ResolveRegionId(data, RegionIds.DefaultWorld), Is.EqualTo(RegionIds.DefaultWorld));
			Assert.That(Evaluate(data, _fixture.Full).IsCompatible, Is.True);
			Assert.That(Evaluate(data, _fixture.Demo).IsCompatible, Is.True);
		}

		[Test]
		public void DemoSave_OpensInFull()
		{
			GameSaveData data = new() { edition = GameEdition.Demo.ToString(), regionId = RegionIds.DefaultWorld };

			Assert.That(Evaluate(data, _fixture.Full).IsCompatible, Is.True);
		}

		[Test]
		public void FullSave_IsRejectedByDemo()
		{
			GameSaveData data = new() { edition = GameEdition.Full.ToString(), regionId = RegionIds.DefaultWorld };

			Assert.That(Evaluate(data, _fixture.Demo).Status, Is.EqualTo(SaveCompatibilityStatus.FullSaveInDemo));
		}

		[Test]
		public void SaveInDlcRegion_WithoutOwnership_IsRegionUnavailable()
		{
			GameSaveData data = new() { edition = GameEdition.Full.ToString(), regionId = EditionTestFactory.DlcRegionId };

			SaveCompatibilityResult result = Evaluate(data, _fixture.Full);

			Assert.That(result.Status, Is.EqualTo(SaveCompatibilityStatus.RegionUnavailable));
			Assert.That(result.RegionAvailability, Is.EqualTo(ContentAvailability.NotOwned));
			Assert.That(result.RegionId, Is.EqualTo(EditionTestFactory.DlcRegionId));
		}

		[Test]
		public void SaveInDlcRegion_OwnedAndInstalled_IsCompatible()
		{
			_fixture.Entitlements.Owned.Add(EditionTestFactory.DlcPackId);
			_fixture.Entitlements.Installed.Add(EditionTestFactory.DlcPackId);
			GameSaveData data = new() { edition = GameEdition.Full.ToString(), regionId = EditionTestFactory.DlcRegionId };

			Assert.That(Evaluate(data, _fixture.Full).IsCompatible, Is.True);
		}

		[Test]
		public void SaveInUnknownRegion_IsRegionUnavailable()
		{
			GameSaveData data = new() { regionId = "removed.region" };

			SaveCompatibilityResult result = Evaluate(data, _fixture.Full);

			Assert.That(result.Status, Is.EqualTo(SaveCompatibilityStatus.RegionUnavailable));
			Assert.That(result.RegionAvailability, Is.EqualTo(ContentAvailability.Unknown));
		}
	}
}
