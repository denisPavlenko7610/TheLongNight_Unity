using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using D = TLN.Editor.Tools.WorldAtlas.WorldAtlasDesign;

namespace TLN.Editor.Tools.WorldAtlas
{
	/// <summary>Writes the field into terrain tiles: heights, splat layers, trees and ground scatter.</summary>
	internal static class WorldAtlasTerrain
	{
		private const string TreesDir = "Assets/_Project/Prefabs/Environment/Trees/";
		private const string PropsDir = "Assets/_Project/Prefabs/Environment/Props/";

		// Splat layer indices.
		private const int Snow = 0, Rock = 1, Ground = 2, Ice = 3;

		// Prototype indices: 0..4 trees (see RegionSpec.TreeWeights), 5.. scatter.
		private static readonly string[] Prototypes =
		{
			TreesDir + "Pine_1_Dark.prefab", TreesDir + "Pine_3_Dark.prefab",
			TreesDir + "Pine_1_Frost.prefab", TreesDir + "Pine_3_Frost.prefab",
			TreesDir + "DeadTree_Grey.prefab",
			PropsDir + "Detail_Rock_A.prefab", PropsDir + "Detail_Rock_B.prefab", PropsDir + "Detail_Rock_C.prefab",
			PropsDir + "Detail_Stump.prefab", PropsDir + "Detail_Shrub_Dead.prefab",
		};

		public static GameObject Build(WorldAtlasField f, string dataDir, System.Action<string, float> progress, out int treeCount)
		{
			WorldAtlasKit.EnsureFolder(dataDir);
			TerrainLayer[] layers =
			{
				AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Content/World/Streaming/Materials/TL_Streaming_Snow.terrainlayer"),
				AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Content/World/Environment/Terrain/TL_Rock.terrainlayer"),
				AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Content/World/Environment/Terrain/TL_FrozenGround.terrainlayer"),
				AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Project/Content/World/Environment/Terrain/TL_Ice.terrainlayer"),
			};

			var protos = new List<TreePrototype>();
			foreach (string path in Prototypes)
			{
				var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
				if (prefab == null)
				{
					Debug.LogWarning("[WorldAtlas] Missing tree/scatter prefab " + path);
					prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prototypes[0]);
				}

				protos.Add(new TreePrototype { prefab = prefab, bendFactor = 0f });
			}

			List<TreeInstance>[] perTile = Scatter(f, out treeCount);
			Material terrainMat = WorldAtlasKit.TerrainMaterial();

			var root = new GameObject("Atlas_Terrain");
			var tiles = new Terrain[D.TilesX, D.TilesZ];

			for (int tz = 0; tz < D.TilesZ; tz++)
			{
				for (int tx = 0; tx < D.TilesX; tx++)
				{
					progress("Terrain tile " + tx + "," + tz, 0.7f + 0.2f * (tz * D.TilesX + tx) / (D.TilesX * D.TilesZ));
					string path = dataDir + "/TD_" + D.AtlasId + "_" + tx + "_" + tz + ".asset";
					if (AssetDatabase.LoadAssetAtPath<TerrainData>(path) != null) AssetDatabase.DeleteAsset(path);

					var td = new TerrainData();
					td.heightmapResolution = D.TileRes + 1;
					td.alphamapResolution = D.TileRes;
					td.baseMapResolution = 512;
					td.SetDetailResolution(32, 16);
					td.size = new Vector3(D.TileSize, D.MaxHeight, D.TileSize);
					td.terrainLayers = layers;
					td.treePrototypes = protos.ToArray();
					AssetDatabase.CreateAsset(td, path);

					WriteHeights(f, td, tx, tz);
					WriteSplat(f, td, tx, tz);
					td.SetTreeInstances(perTile[tz * D.TilesX + tx].ToArray(), true);

					GameObject go = Terrain.CreateTerrainGameObject(td);
					go.name = "Tile_" + tx + "_" + tz;
					go.transform.SetParent(root.transform, false);
					go.transform.position = new Vector3(tx * D.TileSize, 0f, tz * D.TileSize);
					GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.NavigationStatic);

					Terrain t = go.GetComponent<Terrain>();
					t.materialTemplate = terrainMat;
					t.drawInstanced = true;
					t.heightmapPixelError = 6f;
					t.basemapDistance = 350f;
					t.treeDistance = 700f;
					t.treeBillboardDistance = 160f;
					t.treeCrossFadeLength = 20f;
					t.treeMaximumFullLODCount = 150;
					t.detailObjectDistance = 0f;
					t.groupingID = 7610;
					t.allowAutoConnect = true;
					t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
					tiles[tx, tz] = t;
					EditorUtility.SetDirty(td);
				}
			}

			for (int tz = 0; tz < D.TilesZ; tz++)
			{
				for (int tx = 0; tx < D.TilesX; tx++)
				{
					tiles[tx, tz].SetNeighbors(
						tx > 0 ? tiles[tx - 1, tz] : null,
						tz < D.TilesZ - 1 ? tiles[tx, tz + 1] : null,
						tx < D.TilesX - 1 ? tiles[tx + 1, tz] : null,
						tz > 0 ? tiles[tx, tz - 1] : null);
				}
			}

			return root;
		}

		private static void WriteHeights(WorldAtlasField f, TerrainData td, int tx, int tz)
		{
			int n = D.TileRes + 1;
			var h = new float[n, n];
			int ox = tx * D.TileRes, oz = tz * D.TileRes;
			for (int z = 0; z < n; z++)
			{
				int row = (oz + z) * f.NX;
				for (int x = 0; x < n; x++)
				{
					h[z, x] = Mathf.Clamp01(f.Height[row + ox + x] / D.MaxHeight);
				}
			}

			td.SetHeights(0, 0, h);
		}

		private static void WriteSplat(WorldAtlasField f, TerrainData td, int tx, int tz)
		{
			int n = D.TileRes;
			var a = new float[n, n, 4];
			int ox = tx * D.TileRes, oz = tz * D.TileRes;

			for (int z = 0; z < n; z++)
			{
				for (int x = 0; x < n; x++)
				{
					int gx = ox + x, gz = oz + z;
					int i = gz * f.NX + gx;
					float h = f.Height[i];
					float slope = f.SlopeDeg(gx, gz);
					float noise = f.Perlin(gx, gz, 1f / 9f);
					float patch = f.Perlin(gx, gz, 1f / 45f);

					float ice = f.Water[i] != 0 ? 1f : 0f;
					float rock = Mathf.Clamp01((slope - 30f + noise * 8f) / 10f);
					rock = Mathf.Max(rock, Mathf.Clamp01((h - 300f) / 70f) * Mathf.Clamp01((patch - 0.5f) * 4f));

					float road = Mathf.Clamp01(1f - (f.RoadEdge[i] + noise * 0.8f) / 1.6f);
					float trail = Mathf.Clamp01(1f - (f.TrailEdge[i] + noise * 0.6f) / 1.0f) * 0.85f;
					float rail = Mathf.Clamp01(1f - (f.RailEdge[i] + 1.5f) / 2f);
					float ground = Mathf.Max(road, trail);

					RegionSpec region = f.RegionAt(gx, gz);
					float forestFloor = region.TreeDensity * Mathf.Clamp01((f.Perlin(gx, gz, 1f / 30f) - 0.55f) * 3f) * 0.55f;
					ground = Mathf.Max(ground, forestFloor);

					ground = Mathf.Max(ground, PoiDirt(f, gx, gz, noise));

					float r = Mathf.Max(rock, rail);
					float wIce = ice;
					float wRock = r * (1f - wIce);
					float wGround = ground * (1f - wIce) * (1f - wRock * 0.7f);
					float wSnow = Mathf.Max(0f, 1f - wIce - wRock - wGround);
					float sum = wSnow + wRock + wGround + wIce;
					a[z, x, Snow] = wSnow / sum;
					a[z, x, Rock] = wRock / sum;
					a[z, x, Ground] = wGround / sum;
					a[z, x, Ice] = wIce / sum;
				}
			}

			td.SetAlphamaps(0, 0, a);
		}

		private static float PoiDirt(WorldAtlasField f, int x, int z, float noise)
		{
			float best = 0f;
			foreach (PoiSpec poi in D.Pois)
			{
				if (poi.FlatRadius <= 0f) continue;
				float r = poi.FlatRadius * 0.75f;
				Vector2 p = f.PoiPos(poi);
				float dx = x - p.x, dz = z - p.y;
				float d2 = dx * dx + dz * dz;
				if (d2 > r * r) continue;
				float t = 1f - Mathf.Sqrt(d2) / r;
				best = Mathf.Max(best, Mathf.Clamp01(t * 2.2f) * Mathf.Clamp01(noise * 1.6f - 0.15f));
			}

			return best;
		}

		// ------------------------------------------------------------------
		// Scatter
		// ------------------------------------------------------------------

		private static List<TreeInstance>[] Scatter(WorldAtlasField f, out int count)
		{
			var lists = new List<TreeInstance>[D.TilesX * D.TilesZ];
			for (int i = 0; i < lists.Length; i++) lists[i] = new List<TreeInstance>();
			var rng = new System.Random(D.Seed + 99);
			count = 0;

			// Trees
			const float step = 5f;
			for (float z = 3f; z < D.Depth - 3f; z += step)
			{
				for (float x = 3f; x < D.Width - 3f; x += step)
				{
					float px = x + (float)(rng.NextDouble() - 0.5) * step * 0.95f;
					float pz = z + (float)(rng.NextDouble() - 0.5) * step * 0.95f;
					double roll = rng.NextDouble();
					if (!CanPlace(f, px, pz, 3.5f, 1.8f, 5f, true)) continue;

					RegionSpec region = f.RegionAt(px, pz);
					float h = f.Sample(px, pz);
					float cluster = Mathf.Clamp01((f.Perlin(px, pz, 1f / 230f) - 0.24f) * 2.6f);
					float grove = Mathf.Clamp01((f.Perlin(px + 500f, pz, 1f / 60f) - 0.25f) * 2f);
					float alt = Mathf.Clamp01((390f - h) / 90f);
					float density = region.TreeDensity * cluster * (0.5f + grove * 0.5f) * alt;
					density *= ClearingFactor(f, px, pz);
					if (roll > density * 1.25f) continue;

					int proto = PickWeighted(region.TreeWeights, rng);
					if (h > 330f && proto < 2) proto += 2; // frost pines up high
					float scale = 0.95f + (float)rng.NextDouble() * 0.7f;
					Add(lists, px, pz, f, proto, scale, (float)rng.NextDouble() * Mathf.PI * 2f);
					count++;
				}
			}

			// Ground scatter: rocks, stumps, dead shrubs.
			const float sstep = 9f;
			for (float z = 4f; z < D.Depth - 4f; z += sstep)
			{
				for (float x = 4f; x < D.Width - 4f; x += sstep)
				{
					float px = x + (float)(rng.NextDouble() - 0.5) * sstep;
					float pz = z + (float)(rng.NextDouble() - 0.5) * sstep;
					double roll = rng.NextDouble();
					if (!CanPlace(f, px, pz, 2.5f, 1.2f, 4f, false)) continue;

					RegionSpec region = f.RegionAt(px, pz);
					int gx = Mathf.RoundToInt(px), gz = Mathf.RoundToInt(pz);
					float slope = f.SlopeDeg(Mathf.Clamp(gx, 0, f.NX - 1), Mathf.Clamp(gz, 0, f.NZ - 1));
					float rocky = Mathf.Clamp01((slope - 18f) / 20f);
					float chance = region.ScatterDensity * 0.22f + rocky * 0.25f;
					if (roll > chance) continue;

					int proto;
					float scale;
					double kind = rng.NextDouble();
					if (rocky > 0.3f || kind < 0.55)
					{
						proto = 5 + rng.Next(3);
						scale = 0.6f + (float)rng.NextDouble() * (1.2f + rocky * 2.4f);
					}
					else if (kind < 0.8)
					{
						proto = 8;
						scale = 0.8f + (float)rng.NextDouble() * 0.5f;
					}
					else
					{
						proto = 9;
						scale = 0.7f + (float)rng.NextDouble() * 0.6f;
					}

					Add(lists, px, pz, f, proto, scale, (float)rng.NextDouble() * Mathf.PI * 2f);
					count++;
				}
			}

			return lists;
		}

		private static float ClearingFactor(WorldAtlasField f, float x, float z)
		{
			// Thin forest near lakes and the sea, keeps shorelines readable.
			float factor = 1f;
			foreach (LakeSpec lake in D.Lakes)
			{
				float d = Vector2.Distance(new Vector2(x, z), lake.Center) - lake.Radius * 1.1f;
				factor *= Mathf.Clamp01(0.35f + d / 60f);
			}

			return factor;
		}

		private static bool CanPlace(WorldAtlasField f, float x, float z, float roadClear, float trailClear, float railClear, bool tree)
		{
			if (x < 1f || z < 1f || x > D.Width - 1f || z > D.Depth - 1f) return false;
			int gx = Mathf.RoundToInt(x), gz = Mathf.RoundToInt(z);
			int i = gz * f.NX + gx;
			if (f.Water[i] != 0) return false;
			if (f.RoadEdge[i] < roadClear || f.TrailEdge[i] < trailClear || f.RailEdge[i] < railClear) return false;
			if (f.SlopeDeg(gx, gz) > (tree ? 37f : 50f)) return false;
			if (f.Coast[i] > 0.9f) return false;

			foreach (PoiSpec poi in D.Pois)
			{
				float r = PoiClearRadius(poi);
				if ((f.PoiPos(poi) - new Vector2(x, z)).sqrMagnitude < r * r) return false;
			}

			foreach (BridgeSpan b in f.Bridges)
			{
				Vector2 mid = b.Path.P[(b.From + b.To) / 2];
				if ((mid - new Vector2(x, z)).sqrMagnitude < 18f * 18f) return false;
			}

			return true;
		}

		public static float PoiClearRadius(PoiSpec poi)
		{
			switch (poi.Kind)
			{
				case PoiKind.Dam: return 90f;
				case PoiKind.Quarry: return 190f;
				case PoiKind.Signpost: return 4f;
				case PoiKind.AbandonedCar: return 6f;
				case PoiKind.HuntingBlind: return 7f;
				case PoiKind.AvalancheGate: return 40f;
				case PoiKind.CollapsedTunnel: return 26f;
			}

			return poi.FlatRadius > 0f ? poi.FlatRadius + 4f : 30f;
		}

		private static void Add(List<TreeInstance>[] lists, float x, float z, WorldAtlasField f, int proto, float scale, float rotation)
		{
			int tx = Mathf.Clamp((int)(x / D.TileSize), 0, D.TilesX - 1);
			int tz = Mathf.Clamp((int)(z / D.TileSize), 0, D.TilesZ - 1);
			float lx = (x - tx * D.TileSize) / D.TileSize;
			float lz = (z - tz * D.TileSize) / D.TileSize;
			float y = f.Sample(x, z) / D.MaxHeight;
			lists[tz * D.TilesX + tx].Add(new TreeInstance
			{
				position = new Vector3(lx, y, lz),
				prototypeIndex = proto,
				widthScale = scale,
				heightScale = scale * (0.92f + (proto * 0.37f % 0.16f)),
				rotation = rotation,
				color = Color.white,
				lightmapColor = Color.white
			});
		}

		private static int PickWeighted(float[] weights, System.Random rng)
		{
			float sum = 0f;
			foreach (float w in weights) sum += w;
			float roll = (float)rng.NextDouble() * sum;
			for (int i = 0; i < weights.Length; i++)
			{
				roll -= weights[i];
				if (roll <= 0f) return i;
			}

			return 0;
		}
	}
}
