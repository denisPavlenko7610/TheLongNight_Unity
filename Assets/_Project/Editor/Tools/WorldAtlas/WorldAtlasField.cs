using System;
using System.Collections.Generic;
using UnityEngine;
using D = TLN.Editor.Tools.WorldAtlas.WorldAtlasDesign;

namespace TLN.Editor.Tools.WorldAtlas
{
	/// <summary>A design path resampled every metre with a height profile.</summary>
	internal sealed class SampledPath
	{
		public PathSpec Spec;
		public Vector2[] P;
		public Vector2[] T;
		public float[] H;
		/// <summary>Rail only: first/last index that is outside a tunnel.</summary>
		public int StartIndex;
		public int EndIndex;

		public int Count => P.Length;
	}

	internal struct BridgeSpan
	{
		public SampledPath Path;
		public int From;
		public int To;
		public float RiverBed;
	}

	/// <summary>
	/// The whole map as one 1 m heightfield plus the masks the painter and the
	/// scatterer need. Built in a fixed order of design passes.
	/// </summary>
	internal sealed class WorldAtlasField
	{
		public readonly int NX = D.TilesX * D.TileRes + 1;
		public readonly int NZ = D.TilesZ * D.TileRes + 1;

		public float[] Height;
		/// <summary>Distance (m) from the edge of any road/trail surface; negative inside.</summary>
		public float[] RoadEdge;
		public float[] TrailEdge;
		public float[] RailEdge;
		public byte[] Water; // 0 none, 1 lake, 2 river, 3 sea
		public float[] Coast;

		public readonly Dictionary<string, SampledPath> Paths = new Dictionary<string, SampledPath>();
		public readonly Dictionary<string, float> LakeLevels = new Dictionary<string, float>();
		public readonly Dictionary<string, float> PoiGround = new Dictionary<string, float>();
		public readonly Dictionary<string, Vector2> PoiPosOverride = new Dictionary<string, Vector2>();
		public readonly Dictionary<string, float> PoiYawOverride = new Dictionary<string, float>();
		public readonly List<BridgeSpan> Bridges = new List<BridgeSpan>();
		public float QuarryRim;

		private readonly float _ox;
		private readonly float _oz;

		public WorldAtlasField()
		{
			var rng = new System.Random(D.Seed);
			_ox = rng.Next(1000, 9000) + 0.37f;
			_oz = rng.Next(1000, 9000) + 0.71f;
		}

		// ------------------------------------------------------------------
		// Build
		// ------------------------------------------------------------------

		public void Build(Action<string, float> progress)
		{
			int n = NX * NZ;
			Height = new float[n];
			RoadEdge = Fill(n, 999f);
			TrailEdge = Fill(n, 999f);
			RailEdge = Fill(n, 999f);
			Water = new byte[n];
			Coast = new float[n];

			progress("Base relief", 0.05f);
			PassBase();
			progress("Ridges and ravines", 0.15f);
			PassRidges();
			progress("River valleys", 0.25f);
			SamplePaths();
			PassRiverValleys();
			progress("Lakes", 0.35f);
			PassLakes();
			progress("Plateaus", 0.42f);
			PassPlateaus();
			PassQuarry();
			progress("Railway", 0.5f);
			PassRail();
			progress("Roads", 0.58f);
			PassRoads();
			progress("Rivers", 0.66f);
			PassRiverChannels();
			PassLakes(reflattenOnly: true);
			PassSea();
			FindBridges();
			ResolvePoiGround();
		}

		// ------------------------------------------------------------------
		// Noise
		// ------------------------------------------------------------------

		public float Perlin(float x, float z, float freq)
		{
			return Mathf.PerlinNoise(x * freq + _ox, z * freq + _oz);
		}

		public float Fbm(float x, float z, float freq, int octaves)
		{
			float sum = 0f, amp = 1f, norm = 0f;
			for (int i = 0; i < octaves; i++)
			{
				sum += (Mathf.PerlinNoise(x * freq + _ox + i * 31.7f, z * freq + _oz - i * 17.3f) - 0.5f) * 2f * amp;
				norm += amp;
				amp *= 0.5f;
				freq *= 2.03f;
			}

			return sum / norm;
		}

		public float Ridged(float x, float z, float freq, int octaves)
		{
			float sum = 0f, amp = 1f, norm = 0f, weight = 1f;
			for (int i = 0; i < octaves; i++)
			{
				float v = 1f - Mathf.Abs(Mathf.PerlinNoise(x * freq + _oz + i * 13.1f, z * freq + _ox + i * 7.9f) * 2f - 1f);
				v *= v;
				v *= weight;
				weight = Mathf.Clamp01(v * 1.6f);
				sum += v * amp;
				norm += amp;
				amp *= 0.5f;
				freq *= 2.1f;
			}

			return sum / norm;
		}

		private static float Smooth(float a, float b, float x)
		{
			float t = Mathf.Clamp01((x - a) / (b - a));
			return t * t * (3f - 2f * t);
		}

		// ------------------------------------------------------------------
		// Passes
		// ------------------------------------------------------------------

		private void PassBase()
		{
			for (int z = 0; z < NZ; z++)
			{
				for (int x = 0; x < NX; x++)
				{
					float rolling = 48f + Fbm(x, z, 1f / 700f, 5) * 34f + Fbm(x, z, 1f / 160f, 3) * 5f;
					float hillMask = Smooth(0.35f, 0.75f, Perlin(x, z, 1f / 1300f));
					float hills = Ridged(x, z, 1f / 420f, 4) * 48f * (0.35f + hillMask);

					float north = Smooth(1700f, 2430f, z + Fbm(x, z, 1f / 500f, 2) * 120f);
					float edgeW = Smooth(270f, 10f, x + Fbm(x, z, 1f / 400f, 2) * 60f);
					float edgeE = Smooth(D.Width - 270f, D.Width - 10f, x + Fbm(x, z, 1f / 400f, 2) * 60f);
					float edgeN = Smooth(D.Depth - 200f, D.Depth, z);
					float mountainMask = Mathf.Max(north, Mathf.Max(edgeW, Mathf.Max(edgeE, edgeN)));
					float mountains = mountainMask > 0.001f ? mountainMask * (140f + Ridged(x, z, 1f / 360f, 5) * 300f) : 0f;

					float h = rolling + hills + mountains;

					float coast = Smooth(440f, 175f, z + Fbm(x, 0f, 1f / 300f, 3) * 70f);
					Coast[z * NX + x] = coast;
					h = Mathf.Lerp(h, D.SeaLevel - 0.6f, coast);

					Height[z * NX + x] = h;
				}
			}
		}

		private void PassRidges()
		{
			foreach (RidgeSpec ridge in D.Ridges)
			{
				Vector2[] pts = Resample(CatmullRom(ridge.Points), 4f);
				Vector2[] tan = Tangents(pts);
				for (int k = 0; k < pts.Length; k++)
				{
					// Meander the crest so ridges never read as straight walls.
					float along = k * 4f;
					Vector2 n = new Vector2(-tan[k].y, tan[k].x);
					pts[k] += n * Fbm(along, ridge.Height * 13f, 1f / 260f, 3) * ridge.Width * 1.6f;
				}
				float reach = ridge.Width * 2.2f;
				var dist = new Dictionary<int, float>();
				StampDistance(pts, reach, dist, null);

				foreach (KeyValuePair<int, float> pair in dist)
				{
					int i = pair.Key;
					float d = pair.Value;
					int x = i % NX, z = i / NX;
					float w = ridge.Width * (0.7f + Perlin(x, z, 1f / 180f) * 0.7f);
					float profile = Mathf.Exp(-(d * d) / (2f * w * w * 0.45f));

					if (ridge.Height > 0f)
					{
						float jag = 0.75f + Ridged(x, z, 1f / 90f, 3) * 0.6f;
						Height[i] += ridge.Height * profile * jag * (1f - Coast[i] * 0.6f);
					}
					else
					{
						Height[i] += ridge.Height * profile;
					}
				}
			}
		}

		private void SamplePaths()
		{
			foreach (PathSpec spec in D.Paths)
			{
				Vector2[] pts = Resample(CatmullRom(spec.Points), 1f);
				var sp = new SampledPath
				{
					Spec = spec,
					P = pts,
					T = Tangents(pts),
					H = new float[pts.Length],
					StartIndex = 0,
					EndIndex = pts.Length - 1
				};

				Paths[spec.Id] = sp;
			}

			foreach (SampledPath river in RiversOf())
			{
				for (int i = 0; i < river.Count; i++) river.H[i] = SampleRaw(river.P[i]);

				river.H = MovingAverage(river.H, 60);
				float run = float.MaxValue;
				for (int i = 0; i < river.Count; i++)
				{
					run = Mathf.Min(run, river.H[i]);
					river.H[i] = run;
				}

				// Gentle continuous fall so the ice never looks perfectly level.
				for (int i = river.Count - 1; i >= 0; i--)
				{
					float tail = (river.Count - 1 - i) * 0.004f;
					river.H[i] = Mathf.Max(river.H[i], D.SeaLevel + tail);
				}

				river.H = MovingAverage(river.H, 30);
				river.H[river.Count - 1] = D.SeaLevel;
			}
		}

		private void PassRiverValleys()
		{
			foreach (SampledPath river in RiversOf())
			{
				var dist = new Dictionary<int, float>();
				var idx = new Dictionary<int, int>();
				StampDistance(river.P, 260f, dist, idx, 6);

				foreach (KeyValuePair<int, float> pair in dist)
				{
					int i = pair.Key;
					float d = pair.Value;
					int x = i % NX, z = i / NX;
					float rh = river.H[idx[i]];
					float slope = 0.16f + Perlin(x, z, 1f / 120f) * 0.12f;
					float target = rh + 2.0f + Mathf.Max(0f, d - river.Spec.HalfWidth) * slope;
					float fade = Smooth(260f, 180f, d);
					float lowered = Mathf.Min(Height[i], target);
					Height[i] = Mathf.Lerp(Height[i], lowered, fade);
				}
			}
		}

		private void PassLakes(bool reflattenOnly = false)
		{
			foreach (LakeSpec lake in D.Lakes)
			{
				float level;

				if (!reflattenOnly)
				{
					float rimMin = float.MaxValue;
					for (int a = 0; a < 72; a++)
					{
						float ang = a * Mathf.PI * 2f / 72f;
						Vector2 p = lake.Center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * LakeRadius(lake, ang) * 1.05f;
						rimMin = Mathf.Min(rimMin, SampleRaw(p));
					}

					level = rimMin - 0.8f;
					LakeLevels[lake.Id] = level;
				}
				else
				{
					level = LakeLevels[lake.Id];
				}

				float reach = lake.Radius * 1.25f + 60f;
				ForCells(lake.Center, reach, (i, x, z) =>
				{
					Vector2 d = new Vector2(x, z) - lake.Center;
					float ang = Mathf.Atan2(d.y, d.x);
					float r = LakeRadius(lake, ang);
					float dist = d.magnitude;

					if (dist <= r)
					{
						Height[i] = level;
						Water[i] = 1;
					}
					else if (!reflattenOnly && dist < r + 55f)
					{
						float t = Smooth(0f, 55f, dist - r);
						float shore = level + 0.35f + (dist - r) * 0.05f;
						Height[i] = Mathf.Max(level + 0.35f, Mathf.Lerp(shore, Height[i], t));
					}
				});
			}
		}

		public float LakeRadius(LakeSpec lake, float angle)
		{
			float n = Mathf.PerlinNoise(Mathf.Cos(angle) * 1.7f + _ox * 0.01f + lake.Center.x * 0.001f,
				Mathf.Sin(angle) * 1.7f + _oz * 0.01f);
			return lake.Radius * (0.9f + n * 0.2f);
		}

		private void PassPlateaus()
		{
			foreach (PoiSpec poi in D.Pois)
			{
				if (poi.FlatRadius <= 0f || IsWaterAt(poi.Pos)) continue;

				float sum = 0f;
				int count = 0;
				ForCells(poi.Pos, poi.FlatRadius, (i, x, z) =>
				{
					sum += Height[i];
					count++;
				});

				float plateau = count > 0 ? sum / count : SampleRaw(poi.Pos);
				plateau = Mathf.Max(plateau, D.SeaLevel + 1.6f);
				foreach (KeyValuePair<string, float> lake in LakeLevels)
				{
					if (NearLake(poi.Pos, lake.Key)) plateau = Mathf.Max(plateau, lake.Value + 1.2f);
				}

				// Widen the transition where the plateau differs a lot from its surroundings,
				// otherwise a mountainside POI ends up on a sheer-walled pillar.
				float blend = Mathf.Clamp(poi.FlatRadius * 0.6f, 12f, 45f);
				float ringDiff = 0f;
				for (int a = 0; a < 16; a++)
				{
					float ang = a * Mathf.PI / 8f;
					Vector2 q = poi.Pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (poi.FlatRadius + blend);
					ringDiff = Mathf.Max(ringDiff, Mathf.Abs(SampleRaw(q) - plateau));
				}
				blend = Mathf.Clamp(Mathf.Max(blend, ringDiff * 1.4f), 12f, 140f);
				ForCells(poi.Pos, poi.FlatRadius + blend, (i, x, z) =>
				{
					if (Water[i] != 0) return;
					float d = Vector2.Distance(new Vector2(x, z), poi.Pos);
					float t = Smooth(poi.FlatRadius, poi.FlatRadius + blend, d);
					float micro = Fbm(x, z, 1f / 25f, 2) * 0.25f;
					Height[i] = Mathf.Lerp(plateau + micro, Height[i], t);
				});
			}
		}

		private bool NearLake(Vector2 p, string lakeId)
		{
			foreach (LakeSpec lake in D.Lakes)
			{
				if (lake.Id == lakeId) return Vector2.Distance(p, lake.Center) < lake.Radius * 1.4f + 80f;
			}

			return false;
		}

		private void PassQuarry()
		{
			PoiSpec pit = Array.Find(D.Pois, p => p.Kind == PoiKind.Quarry);
			if (pit == null) return;

			const float r = 150f;
			float sum = 0f;
			int count = 0;
			for (int a = 0; a < 48; a++)
			{
				float ang = a * Mathf.PI * 2f / 48f;
				sum += SampleRaw(pit.Pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r);
				count++;
			}

			QuarryRim = sum / count;
			const float ring = 30f, step = 9f;
			ForCells(pit.Pos, r + 30f, (i, x, z) =>
			{
				float d = Vector2.Distance(new Vector2(x, z), pit.Pos);
				if (d > r)
				{
					float t = Smooth(r, r + 30f, d);
					Height[i] = Mathf.Lerp(QuarryRim, Height[i], t);
					return;
				}

				float k = Mathf.Min((r - d) / ring, 4.2f);
				int whole = Mathf.FloorToInt(k);
				float frac = k - whole;
				float drop = step * (whole + Smooth(0f, 0.27f, frac));
				if (whole >= 4) drop = step * 4f + 0.5f;
				Height[i] = QuarryRim - drop + Fbm(x, z, 1f / 12f, 2) * 0.35f;
			});
		}

		private void PassRail()
		{
			foreach (SampledPath rail in PathsOf(PathKind.Rail))
			{
				for (int i = 0; i < rail.Count; i++) rail.H[i] = SampleRaw(rail.P[i]);

				// Follow the valley floor closely: a gentle grade cap is what kept the
				// line 100 m in the air after it left the western mountains.
				float[] h = MovingAverage(rail.H, 90);
				h = MovingAverage(h, 45);
				rail.H = h;
				PinToPlateaus(rail, 0.07f);
				h = rail.H;

				float worstFloat = 0f, worstCut = 0f;
				for (int i = 0; i < rail.Count; i++)
				{
					float g = SampleRaw(rail.P[i]);
					worstFloat = Mathf.Max(worstFloat, h[i] - g);
					worstCut = Mathf.Max(worstCut, g - h[i]);
				}
				UnityEngine.Debug.Log($"[WorldAtlas] Rail profile: max above ground {worstFloat:F1} m, max below ground {worstCut:F1} m");

				// Find tunnel portals: walk inwards from each end until the ground is
				// no longer far above the rails.
				int start = 0;
				while (start < rail.Count / 3 && SampleRaw(rail.P[start]) - h[start] > 7f) start++;
				int end = rail.Count - 1;
				while (end > rail.Count * 2 / 3 && SampleRaw(rail.P[end]) - h[end] > 7f) end--;
				rail.StartIndex = start;
				rail.EndIndex = end;

				ApplyPath(rail, 2.4f, 22f, RailEdge, i => i >= start - 25 && i <= end + 25, maxCut: 45f, maxFill: 25f, sink: 0.55f);
			}
		}

		private void PassRoads()
		{
			foreach (SampledPath road in PathsOf(PathKind.Road)) ProfileAndApply(road, 60, 0.11f, 13f, RoadEdge);
			foreach (SampledPath trail in PathsOf(PathKind.Trail)) ProfileAndApply(trail, 18, 0.45f, 5f, TrailEdge);
		}

		private void ProfileAndApply(SampledPath path, int window, float grade, float blend, float[] edge)
		{
			for (int i = 0; i < path.Count; i++) path.H[i] = SampleRaw(path.P[i]);
			path.H = MovingAverage(path.H, window);
			PinToPlateaus(path, grade);
			for (int i = 0; i < path.Count; i++)
			{
				if (IsWaterAt(path.P[i]) && Water[Index(path.P[i])] != 2)
				{
					path.H[i] = Mathf.Max(path.H[i], SampleRaw(path.P[i]));
				}
			}

			// Past these limits the road simply follows the ground instead of carving canyons.
			ApplyPath(path, path.Spec.HalfWidth, blend, edge, null, maxCut: 14f, maxFill: 9f, sink: 0.05f);
		}

		/// <summary>
		/// Holds a path at the plateau height wherever it crosses a POI's flat area, then limits the
		/// grade around those fixed points so the path ramps onto the plateau instead of trenching it.
		/// </summary>
		private void PinToPlateaus(SampledPath path, float grade)
		{
			var pinned = new bool[path.Count];
			foreach (PoiSpec poi in D.Pois)
			{
				if (poi.FlatRadius <= 0f || poi.Kind == PoiKind.CollapsedTunnel) continue;
				float r = poi.FlatRadius + 4f;
				for (int i = 0; i < path.Count; i++)
				{
					if ((path.P[i] - poi.Pos).sqrMagnitude > r * r) continue;
					pinned[i] = true;
					path.H[i] = SampleRaw(path.P[i]);
				}
			}

			float[] fixedH = (float[])path.H.Clone();
			for (int pass = 0; pass < 3; pass++)
			{
				for (int i = 1; i < path.Count; i++)
					if (!pinned[i]) path.H[i] = Mathf.Clamp(path.H[i], path.H[i - 1] - grade, path.H[i - 1] + grade);
				for (int i = path.Count - 2; i >= 0; i--)
					if (!pinned[i]) path.H[i] = Mathf.Clamp(path.H[i], path.H[i + 1] - grade, path.H[i + 1] + grade);
				for (int i = 0; i < path.Count; i++)
					if (pinned[i]) path.H[i] = fixedH[i];
			}
		}

		private void ApplyPath(SampledPath path, float halfWidth, float blend, float[] edge, Func<int, bool> include,
			float maxCut, float maxFill, float sink)
		{
			var dist = new Dictionary<int, float>();
			var idx = new Dictionary<int, int>();
			StampDistance(path.P, halfWidth + blend, dist, idx);

			foreach (KeyValuePair<int, float> pair in dist)
			{
				int i = pair.Key;
				int k = idx[i];
				if (include != null && !include(k)) continue;
				if (Water[i] == 1 || Water[i] == 3) continue;

				float d = pair.Value;
				float target = path.H[k] - sink;
				float delta = Height[i] - target;
				if (delta > maxCut || delta < -maxFill) continue;

				float e = d - halfWidth;
				edge[i] = Mathf.Min(edge[i], e);

				float t = e <= 0f ? 0f : Smooth(0f, blend, e);
				Height[i] = Mathf.Lerp(target, Height[i], t);
			}
		}

		private void PassRiverChannels()
		{
			foreach (SampledPath river in RiversOf())
			{
				var dist = new Dictionary<int, float>();
				var idx = new Dictionary<int, int>();
				float hw = river.Spec.HalfWidth;
				StampDistance(river.P, hw + 20f, dist, idx);

				foreach (KeyValuePair<int, float> pair in dist)
				{
					int i = pair.Key;
					float d = pair.Value;
					int x = i % NX, z = i / NX;
					float rh = river.H[idx[i]];
					float wobble = Fbm(x, z, 1f / 40f, 2) * 2.2f;
					float edgeD = d - (hw + wobble);

					if (edgeD <= 0f)
					{
						if (Water[i] == 1) continue;
						Height[i] = rh;
						Water[i] = 2;
					}
					else
					{
						float bank = rh + 0.25f + edgeD * 0.55f;
						if (Height[i] > bank) Height[i] = Mathf.Lerp(bank, Height[i], Smooth(4f, 20f, edgeD));
					}
				}
			}
		}

		private void PassSea()
		{
			for (int i = 0; i < Height.Length; i++)
			{
				if (Coast[i] > 0.985f || Height[i] < D.SeaLevel)
				{
					if (Water[i] == 0 && Coast[i] > 0.6f)
					{
						Height[i] = D.SeaLevel - 0.6f;
						Water[i] = 3;
					}
				}
			}
		}

		private void FindBridges()
		{
			foreach (SampledPath path in Paths.Values)
			{
				if (path.Spec.Kind == PathKind.River) continue;

				int from = -1;
				float bed = 0f;
				for (int i = path.StartIndex; i <= path.EndIndex; i++)
				{
					int cell = Index(path.P[i]);
					bool wet = Water[cell] == 2;

					if (wet && from < 0)
					{
						from = i;
						bed = Height[cell];
					}
					else if (!wet && from >= 0)
					{
						Bridges.Add(new BridgeSpan { Path = path, From = Mathf.Max(0, from - 7), To = Mathf.Min(path.Count - 1, i + 6), RiverBed = bed });
						from = -1;
					}
				}
			}
		}

		private void ResolvePoiGround()
		{
			foreach (PoiSpec poi in D.Pois)
			{
				Vector2 pos = poi.Pos;

				if (poi.Kind == PoiKind.CollapsedTunnel && Paths.TryGetValue("rail_main", out SampledPath rail))
				{
					bool west = Vector2.Distance(pos, rail.P[0]) < Vector2.Distance(pos, rail.P[rail.Count - 1]);
					int k = west ? rail.StartIndex : rail.EndIndex;
					pos = rail.P[k];
					PoiPosOverride[poi.Id] = pos;
					Vector2 dir = west ? -rail.T[k] : rail.T[k];
					PoiYawOverride[poi.Id] = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
					PoiGround[poi.Id] = rail.H[k];
					continue;
				}

				PoiGround[poi.Id] = SampleRaw(pos);
			}
		}

		// ------------------------------------------------------------------
		// Queries
		// ------------------------------------------------------------------

		public Vector2 PoiPos(PoiSpec poi) => PoiPosOverride.TryGetValue(poi.Id, out Vector2 p) ? p : poi.Pos;
		public float PoiYaw(PoiSpec poi) => PoiYawOverride.TryGetValue(poi.Id, out float y) ? y : poi.Yaw;

		public int Index(Vector2 p)
		{
			int x = Mathf.Clamp(Mathf.RoundToInt(p.x), 0, NX - 1);
			int z = Mathf.Clamp(Mathf.RoundToInt(p.y), 0, NZ - 1);
			return z * NX + x;
		}

		public bool IsWaterAt(Vector2 p) => Water[Index(p)] != 0;

		public float SampleRaw(Vector2 p) => Sample(p.x, p.y);

		public float Sample(float x, float z)
		{
			x = Mathf.Clamp(x, 0f, NX - 1.001f);
			z = Mathf.Clamp(z, 0f, NZ - 1.001f);
			int x0 = (int)x, z0 = (int)z;
			float fx = x - x0, fz = z - z0;
			float a = Height[z0 * NX + x0], b = Height[z0 * NX + x0 + 1];
			float c = Height[(z0 + 1) * NX + x0], d = Height[(z0 + 1) * NX + x0 + 1];
			return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
		}

		public float SlopeDeg(int x, int z)
		{
			int xl = Mathf.Max(0, x - 1), xr = Mathf.Min(NX - 1, x + 1);
			int zl = Mathf.Max(0, z - 1), zr = Mathf.Min(NZ - 1, z + 1);
			float dx = (Height[z * NX + xr] - Height[z * NX + xl]) / (xr - xl);
			float dz = (Height[zr * NX + x] - Height[zl * NX + x]) / (zr - zl);
			return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
		}

		public RegionSpec RegionAt(float x, float z)
		{
			if (z < 370f + Fbm(x, z, 1f / 400f, 2) * 60f) return D.GetRegion("frozenshore");

			float wx = x + Fbm(x, z, 1f / 600f, 3) * 140f;
			float wz = z + Fbm(z, x, 1f / 600f, 3) * 140f;
			RegionSpec best = null;
			float bestD = float.MaxValue;
			foreach (RegionSpec r in D.Regions)
			{
				if (r.Id == "frozenshore") continue;
				float d = (new Vector2(wx, wz) - r.Center).sqrMagnitude;
				if (d < bestD)
				{
					bestD = d;
					best = r;
				}
			}

			return best;
		}

		public bool NearestOnPath(string pathId, Vector2 p, out int index, out float distance)
		{
			index = -1;
			distance = float.MaxValue;
			if (!Paths.TryGetValue(pathId, out SampledPath path)) return false;
			for (int i = 0; i < path.Count; i += 1)
			{
				float d = (path.P[i] - p).sqrMagnitude;
				if (d < distance)
				{
					distance = d;
					index = i;
				}
			}

			distance = Mathf.Sqrt(distance);
			return true;
		}

		public IEnumerable<SampledPath> PathsOf(PathKind kind)
		{
			foreach (PathSpec spec in D.Paths)
			{
				if (spec.Kind == kind) yield return Paths[spec.Id];
			}
		}

		private IEnumerable<SampledPath> RiversOf() => PathsOf(PathKind.River);

		// ------------------------------------------------------------------
		// Geometry helpers
		// ------------------------------------------------------------------

		private void ForCells(Vector2 center, float radius, Action<int, int, int> action)
		{
			int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - radius));
			int x1 = Mathf.Min(NX - 1, Mathf.CeilToInt(center.x + radius));
			int z0 = Mathf.Max(0, Mathf.FloorToInt(center.y - radius));
			int z1 = Mathf.Min(NZ - 1, Mathf.CeilToInt(center.y + radius));
			float r2 = radius * radius;

			for (int z = z0; z <= z1; z++)
			{
				for (int x = x0; x <= x1; x++)
				{
					float dx = x - center.x, dz = z - center.y;
					if (dx * dx + dz * dz <= r2) action(z * NX + x, x, z);
				}
			}
		}

		private float[] _scratchDist;
		private int[] _scratchIdx;
		private readonly List<int> _touched = new List<int>();

		/// <summary>
		/// Nearest-point distance field around a polyline. Results are written to
		/// dist/idx keyed by cell; step skips points for wide, coarse stamps.
		/// </summary>
		private void StampDistance(Vector2[] pts, float radius, Dictionary<int, float> dist, Dictionary<int, int> idx, int step = 1)
		{
			int n = NX * NZ;
			if (_scratchDist == null)
			{
				_scratchDist = Fill(n, float.MaxValue);
				_scratchIdx = new int[n];
			}

			int r = Mathf.CeilToInt(radius);
			float r2 = radius * radius;
			_touched.Clear();

			for (int k = 0; k < pts.Length; k += step)
			{
				StampPoint(pts[k], k, r, r2);
			}

			if ((pts.Length - 1) % step != 0) StampPoint(pts[pts.Length - 1], pts.Length - 1, r, r2);

			for (int t = 0; t < _touched.Count; t++)
			{
				int i = _touched[t];
				dist[i] = _scratchDist[i];
				if (idx != null) idx[i] = _scratchIdx[i];
				_scratchDist[i] = float.MaxValue;
			}
		}

		private void StampPoint(Vector2 p, int k, int r, float r2)
		{
			int cx = Mathf.RoundToInt(p.x), cz = Mathf.RoundToInt(p.y);
			int z0 = Mathf.Max(0, cz - r), z1 = Mathf.Min(NZ - 1, cz + r);
			int x0 = Mathf.Max(0, cx - r), x1 = Mathf.Min(NX - 1, cx + r);

			for (int z = z0; z <= z1; z++)
			{
				float dz = z - p.y;
				float dz2 = dz * dz;
				int row = z * NX;
				for (int x = x0; x <= x1; x++)
				{
					float dx = x - p.x;
					float d2 = dx * dx + dz2;
					if (d2 > r2) continue;

					int i = row + x;
					float d = Mathf.Sqrt(d2);
					float old = _scratchDist[i];
					if (d < old)
					{
						if (old == float.MaxValue) _touched.Add(i);
						_scratchDist[i] = d;
						_scratchIdx[i] = k;
					}
				}
			}
		}

		public static List<Vector2> CatmullRom(Vector2[] pts)
		{
			var result = new List<Vector2>();
			if (pts.Length < 3)
			{
				result.AddRange(pts);
				return result;
			}

			for (int i = 0; i < pts.Length - 1; i++)
			{
				Vector2 p0 = pts[Mathf.Max(0, i - 1)];
				Vector2 p1 = pts[i];
				Vector2 p2 = pts[i + 1];
				Vector2 p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
				int steps = Mathf.Max(4, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 4f));

				for (int s = 0; s < steps; s++)
				{
					float t = s / (float)steps;
					float t2 = t * t, t3 = t2 * t;
					result.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
				}
			}

			result.Add(pts[pts.Length - 1]);
			return result;
		}

		public static Vector2[] Resample(List<Vector2> pts, float spacing)
		{
			var result = new List<Vector2> { pts[0] };
			float carry = 0f;

			for (int i = 1; i < pts.Count; i++)
			{
				Vector2 a = pts[i - 1], b = pts[i];
				float len = Vector2.Distance(a, b);
				float pos = spacing - carry;

				while (pos <= len)
				{
					result.Add(Vector2.Lerp(a, b, pos / len));
					pos += spacing;
				}

				carry = len - (pos - spacing);
			}

			if (Vector2.Distance(result[result.Count - 1], pts[pts.Count - 1]) > spacing * 0.3f) result.Add(pts[pts.Count - 1]);
			return result.ToArray();
		}

		private static Vector2[] Tangents(Vector2[] pts)
		{
			var t = new Vector2[pts.Length];
			for (int i = 0; i < pts.Length; i++)
			{
				Vector2 a = pts[Mathf.Max(0, i - 2)], b = pts[Mathf.Min(pts.Length - 1, i + 2)];
				t[i] = (b - a).normalized;
			}

			return t;
		}

		private static float[] MovingAverage(float[] values, int window)
		{
			var result = new float[values.Length];
			int half = window / 2;
			double sum = 0;
			int count = 0;
			int lo = 0, hi = -1;

			for (int i = 0; i < values.Length; i++)
			{
				int wantLo = Mathf.Max(0, i - half), wantHi = Mathf.Min(values.Length - 1, i + half);
				while (hi < wantHi) { hi++; sum += values[hi]; count++; }
				while (lo < wantLo) { sum -= values[lo]; lo++; count--; }
				result[i] = (float)(sum / count);
			}

			return result;
		}

		private static void ClampGrade(float[] h, float grade)
		{
			for (int pass = 0; pass < 2; pass++)
			{
				for (int i = 1; i < h.Length; i++) h[i] = Mathf.Clamp(h[i], h[i - 1] - grade, h[i - 1] + grade);
				for (int i = h.Length - 2; i >= 0; i--) h[i] = Mathf.Clamp(h[i], h[i + 1] - grade, h[i + 1] + grade);
			}
		}

		private static float[] Fill(int n, float value)
		{
			var a = new float[n];
			for (int i = 0; i < n; i++) a[i] = value;
			return a;
		}
	}
}
