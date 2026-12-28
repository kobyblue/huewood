using System.Collections.Generic;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Vẽ vùng đang đứng theo dữ liệu trong GameSession. Chỉ đọc, không sửa luật chơi.
    public class WorldView
    {
        const int GroundOrder = -20000, FlowerOrder = -19000, SoilOrder = -18000, ShadowOrder = -17000, FrameOrder = -16000;

        class Lit { public DualSprite Sprite; public float X, Y; }

        class TileView
        {
            public DualSprite Soil, Crop, Object;
            public GameObject Shadow;
            public float ShakeUntil;
        }

        readonly GameSession session;
        readonly RegionDef region;
        readonly ArtLibrary art;
        readonly Transform root;
        readonly List<Lit> ground = new List<Lit>();
        readonly TileView[] tiles;
        readonly List<int> shaking = new List<int>();
        readonly DualSprite player, cat, motherTree;
        readonly SpriteRenderer frame;
        float shownRadius;

        // Màu trên màn hình đã lan tới đúng mức trong luật chơi chưa
        public bool ColorSettled { get { return Mathf.Abs(session.Color.Radius - shownRadius) <= 0.01f; } }

        public WorldView(GameSession session, ArtLibrary art)
        {
            this.session = session;
            this.art = art;
            region = session.World.Region;
            root = new GameObject("World").transform;
            shownRadius = session.Color.Radius;
            tiles = new TileView[region.width * region.height];

            for (int y = 0; y < region.height; y++)
            for (int x = 0; x < region.width; x++)
            {
                int h = Hash(x, y);
                AddGround("Grass", x, y, GroundOrder).SetArt(art.Grass[h % 7 == 0 ? 3 : h % 3]);
                if (h % 11 == 0) AddGround("Flower", x, y, FlowerOrder).SetColorOnly(art.Flowers[(h / 11) % 4]);
                tiles[Index(x, y)] = new TileView();
                RefreshTile(x, y);
            }

            float tx = region.treeX + 0.5f, ty = region.treeY;
            MakeShadow(art.BigShadow, root, tx, ty + 0.25f);
            motherTree = new DualSprite("MotherTree", root, tx, ty - 0.25f, OrderAt(ty));
            motherTree.SetArt(art.MotherTree);

            float catX = region.catX + 0.5f, catY = region.catY + 0.15f;
            MakeShadow(art.Shadow, root, catX, catY + 0.05f);
            cat = new DualSprite("Cat", root, catX, catY, OrderAt(catY));

            player = new DualSprite("Player", root, 0f, 0f, 0);
            MakeShadow(art.Shadow, player.Root.transform, 0f, 0.06f);

            var frameGo = new GameObject("TargetFrame");
            frameGo.transform.SetParent(root, false);
            frame = frameGo.AddComponent<SpriteRenderer>();
            frame.sprite = art.Frame;
            frame.sortingOrder = FrameOrder;

            ApplyColor();
            session.Events.Subscribe<TileChanged>(e => { RefreshTile(e.X, e.Y); Shake(e.X, e.Y); });
            session.Events.Subscribe<DayStarted>(_ => RefreshAll());
        }

        public void Destroy() { Object.Destroy(root.gameObject); }

        DualSprite AddGround(string name, int x, int y, int order)
        {
            var sprite = new DualSprite(name, root, x + 0.5f, y + 0.5f, order);
            ground.Add(new Lit { Sprite = sprite, X = x + 0.5f, Y = y + 0.5f });
            return sprite;
        }

        int Index(int x, int y) { return y * region.width + x; }

        // Vật càng thấp trên màn hình càng vẽ sau. Nhân 2 vì mỗi DualSprite chiếm hai lớp.
        static int OrderAt(float y) { return -(int)(y * 32f) * 2; }

        static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }

        static GameObject MakeShadow(Sprite sprite, Transform parent, float x, float y)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = ShadowOrder;
            return go;
        }

        void RefreshAll()
        {
            for (int y = 0; y < region.height; y++)
            for (int x = 0; x < region.width; x++)
                RefreshTile(x, y);
        }

        void RefreshTile(int x, int y)
        {
            var t = session.World.Tile(x, y);
            var v = tiles[Index(x, y)];
            float cx = x + 0.5f;

            if (t.tilled && v.Soil == null) v.Soil = new DualSprite("Soil", root, cx, y + 0.5f, SoilOrder);
            if (v.Soil != null) v.Soil.SetArt(!t.tilled ? null : t.watered ? art.SoilWet : art.SoilDry);

            bool planted = !string.IsNullOrEmpty(t.crop);
            if (planted && v.Crop == null) v.Crop = new DualSprite("Crop", root, cx, y + 0.1f, OrderAt(y + 0.1f));
            if (v.Crop != null) v.Crop.SetArt(planted ? art.Crop(t.crop)[session.Farming.Stage(t)] : null);

            bool hasNode = session.Db.Node(t.node) != null;
            if (hasNode && v.Object == null)
            {
                v.Object = new DualSprite("Node", root, cx, y + 0.1f, OrderAt(y + 0.1f));
                v.Shadow = MakeShadow(art.Shadow, root, cx, y + 0.18f);
            }
            if (v.Object != null)
            {
                v.Object.SetArt(hasNode ? art.Node(t.node, Hash(x, y)) : null);
                v.Shadow.SetActive(hasNode);
            }
            ColorTile(x, y);
        }

        void Shake(int x, int y)
        {
            tiles[Index(x, y)].ShakeUntil = Time.time + 0.18f;
            if (!shaking.Contains(Index(x, y))) shaking.Add(Index(x, y));
        }

        void ColorTile(int x, int y)
        {
            var v = tiles[Index(x, y)];
            float level = session.Color.LevelAt(x + 0.5f, y + 0.5f, shownRadius);
            if (v.Soil != null) v.Soil.SetLevel(level);
            if (v.Crop != null) v.Crop.SetLevel(level);
            if (v.Object != null) v.Object.SetLevel(level);
        }

        void ApplyColor()
        {
            foreach (var g in ground) g.Sprite.SetLevel(session.Color.LevelAt(g.X, g.Y, shownRadius));
            for (int y = 0; y < region.height; y++)
            for (int x = 0; x < region.width; x++)
                ColorTile(x, y);
        }

        public void SetTarget(int x, int y, bool visible)
        {
            frame.enabled = visible;
            frame.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0f);
        }

        public void Update(float dt, Facing facing, bool walking)
        {
            if (!ColorSettled)
            {
                shownRadius = Mathf.MoveTowards(shownRadius, session.Color.Radius, dt * 1.6f);
                ApplyColor();
            }

            float px = session.Player.X, py = session.Player.Y;
            int step = walking ? 1 + (int)(Time.time * 7f) % 2 : 0;
            // Đi trái dùng hình đi phải lật lại
            player.SetArt(art.Player[Mathf.Min((int)facing, (int)Facing.Right), step]);
            player.FlipX = facing == Facing.Left;
            player.SetPosition(px, py - 0.15f);
            player.Order = OrderAt(py - 0.15f);
            player.SetLevel(session.Color.LevelAt(px, py, shownRadius));

            // Mèo luôn có màu
            cat.SetArt(art.Cat[Time.time % 3.4f > 3.2f ? 1 : 0]);
            cat.SetLevel(1f);

            // Cây Mẹ mờ đi khi người chơi đứng sau tán lá, và lấy lại màu cùng với khu rừng
            bool behind = py > region.treeY + 1.5f && py < region.treeY + 9f && Mathf.Abs(px - region.treeX - 0.5f) < 4.8f;
            float restored = Mathf.InverseLerp(region.colorStartRadius, region.colorEndRadius, shownRadius);
            motherTree.SetLevel(0.2f + 0.8f * restored, behind ? 0.45f : 1f);

            UpdateShaking();
        }

        void UpdateShaking()
        {
            for (int i = shaking.Count - 1; i >= 0; i--)
            {
                int id = shaking[i];
                var v = tiles[id];
                float left = v.ShakeUntil - Time.time;
                float offset = left > 0f ? Mathf.Sin(left * 70f) * 0.06f : 0f;
                if (v.Object != null) v.Object.SetPosition(id % region.width + 0.5f + offset, id / region.width + 0.1f);
                if (left <= 0f) shaking.RemoveAt(i);
            }
        }
    }
}
