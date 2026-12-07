using UnityEngine;

namespace TLN.Editor.Tools.WorldAtlas
{
	internal sealed class HouseOpts
	{
		public float W = 6f, D = 8f, WallH = 2.8f, RoofH = 2.2f;
		public Material Wall, Roof, Foundation;
		public bool Chimney = true, Porch, Stove, Bed, FlatRoof, DoubleDoor, NoWindows;
		public int Containers = 1;
		public float DoorX;
		public float WindowY = 1.55f;
	}

	/// <summary>
	/// Generic structures placed on the generated heightfield. Every structure
	/// gets its own root, levelled to the highest ground under its footprint,
	/// with a foundation that reaches below the lowest point (no floating corners).
	/// </summary>
	internal sealed class WorldAtlasStructures
	{
		private readonly WorldAtlasKit _k;
		private readonly WorldAtlasField _f;
		public System.Random Rng;

		public WorldAtlasStructures(WorldAtlasKit kit, WorldAtlasField field, int seed)
		{
			_k = kit;
			_f = field;
			Rng = new System.Random(seed);
		}

		public float Rand(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
		public int RandInt(int a, int b) => Rng.Next(a, b);
		public T Pick<T>(T[] items) => items[Rng.Next(items.Length)];

		public float GroundWorld(Vector3 world) => _f.Sample(world.x, world.z);

		/// <summary>Creates a levelled site root on the ground. Returns the local floor-to-ground drop (negative).</summary>
		public Transform Site(Transform parent, string name, float lx, float lz, float yaw, float w, float d, out float foundationBottom, float raise = 0.3f)
		{
			Transform site = WorldAtlasKit.Group(parent, name, new Vector3(lx, 0f, lz), yaw).transform;
			float min = float.MaxValue, max = float.MinValue, sum = 0f;

			for (int ix = -1; ix <= 1; ix++)
			{
				for (int iz = -1; iz <= 1; iz++)
				{
					Vector3 world = site.TransformPoint(new Vector3(ix * w * 0.5f, 0f, iz * d * 0.5f));
					float g = GroundWorld(world);
					min = Mathf.Min(min, g);
					max = Mathf.Max(max, g);
					sum += g;
				}
			}

			// Sit into an uphill slope a little rather than towering over the downhill side.
			float floorWorld = Mathf.Min(max, sum / 9f + 0.5f) + raise;
			Vector3 lp = site.localPosition;
			lp.y = floorWorld - parent.position.y;
			site.localPosition = lp;
			foundationBottom = min - 0.8f - floorWorld;
			return site;
		}

		/// <summary>Puts a transform's local origin onto the ground (keeps x/z).</summary>
		public void Ground(Transform t, float offset = 0f)
		{
			Vector3 world = t.position;
			world.y = GroundWorld(world) + offset;
			t.position = world;
		}

		// ------------------------------------------------------------------
		// House
		// ------------------------------------------------------------------

		public Transform House(Transform parent, string name, float lx, float lz, float yaw, HouseOpts o)
		{
			Transform r = Site(parent, name, lx, lz, yaw, o.W + 0.4f, o.D + 0.4f, out float fb);
			Material wall = o.Wall ?? _k.WoodLight;
			Material roof = o.Roof ?? _k.WoodRoof;
			const float t = 0.2f;
			float W = o.W, D = o.D, H = o.WallH;

			_k.Box(r, "Foundation", new Vector3(0f, (fb - 0.05f) * 0.5f, 0f), new Vector3(W + 0.25f, -fb - 0.05f, D + 0.25f), o.Foundation ?? _k.Concrete);
			_k.Box(r, "Floor", new Vector3(0f, -0.05f, 0f), new Vector3(W - 0.1f, 0.1f, D - 0.1f), _k.WoodDark);

			float cy = H * 0.5f;
			_k.Box(r, "Wall_Back", new Vector3(0f, cy, -D * 0.5f + t * 0.5f), new Vector3(W, H, t), wall);
			_k.Box(r, "Wall_Left", new Vector3(-W * 0.5f + t * 0.5f, cy, 0f), new Vector3(t, H, D - 2f * t), wall);
			_k.Box(r, "Wall_Right", new Vector3(W * 0.5f - t * 0.5f, cy, 0f), new Vector3(t, H, D - 2f * t), wall);

			float dw = o.DoubleDoor ? 3.4f : 1.15f;
			float dh = o.DoubleDoor ? Mathf.Min(3.2f, H - 0.4f) : 2.1f;
			float zf = D * 0.5f - t * 0.5f;
			float leftW = (o.DoorX - dw * 0.5f) + W * 0.5f;
			float rightW = W * 0.5f - (o.DoorX + dw * 0.5f);
			if (leftW > 0.05f) _k.Box(r, "Wall_Front_L", new Vector3(-W * 0.5f + leftW * 0.5f, cy, zf), new Vector3(leftW, H, t), wall);
			if (rightW > 0.05f) _k.Box(r, "Wall_Front_R", new Vector3(W * 0.5f - rightW * 0.5f, cy, zf), new Vector3(rightW, H, t), wall);
			_k.Box(r, "Wall_Front_Lintel", new Vector3(o.DoorX, (dh + H) * 0.5f, zf), new Vector3(dw + 0.02f, H - dh, t), wall);

			if (!o.NoWindows)
			{
				float wy = Mathf.Min(o.WindowY, H - 0.9f);
				int nSide = Mathf.Max(0, Mathf.FloorToInt((D - 1.4f) / 3.2f));
				for (int i = 0; i < nSide; i++)
				{
					float z = -D * 0.5f + (i + 1) * D / (nSide + 1);
					Window(r, new Vector3(-W * 0.5f + t * 0.5f, wy, z), true);
					Window(r, new Vector3(W * 0.5f - t * 0.5f, wy, z), true);
				}

				int nBack = Mathf.Max(0, Mathf.FloorToInt((W - 1.4f) / 3.4f));
				for (int i = 0; i < nBack; i++)
				{
					Window(r, new Vector3(-W * 0.5f + (i + 1) * W / (nBack + 1), wy, -D * 0.5f + t * 0.5f), false);
				}

				if (leftW > 2.0f) Window(r, new Vector3(-W * 0.5f + leftW * 0.5f, wy, zf), false);
				if (rightW > 2.0f) Window(r, new Vector3(W * 0.5f - rightW * 0.5f, wy, zf), false);
			}

			float roofTop = H + (o.FlatRoof ? 0.3f : o.RoofH);
			if (o.FlatRoof)
			{
				_k.Box(r, "Roof", new Vector3(0f, H + 0.15f, 0f), new Vector3(W + 0.5f, 0.3f, D + 0.5f), roof);
				_k.Box(r, "Roof_Snow", new Vector3(0f, H + 0.36f, 0f), new Vector3(W + 0.3f, 0.12f, D + 0.3f), _k.Snow, default, false);
			}
			else
			{
				GableRoof(r, H, W + 0.7f, D + 0.7f, o.RoofH, roof);
			}

			if (o.Chimney)
			{
				float ch = (o.FlatRoof ? 0.3f : o.RoofH) + 1.3f;
				_k.Box(r, "Chimney", new Vector3(W * 0.22f, H + ch * 0.5f - 0.2f, -D * 0.18f), new Vector3(0.65f, ch, 0.65f), _k.Brick);
				_k.Box(r, "Chimney_Snow", new Vector3(W * 0.22f, H + ch - 0.15f, -D * 0.18f), new Vector3(0.7f, 0.1f, 0.7f), _k.Snow, default, false);
			}

			if (o.Porch)
			{
				float pw = Mathf.Min(W - 0.4f, 5f);
				_k.Box(r, "Porch_Deck", new Vector3(o.DoorX, -0.08f, D * 0.5f + 0.95f), new Vector3(pw, 0.16f, 1.9f), _k.WoodDark);
				_k.Box(r, "Porch_Base", new Vector3(o.DoorX, (fb - 0.16f) * 0.5f, D * 0.5f + 0.95f), new Vector3(pw - 0.1f, -fb - 0.16f, 1.8f), _k.WoodDark);
				_k.Box(r, "Porch_Post_L", new Vector3(o.DoorX - pw * 0.5f + 0.12f, 1.15f, D * 0.5f + 1.75f), new Vector3(0.14f, 2.3f, 0.14f), _k.WoodDark);
				_k.Box(r, "Porch_Post_R", new Vector3(o.DoorX + pw * 0.5f - 0.12f, 1.15f, D * 0.5f + 1.75f), new Vector3(0.14f, 2.3f, 0.14f), _k.WoodDark);
				_k.Box(r, "Porch_Roof", new Vector3(o.DoorX, 2.42f, D * 0.5f + 1.0f), new Vector3(pw + 0.3f, 0.12f, 2.2f), roof, new Vector3(9f, 0f, 0f));
				_k.Box(r, "Porch_Roof_Snow", new Vector3(o.DoorX, 2.52f, D * 0.5f + 1.0f), new Vector3(pw + 0.2f, 0.08f, 2.1f), _k.Snow, new Vector3(9f, 0f, 0f), false);
			}

			float drop = -fb - 0.8f;
			if (drop > 0.25f)
			{
				float sz = o.Porch ? D * 0.5f + 2.3f : D * 0.5f + 0.5f;
				Steps(r, new Vector3(o.DoorX, 0f, sz), drop, o.DoubleDoor ? 3f : 1.4f);
			}

			// Interior
			if (o.Stove) _k.Stove(r, new Vector3(-W * 0.5f + 0.85f, 0f, -D * 0.5f + 0.85f), roofTop);
			if (o.Bed) _k.Place(_k.Bedroll, r, new Vector3(W * 0.5f - 1.0f, 0.04f, -D * 0.5f + 1.3f), 0f);

			Vector3[] slots =
			{
				new Vector3(W * 0.5f - 0.65f, 0f, D * 0.5f - 1.1f),
				new Vector3(-W * 0.5f + 0.65f, 0f, D * 0.2f),
				new Vector3(W * 0.15f, 0f, -D * 0.5f + 0.6f),
				new Vector3(W * 0.5f - 0.65f, 0f, -D * 0.05f),
			};
			float[] yaws = { -90f, 90f, 0f, -90f };
			for (int i = 0; i < Mathf.Min(o.Containers, slots.Length); i++)
			{
				_k.Container(r, slots[i], yaws[i], RandInt(0, 3));
			}

			if (W >= 5f)
			{
				_k.Box(r, "Table", new Vector3(W * 0.1f, 0.78f, 0f), new Vector3(1.4f, 0.08f, 0.85f), _k.WoodDark);
				_k.Box(r, "Table_Leg", new Vector3(W * 0.1f, 0.38f, 0f), new Vector3(0.12f, 0.74f, 0.12f), _k.WoodDark);
			}

			return r;
		}

		public void GableRoof(Transform r, float baseY, float w, float d, float h, Material roof)
		{
			_k.PrismPart(r, "Roof", new Vector3(0f, baseY, 0f), new Vector3(w, h, d), roof);
			float half = w * 0.5f;
			float len = Mathf.Sqrt(half * half + h * h);
			float ang = Mathf.Atan2(h, half) * Mathf.Rad2Deg;
			Vector3 n = new Vector3(-h, half, 0f).normalized * 0.07f;
			_k.Box(r, "Roof_Snow_L", new Vector3(-half * 0.5f, baseY + h * 0.5f, 0f) + n, new Vector3(len, 0.1f, d - 0.05f), _k.Snow, new Vector3(0f, 0f, ang), false);
			n.x = -n.x;
			_k.Box(r, "Roof_Snow_R", new Vector3(half * 0.5f, baseY + h * 0.5f, 0f) + n, new Vector3(len, 0.1f, d - 0.05f), _k.Snow, new Vector3(0f, 0f, -ang), false);
		}

		private void Window(Transform r, Vector3 pos, bool sideWall)
		{
			Vector3 trim = sideWall ? new Vector3(0.26f, 1.3f, 1.2f) : new Vector3(1.2f, 1.3f, 0.26f);
			Vector3 glass = sideWall ? new Vector3(0.3f, 1.08f, 0.98f) : new Vector3(0.98f, 1.08f, 0.3f);
			_k.Box(r, "Window_Trim", pos, trim, _k.Trim, default, false);
			_k.Box(r, "Window_Glass", pos, glass, _k.Glass, default, false);
		}

		public void Steps(Transform r, Vector3 top, float drop, float width)
		{
			int n = Mathf.Clamp(Mathf.CeilToInt(drop / 0.22f), 1, 12);
			float sh = drop / n;
			for (int i = 0; i < n; i++)
			{
				float y = -sh * (i + 1);
				_k.Box(r, "Step_" + i, new Vector3(top.x, y + sh * 0.5f - 0.6f * 0f, top.z + 0.15f + i * 0.3f), new Vector3(width, sh + 0.02f, 0.32f), _k.WoodDark);
				_k.Box(r, "Step_Fill_" + i, new Vector3(top.x, y - 0.4f, top.z + 0.15f + i * 0.3f), new Vector3(width - 0.05f, 0.8f, 0.3f), _k.WoodDark);
			}
		}

		// ------------------------------------------------------------------
		// Other structures
		// ------------------------------------------------------------------

		public Transform Shelter(Transform parent, string name, float lx, float lz, float yaw, float w, float d, float h, Material roof, bool logs)
		{
			Transform r = Site(parent, name, lx, lz, yaw, w, d, out float fb, 0.05f);
			_k.Box(r, "Base", new Vector3(0f, fb * 0.5f, 0f), new Vector3(w, -fb, d), _k.WoodDark);
			foreach (float sx in new[] { -1f, 1f })
			{
				_k.Box(r, "Post_F", new Vector3(sx * (w * 0.5f - 0.1f), h * 0.5f, d * 0.5f - 0.1f), new Vector3(0.15f, h, 0.15f), _k.WoodDark);
				_k.Box(r, "Post_B", new Vector3(sx * (w * 0.5f - 0.1f), (h - 0.6f) * 0.5f, -d * 0.5f + 0.1f), new Vector3(0.15f, h - 0.6f, 0.15f), _k.WoodDark);
			}

			_k.Box(r, "Back", new Vector3(0f, (h - 0.6f) * 0.5f, -d * 0.5f + 0.06f), new Vector3(w, h - 0.6f, 0.1f), _k.WoodDark);
			_k.Box(r, "Roof", new Vector3(0f, h - 0.25f, 0f), new Vector3(w + 0.5f, 0.12f, d + 0.6f), roof, new Vector3(-Mathf.Atan2(0.6f, d) * Mathf.Rad2Deg, 0f, 0f));
			_k.Box(r, "Roof_Snow", new Vector3(0f, h - 0.15f, 0f), new Vector3(w + 0.4f, 0.08f, d + 0.5f), _k.Snow, new Vector3(-Mathf.Atan2(0.6f, d) * Mathf.Rad2Deg, 0f, 0f), false);
			if (logs) LogPile(r, new Vector3(0f, 0f, -0.2f), 0f, 6, w - 0.6f, 0.26f);
			return r;
		}

		public void LogPile(Transform r, Vector3 pos, float yaw, int rows, float length, float dia)
		{
			Transform g = WorldAtlasKit.Group(r, "LogPile", pos, yaw).transform;
			for (int row = 0; row < rows; row++)
			{
				int n = rows - row;
				for (int i = 0; i < n; i++)
				{
					float x = -length * 0.5f;
					float z = (i - (n - 1) * 0.5f) * dia * 1.02f;
					float y = dia * 0.5f + row * dia * 0.87f;
					_k.Beam(g, "Log", new Vector3(x, y, z), new Vector3(-x + Rand(-0.15f, 0.15f), y, z), dia * Rand(0.9f, 1.1f), _k.WoodDark, row == 0);
				}
			}
		}

		public Transform Tower(Transform parent, string name, float lx, float lz, float yaw, float height, float footprint, float cabin, bool stairs, Material frame)
		{
			Transform r = Site(parent, name, lx, lz, yaw, footprint + 1f, footprint + 1f, out float fb, 0.1f);
			float f = footprint * 0.5f;
			foreach (Vector2 c in new[] { new Vector2(-f, -f), new Vector2(f, -f), new Vector2(f, f), new Vector2(-f, f) })
			{
				_k.Box(r, "Footing", new Vector3(c.x, fb * 0.5f, c.y), new Vector3(0.7f, -fb + 0.2f, 0.7f), _k.Concrete);
				_k.Box(r, "Leg", new Vector3(c.x, height * 0.5f, c.y), new Vector3(0.22f, height, 0.22f), frame);
			}

			int levels = Mathf.Max(2, Mathf.RoundToInt(height / 4f));
			float lh = height / levels;
			for (int i = 0; i <= levels; i++)
			{
				float y = i * lh;
				_k.Box(r, "Ring_N", new Vector3(0f, y, f), new Vector3(footprint, 0.12f, 0.12f), frame, default, false);
				_k.Box(r, "Ring_S", new Vector3(0f, y, -f), new Vector3(footprint, 0.12f, 0.12f), frame, default, false);
				_k.Box(r, "Ring_E", new Vector3(f, y, 0f), new Vector3(0.12f, 0.12f, footprint), frame, default, false);
				_k.Box(r, "Ring_W", new Vector3(-f, y, 0f), new Vector3(0.12f, 0.12f, footprint), frame, default, false);
				if (i == levels) break;
				float y1 = y + lh;
				_k.Span(r, "Brace", new Vector3(-f, y, f), new Vector3(f, y1, f), 0.08f, 0.08f, frame, false);
				_k.Span(r, "Brace", new Vector3(f, y, -f), new Vector3(-f, y1, -f), 0.08f, 0.08f, frame, false);
				_k.Span(r, "Brace", new Vector3(f, y, f), new Vector3(f, y1, -f), 0.08f, 0.08f, frame, false);
				_k.Span(r, "Brace", new Vector3(-f, y, -f), new Vector3(-f, y1, f), 0.08f, 0.08f, frame, false);
			}

			if (cabin > 0f)
			{
				float c = cabin * 0.5f;
				_k.Box(r, "Cabin_Floor", new Vector3(0f, height + 0.1f, 0f), new Vector3(cabin, 0.2f, cabin), _k.WoodDark);
				_k.Box(r, "Cabin_Wall_N", new Vector3(0f, height + 0.75f, c - 0.08f), new Vector3(cabin, 1.1f, 0.16f), _k.WoodLight);
				_k.Box(r, "Cabin_Wall_S", new Vector3(0f, height + 0.75f, -c + 0.08f), new Vector3(cabin, 1.1f, 0.16f), _k.WoodLight);
				_k.Box(r, "Cabin_Wall_W", new Vector3(-c + 0.08f, height + 0.75f, 0f), new Vector3(0.16f, 1.1f, cabin), _k.WoodLight);
				_k.Box(r, "Cabin_Wall_E_A", new Vector3(c - 0.08f, height + 0.75f, -c * 0.5f - 0.3f), new Vector3(0.16f, 1.1f, c - 0.6f), _k.WoodLight);
				_k.Box(r, "Cabin_Wall_E_B", new Vector3(c - 0.08f, height + 0.75f, c * 0.5f + 0.3f), new Vector3(0.16f, 1.1f, c - 0.6f), _k.WoodLight);
				_k.Box(r, "Cabin_Glass_N", new Vector3(0f, height + 1.8f, c - 0.08f), new Vector3(cabin - 0.3f, 1.0f, 0.06f), _k.Glass, default, false);
				_k.Box(r, "Cabin_Glass_S", new Vector3(0f, height + 1.8f, -c + 0.08f), new Vector3(cabin - 0.3f, 1.0f, 0.06f), _k.Glass, default, false);
				_k.Box(r, "Cabin_Glass_W", new Vector3(-c + 0.08f, height + 1.8f, 0f), new Vector3(0.06f, 1.0f, cabin - 0.3f), _k.Glass, default, false);
				foreach (Vector2 p in new[] { new Vector2(-c, -c), new Vector2(c, -c), new Vector2(c, c), new Vector2(-c, c) })
				{
					_k.Box(r, "Cabin_Post", new Vector3(p.x * 0.97f, height + 1.4f, p.y * 0.97f), new Vector3(0.14f, 2.6f, 0.14f), _k.WoodDark);
				}

				_k.Box(r, "Cabin_Ceiling", new Vector3(0f, height + 2.65f, 0f), new Vector3(cabin + 0.2f, 0.12f, cabin + 0.2f), _k.WoodDark);
				_k.PrismPart(r, "Cabin_Roof", new Vector3(0f, height + 2.7f, 0f), new Vector3(cabin + 0.9f, 1.3f, cabin + 0.9f), _k.RoofTin);
			}

			if (stairs)
			{
				int flights = Mathf.Max(1, Mathf.CeilToInt(height / 3.2f));
				float dh = height / flights;
				float sx = (cabin > 0f ? cabin * 0.5f : f) + 0.8f;
				const float run = 3.6f;
				for (int i = 0; i < flights; i++)
				{
					float za = (i % 2 == 0) ? -run * 0.5f : run * 0.5f;
					float zb = -za;
					Vector3 a = new Vector3(sx, i * dh, za);
					Vector3 b = new Vector3(sx, (i + 1) * dh, zb);
					_k.Span(r, "Stair_" + i, a + new Vector3(0f, -0.08f, 0f), b + new Vector3(0f, -0.08f, 0f), 1.15f, 0.16f, _k.WoodDark);
					_k.Box(r, "Landing_" + i, new Vector3(sx, (i + 1) * dh - 0.08f, zb + Mathf.Sign(zb) * 0.6f), new Vector3(1.3f, 0.16f, 1.3f), _k.WoodDark);
					_k.Box(r, "Stair_Rail_" + i, (a + b) * 0.5f + new Vector3(0.62f, 0.9f, 0f), new Vector3(0.06f, 0.06f, Vector3.Distance(a, b)), frame,
						new Vector3(-Mathf.Atan2(b.y - a.y, b.z - a.z) * Mathf.Rad2Deg, 0f, 0f), false);
				}

				if (cabin > 0f)
				{
					float zTop = (flights % 2 == 1) ? run * 0.5f + 0.6f : -run * 0.5f - 0.6f;
					_k.Box(r, "Top_Bridge", new Vector3(sx - 0.55f, height + 0.05f, zTop * 0.5f), new Vector3(0.6f, 0.16f, Mathf.Abs(zTop) + 1.2f), _k.WoodDark);
				}
			}

			return r;
		}

		public void Fence(Transform parent, Vector3 a, Vector3 b, Material mat)
		{
			float len = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
			int n = Mathf.Max(1, Mathf.CeilToInt(len / 2.6f));
			Vector3 prevTop = Vector3.zero;
			for (int i = 0; i <= n; i++)
			{
				Vector3 p = Vector3.Lerp(a, b, i / (float)n);
				GameObject post = _k.Box(parent, "Fence_Post", p, new Vector3(0.12f, 1.5f, 0.12f), mat);
				Ground(post.transform, 0.45f);
				Vector3 top = post.transform.localPosition;
				if (i > 0)
				{
					_k.Span(parent, "Fence_Rail", prevTop + Vector3.up * 0.55f, top + Vector3.up * 0.55f, 0.06f, 0.12f, mat);
					_k.Span(parent, "Fence_Rail", prevTop + Vector3.up * 0.0f, top + Vector3.up * 0.0f, 0.06f, 0.12f, mat, false);
				}

				prevTop = top;
			}
		}

		public Transform Car(Transform parent, string name, float lx, float lz, float yaw, Material paint, bool truck = false)
		{
			Transform r = WorldAtlasKit.Group(parent, name, new Vector3(lx, 0f, lz), yaw).transform;
			Ground(r, -0.05f);
			r.localRotation *= Quaternion.Euler(Rand(-3f, 3f), 0f, Rand(-4f, 4f));
			float len = truck ? 7f : 4.3f;
			_k.Box(r, "Body", new Vector3(0f, 0.75f, 0f), new Vector3(1.85f, 0.75f, len), paint);
			if (truck)
			{
				_k.Box(r, "Cab", new Vector3(0f, 1.7f, len * 0.5f - 1.1f), new Vector3(1.9f, 1.2f, 1.9f), paint);
				_k.Box(r, "Cab_Glass", new Vector3(0f, 1.9f, len * 0.5f - 0.15f), new Vector3(1.7f, 0.7f, 0.06f), _k.Glass, default, false);
				_k.Box(r, "Bed", new Vector3(0f, 1.2f, -0.9f), new Vector3(2.0f, 0.12f, len - 2.4f), _k.Rust);
			}
			else
			{
				_k.Box(r, "Cabin", new Vector3(0f, 1.38f, -0.15f), new Vector3(1.6f, 0.55f, 2.2f), paint);
				_k.Box(r, "Glass_F", new Vector3(0f, 1.38f, 0.97f), new Vector3(1.5f, 0.45f, 0.06f), _k.Glass, new Vector3(-25f, 0f, 0f), false);
				_k.Box(r, "Glass_S", new Vector3(0f, 1.4f, -0.15f), new Vector3(1.64f, 0.38f, 1.9f), _k.Glass, default, false);
				_k.Box(r, "Roof_Snow", new Vector3(0f, 1.7f, -0.15f), new Vector3(1.55f, 0.1f, 2.1f), _k.Snow, default, false);
				_k.Box(r, "Hood_Snow", new Vector3(0f, 1.15f, 1.5f), new Vector3(1.7f, 0.07f, 1.2f), _k.Snow, default, false);
			}

			float wz = len * 0.5f - 0.85f;
			foreach (float sx in new[] { -0.92f, 0.92f })
			{
				foreach (float sz in new[] { -wz, wz })
				{
					_k.Cyl(r, "Wheel", new Vector3(sx, 0.38f, sz), 0.76f, 0.26f, _k.Coal, new Vector3(0f, 0f, 90f), false);
				}
			}

			return r;
		}

		public void Pier(Transform parent, string name, Vector3 startLocal, float yaw, float length, float width, float deckWorldY)
		{
			Transform r = WorldAtlasKit.Group(parent, name, startLocal, yaw).transform;
			Vector3 lp = r.localPosition;
			lp.y = deckWorldY - parent.position.y;
			r.localPosition = lp;
			_k.Box(r, "Deck", new Vector3(0f, -0.1f, length * 0.5f), new Vector3(width, 0.2f, length), _k.WoodDark);
			for (float z = 0.5f; z <= length; z += 3f)
			{
				foreach (float sx in new[] { -width * 0.5f + 0.15f, width * 0.5f - 0.15f })
				{
					Vector3 top = new Vector3(sx, -0.2f, z);
					float ground = GroundWorld(r.TransformPoint(top)) - deckWorldY;
					float h = -0.2f - ground + 1.0f;
					_k.Cyl(r, "Pile", new Vector3(sx, -0.2f - h * 0.5f, z), 0.28f, h, _k.WoodDark);
				}
			}
		}

		public Transform Boat(Transform parent, string name, float lx, float lz, float yaw, float length, Material paint, bool wheelhouse)
		{
			Transform r = WorldAtlasKit.Group(parent, name, new Vector3(lx, 0f, lz), yaw).transform;
			Ground(r, -0.35f);
			r.localRotation *= Quaternion.Euler(Rand(-4f, 4f), 0f, Rand(5f, 12f));
			float w = length * 0.32f;
			float hh = length * 0.16f;
			_k.Box(r, "Hull", new Vector3(0f, hh * 0.5f, -length * 0.1f), new Vector3(w, hh, length * 0.8f), paint);
			_k.PrismPart(r, "Bow", new Vector3(0f, hh * 0.5f, length * 0.3f), new Vector3(hh, w, length * 0.4f), paint, new Vector3(0f, 0f, 90f));
			_k.Box(r, "Deck_Snow", new Vector3(0f, hh + 0.04f, -length * 0.1f), new Vector3(w * 0.95f, 0.08f, length * 0.78f), _k.Snow, default, false);
			if (wheelhouse)
			{
				_k.Box(r, "Wheelhouse", new Vector3(0f, hh + 1.2f, -length * 0.15f), new Vector3(w * 0.6f, 2.4f, length * 0.2f), _k.PaintWhite);
				_k.Box(r, "Wheelhouse_Glass", new Vector3(0f, hh + 1.7f, -length * 0.05f + 0.02f), new Vector3(w * 0.55f, 0.6f, 0.06f), _k.Glass, default, false);
				_k.Cyl(r, "Mast", new Vector3(0f, hh + 4f, -length * 0.15f), 0.18f, 6f, _k.Metal, default, false);
			}

			return r;
		}

		public void Signpost(Transform parent, string name, float lx, float lz, float yaw)
		{
			Transform r = WorldAtlasKit.Group(parent, name, new Vector3(lx, 0f, lz), yaw).transform;
			Ground(r, -0.3f);
			_k.Box(r, "Post", new Vector3(0f, 1.45f, 0f), new Vector3(0.16f, 2.9f, 0.16f), _k.WoodDark);
			for (int i = 0; i < 3; i++)
			{
				float y = 2.4f - i * 0.38f;
				float a = Rand(-140f, 140f);
				Transform arm = WorldAtlasKit.Group(r, "Arm", new Vector3(0f, y, 0f), a).transform;
				_k.Box(arm, "Plank", new Vector3(0.65f, 0f, 0.1f), new Vector3(1.2f, 0.26f, 0.05f), _k.WoodLight, default, false);
				_k.PrismPart(arm, "Tip", new Vector3(1.25f, 0f, 0.1f), new Vector3(0.26f, 0.22f, 0.05f), _k.WoodLight, new Vector3(0f, 0f, -90f), false);
			}

			_k.Box(r, "Cap_Snow", new Vector3(0f, 2.93f, 0f), new Vector3(0.2f, 0.06f, 0.2f), _k.Snow, default, false);
		}

		public void Tent(Transform parent, Vector3 local, float yaw)
		{
			Transform r = WorldAtlasKit.Group(parent, "Tent", local, yaw).transform;
			Ground(r, -0.05f);
			_k.PrismPart(r, "Canvas", Vector3.zero, new Vector3(2.4f, 1.55f, 3.0f), _k.Canvas);
			_k.Box(r, "Snow", new Vector3(0f, 1.5f, -0.2f), new Vector3(0.6f, 0.08f, 2.4f), _k.Snow, default, false);
		}

		public void PowerPole(Transform parent, Vector3 worldBase, float yaw)
		{
			Transform r = WorldAtlasKit.Group(parent, "Pole", Vector3.zero, yaw).transform;
			r.position = worldBase;
			r.localRotation *= Quaternion.Euler(Rand(-2f, 2f), 0f, Rand(-2.5f, 2.5f));
			_k.Cyl(r, "Pole", new Vector3(0f, 4.0f, 0f), 0.26f, 9f, _k.WoodDark);
			_k.Box(r, "Crossbar", new Vector3(0f, 7.9f, 0f), new Vector3(1.9f, 0.12f, 0.12f), _k.WoodDark, default, false);
			_k.Cyl(r, "Insulator", new Vector3(-0.8f, 8.05f, 0f), 0.08f, 0.2f, _k.Glass, default, false);
			_k.Cyl(r, "Insulator", new Vector3(0.8f, 8.05f, 0f), 0.08f, 0.2f, _k.Glass, default, false);
		}

		public void RockCluster(Transform parent, Vector3 local, int count, float spread, float minScale, float maxScale)
		{
			for (int i = 0; i < count; i++)
			{
				Vector3 p = local + new Vector3(Rand(-spread, spread), 0f, Rand(-spread, spread));
				Transform t = WorldAtlasKit.Group(parent, "RockSpot", p).transform;
				Ground(t, -0.3f);
				_k.Rock(parent, t.localPosition, Rand(minScale, maxScale), Rand(0f, 360f), RandInt(0, 99));
				Object.DestroyImmediate(t.gameObject);
			}
		}
	}
}
