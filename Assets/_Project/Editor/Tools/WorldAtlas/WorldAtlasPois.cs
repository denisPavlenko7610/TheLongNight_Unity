using System.Collections.Generic;
using TLN.Gameplay.World;
using TLN.Gameplay.World.Streaming;
using UnityEditor;
using UnityEngine;
using D = TLN.Editor.Tools.WorldAtlas.WorldAtlasDesign;

namespace TLN.Editor.Tools.WorldAtlas
{
	/// <summary>Hand-designed layouts of every point of interest.</summary>
	internal sealed class WorldAtlasPois
	{
		private readonly WorldAtlasKit K;
		private readonly WorldAtlasField F;
		private readonly WorldAtlasStructures S;

		public WorldAtlasPois(WorldAtlasKit kit, WorldAtlasField field)
		{
			K = kit;
			F = field;
			S = new WorldAtlasStructures(kit, field, D.Seed);
		}

		public WorldAtlasStructures Structures => S;

		public Transform Build(PoiSpec poi, Transform parent)
		{
			S.Rng = new System.Random(D.Seed ^ poi.Id.GetHashCode());
			Vector2 p = F.PoiPos(poi);
			var root = new GameObject("POI_" + poi.Id).transform;
			root.SetParent(parent, false);
			root.position = new Vector3(p.x, F.PoiGround[poi.Id], p.y);
			root.rotation = Quaternion.Euler(0f, F.PoiYaw(poi), 0f);

			switch (poi.Kind)
			{
				case PoiKind.StartCamp: StartCamp(root); break;
				case PoiKind.Farmstead: Farmstead(root); break;
				case PoiKind.ForesterHut: ForesterHut(root); break;
				case PoiKind.HunterLodge: HunterLodge(root); break;
				case PoiKind.RailDepot: RailDepot(root, poi); break;
				case PoiKind.LoggingCamp: LoggingCamp(root); break;
				case PoiKind.TrapperCabin: TrapperCabin(root); break;
				case PoiKind.WolfCave: RockShelter(root, false); break;
				case PoiKind.IceFishingCamp: IceFishingCamp(root); break;
				case PoiKind.LakeResort: LakeResort(root); break;
				case PoiKind.FireTower: FireTower(root); break;
				case PoiKind.Dam: Dam(root); break;
				case PoiKind.Town: Town(root); break;
				case PoiKind.GasStation: GasStation(root); break;
				case PoiKind.MineYard: MineYard(root); break;
				case PoiKind.Quarry: Quarry(root, poi); break;
				case PoiKind.FishingVillage: FishingVillage(root); break;
				case PoiKind.Lighthouse: Lighthouse(root); break;
				case PoiKind.Cannery: Cannery(root); break;
				case PoiKind.Shipwreck: Shipwreck(root); break;
				case PoiKind.RadioStation: RadioStation(root); break;
				case PoiKind.MountainHut: MountainHut(root); break;
				case PoiKind.PlaneCrash: PlaneCrash(root); break;
				case PoiKind.IceCave: RockShelter(root, true); break;
				case PoiKind.WeatherStation: WeatherStation(root); break;
				case PoiKind.CollapsedTunnel: CollapsedTunnel(root, poi); break;
				case PoiKind.AvalancheGate: AvalancheGate(root, poi); break;
				case PoiKind.Signpost: S.Signpost(root, "Signpost", 0f, 0f, 0f); break;
				case PoiKind.AbandonedCar: AbandonedCar(root); break;
				case PoiKind.HuntingBlind: HuntingBlind(root); break;
			}

			if (poi.Title != null) TitleZone(root, poi);
			return root;
		}

		// ------------------------------------------------------------------
		// Quiet Valley
		// ------------------------------------------------------------------

		private void StartCamp(Transform r)
		{
			Transform fire = WorldAtlasKit.Group(r, "Firepit", Vector3.zero).transform;
			S.Ground(fire, 0f);
			K.Place(K.Campfire, fire, new Vector3(0f, 0.02f, 0f), 0f);
			for (int i = 0; i < 9; i++)
			{
				float a = i * Mathf.PI * 2f / 9f;
				K.Rock(fire, new Vector3(Mathf.Cos(a) * 1.05f, -0.05f, Mathf.Sin(a) * 1.05f), 0.32f, i * 40f, i);
			}

			S.Tent(r, new Vector3(-3.6f, 0f, 2.6f), 35f);
			Transform benches = WorldAtlasKit.Group(r, "Benches", Vector3.zero).transform;
			S.Ground(benches, 0f);
			K.Beam(benches, "Bench_Log", new Vector3(1.9f, 0.22f, -1.9f), new Vector3(3.0f, 0.22f, 0.2f), 0.42f, K.WoodDark);
			K.Beam(benches, "Bench_Log", new Vector3(-2.2f, 0.22f, -1.4f), new Vector3(-0.6f, 0.22f, -2.6f), 0.42f, K.WoodDark);
			K.Place(K.Bedroll, benches, new Vector3(-1.4f, 0.03f, 3.8f), 120f);
			K.Container(benches, new Vector3(3.4f, 0f, 2.4f), -120f, 0);
			S.LogPile(benches, new Vector3(-3.2f, 0f, -3.4f), 20f, 3, 1.6f, 0.2f);
			S.RockCluster(r, new Vector3(9f, 0f, -6f), 3, 3f, 1.2f, 2.4f);
		}

		private void Farmstead(Transform r)
		{
			S.House(r, "Farmhouse", -12f, -2f, 0f, new HouseOpts
			{
				W = 8, D = 9.5f, WallH = 3.1f, RoofH = 2.9f, Wall = K.PaintWhite, Roof = K.RoofRed,
				Porch = true, Stove = true, Bed = true, Containers = 3
			});
			Transform barn = S.House(r, "Barn", 15f, -15f, 0f, new HouseOpts
			{
				W = 11, D = 15, WallH = 5f, RoofH = 4.6f, Wall = K.PaintRed, Roof = K.RoofTin,
				DoubleDoor = true, Chimney = false, Containers = 2, WindowY = 3.6f
			});
			S.LogPile(barn, new Vector3(-3.5f, 0f, -4f), 90f, 3, 2.2f, 0.9f);
			S.House(r, "Toolshed", 1f, -22f, 0f, new HouseOpts { W = 3.6f, D = 4f, WallH = 2.4f, RoofH = 1.3f, Wall = K.WoodDark, Chimney = false, NoWindows = true, Containers = 1 });
			S.House(r, "Coop", -4f, -26f, 0f, new HouseOpts { W = 3f, D = 2.6f, WallH = 1.9f, RoofH = 1.0f, Wall = K.WoodLight, Chimney = false, NoWindows = true, Containers = 0 });

			Transform silo = WorldAtlasKit.Group(r, "Silo", new Vector3(28f, 0f, -6f)).transform;
			S.Ground(silo, -0.5f);
			K.Cyl(silo, "Silo_Body", new Vector3(0f, 6.5f, 0f), 4.6f, 13f, K.RoofTin);
			K.Ball(silo, "Silo_Dome", new Vector3(0f, 13f, 0f), new Vector3(4.7f, 2.6f, 4.7f), K.Snow);
			for (int i = 0; i < 5; i++) K.Cyl(silo, "Silo_Band", new Vector3(0f, 2f + i * 2.4f, 0f), 4.68f, 0.2f, K.Rust, default, false);

			Transform well = WorldAtlasKit.Group(r, "Well", new Vector3(2f, 0f, 5f)).transform;
			S.Ground(well, -0.1f);
			K.Cyl(well, "Well_Ring", new Vector3(0f, 0.45f, 0f), 1.5f, 0.9f, K.RockMat);
			K.Box(well, "Well_Post_A", new Vector3(-0.7f, 1.2f, 0f), new Vector3(0.12f, 2.2f, 0.12f), K.WoodDark);
			K.Box(well, "Well_Post_B", new Vector3(0.7f, 1.2f, 0f), new Vector3(0.12f, 2.2f, 0.12f), K.WoodDark);
			K.PrismPart(well, "Well_Roof", new Vector3(0f, 2.2f, 0f), new Vector3(2f, 0.8f, 1.6f), K.WoodRoof, new Vector3(0f, 90f, 0f));

			Transform tractor = WorldAtlasKit.Group(r, "Tractor", new Vector3(5f, 0f, -7f), 30f).transform;
			S.Ground(tractor, 0f);
			K.Box(tractor, "Body", new Vector3(0f, 1.1f, 0.4f), new Vector3(1.2f, 0.9f, 2.6f), K.Rust);
			K.Box(tractor, "Cab", new Vector3(0f, 2.0f, -0.6f), new Vector3(1.3f, 1.2f, 1.2f), K.Rust);
			K.Cyl(tractor, "Wheel_RL", new Vector3(-0.9f, 0.75f, -0.7f), 1.5f, 0.45f, K.Coal, new Vector3(0, 0, 90));
			K.Cyl(tractor, "Wheel_RR", new Vector3(0.9f, 0.75f, -0.7f), 1.5f, 0.45f, K.Coal, new Vector3(0, 0, 90));
			K.Cyl(tractor, "Wheel_FL", new Vector3(-0.7f, 0.45f, 1.4f), 0.9f, 0.3f, K.Coal, new Vector3(0, 0, 90), false);
			K.Cyl(tractor, "Wheel_FR", new Vector3(0.7f, 0.45f, 1.4f), 0.9f, 0.3f, K.Coal, new Vector3(0, 0, 90), false);

			for (int i = 0; i < 5; i++)
			{
				Transform bale = WorldAtlasKit.Group(r, "HayBale", new Vector3(24f + (i % 3) * 1.6f, 0f, -24f + (i / 3) * 1.8f)).transform;
				S.Ground(bale, 0.55f);
				K.Cyl(bale, "Bale", Vector3.zero, 1.3f, 1.2f, K.Canvas, new Vector3(0f, 0f, 90f));
			}

			// Paddock fence with a gate gap facing the road.
			Vector3 a = new Vector3(-30f, 0f, 10f), b = new Vector3(-30f, 0f, -34f), c = new Vector3(36f, 0f, -34f), d = new Vector3(36f, 0f, 10f);
			S.Fence(r, a, b, K.WoodDark);
			S.Fence(r, b, c, K.WoodDark);
			S.Fence(r, c, d, K.WoodDark);
			S.Fence(r, d, new Vector3(6f, 0f, 10f), K.WoodDark);
			S.Fence(r, new Vector3(-2f, 0f, 10f), a, K.WoodDark);
		}

		private void ForesterHut(Transform r)
		{
			S.House(r, "Cabin", 0f, 0f, 0f, new HouseOpts
			{
				W = 6.2f, D = 7f, WallH = 2.7f, RoofH = 2.3f, Wall = K.WoodDark, Roof = K.WoodRoof, Foundation = K.RockMat,
				Porch = true, Stove = true, Bed = true, Containers = 2
			});
			S.Shelter(r, "Woodshed", 6.5f, -2f, -90f, 3.2f, 2.2f, 2.3f, K.WoodRoof, true);
			S.House(r, "Outhouse", -6f, -6f, 30f, new HouseOpts { W = 1.4f, D = 1.4f, WallH = 2.1f, RoofH = 0.7f, Wall = K.WoodLight, Chimney = false, NoWindows = true, Containers = 0 });
			Transform block = WorldAtlasKit.Group(r, "ChoppingBlock", new Vector3(3.5f, 0f, 5f)).transform;
			S.Ground(block, 0f);
			K.Cyl(block, "Block", new Vector3(0f, 0.35f, 0f), 0.7f, 0.7f, K.WoodDark);
			for (int i = 0; i < 6; i++) K.Place(K.Stump, r, LocalOnGround(r, S.Rand(-25f, 25f), S.Rand(8f, 28f)), S.Rand(0f, 360f));
		}

		private void HunterLodge(Transform r)
		{
			S.House(r, "Lodge", 0f, 0f, 0f, new HouseOpts
			{
				W = 9f, D = 8f, WallH = 3f, RoofH = 3.1f, Wall = K.WoodDark, Roof = K.WoodRoof, Foundation = K.RockMat,
				Porch = true, Stove = true, Bed = true, Containers = 3
			});
			S.House(r, "Smokehouse", 8f, -5f, -80f, new HouseOpts { W = 2.6f, D = 2.6f, WallH = 2.2f, RoofH = 1.2f, Wall = K.WoodDark, Chimney = true, NoWindows = true, Containers = 1 });
			S.Shelter(r, "Woodshed", -8f, -3f, 90f, 3.6f, 2.2f, 2.4f, K.WoodRoof, true);
			Transform rack = WorldAtlasKit.Group(r, "DryingRack", new Vector3(5f, 0f, 7f), 15f).transform;
			S.Ground(rack, 0f);
			K.Box(rack, "Post_A", new Vector3(-1.3f, 1.1f, 0f), new Vector3(0.14f, 2.2f, 0.14f), K.WoodDark);
			K.Box(rack, "Post_B", new Vector3(1.3f, 1.1f, 0f), new Vector3(0.14f, 2.2f, 0.14f), K.WoodDark);
			K.Beam(rack, "Bar", new Vector3(-1.4f, 2.05f, 0f), new Vector3(1.4f, 2.05f, 0f), 0.1f, K.WoodDark, false);
			for (int i = 0; i < 3; i++) K.Box(rack, "Hide", new Vector3(-0.8f + i * 0.8f, 1.5f, 0f), new Vector3(0.6f, 1.0f, 0.04f), K.Canvas, default, false);
		}

		private void RailDepot(Transform r, PoiSpec poi)
		{
			AlignToPath(r, "rail_main", poi, 0f, out float railH);
			Vector3 pos = r.position;
			pos.y = railH;
			r.position = pos;

			// Platform runs along the track (local x), between the rails and the station.
			Transform plat = WorldAtlasKit.Group(r, "Platform", new Vector3(0f, 0f, 4.4f)).transform;
			float ground = Mathf.Min(S.GroundWorld(plat.TransformPoint(new Vector3(-18f, 0, 0))), S.GroundWorld(plat.TransformPoint(new Vector3(18f, 0, 0))));
			float pH = Mathf.Clamp(0.85f + (railH - ground), 0.4f, 6f);
			K.Box(plat, "Platform_Body", new Vector3(0f, 0.85f - pH * 0.5f, 0f), new Vector3(36f, pH, 3.6f), K.Concrete);
			K.Box(plat, "Platform_Edge", new Vector3(0f, 0.88f, -1.7f), new Vector3(36f, 0.08f, 0.25f), K.PaintYellow, default, false);
			for (int i = -1; i <= 1; i++)
			{
				K.Box(plat, "Bench", new Vector3(i * 9f, 1.3f, 1.1f), new Vector3(1.8f, 0.1f, 0.5f), K.WoodDark);
				K.Box(plat, "Bench_Leg", new Vector3(i * 9f, 1.05f, 1.1f), new Vector3(1.6f, 0.4f, 0.1f), K.Metal);
			}

			S.House(r, "Station", 0f, 11f, 180f, new HouseOpts
			{
				W = 14f, D = 7f, WallH = 3.4f, RoofH = 2.6f, Wall = K.PaintYellow, Roof = K.RoofTin,
				Stove = true, Bed = true, Containers = 3, DoorX = 2f
			});
			S.House(r, "FreightShed", -30f, 13f, 180f, new HouseOpts
			{
				W = 10f, D = 15f, WallH = 4.6f, RoofH = 2.5f, Wall = K.PaintGrey, Roof = K.RoofTin, DoubleDoor = true, Chimney = false, Containers = 2, WindowY = 3.4f
			});

			Transform tower = S.Tower(r, "WaterTower", 26f, 10f, 0f, 6f, 3.2f, 0f, false, K.WoodDark);
			K.Cyl(tower, "Tank", new Vector3(0f, 8f, 0f), 4.4f, 4f, K.WoodDark);
			K.PrismPart(tower, "Tank_Roof", new Vector3(0f, 10f, 0f), new Vector3(4.8f, 1.2f, 4.8f), K.WoodRoof);
			K.Beam(tower, "Spout", new Vector3(-2f, 7f, -1f), new Vector3(-3.6f, 5.6f, -4.5f), 0.3f, K.Metal, false);

			Transform signal = WorldAtlasKit.Group(r, "Signal", new Vector3(42f, 0f, 3.2f)).transform;
			S.Ground(signal, 0f);
			K.Cyl(signal, "Mast", new Vector3(0f, 3f, 0f), 0.18f, 6f, K.Metal);
			K.Box(signal, "Head", new Vector3(0f, 5.8f, -0.1f), new Vector3(0.5f, 1.2f, 0.3f), K.Coal, default, false);
			K.Box(signal, "Arm", new Vector3(0.6f, 5.3f, 0f), new Vector3(1.2f, 0.12f, 0.05f), K.PaintRed, new Vector3(0f, 0f, 25f), false);

			Boxcar(r, -56f, 8f, 4f, 7f, K.PaintRed);
			Boxcar(r, -72f, 9.5f, -3f, -9f, K.Rust);
		}

		private void Boxcar(Transform r, float x, float z, float yaw, float roll, Material paint)
		{
			Transform car = WorldAtlasKit.Group(r, "Boxcar", new Vector3(x, 0f, z), yaw).transform;
			S.Ground(car, -0.2f);
			car.localRotation *= Quaternion.Euler(0f, 0f, roll);
			K.Box(car, "Body", new Vector3(0f, 2.4f, 0f), new Vector3(12f, 3f, 2.9f), paint);
			K.Box(car, "Roof_Snow", new Vector3(0f, 3.96f, 0f), new Vector3(11.8f, 0.12f, 2.7f), K.Snow, default, false);
			K.Box(car, "Door", new Vector3(0f, 2.3f, 1.47f), new Vector3(2.6f, 2.4f, 0.06f), K.Rust, default, false);
			K.Box(car, "Frame", new Vector3(0f, 0.75f, 0f), new Vector3(12.4f, 0.4f, 2.4f), K.Coal);
			foreach (float wx in new[] { -4.5f, -3.3f, 3.3f, 4.5f })
			{
				K.Cyl(car, "Wheel", new Vector3(wx, 0.45f, 0.75f), 0.9f, 0.15f, K.Metal, new Vector3(90f, 0f, 0f), false);
				K.Cyl(car, "Wheel", new Vector3(wx, 0.45f, -0.75f), 0.9f, 0.15f, K.Metal, new Vector3(90f, 0f, 0f), false);
			}
		}

		// ------------------------------------------------------------------
		// Wolf Hollow
		// ------------------------------------------------------------------

		private void LoggingCamp(Transform r)
		{
			S.House(r, "Bunkhouse_A", -13f, 9f, 90f, new HouseOpts { W = 5.2f, D = 12f, WallH = 2.6f, RoofH = 1.8f, Wall = K.WoodDark, Roof = K.RoofTin, Stove = true, Bed = true, Containers = 3 });
			S.House(r, "Bunkhouse_B", -13f, -9f, 90f, new HouseOpts { W = 5.2f, D = 12f, WallH = 2.6f, RoofH = 1.8f, Wall = K.WoodDark, Roof = K.RoofTin, Containers = 2 });
			S.House(r, "MessShed", -2f, -24f, 0f, new HouseOpts { W = 6f, D = 5f, WallH = 2.6f, RoofH = 1.6f, Wall = K.WoodLight, Roof = K.WoodRoof, Containers = 1, Stove = true });

			Transform mill = S.Shelter(r, "Sawmill", 13f, -12f, 180f, 10f, 14f, 4.8f, K.RoofTin, false);
			K.Box(mill, "SawTable", new Vector3(0f, 0.6f, 0f), new Vector3(1.4f, 1.0f, 9f), K.Metal);
			K.Cyl(mill, "Blade", new Vector3(0f, 1.3f, 0f), 1.4f, 0.05f, K.Metal, new Vector3(0f, 0f, 90f), false);
			S.LogPile(mill, new Vector3(3f, 0f, 3f), 0f, 3, 4f, 0.35f);

			for (int i = 0; i < 3; i++)
			{
				Transform pile = WorldAtlasKit.Group(r, "LogStack", new Vector3(10f + i * 6f, 0f, 9f + (i % 2) * 4f), 10f * i).transform;
				S.Ground(pile, -0.1f);
				S.LogPile(pile, Vector3.zero, 0f, 4 + i % 2, 7f, 0.5f);
			}

			Transform truck = S.Car(r, "LoggingTruck", 2f, 18f, 75f, K.PaintBlue, true);
			S.LogPile(truck, new Vector3(0f, 1.3f, -0.9f), 90f, 3, 4.2f, 0.45f);

			Transform barrel = WorldAtlasKit.Group(r, "BurnBarrel", new Vector3(-5f, 0f, 0f)).transform;
			S.Ground(barrel, 0f);
			K.Cyl(barrel, "Barrel", new Vector3(0f, 0.5f, 0f), 0.65f, 1f, K.Rust);

			for (int i = 0; i < 26; i++)
			{
				float a = S.Rand(0f, Mathf.PI * 2f);
				float d = S.Rand(32f, 70f);
				K.Place(K.Stump, r, LocalOnGround(r, Mathf.Cos(a) * d, Mathf.Sin(a) * d), S.Rand(0f, 360f), S.Rand(0.9f, 1.4f));
			}
		}

		private void TrapperCabin(Transform r)
		{
			S.House(r, "Shack", 0f, 0f, 0f, new HouseOpts
			{
				W = 4.2f, D = 5f, WallH = 2.4f, RoofH = 1.7f, Wall = K.WoodDark, Roof = K.WoodRoof, Foundation = K.RockMat,
				Stove = true, Bed = true, Containers = 1
			});
			S.Shelter(r, "LeanTo", 5f, -1f, -90f, 2.6f, 2f, 2.1f, K.WoodRoof, true);
			for (int i = 0; i < 4; i++)
			{
				Transform trap = WorldAtlasKit.Group(r, "Trap", new Vector3(S.Rand(-8f, 8f), 0f, S.Rand(5f, 12f))).transform;
				S.Ground(trap, 0f);
				K.Box(trap, "Snare", new Vector3(0f, 0.1f, 0f), new Vector3(0.5f, 0.2f, 0.5f), K.Metal, default, false);
			}
		}

		private void RockShelter(Transform r, bool icy)
		{
			float scale = icy ? 1.35f : 1f;
			for (int i = 0; i < 9; i++)
			{
				float a = Mathf.Lerp(-200f, 20f, i / 8f) * Mathf.Deg2Rad;
				float d = 5.2f * scale + S.Rand(-0.4f, 0.6f);
				Vector3 p = LocalOnGround(r, Mathf.Cos(a) * d, Mathf.Sin(a) * d) + Vector3.down * 0.5f;
				K.Rock(r, p, S.Rand(3.4f, 4.8f) * scale, S.Rand(0f, 360f), i);
			}

			// Roof: one flat boulder resting on the ring of rocks (Detail_Rock_B is a slab ~1.7 x 0.43 x 1.3).
			Vector3 top = LocalOnGround(r, 0f, -1.5f);
			K.Rock(r, top + new Vector3(0f, 3.1f * scale, -1.2f), 6.5f * scale, 12f, 1);

			if (icy)
			{
				for (int i = 0; i < 16; i++)
				{
					float x = S.Rand(-4f, 4f) * scale, z = S.Rand(-4f, 1.5f) * scale;
					float len = S.Rand(0.6f, 2.2f);
					K.Cyl(r, "Icicle", top + new Vector3(x, 3.6f * scale - len * 0.5f, z), S.Rand(0.12f, 0.3f), len, K.Ice, default, false);
				}

				K.Span(r, "FrozenFall", top + new Vector3(-3.5f, 5.2f, -4.5f), top + new Vector3(-2.6f, -0.2f, -2.8f), 2.6f, 0.6f, K.Ice);
				for (int i = 0; i < 3; i++) K.Cyl(r, "IcePillar", top + new Vector3(2.5f - i * 1.4f, 1.6f, -3.6f + i * 0.4f), 0.5f, 3.2f, K.Ice);
				K.Place(K.Campfire, r, top + new Vector3(0.5f, 0.05f, 0.5f), 0f);
				K.Place(K.Bedroll, r, top + new Vector3(-2f, 0.05f, -1.5f), 70f);
			}

			K.Container(r, top + new Vector3(1.8f, 0f, -2.6f), 20f, 2);
			for (int i = 0; i < 5; i++)
			{
				Vector3 a = top + new Vector3(S.Rand(-3f, 3f), 0.08f, S.Rand(-3f, 2f));
				K.Beam(r, "Bone", a, a + new Vector3(S.Rand(-0.6f, 0.6f), 0f, S.Rand(-0.6f, 0.6f)), 0.07f, K.Bone, false);
			}
		}

		// ------------------------------------------------------------------
		// Goose Lake
		// ------------------------------------------------------------------

		private void IceFishingCamp(Transform r)
		{
			Material[] paints = { K.PaintRed, K.PaintBlue, K.PaintGreen, K.WoodLight };
			Vector2[] spots = { new Vector2(-8f, 3f), new Vector2(6f, 9f), new Vector2(14f, -6f), new Vector2(-3f, -14f) };
			for (int i = 0; i < spots.Length; i++)
			{
				S.House(r, "IceHut_" + i, spots[i].x, spots[i].y, S.Rand(0f, 360f), new HouseOpts
				{
					W = 2.4f, D = 2.8f, WallH = 2.1f, RoofH = 0.8f, Wall = paints[i], Roof = K.RoofTin, Foundation = K.WoodDark,
					Chimney = false, Stove = i == 1, Bed = i == 1, Containers = i == 3 ? 0 : 1
				});
			}

			for (int i = 0; i < 10; i++)
			{
				Transform hole = WorldAtlasKit.Group(r, "IceHole", new Vector3(S.Rand(-20f, 20f), 0f, S.Rand(-20f, 20f))).transform;
				S.Ground(hole, 0.01f);
				K.Cyl(hole, "Hole", Vector3.zero, 0.7f, 0.03f, K.Coal, default, false);
				K.Ball(hole, "Slush", new Vector3(0.6f, 0f, 0.1f), new Vector3(0.7f, 0.25f, 0.5f), K.Snow, default, false);
			}

			for (int i = 0; i < 2; i++)
			{
				Transform sled = WorldAtlasKit.Group(r, "Sled", new Vector3(S.Rand(-12f, 12f), 0f, S.Rand(-12f, 12f)), S.Rand(0f, 360f)).transform;
				S.Ground(sled, 0f);
				K.Box(sled, "Bed", new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.1f, 1.8f), K.WoodDark);
				K.Box(sled, "Runner_L", new Vector3(-0.4f, 0.1f, 0f), new Vector3(0.06f, 0.15f, 2f), K.Metal, default, false);
				K.Box(sled, "Runner_R", new Vector3(0.4f, 0.1f, 0f), new Vector3(0.06f, 0.15f, 2f), K.Metal, default, false);
				K.Box(sled, "FishBox", new Vector3(0f, 0.55f, -0.2f), new Vector3(0.7f, 0.5f, 0.8f), K.WoodLight);
			}
		}

		private void LakeResort(Transform r)
		{
			S.House(r, "MainLodge", 0f, -8f, 0f, new HouseOpts
			{
				W = 14f, D = 10f, WallH = 3.3f, RoofH = 3.4f, Wall = K.PaintGreen, Roof = K.RoofTin, Foundation = K.RockMat,
				Porch = true, Stove = true, Bed = true, Containers = 4
			});

			Vector3[] cabins = { new Vector3(-30f, -2f, 22f), new Vector3(-21f, 13f, 12f), new Vector3(21f, 13f, -12f), new Vector3(30f, -2f, -22f) };
			for (int i = 0; i < cabins.Length; i++)
			{
				S.House(r, "Cabin_" + i, cabins[i].x, cabins[i].y, cabins[i].z, new HouseOpts
				{
					W = 5f, D = 5.5f, WallH = 2.6f, RoofH = 2f, Wall = K.HousePaints[(i * 2 + 1) % K.HousePaints.Length], Roof = K.WoodRoof,
					Porch = i % 2 == 0, Stove = i == 2, Bed = i == 2, Containers = 1
				});
			}

			// Dock: walk towards the lake until we reach the ice.
			float shore = FindWater(r, 0f, 1f, 160f);
			if (shore > 0f)
			{
				float level = F.LakeLevels["gooselake"];
				S.Pier(r, "Dock", new Vector3(6f, 0f, shore - 6f), 0f, 26f, 2.6f, level + 1.3f);
				S.Pier(r, "Dock_T", new Vector3(-1f, 0f, shore + 18f), 90f, 14f, 2.6f, level + 1.3f);
				S.House(r, "Boathouse", -14f, shore - 9f, 180f, new HouseOpts { W = 6f, D = 8f, WallH = 3f, RoofH = 1.8f, Wall = K.WoodLight, Roof = K.RoofTin, Chimney = false, DoubleDoor = true, Containers = 1 });
				S.Boat(r, "Rowboat_A", 12f, shore + 8f, 80f, 4.2f, K.PaintRed, false);
				S.Boat(r, "Rowboat_B", -6f, shore + 4f, -20f, 4f, K.PaintBlue, false);
			}

			for (int i = 0; i < 3; i++)
			{
				Transform t = WorldAtlasKit.Group(r, "PicnicTable", new Vector3(-10f + i * 9f, 0f, 12f), S.Rand(-20f, 20f)).transform;
				S.Ground(t, 0f);
				K.Box(t, "Top", new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 0.07f, 0.8f), K.WoodLight);
				K.Box(t, "Bench_A", new Vector3(0f, 0.45f, 0.65f), new Vector3(1.8f, 0.06f, 0.3f), K.WoodLight);
				K.Box(t, "Bench_B", new Vector3(0f, 0.45f, -0.65f), new Vector3(1.8f, 0.06f, 0.3f), K.WoodLight);
				K.Box(t, "Legs", new Vector3(0f, 0.37f, 0f), new Vector3(1.4f, 0.74f, 0.1f), K.WoodDark);
				K.Box(t, "Snow", new Vector3(0f, 0.81f, 0f), new Vector3(1.7f, 0.06f, 0.7f), K.Snow, default, false);
			}

			Transform flag = WorldAtlasKit.Group(r, "Flagpole", new Vector3(8f, 0f, 6f)).transform;
			S.Ground(flag, 0f);
			K.Cyl(flag, "Pole", new Vector3(0f, 4.5f, 0f), 0.12f, 9f, K.Metal);
			K.Box(flag, "Flag", new Vector3(0.6f, 8.2f, 0f), new Vector3(1.2f, 0.7f, 0.02f), K.PaintRed, new Vector3(0f, 10f, -8f), false);
			S.Car(r, "ParkedCar", 16f, -24f, 95f, K.PaintBlue);
		}

		private void FireTower(Transform r)
		{
			Transform tower = S.Tower(r, "Lookout", 0f, 0f, 0f, 15f, 4f, 5.2f, true, K.WoodDark);
			K.Container(tower, new Vector3(-1.6f, 15.2f, -1.6f), 45f, 1);
			K.Place(K.Bedroll, tower, new Vector3(-0.6f, 15.22f, 1.2f), 0f);
			K.Box(tower, "MapTable", new Vector3(0f, 16f, 0f), new Vector3(1.2f, 0.06f, 1.2f), K.WoodLight);
			K.Box(tower, "MapTable_Leg", new Vector3(0f, 15.6f, 0f), new Vector3(0.12f, 0.8f, 0.12f), K.WoodDark);
			S.House(r, "Outhouse", 7f, -6f, 200f, new HouseOpts { W = 1.4f, D = 1.4f, WallH = 2.1f, RoofH = 0.7f, Wall = K.WoodLight, Chimney = false, NoWindows = true, Containers = 0 });
		}

		private void Dam(Transform r)
		{
			if (!F.NearestOnPath("river_goose", new Vector2(r.position.x, r.position.z), out int idx, out _)) return;
			SampledPath river = F.Paths["river_goose"];
			Vector2 t = river.T[idx];
			Vector3 at = new Vector3(river.P[idx].x, 0f, river.P[idx].y);
			float bed = Mathf.Min(river.H[idx], S.GroundWorld(at));
			r.position = new Vector3(at.x, bed, at.z);
			r.rotation = Quaternion.Euler(0f, Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg, 0f);

			// The crest must clear the actual ground on the axis, otherwise the wall ends up buried.
			float level = F.LakeLevels["gooselake"];
			float axisGround = Mathf.Max(S.GroundWorld(at), S.GroundWorld(r.TransformPoint(new Vector3(0f, 0f, 6f))));
			float top = Mathf.Max(level + 3.5f, axisGround + 5f) - bed;
			float bottom = -4f;
			float extR = Extent(r, 1f, top), extL = Extent(r, -1f, top);
			float len = extL + extR;
			float cx = (extR - extL) * 0.5f;

			Transform dam = WorldAtlasKit.Group(r, "DamWall", Vector3.zero).transform;
			K.Box(dam, "Wall", new Vector3(cx, (top + bottom) * 0.5f, 0f), new Vector3(len, top - bottom, 7f), K.Concrete);
			K.Box(dam, "Buttress", new Vector3(cx, bottom + (top - bottom) * 0.3f, 6f), new Vector3(len, (top - bottom) * 0.6f, 6f), K.Concrete);
			K.Box(dam, "Crest_Snow", new Vector3(cx, top + 0.05f, 0f), new Vector3(len, 0.1f, 6.6f), K.Snow, default, false);
			K.Box(dam, "Rail_Up", new Vector3(cx, top + 0.55f, -3.3f), new Vector3(len, 0.08f, 0.08f), K.Metal, default, false);
			K.Box(dam, "Rail_Down", new Vector3(cx, top + 0.55f, 3.3f), new Vector3(len, 0.08f, 0.08f), K.Metal);
			K.Box(dam, "Parapet_Up", new Vector3(cx, top + 0.25f, -3.4f), new Vector3(len, 0.5f, 0.2f), K.Concrete);

			for (int i = 0; i < 5; i++)
			{
				float x = -10f + i * 5f;
				K.Box(dam, "GatePier", new Vector3(x, top + 2.2f, 0f), new Vector3(1.4f, 4.4f, 5f), K.Concrete);
				if (i < 4)
				{
					K.Box(dam, "Gate", new Vector3(x + 2.5f, top - 1.2f, 3.6f), new Vector3(3.4f, 3.2f, 0.3f), K.Rust);
					K.Box(dam, "Hoist", new Vector3(x + 2.5f, top + 3.9f, 0f), new Vector3(3.6f, 0.9f, 1.2f), K.Rust, default, false);
				}
			}

			K.Box(dam, "GateBridge", new Vector3(0f, top + 4.5f, 0f), new Vector3(22f, 0.4f, 2.6f), K.Concrete);
			K.Span(dam, "FrozenSpill", new Vector3(0f, top - 2.6f, 3.9f), new Vector3(0f, 0.2f, 16f), 19f, 0.8f, K.Ice);

			Transform house = WorldAtlasKit.Group(dam, "ControlHouse", new Vector3(extR - 12f, top, 0f)).transform;
			var opts = new HouseOpts { W = 6f, D = 5.4f, WallH = 2.9f, Wall = K.Concrete, Roof = K.Concrete, FlatRoof = true, Stove = true, Containers = 2, Bed = true };
			BuildHouseAt(house, opts);
		}

		/// <summary>House on a fixed floor (dam crest, decks) rather than the terrain.</summary>
		private void BuildHouseAt(Transform anchor, HouseOpts o)
		{
			Transform tmp = S.House(anchor, "House", 0f, 0f, 0f, o);
			tmp.localPosition = Vector3.zero;
			Transform foundation = tmp.Find("Foundation");
			if (foundation != null)
			{
				foundation.localPosition = new Vector3(0f, -0.15f, 0f);
				foundation.localScale = new Vector3(o.W + 0.25f, 0.3f, o.D + 0.25f);
			}

			foreach (Transform child in tmp.GetComponentsInChildren<Transform>())
			{
				if (child.name.StartsWith("Step")) Object.DestroyImmediate(child.gameObject);
			}
		}

		private float Extent(Transform r, float side, float top)
		{
			for (float d = 6f; d < 170f; d += 2f)
			{
				Vector3 w = r.TransformPoint(new Vector3(side * d, 0f, 0f));
				if (S.GroundWorld(w) - r.position.y > top + 1.5f) return d + 10f;
			}

			return 170f;
		}

		// ------------------------------------------------------------------
		// Kedrovy
		// ------------------------------------------------------------------

		private void Town(Transform r)
		{
			Material[] roofs = { K.RoofTin, K.RoofRed, K.WoodRoof };
			var reserved = new List<Vector2>
			{
				new Vector2(-36f, 24f), new Vector2(150f, 26f), new Vector2(-100f, -25f), new Vector2(42f, -24f),
			};

			S.House(r, "GeneralStore", -36f, 24f, 180f, new HouseOpts
			{
				W = 13f, D = 10f, WallH = 3.8f, Wall = K.PaintYellow, Roof = K.RoofTin, FlatRoof = true,
				Stove = true, Containers = 4, Porch = true
			});
			Transform church = S.House(r, "Church", 150f, 26f, 180f, new HouseOpts
			{
				W = 8.5f, D = 17f, WallH = 5f, RoofH = 4.8f, Wall = K.PaintWhite, Roof = K.RoofTin, Chimney = false, Containers = 1, WindowY = 2.6f
			});
			K.Box(church, "Belfry", new Vector3(0f, 6.5f, 7.2f), new Vector3(3f, 13f, 3f), K.PaintWhite);
			K.PrismPart(church, "Spire_A", new Vector3(0f, 13f, 7.2f), new Vector3(3.4f, 5.5f, 3.4f), K.RoofTin);
			K.PrismPart(church, "Spire_B", new Vector3(0f, 13f, 7.2f), new Vector3(3.4f, 5.5f, 3.4f), K.RoofTin, new Vector3(0f, 90f, 0f));
			K.Box(church, "Cross_V", new Vector3(0f, 19.4f, 7.2f), new Vector3(0.14f, 1.6f, 0.14f), K.Metal, default, false);
			K.Box(church, "Cross_H", new Vector3(0f, 19.7f, 7.2f), new Vector3(0.8f, 0.14f, 0.14f), K.Metal, default, false);
			S.House(r, "School", -100f, -25f, 0f, new HouseOpts
			{
				W = 18f, D = 9f, WallH = 3.4f, RoofH = 2.6f, Wall = K.PaintRed, Roof = K.RoofTin, Stove = true, Containers = 3
			});
			S.House(r, "PostOffice", 42f, -24f, 0f, new HouseOpts
			{
				W = 9f, D = 8f, WallH = 3.2f, Wall = K.Brick, Roof = K.Concrete, FlatRoof = true, Containers = 2, Chimney = false
			});

			int houseIndex = 0;
			for (int side = -1; side <= 1; side += 2)
			{
				for (float x = -150f; x <= 132f; x += 23f)
				{
					float lx = x + S.Rand(-3f, 3f);
					float lz = side * (21f + S.Rand(-1.5f, 2.5f));
					if (side < 0 && lx > -26f && lx < 8f) continue; // side street to the shore
					bool blocked = false;
					foreach (Vector2 res in reserved)
					{
						if (Mathf.Abs(res.x - lx) < 16f && Mathf.Sign(res.y) == side) blocked = true;
					}

					if (blocked) continue;

					var o = new HouseOpts
					{
						W = S.Rand(6.5f, 9f), D = S.Rand(7f, 9.5f), WallH = S.Rand(2.8f, 3.2f), RoofH = S.Rand(2f, 3f),
						Wall = S.Pick(K.HousePaints), Roof = S.Pick(roofs), Porch = S.Rand(0f, 1f) < 0.5f,
						Stove = houseIndex % 3 == 0, Bed = houseIndex % 4 == 1, Containers = S.RandInt(1, 3),
						DoorX = S.Rand(-1f, 1f)
					};
					S.House(r, "House_" + houseIndex, lx, lz, side > 0 ? 180f : 0f, o);

					if (S.Rand(0f, 1f) < 0.45f)
					{
						float fz = side * 11f;
						S.Fence(r, new Vector3(lx - 9f, 0f, fz), new Vector3(lx - 1.5f, 0f, fz), K.PaintWhite);
						S.Fence(r, new Vector3(lx + 1.5f, 0f, fz), new Vector3(lx + 9f, 0f, fz), K.PaintWhite);
					}

					if (S.Rand(0f, 1f) < 0.35f)
					{
						S.Shelter(r, "Woodshed_" + houseIndex, lx + side * 1f + 7f, lz + side * 9f, side > 0 ? 180f : 0f, 2.6f, 2f, 2.1f, K.RoofTin, true);
					}

					houseIndex++;
				}
			}

			// Station next to the railway.
			if (F.NearestOnPath("rail_main", new Vector2(r.position.x - 55f, r.position.z + 60f), out int ri, out _))
			{
				SampledPath rail = F.Paths["rail_main"];
				Vector2 t = rail.T[ri];
				Vector2 n = new Vector2(t.y, -t.x);
				Vector2 toTown = new Vector2(r.position.x, r.position.z) - rail.P[ri];
				if (Vector2.Dot(n, toTown) < 0f) n = -n;
				Vector2 sp = rail.P[ri] + n * 11f;
				Vector3 local = r.InverseTransformPoint(new Vector3(sp.x, 0f, sp.y));
				float yaw = Mathf.Atan2(-n.x, -n.y) * Mathf.Rad2Deg - r.eulerAngles.y;
				S.House(r, "Station", local.x, local.z, yaw, new HouseOpts { W = 12f, D = 7f, WallH = 3.3f, RoofH = 2.4f, Wall = K.PaintBlue, Roof = K.RoofTin, Stove = true, Containers = 2 });
				Vector2 pp = rail.P[ri] + n * 4.4f;
				Vector3 pl = r.InverseTransformPoint(new Vector3(pp.x, 0f, pp.y));
				Transform plat = WorldAtlasKit.Group(r, "Platform", new Vector3(pl.x, rail.H[ri] - r.position.y, pl.z), Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg - r.eulerAngles.y).transform;
				K.Box(plat, "Platform", new Vector3(0f, -0.4f, 0f), new Vector3(3.6f, 2.5f, 30f), K.Concrete);
			}

			// Street furniture.
			for (float x = -140f; x <= 140f; x += 32f)
			{
				Transform lamp = WorldAtlasKit.Group(r, "StreetLamp", new Vector3(x, 0f, 6.5f)).transform;
				S.Ground(lamp, 0f);
				K.Cyl(lamp, "Post", new Vector3(0f, 3f, 0f), 0.16f, 6f, K.Metal);
				K.Box(lamp, "Arm", new Vector3(0f, 5.9f, -0.7f), new Vector3(0.08f, 0.08f, 1.4f), K.Metal, default, false);
				K.Box(lamp, "Head", new Vector3(0f, 5.8f, -1.35f), new Vector3(0.35f, 0.18f, 0.6f), K.Metal, default, false);
			}

			S.Car(r, "Car_A", -60f, 5f, 92f, K.PaintRed);
			S.Car(r, "Car_B", 18f, -6f, -85f, K.PaintGreen);
			S.Car(r, "Car_C", 96f, 4.5f, 88f, K.PaintWhite);
			S.Car(r, "Truck", -122f, -6f, 270f, K.PaintBlue, true);

			Transform tank = S.Tower(r, "WaterTower", 64f, 52f, 0f, 9f, 4f, 0f, false, K.Metal);
			K.Cyl(tank, "Tank", new Vector3(0f, 11.5f, 0f), 6f, 5f, K.PaintGrey);
			K.Ball(tank, "Tank_Top", new Vector3(0f, 14f, 0f), new Vector3(6f, 1.6f, 6f), K.Snow);

			Transform stop = S.Shelter(r, "BusStop", -8f, -9f, 0f, 3.5f, 1.6f, 2.4f, K.RoofTin, false);
			K.Box(stop, "Bench", new Vector3(0f, 0.45f, -0.3f), new Vector3(2.8f, 0.08f, 0.4f), K.WoodLight);
		}

		private void GasStation(Transform r)
		{
			Transform c = WorldAtlasKit.Group(r, "Canopy", Vector3.zero).transform;
			S.Ground(c, 0f);
			foreach (Vector2 p in new[] { new Vector2(-4f, -3f), new Vector2(4f, -3f), new Vector2(-4f, 3f), new Vector2(4f, 3f) })
			{
				K.Box(c, "Post", new Vector3(p.x, 2.3f, p.y), new Vector3(0.3f, 4.6f, 0.3f), K.PaintWhite);
			}

			K.Box(c, "Slab", new Vector3(0f, 4.75f, 0f), new Vector3(11f, 0.4f, 9f), K.PaintRed);
			K.Box(c, "Slab_Snow", new Vector3(0f, 5.0f, 0f), new Vector3(10.8f, 0.1f, 8.8f), K.Snow, default, false);
			K.Box(c, "Island", new Vector3(0f, 0.12f, 0f), new Vector3(5f, 0.24f, 1.4f), K.Concrete);
			K.Box(c, "Pump_A", new Vector3(-1.5f, 0.95f, 0f), new Vector3(0.8f, 1.5f, 0.5f), K.PaintWhite);
			K.Box(c, "Pump_B", new Vector3(1.5f, 0.95f, 0f), new Vector3(0.8f, 1.5f, 0.5f), K.PaintWhite);

			S.House(r, "Shop", 0f, -13f, 0f, new HouseOpts { W = 9f, D = 6.5f, WallH = 3.2f, Wall = K.PaintWhite, Roof = K.Concrete, FlatRoof = true, Chimney = false, Containers = 3, Stove = true });
			Transform sign = WorldAtlasKit.Group(r, "Sign", new Vector3(9f, 0f, 6f)).transform;
			S.Ground(sign, 0f);
			K.Cyl(sign, "Post", new Vector3(0f, 3.5f, 0f), 0.3f, 7f, K.Metal);
			K.Box(sign, "Board", new Vector3(0f, 7.2f, 0f), new Vector3(2.6f, 1.6f, 0.3f), K.PaintRed);
			S.Car(r, "Car", 2.5f, 3.2f, 85f, K.PaintYellow);
			for (int i = 0; i < 4; i++)
			{
				Transform tire = WorldAtlasKit.Group(r, "Tire", new Vector3(-6.5f, 0f, -9f)).transform;
				S.Ground(tire, 0.15f + i * 0.28f);
				K.Cyl(tire, "Tire", Vector3.zero, 0.75f, 0.27f, K.Coal);
			}
		}

		// ------------------------------------------------------------------
		// Coal Cut
		// ------------------------------------------------------------------

		private void MineYard(Transform r)
		{
			Transform head = S.Tower(r, "Headframe", 0f, 0f, 0f, 24f, 6f, 0f, false, K.Rust);
			K.Cyl(head, "Sheave_A", new Vector3(-1.2f, 24.8f, 0f), 3f, 0.25f, K.Metal, new Vector3(0f, 0f, 90f), false);
			K.Cyl(head, "Sheave_B", new Vector3(1.2f, 24.8f, 0f), 3f, 0.25f, K.Metal, new Vector3(0f, 0f, 90f), false);
			K.Box(head, "Platform", new Vector3(0f, 24f, 0f), new Vector3(6.4f, 0.3f, 6.4f), K.Metal);
			K.Span(head, "BackLeg_A", new Vector3(-3f, 23f, -3f), new Vector3(-3f, -0.5f, -16f), 0.5f, 0.5f, K.Rust);
			K.Span(head, "BackLeg_B", new Vector3(3f, 23f, -3f), new Vector3(3f, -0.5f, -16f), 0.5f, 0.5f, K.Rust);
			K.Box(head, "Cage", new Vector3(0f, 1.6f, 0f), new Vector3(2.2f, 3.2f, 2.2f), K.Metal);

			S.House(r, "HoistHouse", 0f, -26f, 0f, new HouseOpts { W = 12f, D = 13f, WallH = 6f, RoofH = 2.4f, Wall = K.Brick, Roof = K.RoofTin, DoubleDoor = true, Containers = 2, WindowY = 4f });
			S.House(r, "Office", -27f, 8f, 90f, new HouseOpts { W = 9f, D = 7f, WallH = 3f, RoofH = 2.2f, Wall = K.PaintGrey, Roof = K.RoofRed, Stove = true, Containers = 3 });
			S.House(r, "Barracks", -27f, -20f, 90f, new HouseOpts { W = 6f, D = 18f, WallH = 2.8f, RoofH = 2f, Wall = K.WoodLight, Roof = K.RoofTin, Stove = true, Bed = true, Containers = 3 });

			Transform bunker = S.Tower(r, "Bunker", 26f, 12f, 0f, 6f, 7f, 0f, false, K.Rust);
			K.Box(bunker, "Hopper", new Vector3(0f, 8.5f, 0f), new Vector3(8f, 5f, 8f), K.Rust);
			K.Box(bunker, "Hopper_Snow", new Vector3(0f, 11.05f, 0f), new Vector3(7.8f, 0.12f, 7.8f), K.Snow, default, false);
			Vector3 belt0 = new Vector3(0f, 10.5f, -4f);
			Vector3 belt1 = new Vector3(0f, 1f, -40f);
			K.Span(bunker, "Conveyor", belt0, belt1, 1.6f, 0.5f, K.Metal);
			for (int i = 1; i < 6; i++)
			{
				Vector3 p = Vector3.Lerp(belt0, belt1, i / 6f);
				K.Box(bunker, "Conveyor_Leg", new Vector3(p.x, p.y * 0.5f - 0.2f, p.z), new Vector3(0.3f, p.y + 0.4f, 0.3f), K.Rust);
			}

			for (int i = 0; i < 3; i++)
			{
				Transform heap = WorldAtlasKit.Group(r, "CoalHeap", new Vector3(32f + i * 9f, 0f, -14f - i * 7f)).transform;
				S.Ground(heap, -1.2f);
				K.Ball(heap, "Heap", Vector3.zero, new Vector3(S.Rand(9f, 13f), S.Rand(4f, 6f), S.Rand(8f, 11f)), K.Coal);
			}

			for (int i = 0; i < 3; i++)
			{
				Transform cart = WorldAtlasKit.Group(r, "OreCart", new Vector3(8f + i * 2.4f, 0f, 4f), 90f).transform;
				S.Ground(cart, 0f);
				K.Box(cart, "Tub", new Vector3(0f, 0.8f, 0f), new Vector3(1.1f, 0.9f, 1.8f), K.Rust);
				K.Box(cart, "Coal", new Vector3(0f, 1.25f, 0f), new Vector3(1f, 0.2f, 1.7f), K.Coal, default, false);
			}
		}

		private void Quarry(Transform r, PoiSpec poi)
		{
			float rim = F.QuarryRim;
			float angle = 225f * Mathf.Deg2Rad;
			Vector2 dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
			Vector2 c = F.PoiPos(poi);

			for (int k = 0; k < 4; k++)
			{
				float rt = 150f - 30f * k + 3f;
				float rb = 150f - 30f * k - 13f;
				Vector2 a2 = c + dir * rt;
				Vector2 b2 = c + dir * rb;
				Vector3 a = r.InverseTransformPoint(new Vector3(a2.x, rim - 9f * k - 0.35f, a2.y));
				Vector3 b = r.InverseTransformPoint(new Vector3(b2.x, rim - 9f * (k + 1) - 0.35f, b2.y));
				K.Span(r, "HaulRamp_" + k, a, b, 6f, 0.8f, K.RockMat);
			}

			Transform ex = WorldAtlasKit.Group(r, "Excavator", new Vector3(-10f, 0f, 14f), 40f).transform;
			S.Ground(ex, 0f);
			K.Box(ex, "Track_L", new Vector3(-1.6f, 0.5f, 0f), new Vector3(0.9f, 1f, 5f), K.Coal);
			K.Box(ex, "Track_R", new Vector3(1.6f, 0.5f, 0f), new Vector3(0.9f, 1f, 5f), K.Coal);
			K.Box(ex, "Body", new Vector3(0f, 1.8f, -0.5f), new Vector3(3.4f, 1.6f, 4f), K.PaintYellow);
			K.Box(ex, "Cab", new Vector3(-0.9f, 3.3f, 1f), new Vector3(1.4f, 1.6f, 1.6f), K.PaintYellow);
			K.Span(ex, "Boom", new Vector3(0.6f, 2.5f, 1.5f), new Vector3(0.6f, 6f, 6f), 0.6f, 0.7f, K.PaintYellow);
			K.Span(ex, "Arm", new Vector3(0.6f, 6f, 6f), new Vector3(0.6f, 1f, 8.5f), 0.5f, 0.5f, K.PaintYellow);
			K.Box(ex, "Bucket", new Vector3(0.6f, 0.7f, 8.8f), new Vector3(1.6f, 1.2f, 1.1f), K.Rust);

			S.RockCluster(r, new Vector3(12f, 0f, -8f), 6, 8f, 2f, 4.5f);
			S.Car(r, "DumpTruck", 20f, 22f, 160f, K.PaintYellow, true);

			// Site hut on the rim, next to the top of the ramps.
			Vector2 hut = c + dir * 172f + new Vector2(dir.y, -dir.x) * 14f;
			Vector3 hl = r.InverseTransformPoint(new Vector3(hut.x, 0f, hut.y));
			S.House(r, "SiteHut", hl.x, hl.z, Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg, new HouseOpts
			{
				W = 4.4f, D = 5.4f, WallH = 2.6f, RoofH = 1.4f, Wall = K.PaintGrey, Roof = K.RoofTin, Stove = true, Containers = 2
			});
		}

		// ------------------------------------------------------------------
		// Frozen Shore
		// ------------------------------------------------------------------

		private void FishingVillage(Transform r)
		{
			float[] xs = { -42f, -21f, 0f, 21f, 42f };
			for (int i = 0; i < xs.Length; i++)
			{
				S.House(r, "FisherHouse_" + i, xs[i] + S.Rand(-2f, 2f), -14f + S.Rand(-3f, 3f), S.Rand(-6f, 6f), new HouseOpts
				{
					W = S.Rand(6f, 7.5f), D = S.Rand(7f, 8f), WallH = 2.8f, RoofH = 2.6f, Wall = K.HousePaints[(i * 3) % K.HousePaints.Length],
					Roof = i % 2 == 0 ? K.RoofTin : K.WoodRoof, Porch = i % 2 == 1, Stove = i == 1 || i == 3, Bed = i == 1, Containers = 1 + i % 2
				});
			}

			S.House(r, "Smokehouse", -60f, -6f, 90f, new HouseOpts { W = 3f, D = 3f, WallH = 2.2f, RoofH = 1.3f, Wall = K.WoodDark, NoWindows = true, Containers = 1 });

			for (int i = 0; i < 3; i++)
			{
				Transform rack = WorldAtlasKit.Group(r, "NetRack", new Vector3(-30f + i * 24f, 0f, 3f), S.Rand(-10f, 10f)).transform;
				S.Ground(rack, 0f);
				K.Box(rack, "Post_A", new Vector3(-2.2f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f), K.WoodDark);
				K.Box(rack, "Post_B", new Vector3(2.2f, 1.1f, 0f), new Vector3(0.12f, 2.2f, 0.12f), K.WoodDark);
				K.Box(rack, "Net", new Vector3(0f, 1.4f, 0f), new Vector3(4.2f, 1.4f, 0.03f), K.Canvas, default, false);
			}

			float shore = FindWater(r, 0f, 1f, 160f);
			if (shore > 0f)
			{
				float deck = D.SeaLevel + 1.4f;
				float[] piers = { -26f, 8f, 36f };
				for (int i = 0; i < piers.Length; i++)
				{
					float s = FindWater(r, piers[i], 1f, 160f);
					if (s < 0f) s = shore;
					S.Pier(r, "Pier_" + i, new Vector3(piers[i], 0f, s - 5f), 0f, 32f, 2.4f, deck);
					S.Boat(r, "Boat_" + i, piers[i] + 4f, s + 14f + i * 3f, S.Rand(-20f, 20f), S.Rand(6f, 9f), K.HousePaints[(i + 2) % K.HousePaints.Length], i != 1);
				}
			}

			S.Boat(r, "Boat_OnBlocks", -6f, 6f, 70f, 6f, K.PaintBlue, false);
			for (int i = 0; i < 6; i++)
			{
				Transform barrel = WorldAtlasKit.Group(r, "Barrel", new Vector3(14f + (i % 3) * 0.8f, 0f, -2f + (i / 3) * 0.8f)).transform;
				S.Ground(barrel, 0f);
				K.Cyl(barrel, "Barrel", new Vector3(0f, 0.45f, 0f), 0.62f, 0.9f, i % 2 == 0 ? K.Rust : K.PaintBlue);
			}
		}

		private void Lighthouse(Transform r)
		{
			Transform t = WorldAtlasKit.Group(r, "Tower", Vector3.zero).transform;
			S.Ground(t, -0.5f);
			K.Cyl(t, "Base", new Vector3(0f, 0.6f, 0f), 6f, 1.2f, K.Concrete);
			K.Cyl(t, "Shaft", new Vector3(0f, 9f, 0f), 4.6f, 16f, K.PaintWhite);
			K.Cyl(t, "Band", new Vector3(0f, 11.5f, 0f), 4.66f, 1.8f, K.PaintRed, default, false);
			K.Cyl(t, "Band_Low", new Vector3(0f, 5f, 0f), 4.66f, 1.8f, K.PaintRed, default, false);
			K.Cyl(t, "Gallery", new Vector3(0f, 17.2f, 0f), 6f, 0.3f, K.Metal);
			K.Cyl(t, "Lantern", new Vector3(0f, 18.5f, 0f), 3.1f, 2.4f, K.Glow, default, false);
			K.Cyl(t, "Cap", new Vector3(0f, 19.9f, 0f), 3.6f, 0.5f, K.Metal);
			K.Ball(t, "Dome", new Vector3(0f, 20.2f, 0f), new Vector3(2.6f, 1.6f, 2.6f), K.Metal);
			K.Box(t, "Door", new Vector3(0f, 2.3f, 2.28f), new Vector3(1.1f, 2.1f, 0.1f), K.PaintRed, default, false);

			S.House(r, "KeeperHouse", 0f, -13f, 0f, new HouseOpts
			{
				W = 7f, D = 8f, WallH = 2.9f, RoofH = 2.6f, Wall = K.PaintWhite, Roof = K.RoofRed, Foundation = K.RockMat,
				Porch = true, Stove = true, Bed = true, Containers = 3
			});
			S.House(r, "Shed", 9f, -15f, -90f, new HouseOpts { W = 3f, D = 3.6f, WallH = 2.3f, RoofH = 1.2f, Wall = K.PaintWhite, Roof = K.RoofRed, NoWindows = true, Chimney = false, Containers = 1 });
			S.RockCluster(r, new Vector3(0f, 0f, 14f), 7, 9f, 2f, 5f);
		}

		private void Cannery(Transform r)
		{
			S.House(r, "Warehouse", 0f, -8f, 0f, new HouseOpts
			{
				W = 30f, D = 18f, WallH = 7f, RoofH = 3.5f, Wall = K.PaintGrey, Roof = K.RoofTin, DoubleDoor = true,
				Chimney = false, Containers = 4, Stove = true, WindowY = 5f
			});
			S.House(r, "Office", 23f, -10f, -90f, new HouseOpts { W = 7f, D = 8f, WallH = 3f, Wall = K.Brick, Roof = K.Concrete, FlatRoof = true, Stove = true, Bed = true, Containers = 2 });

			Transform stack = WorldAtlasKit.Group(r, "Smokestack", new Vector3(-20f, 0f, -21f)).transform;
			S.Ground(stack, -0.5f);
			K.Cyl(stack, "Stack", new Vector3(0f, 11f, 0f), 2.3f, 22f, K.Brick);
			K.Cyl(stack, "Stack_Top", new Vector3(0f, 22.1f, 0f), 2.6f, 0.4f, K.Concrete);

			for (int i = 0; i < 2; i++)
			{
				Transform tank = WorldAtlasKit.Group(r, "Tank", new Vector3(-24f + i * 6f, 0f, 9f)).transform;
				S.Ground(tank, -0.3f);
				K.Cyl(tank, "Tank", new Vector3(0f, 2.6f, 0f), 4.2f, 5.2f, K.Rust);
				K.Cyl(tank, "Tank_Snow", new Vector3(0f, 5.25f, 0f), 4.1f, 0.12f, K.Snow, default, false);
			}

			for (int i = 0; i < 12; i++)
			{
				Transform crate = WorldAtlasKit.Group(r, "CrateStack", new Vector3(8f + (i % 4) * 1.3f, 0f, 6f + (i / 4) * 1.3f)).transform;
				S.Ground(crate, 0f);
				int h = 1 + (i * 7) % 3;
				for (int j = 0; j < h; j++) K.Box(crate, "Crate", new Vector3(0f, 0.6f + j * 1.2f, 0f), new Vector3(1.2f, 1.2f, 1.2f), K.WoodLight, new Vector3(0f, (i * 13 + j * 29) % 20 - 10, 0f));
			}

			float shore = FindWater(r, 0f, 1f, 170f);
			if (shore > 0f)
			{
				S.Pier(r, "CargoPier", new Vector3(0f, 0f, shore - 6f), 0f, 44f, 6f, D.SeaLevel + 1.6f);
				S.Boat(r, "Seiner", 9f, shore + 26f, 10f, 13f, K.PaintRed, true);
			}
		}

		private void Shipwreck(Transform r)
		{
			Transform hull = S.Boat(r, "Trawler", 0f, 0f, 0f, 26f, K.Rust, true);
			hull.localRotation *= Quaternion.Euler(6f, 0f, 8f);
			hull.localPosition += Vector3.down * 1.2f;
			K.Container(hull, new Vector3(0f, 4.2f, -9f), 0f, 0);
			K.Container(hull, new Vector3(1.5f, 4.2f, 2f), 90f, 2);

			for (int i = 0; i < 18; i++)
			{
				float a = S.Rand(0f, Mathf.PI * 2f);
				float d = S.Rand(13f, 26f);
				Transform block = WorldAtlasKit.Group(r, "PressureIce", new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d * 1.4f)).transform;
				S.Ground(block, 0.1f);
				K.Box(block, "Slab", Vector3.zero, new Vector3(S.Rand(1.5f, 4f), S.Rand(0.4f, 1.2f), S.Rand(2f, 5f)), i % 3 == 0 ? K.Ice : K.Snow,
					new Vector3(S.Rand(-35f, 35f), S.Rand(0f, 180f), S.Rand(-35f, 35f)));
			}

			for (int i = 0; i < 4; i++)
			{
				Transform barrel = WorldAtlasKit.Group(r, "Barrel", new Vector3(S.Rand(-12f, 12f), 0f, S.Rand(-18f, 18f))).transform;
				S.Ground(barrel, 0.3f);
				K.Cyl(barrel, "Barrel", Vector3.zero, 0.62f, 0.9f, K.Rust, new Vector3(90f, S.Rand(0f, 180f), 0f));
			}
		}

		// ------------------------------------------------------------------
		// Radio Pass / Deadman's Ridge
		// ------------------------------------------------------------------

		private void RadioStation(Transform r)
		{
			S.House(r, "Station", 0f, 0f, 0f, new HouseOpts
			{
				W = 9f, D = 11f, WallH = 3.2f, Wall = K.Concrete, Roof = K.Concrete, FlatRoof = true, Stove = true, Bed = true, Containers = 4
			});
			Transform mast = S.Tower(r, "Mast", 15f, 4f, 0f, 38f, 2.2f, 0f, false, K.Metal);
			K.Box(mast, "Beacon", new Vector3(0f, 38.6f, 0f), new Vector3(0.5f, 0.6f, 0.5f), K.Glow, default, false);
			for (int i = 0; i < 4; i++)
			{
				float a = i * 90f * Mathf.Deg2Rad + 0.6f;
				Vector3 anchor = new Vector3(Mathf.Cos(a) * 18f, 0f, Mathf.Sin(a) * 18f);
				Transform peg = WorldAtlasKit.Group(mast, "GuyAnchor", anchor).transform;
				S.Ground(peg, 0f);
				K.Beam(mast, "GuyWire", new Vector3(0f, 30f, 0f), peg.localPosition, 0.04f, K.Metal, false);
				K.Box(peg, "Block", new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.6f, 0.8f), K.Concrete);
			}

			Transform dish = WorldAtlasKit.Group(r, "Dish", new Vector3(-10f, 0f, 3f), 40f).transform;
			S.Ground(dish, 0f);
			K.Cyl(dish, "Post", new Vector3(0f, 1.3f, 0f), 0.3f, 2.6f, K.Metal);
			K.Ball(dish, "Reflector", new Vector3(0f, 3f, 0.3f), new Vector3(3.4f, 3.4f, 0.9f), K.PaintWhite, new Vector3(-30f, 0f, 0f));

			S.House(r, "Generator", -8f, -11f, 90f, new HouseOpts { W = 3.2f, D = 4.2f, WallH = 2.4f, RoofH = 1f, Wall = K.PaintGrey, Roof = K.RoofTin, NoWindows = true, Chimney = false, Containers = 1 });
			for (int i = 0; i < 2; i++)
			{
				Transform tank = WorldAtlasKit.Group(r, "FuelTank", new Vector3(-15f, 0f, -6f + i * 2.4f)).transform;
				S.Ground(tank, 0.2f);
				K.Beam(tank, "Tank", new Vector3(-2f, 0.8f, 0f), new Vector3(2f, 0.8f, 0f), 1.5f, K.PaintRed);
			}
		}

		private void MountainHut(Transform r)
		{
			S.House(r, "Refuge", 0f, 0f, 0f, new HouseOpts
			{
				W = 5.2f, D = 6.2f, WallH = 2.6f, RoofH = 2.8f, Wall = K.WoodDark, Roof = K.RoofRed, Foundation = K.RockMat,
				Stove = true, Bed = true, Containers = 2
			});
			S.Shelter(r, "Firewood", -4.5f, -2f, 90f, 2.4f, 1.6f, 2f, K.WoodRoof, true);
			Transform cairn = WorldAtlasKit.Group(r, "Cairn", new Vector3(6f, 0f, 6f)).transform;
			S.Ground(cairn, 0f);
			for (int i = 0; i < 5; i++) K.Rock(cairn, new Vector3(0f, 0.25f + i * 0.4f, 0f), 0.9f - i * 0.14f, i * 70f, i);
		}

		private void PlaneCrash(Transform r)
		{
			Transform c = WorldAtlasKit.Group(r, "Wreck", Vector3.zero).transform;
			S.Ground(c, -0.4f);
			K.Beam(c, "Fuselage", new Vector3(-5f, 0.8f, -2f), new Vector3(5f, 2.0f, 2f), 2.4f, K.PaintWhite);
			K.Beam(c, "Stripe", new Vector3(-4.8f, 0.85f, -1.9f), new Vector3(1f, 1.55f, 0.4f), 2.44f, K.PaintRed, false);
			K.Box(c, "Cockpit", new Vector3(5.4f, 2.4f, 2.1f), new Vector3(1.6f, 0.8f, 1.2f), K.Glass, new Vector3(0f, -22f, -8f), false);
			K.Box(c, "Wing_Torn", new Vector3(3f, 0.4f, -9f), new Vector3(9f, 0.25f, 2.2f), K.PaintWhite, new Vector3(5f, 30f, 12f));
			K.Box(c, "Wing_Attached", new Vector3(-1f, 1.6f, 5.5f), new Vector3(8f, 0.25f, 2.2f), K.PaintWhite, new Vector3(0f, -70f, -9f));
			K.Box(c, "TailFin", new Vector3(-7.5f, 2.2f, -4f), new Vector3(0.22f, 2.8f, 2.2f), K.PaintRed, new Vector3(0f, 25f, 18f));
			K.Box(c, "Stabilizer", new Vector3(-7f, 1f, -3f), new Vector3(3.8f, 0.18f, 1.2f), K.PaintWhite, new Vector3(10f, 25f, 5f));
			K.Cyl(c, "Engine", new Vector3(7f, 0.6f, 5f), 1.2f, 1.6f, K.Metal, new Vector3(80f, 40f, 0f));
			K.Box(c, "Prop_A", new Vector3(7.8f, 0.7f, 5.6f), new Vector3(0.18f, 2.2f, 0.08f), K.Metal, new Vector3(0f, 40f, 30f), false);
			for (int i = 0; i < 14; i++)
			{
				Transform piece = WorldAtlasKit.Group(r, "Debris", new Vector3(S.Rand(-18f, 18f), 0f, S.Rand(-14f, 14f))).transform;
				S.Ground(piece, 0.05f);
				K.Box(piece, "Panel", Vector3.zero, new Vector3(S.Rand(0.4f, 1.6f), 0.08f, S.Rand(0.3f, 1.2f)), i % 3 == 0 ? K.PaintRed : K.PaintWhite,
					new Vector3(S.Rand(-25f, 25f), S.Rand(0f, 360f), S.Rand(-25f, 25f)), false);
			}

			K.Container(r, LocalOnGround(r, -3f, 8f), 30f, 0);
			K.Container(r, LocalOnGround(r, 9f, -5f), 110f, 2);
			S.Tent(r, new Vector3(-12f, 0f, 9f), 140f);
			Transform pit = WorldAtlasKit.Group(r, "SurvivorFire", new Vector3(-9f, 0f, 12f)).transform;
			S.Ground(pit, 0f);
			K.Place(K.Campfire, pit, Vector3.zero, 0f);
			for (int i = 0; i < 6; i++)
			{
				float a = i * Mathf.PI / 3f;
				K.Rock(pit, new Vector3(Mathf.Cos(a), -0.05f, Mathf.Sin(a)), 0.3f, i * 50f, i);
			}

			for (int i = 0; i < 5; i++) K.Place(K.DeadTree, r, LocalOnGround(r, S.Rand(-24f, 24f), S.Rand(-24f, 24f)), S.Rand(0f, 360f), S.Rand(0.8f, 1.2f));
		}

		private void WeatherStation(Transform r)
		{
			S.House(r, "Hut", 0f, 0f, 0f, new HouseOpts
			{
				W = 4.6f, D = 5.2f, WallH = 2.6f, RoofH = 1.6f, Wall = K.PaintWhite, Roof = K.RoofRed, Foundation = K.RockMat,
				Stove = true, Bed = true, Containers = 2
			});
			Transform screen = WorldAtlasKit.Group(r, "StevensonScreen", new Vector3(6.5f, 0f, 3f)).transform;
			S.Ground(screen, 0f);
			K.Box(screen, "Box", new Vector3(0f, 1.6f, 0f), new Vector3(0.8f, 0.8f, 0.6f), K.PaintWhite);
			for (int i = 0; i < 4; i++) K.Box(screen, "Leg", new Vector3((i % 2) * 0.6f - 0.3f, 0.6f, (i / 2) * 0.4f - 0.2f), new Vector3(0.06f, 1.2f, 0.06f), K.PaintWhite, default, false);

			Transform mast = WorldAtlasKit.Group(r, "Anemometer", new Vector3(-6f, 0f, 3f)).transform;
			S.Ground(mast, 0f);
			K.Cyl(mast, "Mast", new Vector3(0f, 5f, 0f), 0.16f, 10f, K.Metal);
			K.Box(mast, "Cross", new Vector3(0f, 9.6f, 0f), new Vector3(1.4f, 0.06f, 0.06f), K.Metal, default, false);
			for (int i = 0; i < 3; i++)
			{
				float a = i * 120f * Mathf.Deg2Rad;
				K.Ball(mast, "Cup", new Vector3(Mathf.Cos(a) * 0.45f, 10.1f, Mathf.Sin(a) * 0.45f), Vector3.one * 0.18f, K.Metal, default, false);
			}

			for (int i = 0; i < 3; i++)
			{
				float a = i * 120f * Mathf.Deg2Rad + 0.4f;
				Transform peg = WorldAtlasKit.Group(mast, "Peg", new Vector3(Mathf.Cos(a) * 5f, 0f, Mathf.Sin(a) * 5f)).transform;
				S.Ground(peg, 0f);
				K.Beam(mast, "Guy", new Vector3(0f, 8f, 0f), peg.localPosition, 0.03f, K.Metal, false);
			}
		}

		// ------------------------------------------------------------------
		// DLC gates
		// ------------------------------------------------------------------

		private void CollapsedTunnel(Transform r, PoiSpec poi)
		{
			// Root: on the rails, local +z points into the mountain.
			Transform portal = WorldAtlasKit.Group(r, "Portal", new Vector3(0f, -0.8f, 0f)).transform;
			K.Box(portal, "Side_L", new Vector3(-4.6f, 4.6f, 0f), new Vector3(2f, 10.8f, 3f), K.Concrete);
			K.Box(portal, "Side_R", new Vector3(4.6f, 4.6f, 0f), new Vector3(2f, 10.8f, 3f), K.Concrete);
			K.Box(portal, "Lintel", new Vector3(0f, 10.6f, 0f), new Vector3(11.2f, 2.4f, 3f), K.Concrete);
			K.Box(portal, "Headwall_L", new Vector3(-10f, 7f, 0.8f), new Vector3(9f, 16f, 1.6f), K.Concrete);
			K.Box(portal, "Headwall_R", new Vector3(10f, 7f, 0.8f), new Vector3(9f, 16f, 1.6f), K.Concrete);
			K.Box(portal, "Headwall_Top", new Vector3(0f, 14f, 0.8f), new Vector3(11.2f, 4.4f, 1.6f), K.Concrete);
			K.Box(portal, "Wing_L", new Vector3(-9.5f, 3f, -5f), new Vector3(1.2f, 7f, 9f), K.Concrete, new Vector3(0f, -25f, 0f));
			K.Box(portal, "Wing_R", new Vector3(9.5f, 3f, -5f), new Vector3(1.2f, 7f, 9f), K.Concrete, new Vector3(0f, 25f, 0f));
			K.Box(portal, "Tunnel_L", new Vector3(-4.1f, 4.5f, 12f), new Vector3(1f, 10f, 22f), K.Concrete);
			K.Box(portal, "Tunnel_R", new Vector3(4.1f, 4.5f, 12f), new Vector3(1f, 10f, 22f), K.Concrete);
			K.Box(portal, "Tunnel_Roof", new Vector3(0f, 9.8f, 12f), new Vector3(9.2f, 1f, 22f), K.Concrete);
			K.Box(portal, "Tunnel_Dark", new Vector3(0f, 4.5f, 23f), new Vector3(8f, 10f, 0.5f), K.Coal);
			K.Box(portal, "Snow_Top", new Vector3(0f, 16.3f, 0.6f), new Vector3(29f, 0.4f, 2.2f), K.Snow, default, false);

			Transform blocker = WorldAtlasKit.Group(r, "Blocker", Vector3.zero).transform;
			for (int i = 0; i < 14; i++)
			{
				K.Rock(blocker, new Vector3(S.Rand(-3f, 3f), S.Rand(-0.8f, 3f), S.Rand(3f, 11f)), S.Rand(2.2f, 4.5f), S.Rand(0f, 360f), i);
			}

			for (int i = 0; i < 5; i++)
			{
				K.Box(blocker, "Slab", new Vector3(S.Rand(-2.5f, 2.5f), S.Rand(0f, 2f), S.Rand(2f, 6f)), new Vector3(S.Rand(2f, 4f), 0.6f, S.Rand(1.5f, 3f)), K.Concrete,
					new Vector3(S.Rand(-30f, 30f), S.Rand(0f, 180f), S.Rand(-30f, 30f)));
			}

			for (int i = 0; i < 6; i++)
			{
				K.Box(blocker, "Board", new Vector3(0f, 0.2f + i * 0.55f, 1.3f), new Vector3(7.6f, 0.3f, 0.08f), K.WoodDark, new Vector3(0f, 0f, S.Rand(-6f, 6f)));
			}

			GameObject wall = K.Box(blocker, "InvisibleWall", new Vector3(0f, 5f, 2f), new Vector3(9f, 12f, 1f), null);
			Object.DestroyImmediate(wall.GetComponent<MeshRenderer>());
			Object.DestroyImmediate(wall.GetComponent<MeshFilter>());

			Transform stop = WorldAtlasKit.Group(r, "BufferStop", new Vector3(0f, 0f, -4f)).transform;
			K.Box(stop, "Beam", new Vector3(0f, 0.9f, 0f), new Vector3(2.8f, 0.5f, 0.4f), K.PaintRed);
			K.Box(stop, "Frame", new Vector3(0f, 0.45f, 0.4f), new Vector3(2f, 0.9f, 0.9f), K.Metal);

			Gate(r, poi, blocker.gameObject);
		}

		private void AvalancheGate(Transform r, PoiSpec poi)
		{
			Transform blocker = WorldAtlasKit.Group(r, "Blocker", Vector3.zero).transform;
			for (int i = 0; i < 16; i++)
			{
				Vector3 p = LocalOnGround(r, S.Rand(-22f, 22f), S.Rand(2f, 16f));
				K.Rock(blocker, p + Vector3.down * 0.8f, S.Rand(2.5f, 7f), S.Rand(0f, 360f), i);
			}

			for (int i = 0; i < 9; i++)
			{
				Vector3 p = LocalOnGround(r, S.Rand(-26f, 26f), S.Rand(0f, 18f));
				K.Ball(blocker, "SnowMound", p, new Vector3(S.Rand(8f, 14f), S.Rand(3f, 6f), S.Rand(6f, 10f)), K.Snow, new Vector3(0f, S.Rand(0f, 180f), 0f));
			}

			for (int i = 0; i < 3; i++)
			{
				Vector3 p = LocalOnGround(r, -10f + i * 9f, S.Rand(4f, 10f));
				K.Beam(blocker, "BrokenPole", p, p + new Vector3(S.Rand(-4f, 4f), 2f, S.Rand(3f, 6f)), 0.26f, K.WoodDark);
			}

			Transform truck = S.Car(blocker, "BuriedTruck", -4f, 0f, 160f, K.PaintBlue, true);
			truck.localRotation *= Quaternion.Euler(22f, 0f, 12f);
			truck.localPosition += Vector3.down * 1.4f;

			GameObject wall = K.Box(blocker, "InvisibleWall", LocalOnGround(r, 0f, 9f) + Vector3.up * 8f, new Vector3(70f, 24f, 2f), null);
			Object.DestroyImmediate(wall.GetComponent<MeshRenderer>());
			Object.DestroyImmediate(wall.GetComponent<MeshFilter>());

			Transform sign = WorldAtlasKit.Group(r, "WarningSign", new Vector3(5f, 0f, -8f)).transform;
			S.Ground(sign, 0f);
			K.Box(sign, "Post", new Vector3(0f, 1.2f, 0f), new Vector3(0.12f, 2.4f, 0.12f), K.Metal);
			K.Box(sign, "Plate", new Vector3(0f, 2.2f, 0.08f), new Vector3(1f, 1f, 0.04f), K.PaintYellow, new Vector3(0f, 0f, 45f), false);

			Gate(r, poi, blocker.gameObject);
		}

		private void Gate(Transform r, PoiSpec poi, GameObject blocker)
		{
			var open = new GameObject("OpenState");
			open.transform.SetParent(r, false);
			open.SetActive(false);

			ContentGate gate = r.gameObject.AddComponent<ContentGate>();
			var so = new SerializedObject(gate);
			so.FindProperty("_regionId").stringValue = poi.GateRegionId;
			so.FindProperty("_blocker").objectReferenceValue = blocker;
			so.FindProperty("_openState").objectReferenceValue = open;
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		// ------------------------------------------------------------------
		// Minor
		// ------------------------------------------------------------------

		private void AbandonedCar(Transform r)
		{
			SnapToRoad(r, 60f);
			Material[] paints = { K.PaintRed, K.PaintBlue, K.PaintGreen, K.Rust, K.PaintWhite };
			S.Car(r, "Car", 0f, 0f, 0f, S.Pick(paints));
			if (S.Rand(0f, 1f) < 0.6f) K.Container(r, LocalOnGround(r, 1.6f, -2.8f), 90f, 2);
		}

		private void HuntingBlind(Transform r)
		{
			Transform b = S.Site(r, "Blind", 0f, 0f, 0f, 3f, 3f, out float fb, 0.05f);
			const float h = 3f;
			foreach (Vector2 c in new[] { new Vector2(-1.1f, -1.1f), new Vector2(1.1f, -1.1f), new Vector2(1.1f, 1.1f), new Vector2(-1.1f, 1.1f) })
			{
				K.Box(b, "Leg", new Vector3(c.x, (h + fb) * 0.5f, c.y), new Vector3(0.16f, h - fb, 0.16f), K.WoodDark);
			}

			K.Box(b, "Deck", new Vector3(0f, h, 0f), new Vector3(2.6f, 0.16f, 2.6f), K.WoodDark);
			K.Box(b, "Wall_B", new Vector3(0f, h + 0.55f, -1.25f), new Vector3(2.6f, 1f, 0.1f), K.WoodDark);
			K.Box(b, "Wall_L", new Vector3(-1.25f, h + 0.55f, 0f), new Vector3(0.1f, 1f, 2.6f), K.WoodDark);
			K.Box(b, "Wall_R", new Vector3(1.25f, h + 0.55f, 0f), new Vector3(0.1f, 1f, 2.6f), K.WoodDark);
			K.Box(b, "Roof", new Vector3(0f, h + 2.2f, 0f), new Vector3(3f, 0.12f, 3f), K.WoodRoof, new Vector3(8f, 0f, 0f));
			K.Box(b, "Roof_Snow", new Vector3(0f, h + 2.3f, 0f), new Vector3(2.9f, 0.08f, 2.9f), K.Snow, new Vector3(8f, 0f, 0f), false);
			for (int i = 0; i < 4; i++) K.Box(b, "RoofPost", new Vector3((i % 2) * 2.4f - 1.2f, h + 1.1f, (i / 2) * 2.4f - 1.2f), new Vector3(0.1f, 2.1f, 0.1f), K.WoodDark);
			K.Span(b, "Ladder", new Vector3(0f, fb + 0.8f, 5.0f), new Vector3(0f, h, 1.3f), 0.8f, 0.12f, K.WoodDark);
			K.Container(b, new Vector3(0.6f, h + 0.08f, -0.6f), 0f, 2);
		}

		// ------------------------------------------------------------------
		// Helpers
		// ------------------------------------------------------------------

		private void TitleZone(Transform r, PoiSpec poi)
		{
			var go = new GameObject("TitleZone");
			go.transform.SetParent(r, false);
			BoxCollider box = go.AddComponent<BoxCollider>();
			box.isTrigger = true;
			box.size = new Vector3(poi.TitleZoneSize, 40f, poi.TitleZoneSize);
			box.center = new Vector3(0f, 12f, 0f);
			LocationTitleZone zone = go.AddComponent<LocationTitleZone>();
			var so = new SerializedObject(zone);
			so.FindProperty("_titleKey").stringValue = WorldAtlasBuilder.PoiKey(poi);
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		private Vector3 LocalOnGround(Transform r, float lx, float lz)
		{
			Vector3 w = r.TransformPoint(new Vector3(lx, 0f, lz));
			w.y = S.GroundWorld(w);
			return r.InverseTransformPoint(w);
		}

		/// <summary>Distance along local direction (x, z) from the root to the first ice cell, or -1.</summary>
		private float FindWater(Transform r, float lx, float dirZ, float max)
		{
			for (float d = 0f; d < max; d += 1f)
			{
				Vector3 w = r.TransformPoint(new Vector3(lx, 0f, d * dirZ));
				if (F.IsWaterAt(new Vector2(w.x, w.z))) return d;
			}

			return -1f;
		}

		/// <summary>Moves a roadside prop onto the shoulder of the nearest road, facing along it.</summary>
		private void SnapToRoad(Transform r, float maxDistance)
		{
			Vector2 here = new Vector2(r.position.x, r.position.z);
			SampledPath best = null;
			int bestI = -1;
			float bestD = maxDistance;
			foreach (PathSpec spec in D.Paths)
			{
				if (spec.Kind != PathKind.Road || !F.NearestOnPath(spec.Id, here, out int i, out float d) || d >= bestD) continue;
				best = F.Paths[spec.Id];
				bestI = i;
				bestD = d;
			}

			if (best == null) return;

			// Prefer the nearby stretch where the road lies on the ground and the shoulders are level.
			float bestScore = float.MaxValue;
			int pick = bestI;
			for (int k = Mathf.Max(0, bestI - 60); k <= Mathf.Min(best.Count - 1, bestI + 60); k += 3)
			{
				Vector2 nk = new Vector2(-best.T[k].y, best.T[k].x) * (best.Spec.HalfWidth + 2f);
				float g0 = S.GroundWorld(new Vector3(best.P[k].x, 0f, best.P[k].y));
				float gl = S.GroundWorld(new Vector3(best.P[k].x + nk.x, 0f, best.P[k].y + nk.y));
				float gr = S.GroundWorld(new Vector3(best.P[k].x - nk.x, 0f, best.P[k].y - nk.y));
				float score = Mathf.Abs(best.H[k] - g0) + Mathf.Abs(gl - gr) + Mathf.Abs(k - bestI) * 0.01f;
				if (score < bestScore) { bestScore = score; pick = k; }
			}

			bestI = pick;
			Vector2 t = best.T[bestI];
			Vector2 n = new Vector2(-t.y, t.x);
			if (Vector2.Dot(here - best.P[bestI], n) < 0f) n = -n;
			Vector2 p = best.P[bestI] + n * (best.Spec.HalfWidth * 0.3f);
			float roadH = best.H[bestI];
			r.position = new Vector3(p.x, Mathf.Min(roadH, S.GroundWorld(new Vector3(p.x, 0f, p.y))), p.y);
			float yaw = Mathf.Atan2(t.x, t.y) * Mathf.Rad2Deg + S.Rand(-14f, 14f) + (S.Rand(0f, 1f) < 0.5f ? 180f : 0f);
			r.rotation = Quaternion.Euler(0f, yaw, 0f);
		}

		private void AlignToPath(Transform r, string pathId, PoiSpec poi, float offset, out float height)
		{
			height = r.position.y;
			if (!F.NearestOnPath(pathId, poi.Pos, out int i, out _)) return;
			SampledPath path = F.Paths[pathId];
			Vector2 t = path.T[i];
			Vector2 n = new Vector2(-t.y, t.x);
			if (Vector2.Dot(poi.Pos - path.P[i], n) < 0f) n = -n;
			// local +z = n (towards the POI side), local +x along the track.
			float yaw = Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg;
			Vector2 p = path.P[i] + n * offset;
			height = path.H[i];
			r.position = new Vector3(p.x, height, p.y);
			r.rotation = Quaternion.Euler(0f, yaw, 0f);
		}
	}
}
