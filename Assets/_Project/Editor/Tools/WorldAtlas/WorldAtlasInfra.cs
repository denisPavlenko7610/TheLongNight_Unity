using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using D = TLN.Editor.Tools.WorldAtlas.WorldAtlasDesign;

namespace TLN.Editor.Tools.WorldAtlas
{
	/// <summary>Map-wide infrastructure: railway, bridges, power lines, horizon backdrop, bounds and the map image.</summary>
	internal static class WorldAtlasInfra
	{
		// ------------------------------------------------------------------
		// Railway
		// ------------------------------------------------------------------

		public static GameObject BuildRail(WorldAtlasField f, WorldAtlasKit k, string meshAssetPath)
		{
			var root = new GameObject("Atlas_Rail");
			if (AssetDatabase.LoadAssetAtPath<Object>(meshAssetPath) != null) AssetDatabase.DeleteAsset(meshAssetPath);
			Mesh container = null;
			int chunkIndex = 0;

			foreach (SampledPath rail in f.PathsOf(PathKind.Rail))
			{
				int from = Mathf.Max(0, rail.StartIndex - 12);
				int to = Mathf.Min(rail.Count - 1, rail.EndIndex + 12);
				const int chunk = 80;
				for (int s = from; s < to; s += chunk)
				{
					int e = Mathf.Min(to, s + chunk);
					Mesh mesh = RailChunk(rail, s, e, out Vector3 origin);
					mesh.name = "Rail_" + chunkIndex;
					if (container == null)
					{
						AssetDatabase.CreateAsset(mesh, meshAssetPath);
						container = mesh;
					}
					else
					{
						AssetDatabase.AddObjectToAsset(mesh, container);
					}

					var go = new GameObject("RailChunk_" + chunkIndex++);
					go.transform.SetParent(root.transform, false);
					go.transform.position = origin;
					go.AddComponent<MeshFilter>().sharedMesh = mesh;
					go.AddComponent<MeshRenderer>().sharedMaterials = new[] { k.RockMat, k.WoodDark, k.Metal };
					go.AddComponent<MeshCollider>().sharedMesh = mesh;
					GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
				}
			}

			AssetDatabase.SaveAssets();
			return root;
		}

		private static Mesh RailChunk(SampledPath rail, int s, int e, out Vector3 origin)
		{
			Vector3 o = new Vector3(rail.P[s].x, rail.H[s], rail.P[s].y);
			origin = o;
			var v = new List<Vector3>();
			var uv = new List<Vector2>();
			var ballast = new List<int>();
			var sleepers = new List<int>();
			var rails = new List<int>();

			Vector3 P(int i, float side, float up)
			{
				Vector2 t = rail.T[i];
				Vector2 n = new Vector2(-t.y, t.x);
				Vector2 p = rail.P[i] + n * side;
				return new Vector3(p.x, rail.H[i] + up, p.y) - o;
			}

			void Strip(List<int> tris, float sideA, float upA, float sideB, float upB)
			{
				int start = v.Count;
				for (int i = s; i <= e; i++)
				{
					v.Add(P(i, sideA, upA));
					v.Add(P(i, sideB, upB));
					uv.Add(new Vector2(0f, i * 0.5f));
					uv.Add(new Vector2(1f, i * 0.5f));
				}

				for (int i = 0; i < e - s; i++)
				{
					int a = start + i * 2;
					tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
				}
			}

			// Ballast bed (trapezoid) — top, left slope, right slope.
			Strip(ballast, 1.6f, -0.02f, -1.6f, -0.02f);
			Strip(ballast, 2.4f, -0.8f, 1.6f, -0.02f);
			Strip(ballast, -1.6f, -0.02f, -2.4f, -0.8f);

			// Rails — top and both sides of each rail.
			foreach (float g in new[] { -0.76f, 0.76f })
			{
				Strip(rails, g + 0.04f, 0.3f, g - 0.04f, 0.3f);
				Strip(rails, g + 0.04f, 0.14f, g + 0.04f, 0.3f);
				Strip(rails, g - 0.04f, 0.3f, g - 0.04f, 0.14f);
			}

			// Sleepers every 0.7 m.
			float dist = 0f;
			for (int i = s; i < e; i++)
			{
				while (dist < 1f)
				{
					Vector3 a = Vector3.Lerp(P(i, 0f, 0f), P(i + 1, 0f, 0f), dist);
					Vector2 t = rail.T[i];
					Vector3 fwd = new Vector3(t.x, 0f, t.y);
					Vector3 right = new Vector3(-t.y, 0f, t.x);
					SleeperBox(v, uv, sleepers, a, fwd, right);
					dist += 0.7f;
				}

				dist -= 1f;
			}

			var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
			mesh.SetVertices(v);
			mesh.SetUVs(0, uv);
			mesh.subMeshCount = 3;
			mesh.SetTriangles(ballast, 0);
			mesh.SetTriangles(sleepers, 1);
			mesh.SetTriangles(rails, 2);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		private static void SleeperBox(List<Vector3> v, List<Vector2> uv, List<int> tris, Vector3 c, Vector3 fwd, Vector3 right)
		{
			Vector3 hx = right * 1.3f, hz = fwd * 0.12f, up = Vector3.up * 0.14f;
			Vector3[] q =
			{
				c - hx - hz, c + hx - hz, c + hx + hz, c - hx + hz,
			};

			void Face(Vector3 a, Vector3 b, Vector3 cc, Vector3 d)
			{
				int i = v.Count;
				v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
				uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
				tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
			}

			Face(q[0] + up, q[3] + up, q[2] + up, q[1] + up); // top
			Face(q[0], q[0] + up, q[1] + up, q[1]);          // back
			Face(q[2], q[2] + up, q[3] + up, q[3]);          // front
		}

		// ------------------------------------------------------------------
		// Bridges and power lines
		// ------------------------------------------------------------------

		public static GameObject BuildRoadside(WorldAtlasField f, WorldAtlasKit k, WorldAtlasStructures s)
		{
			var root = new GameObject("Atlas_Roadside");

			foreach (BridgeSpan b in f.Bridges)
			{
				SampledPath p = b.Path;
				Vector3 a = new Vector3(p.P[b.From].x, p.H[b.From], p.P[b.From].y);
				Vector3 c = new Vector3(p.P[b.To].x, p.H[b.To], p.P[b.To].y);
				var g = new GameObject("Bridge_" + p.Spec.Id);
				g.transform.SetParent(root.transform, false);
				Transform t = g.transform;

				if (p.Spec.Kind == PathKind.Rail)
				{
					Vector3 down = Vector3.down * 1.4f;
					k.Span(t, "Deck", a + down, c + down, 5f, 1.1f, k.Concrete);
					Vector3 side = Vector3.Cross(Vector3.up, (c - a).normalized) * 2.6f;
					k.Span(t, "Girder_L", a + side + Vector3.down * 0.6f, c + side + Vector3.down * 0.6f, 0.35f, 1.9f, k.Rust);
					k.Span(t, "Girder_R", a - side + Vector3.down * 0.6f, c - side + Vector3.down * 0.6f, 0.35f, 1.9f, k.Rust);
					Piers(k, t, a + down, c + down, b.RiverBed, 3.2f, k.Concrete, 12f);
				}
				else if (p.Spec.Kind == PathKind.Road)
				{
					float w = p.Spec.HalfWidth * 2f + 1.2f;
					Vector3 up = Vector3.up * 0.05f;
					k.Span(t, "Deck", a + up + Vector3.down * 0.25f, c + up + Vector3.down * 0.25f, w, 0.5f, k.WoodDark);
					k.Span(t, "Deck_Snow", a + up, c + up, w - 0.6f, 0.06f, k.Snow, false);
					Vector3 side = Vector3.Cross(Vector3.up, (c - a).normalized) * (w * 0.5f - 0.15f);
					k.Span(t, "Rail_L", a + side + Vector3.up * 0.85f, c + side + Vector3.up * 0.85f, 0.18f, 0.18f, k.WoodDark);
					k.Span(t, "Rail_R", a - side + Vector3.up * 0.85f, c - side + Vector3.up * 0.85f, 0.18f, 0.18f, k.WoodDark);
					Piers(k, t, a + Vector3.down * 0.5f, c + Vector3.down * 0.5f, b.RiverBed, 0.5f, k.WoodDark, 6f, side);
				}
				else
				{
					Vector3 up = Vector3.up * 0.05f;
					k.Span(t, "Planks", a + up + Vector3.down * 0.1f, c + up + Vector3.down * 0.1f, 1.8f, 0.2f, k.WoodLight);
					Vector3 side = Vector3.Cross(Vector3.up, (c - a).normalized) * 0.85f;
					k.Beam(t, "Rope_L", a + side + Vector3.up * 0.9f, c + side + Vector3.up * 0.9f, 0.05f, k.Canvas, false);
					k.Beam(t, "Rope_R", a - side + Vector3.up * 0.9f, c - side + Vector3.up * 0.9f, 0.05f, k.Canvas, false);
					Piers(k, t, a + Vector3.down * 0.2f, c + Vector3.down * 0.2f, b.RiverBed, 0.3f, k.WoodDark, 4f, side);
				}

				GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
			}

			// Power lines along main roads.
			var poles = new GameObject("PowerLines");
			poles.transform.SetParent(root.transform, false);
			foreach (SampledPath road in f.PathsOf(PathKind.Road))
			{
				if (!road.Spec.Poles) continue;
				Vector3? prevL = null, prevR = null;
				for (int i = 10; i < road.Count - 10; i += 42)
				{
					Vector2 tt = road.T[i];
					Vector2 n = new Vector2(-tt.y, tt.x);
					Vector2 p = road.P[i] + n * (road.Spec.HalfWidth + 3.5f);
					if (f.IsWaterAt(p) || NearBridge(f, p) || NearBuilding(f, p))
					{
						prevL = prevR = null;
						continue;
					}

					float y = f.Sample(p.x, p.y) - 0.4f;
					float yaw = Mathf.Atan2(tt.x, tt.y) * Mathf.Rad2Deg;
					s.PowerPole(poles.transform, new Vector3(p.x, y, p.y), yaw);
					Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 0.8f;
					Vector3 top = new Vector3(p.x, y + 8.05f, p.y);
					Vector3 l = top - right, r = top + right;
					if (prevL.HasValue && Vector3.Distance(prevL.Value, l) < 60f)
					{
						Wire(k, poles.transform, prevL.Value, l);
						Wire(k, poles.transform, prevR.Value, r);
					}

					prevL = l;
					prevR = r;
				}
			}

			return root;
		}

		private static void Wire(WorldAtlasKit k, Transform parent, Vector3 a, Vector3 b)
		{
			Vector3 mid = (a + b) * 0.5f + Vector3.down * 0.9f;
			k.Beam(parent, "Wire", a, mid, 0.035f, k.Coal, false);
			k.Beam(parent, "Wire", mid, b, 0.035f, k.Coal, false);
		}

		private static bool NearBridge(WorldAtlasField f, Vector2 p)
		{
			foreach (BridgeSpan b in f.Bridges)
			{
				if ((b.Path.P[(b.From + b.To) / 2] - p).sqrMagnitude < 30f * 30f) return true;
			}

			return false;
		}

		private static bool NearBuilding(WorldAtlasField f, Vector2 p)
		{
			foreach (PoiSpec poi in D.Pois)
			{
				if (poi.Kind == PoiKind.Town) continue;
				float r = WorldAtlasTerrain.PoiClearRadius(poi) * 0.8f;
				if ((f.PoiPos(poi) - p).sqrMagnitude < r * r) return true;
			}

			return false;
		}

		private static void Piers(WorldAtlasKit k, Transform t, Vector3 a, Vector3 c, float bed, float size, Material mat, float spacing, Vector3 side = default)
		{
			float len = Vector3.Distance(a, c);
			int n = Mathf.Max(1, Mathf.FloorToInt(len / spacing));
			for (int i = 1; i < n; i++)
			{
				Vector3 p = Vector3.Lerp(a, c, i / (float)n);
				float h = p.y - (bed - 1.5f);
				if (h < 0.5f) continue;
				if (side == default)
				{
					k.Box(t, "Pier", new Vector3(p.x, p.y - h * 0.5f, p.z), new Vector3(size, h, size), mat);
				}
				else
				{
					k.Cyl(t, "Pile", new Vector3(p.x, p.y - h * 0.5f, p.z) + side, size, h, mat);
					k.Cyl(t, "Pile", new Vector3(p.x, p.y - h * 0.5f, p.z) - side, size, h, mat);
				}
			}
		}

		// ------------------------------------------------------------------
		// Horizon backdrop, skirts and bounds
		// ------------------------------------------------------------------

		public static GameObject BuildHorizon(WorldAtlasField f, WorldAtlasKit k, string meshAssetPath)
		{
			var root = new GameObject("Atlas_Horizon");
			if (AssetDatabase.LoadAssetAtPath<Object>(meshAssetPath) != null) AssetDatabase.DeleteAsset(meshAssetPath);

			const float step = 64f, margin = 3200f;
			int nx = Mathf.RoundToInt((D.Width + margin * 2f) / step) + 1;
			int nz = Mathf.RoundToInt((D.Depth + margin * 2f) / step) + 1;
			var v = new Vector3[nx * nz];
			for (int z = 0; z < nz; z++)
			{
				for (int x = 0; x < nx; x++)
				{
					float wx = -margin + x * step, wz = -margin + z * step;
					v[z * nx + x] = new Vector3(wx, HorizonHeight(f, wx, wz), wz);
				}
			}

			var tris = new List<int>();
			for (int z = 0; z < nz - 1; z++)
			{
				for (int x = 0; x < nx - 1; x++)
				{
					float wx = -margin + x * step, wz = -margin + z * step;
					bool inside = wx >= 0f && wx + step <= D.Width && wz >= 0f && wz + step <= D.Depth;
					if (inside) continue;
					int a = z * nx + x;
					tris.AddRange(new[] { a, a + nx, a + 1, a + 1, a + nx, a + nx + 1 });
				}
			}

			var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = "Horizon" };
			mesh.vertices = v;
			var uv = new Vector2[v.Length];
			for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x / 40f, v[i].z / 40f);
			mesh.uv = uv;
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			AssetDatabase.CreateAsset(mesh, meshAssetPath);

			Material snow = WorldAtlasKit.TexturedMaterial("Horizon_Snow", "Assets/_Project/Art/Terrain/Snow_Albedo.png", new Color(0.86f, 0.89f, 0.94f), Vector2.one);
			var go = new GameObject("HorizonMesh");
			go.transform.SetParent(root.transform, false);
			go.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer mr = go.AddComponent<MeshRenderer>();
			mr.sharedMaterial = snow;
			mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

			// Skirt: a thin wall along the map edge so the seam between the 1 m
			// terrain and the 64 m horizon never shows sky.
			var skirt = new List<Vector3>();
			var sTris = new List<int>();
			void Edge(Vector2 from, Vector2 to)
			{
				float len = Vector2.Distance(from, to);
				int n = Mathf.CeilToInt(len / 4f);
				int start = skirt.Count;
				for (int i = 0; i <= n; i++)
				{
					Vector2 p = Vector2.Lerp(from, to, i / (float)n);
					float h = f.Sample(p.x, p.y);
					skirt.Add(new Vector3(p.x, h - 0.2f, p.y));
					skirt.Add(new Vector3(p.x, h - 60f, p.y));
				}

				for (int i = 0; i < n; i++)
				{
					int a = start + i * 2;
					sTris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, a, a + 1, a + 2, a + 1, a + 3, a + 2 });
				}
			}

			Edge(new Vector2(0f, 0f), new Vector2(D.Width, 0f));
			Edge(new Vector2(D.Width, 0f), new Vector2(D.Width, D.Depth));
			Edge(new Vector2(D.Width, D.Depth), new Vector2(0f, D.Depth));
			Edge(new Vector2(0f, D.Depth), new Vector2(0f, 0f));
			var skirtMesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = "Skirt" };
			skirtMesh.SetVertices(skirt);
			skirtMesh.SetTriangles(sTris, 0);
			skirtMesh.RecalculateNormals();
			AssetDatabase.AddObjectToAsset(skirtMesh, mesh);
			var sk = new GameObject("EdgeSkirt");
			sk.transform.SetParent(root.transform, false);
			sk.AddComponent<MeshFilter>().sharedMesh = skirtMesh;
			sk.AddComponent<MeshRenderer>().sharedMaterial = k.RockMat;

			// Player bounds.
			var bounds = new GameObject("Bounds");
			bounds.transform.SetParent(root.transform, false);
			const float inset = 22f, h2 = 1200f;
			AddWall(bounds.transform, new Vector3(D.Width * 0.5f, 0f, inset), new Vector3(D.Width, h2, 2f));
			AddWall(bounds.transform, new Vector3(D.Width * 0.5f, 0f, D.Depth - inset), new Vector3(D.Width, h2, 2f));
			AddWall(bounds.transform, new Vector3(inset, 0f, D.Depth * 0.5f), new Vector3(2f, h2, D.Depth));
			AddWall(bounds.transform, new Vector3(D.Width - inset, 0f, D.Depth * 0.5f), new Vector3(2f, h2, D.Depth));

			AssetDatabase.SaveAssets();
			return root;
		}

		private static void AddWall(Transform parent, Vector3 pos, Vector3 size)
		{
			var go = new GameObject("BoundsWall");
			go.transform.SetParent(parent, false);
			go.transform.position = pos;
			go.AddComponent<BoxCollider>().size = size;
		}

		private static float HorizonHeight(WorldAtlasField f, float x, float z)
		{
			float cx = Mathf.Clamp(x, 0f, D.Width), cz = Mathf.Clamp(z, 0f, D.Depth);
			float edge = f.Sample(cx, cz);
			float outside = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
			if (outside < 0.01f) return edge - 1.5f;

			float mountains = 160f + f.Ridged(x, z, 1f / 520f, 4) * 520f;
			float h = Mathf.Lerp(edge - 1.5f, mountains, Mathf.SmoothStep(0f, 1f, outside / 900f));

			// The frozen sea continues south.
			float sea = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((260f - z) / 520f));
			float seaH = D.SeaLevel - 0.8f + f.Perlin(x, z, 1f / 200f) * 0.6f;
			if (z < 0f) h = Mathf.Lerp(h, seaH, sea);
			return h;
		}

		// ------------------------------------------------------------------
		// Map image
		// ------------------------------------------------------------------

		public static void WriteMap(WorldAtlasField f, string path)
		{
			const int scale = 3;
			int w = Mathf.CeilToInt(D.Width / scale), h = Mathf.CeilToInt(D.Depth / scale);
			var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
			var px = new Color[w * h];
			var sun = new Vector3(-0.6f, 0.65f, 0.45f).normalized;

			for (int y = 0; y < h; y++)
			{
				for (int x = 0; x < w; x++)
				{
					int gx = Mathf.Min(f.NX - 2, x * scale), gz = Mathf.Min(f.NZ - 2, y * scale);
					int i = gz * f.NX + gx;
					float hh = f.Height[i];
					float dx = f.Height[i + 1] - f.Height[i];
					float dz = f.Height[i + f.NX] - f.Height[i];
					Vector3 n = new Vector3(-dx, 1f, -dz).normalized;
					float shade = Mathf.Clamp01(Vector3.Dot(n, sun) * 0.8f + 0.35f);

					Color c = Color.Lerp(new Color(0.78f, 0.8f, 0.78f), new Color(0.97f, 0.98f, 1f), Mathf.Clamp01(hh / 380f));
					if (f.Water[i] != 0) c = new Color(0.62f, 0.76f, 0.86f);
					else if (f.RailEdge[i] < 0.5f) c = new Color(0.22f, 0.2f, 0.2f);
					else if (f.RoadEdge[i] < 0.5f) c = new Color(0.55f, 0.42f, 0.3f);
					else if (f.TrailEdge[i] < 0.5f) c = new Color(0.62f, 0.52f, 0.42f);
					else
					{
						RegionSpec region = f.RegionAt(gx, gz);
						float forest = region.TreeDensity * Mathf.Clamp01((f.Perlin(gx, gz, 1f / 230f) - 0.32f) * 2.6f) * Mathf.Clamp01((390f - hh) / 90f);
						c = Color.Lerp(c, new Color(0.32f, 0.42f, 0.36f), forest * 0.65f);
					}

					px[y * w + x] = c * (f.Water[i] != 0 ? 1f : shade);
				}
			}

			foreach (PoiSpec poi in D.Pois)
			{
				if (poi.Title == null) continue;
				Vector2 p = f.PoiPos(poi) / scale;
				for (int dy = -4; dy <= 4; dy++)
				{
					for (int dx = -4; dx <= 4; dx++)
					{
						if (dx * dx + dy * dy > 16) continue;
						int x = Mathf.RoundToInt(p.x) + dx, y = Mathf.RoundToInt(p.y) + dy;
						if (x < 0 || y < 0 || x >= w || y >= h) continue;
						px[y * w + x] = poi.GateRegionId != null ? new Color(0.95f, 0.75f, 0.1f) : new Color(0.8f, 0.12f, 0.1f);
					}
				}
			}

			tex.SetPixels(px);
			tex.Apply();
			System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
			Object.DestroyImmediate(tex);
		}
	}
}
