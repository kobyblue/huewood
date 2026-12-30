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
        readonly SpriteRenderer frame, ghost;
        readonly List<Lit> placed = new List<Lit>();       // công trình và vật cốt truyện, vẽ lại cả danh sách khi có thay đổi
        readonly Dictionary<string, DualSprite> villagers = new Dictionary<string, DualSprite>();
        readonly Dictionary<string, bool> lookingLeft = new Dictionary<string, bool>();
        readonly Dictionary<object, DualSprite> moving = new Dictionary<object, DualSprite>();   // thú và mũi tên
        readonly List<DualSprite> grass = new List<DualSprite>(), details = new List<DualSprite>();
        readonly List<int> grassKind = new List<int>(), detailKind = new List<int>();
        float shownRadius;
        bool evening;           // hoa chuông đêm đang nở

        // Màu trên màn hình đã lan tới đúng mức trong luật chơi chưa
        public bool ColorSettled { get { return Mathf.Abs(session.Color.Radius - shownRadius) <= 0.01f; } }

        public WorldView(GameSession session, ArtLibrary art)
        {
            this.session = session;
            this.art = art;
            region = session.World.Region;
            art.Season = session.Clock.Season;
            evening = session.Clock.IsEvening;
            root = new GameObject("World").transform;
            shownRadius = session.Color.Radius;
            tiles = new TileView[region.width * region.height];

            for (int y = 0; y < region.height; y++)
            for (int x = 0; x < region.width; x++)
            {
                int h = Hash(x, y);
                grass.Add(AddGround("Grass", x, y, GroundOrder));
                grassKind.Add(h % 7 == 0 ? 3 : h % 3);
                if (h % 11 == 0)
                {
                    details.Add(AddGround("Detail", x, y, FlowerOrder));
                    detailKind.Add(h / 11 % 4);
                }
                tiles[Index(x, y)] = new TileView();
                RefreshTile(x, y);
            }

            float tx = region.treeX + 0.5f, ty = region.treeY;
            MakeShadow(art.BigShadow, root, tx, ty + 0.25f);
            motherTree = new DualSprite("MotherTree", root, tx, ty - 0.25f, OrderAt(ty));
            RefreshGround();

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

            var ghostGo = new GameObject("Ghost");
            ghostGo.transform.SetParent(root, false);
            ghost = ghostGo.AddComponent<SpriteRenderer>();
            ghost.enabled = false;

            RefreshPlaced();
            ApplyColor();
            session.Events.Subscribe<BuildingsChanged>(_ => RefreshPlaced());
            session.Events.Subscribe<PropsChanged>(_ => RefreshPlaced());
            session.Events.Subscribe<TileChanged>(e => { RefreshTile(e.X, e.Y); Shake(e.X, e.Y); });
            session.Events.Subscribe<VillageChanged>(_ => RefreshPlaced());
            session.Events.Subscribe<FlagSet>(e => { if (e.Flag.EndsWith("_healed")) RefreshPlaced(); });
            session.Events.Subscribe<DayStarted>(_ =>
            {
                if (art.Season != session.Clock.Season)
                {
                    art.Season = session.Clock.Season;
                    RefreshGround();
                }
                RefreshAll();
            });
        }

        void RefreshGround()
        {
            for (int i = 0; i < grass.Count; i++) grass[i].SetArt(art.Grass[grassKind[i]]);
            for (int i = 0; i < details.Count; i++) details[i].SetColorOnly(art.GroundDetails[detailKind[i]]);
            motherTree.SetArt(art.MotherTree);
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
            foreach (var g in ground) g.Sprite.SetLevel(LevelAt(g.X, g.Y));
            foreach (var p in placed) p.Sprite.SetLevel(LevelAt(p.X, p.Y));
            for (int y = 0; y < region.height; y++)
            for (int x = 0; x < region.width; x++)
                ColorTile(x, y);
        }

        float LevelAt(float x, float y) { return session.Color.LevelAt(x, y, shownRadius); }

        // size: số ô mỗi cạnh của khung, 3 = khung kỹ năng 3x3
        public void SetTarget(int x, int y, bool visible, int size = 1)
        {
            frame.enabled = visible;
            frame.transform.localPosition = new Vector3(x + 0.5f, y + 0.5f, 0f);
            frame.transform.localScale = new Vector3(size, size, 1f);
        }

        // Bóng mờ của công trình sắp đặt: xanh = đặt được, đỏ = không
        public void ShowGhost(BuildingDef def, int x, int y, bool ok)
        {
            ghost.enabled = true;
            ghost.sprite = art.Building(def.id).Color;
            ghost.color = ok ? new Color(0.65f, 1f, 0.65f, 0.7f) : new Color(1f, 0.45f, 0.45f, 0.7f);
            ghost.transform.localPosition = new Vector3(x + def.width / 2f, y, 0f);
            ghost.sortingOrder = OrderAt(y) + 3;
        }

        public void HideGhost() { ghost.enabled = false; }

        void RefreshPlaced()
        {
            foreach (var p in placed) p.Sprite.Destroy();
            placed.Clear();
            foreach (var b in session.World.Buildings)
            {
                var def = session.Buildings.Def(b);
                AddPlaced(b.nightsLeft > 0 ? art.Scaffold(def.width) : HasGrayCorner(b, def) ? art.GrayCorner(b.id) : art.Building(b.id, session.Buildings.IsDamaged(b)), b.x + def.width / 2f, b.y, def.kind == BuildingKind.Foundation ? ShadowOrder - 20 : OrderAt(b.y + 0.1f));
            }
            foreach (var prop in session.World.Props)
                if (prop.kind == PropKinds.BootTrack || prop.kind == PropKinds.BeastTrack)
                    AddPlaced(prop.kind == PropKinds.BootTrack ? art.BootTrack : art.BeastTrack, prop.x + 0.5f, prop.y + 0.5f, ShadowOrder - 10);
                else AddPlaced(PropArt(prop.kind), prop.x + 0.5f, prop.y + (PropKinds.IsForage(prop.kind) ? 0.5f : 0f), OrderAt(prop.y));
        }

        ArtPair PropArt(string kind)
        {
            switch (kind)
            {
                case PropKinds.FinnTrap: return art.FinnTrap;
                case PropKinds.Traveler: return art.Villager("rosie")[0, 0];
                case PropKinds.HazelCamp: return art.HazelCamp;
                case PropKinds.NightBell: return evening ? art.Item(kind) : art.ClosedBell;
                default: return art.Item(kind);
            }
        }

        // Từ chương 2, nhà của người chưa kể xong chuyện riêng còn một góc xám, và sảnh cũng vậy
        bool HasGrayCorner(BuildingState b, BuildingDef def)
        {
            if (def.kind == BuildingKind.Hall) return !session.Villagers.AllHealed;
            if (def.kind != BuildingKind.House || !session.Story.Has(StoryFlags.ChapterTwoStart)) return false;
            var owner = session.Villagers.Owner(b);
            return owner != null && !session.Villagers.IsHealed(owner.id);
        }

        void AddPlaced(ArtPair sprite, float x, float y, int order)
        {
            var dual = new DualSprite("Placed", root, x, y, order);
            dual.SetArt(sprite);
            dual.SetLevel(LevelAt(x, y));
            placed.Add(new Lit { Sprite = dual, X = x, Y = y });
        }

        void UpdateVillagers()
        {
            foreach (var def in session.Villagers.Met)
            {
                DualSprite sprite;
                if (!villagers.TryGetValue(def.id, out sprite))
                {
                    villagers[def.id] = sprite = new DualSprite("Villager", root, 0f, 0f, 0);
                    MakeShadow(art.Shadow, sprite.Root.transform, 0f, 0.06f);
                    lookingLeft[def.id] = false;
                }
                sprite.Root.SetActive(!session.Villagers.IsAway(def.id));
                var w = session.Villagers.WalkerOf(def.id);
                bool side = Mathf.Abs(w.DirX) >= Mathf.Abs(w.DirY);
                if (w.Walking && side) lookingLeft[def.id] = w.DirX < 0f;
                int dir = !w.Walking ? 0 : side ? 2 : w.DirY > 0f ? 1 : 0;
                sprite.SetArt(art.Villager(def.id, session.Villagers.Wearing(def.id))[dir, w.Walking ? 1 + (int)(Time.time * 6f) % 2 : 0]);
                sprite.FlipX = dir == 2 && lookingLeft[def.id];
                sprite.SetPosition(w.X, w.Y - 0.15f);
                sprite.Order = OrderAt(w.Y - 0.15f);
                sprite.SetLevel(LevelAt(w.X, w.Y));
            }
        }

        void UpdateAnimals()
        {
            var alive = new HashSet<object>();
            foreach (var a in session.Animals.Wild)
            {
                var sprite = Moving(a, alive, art.Animal(a.Def.id));
                float hop = a.Walking ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 0.12f : 0f;
                if (a.DirX != 0f) sprite.FlipX = a.DirX < 0f;
                sprite.SetPosition(a.X, a.Y - 0.2f + hop);
                sprite.Order = OrderAt(a.Y - 0.2f);
                sprite.SetLevel(LevelAt(a.X, a.Y));
            }
            foreach (var arrow in session.Animals.Arrows)
            {
                var sprite = Moving(arrow, alive, art.Arrow);
                sprite.SetPosition(arrow.X, arrow.Y);
                sprite.SetAngle(Mathf.Atan2(arrow.DirY, arrow.DirX) * Mathf.Rad2Deg);
                sprite.Order = OrderAt(arrow.Y - 0.6f);
                sprite.SetLevel(1f);
            }
            var gone = new List<object>();
            foreach (var key in moving.Keys) if (!alive.Contains(key)) gone.Add(key);
            foreach (var key in gone) { moving[key].Destroy(); moving.Remove(key); }
        }

        DualSprite Moving(object key, HashSet<object> alive, ArtPair sprite)
        {
            alive.Add(key);
            DualSprite dual;
            if (moving.TryGetValue(key, out dual)) return dual;
            moving[key] = dual = new DualSprite("Moving", root, 0f, 0f, 0);
            dual.SetArt(sprite);
            return dual;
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

            UpdateVillagers();
            UpdateAnimals();
            if (evening != session.Clock.IsEvening)
            {
                evening = !evening;
                RefreshPlaced();
            }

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
