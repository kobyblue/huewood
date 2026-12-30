using System;
using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Phím E làm gì ở chỗ đang đứng. Thứ nào đứng trước trong Find thì được ưu tiên.
    public class Interactions
    {
        const float PropDistance = 1.7f;

        public class Option { public string Text; public Action Do; }

        readonly GameController game;

        public Interactions(GameController game) { this.game = game; }

        GameSession Session { get { return game.Session; } }

        // null = không có gì để làm
        public Option Find(int targetX, int targetY)
        {
            return StoryProp() ?? Ripe(targetX, targetY) ?? Forage(ForageAt(targetX, targetY)) ?? Building(Session.World.BuildingAt(targetX, targetY))
                ?? Villager(targetX, targetY) ?? Cat() ?? MotherTree() ?? Building(NearbyBuilding()) ?? Forage(NearbyForage());
        }

        static Option Make(string text, Action run) { return new Option { Text = "[" + KeyMap.Name(GameKey.Interact) + "] " + text, Do = run }; }

        // Diễn cảnh đang chờ của một người hay một vật. false = không có cảnh nào.
        bool PlayTalk(string who, bool insideHall = false)
        {
            var scene = Session.Director.TalkScene(who);
            if (scene == null) return false;
            game.Open(new DialoguePanel(Session.Director.Play(scene.Id), insideHall));
            return true;
        }

        // ---------- Vật của cốt truyện ----------

        Option StoryProp()
        {
            var prop = Session.World.Props.Where(p => !PropKinds.IsForage(p.kind) && (!p.seen || PropKinds.IsSolid(p.kind)) && Session.Player.Near(p.x + 0.5f, p.y + 0.5f, PropDistance)).FirstOrDefault();
            if (prop == null) return null;
            switch (prop.kind)
            {
                case PropKinds.FinnTrap: return Make("Lại gần người bị kẹt", () =>
                {
                    if (!PlayTalk(PropKinds.FinnTrap)) Session.Events.Say("Cần 5 gỗ để bẩy chiếc bẫy lên.");
                });
                case PropKinds.Traveler: return Make("Mời lữ khách ăn", () => { if (!PlayTalk(PropKinds.Traveler)) game.Open(new GiftPanel(null)); });
                case PropKinds.HazelCamp: return Make("Hỏi chuyện người hái thuốc", () =>
                {
                    if (!PlayTalk(PropKinds.HazelCamp)) Session.Events.Say(Session.Story.Has("seen_tham_finn") ? "\"Đừng chạm vào nồi. Có thảo dược và hoa chuông đêm thì nấu ở bếp nhà bạn cũng được.\"" : "Người lạ đang khuấy một nồi thuốc. Ghé thăm Finn trước đã.");
                });
                default: return Make("Xem dấu chân", () =>
                {
                    Session.Director.Inspect(prop);
                    if (!PlayTalk(prop.kind + "_" + prop.number)) Session.Events.Say(BeastTrackText());
                });
            }
        }

        string BeastTrackText()
        {
            int left = Session.State.animals.nextRaidDay - Session.Clock.Day;
            return "Dấu chân thú, còn mới. " + (left > 0 ? "Đêm mai" : "Đêm nay") + " chúng sẽ tới ruộng.";
        }

        // ---------- Đồ nhặt trong rừng ----------

        PropState ForageAt(int x, int y) { return Session.World.Props.FirstOrDefault(p => PropKinds.IsForage(p.kind) && p.x == x && p.y == y); }

        PropState NearbyForage() { return Session.World.Props.FirstOrDefault(p => PropKinds.IsForage(p.kind) && Session.Player.Near(p.x + 0.5f, p.y + 0.5f, 1.2f)); }

        Option Forage(PropState prop)
        {
            if (prop == null) return null;
            string name = Session.Db.Item(prop.kind).name.ToLower();
            return Make(Session.Forage.IsOpen(prop) ? "Hái " + name : "Xem " + name + " (nở từ " + Session.Db.Balance.eveningHour + " giờ)", () => Session.Forage.Pick(prop));
        }

        // Dùng chuột hay phím cách lên đồ nhặt được. false = ô đó không có gì để nhặt.
        public bool PickAt(int x, int y)
        {
            var prop = ForageAt(x, y);
            if (prop == null) return false;
            Session.Forage.Pick(prop);
            return true;
        }

        Option Ripe(int x, int y)
        {
            var t = Session.World.Tile(x, y);
            return t != null && Session.Farming.IsRipe(t) ? Make("Thu hoạch", () => Session.Farming.Harvest(x, y)) : null;
        }

        // ---------- Công trình ----------

        Option Building(BuildingState b)
        {
            if (b == null) return null;
            var def = Session.Buildings.Def(b);
            if (b.nightsLeft == 0)
                switch (def.kind)
                {
                    case BuildingKind.Bench: return Make("Chế tạo", () => game.Open(new CraftPanel(b)));
                    case BuildingKind.Chest: return Make("Mở rương", () => game.Open(new ChestPanel(b)));
                    case BuildingKind.Stove: return Make("Nấu ăn", () => game.Open(new CraftPanel(b, true)));
                    case BuildingKind.Hall: return Make("Vào sảnh chung", () => EnterHall(b));
                }
            string name = Session.Db.Item(def.id).name.ToLower();
            return Make((Session.Buildings.IsDamaged(b) ? "Sửa " : "Xem ") + name, () => game.Open(new BuildingPanel(b)));
        }

        void EnterHall(BuildingState hall)
        {
            if (!Session.Villagers.HallIsOpen) { game.Open(new BuildingPanel(hall)); return; }
            Session.Story.Add(StoryCounters.VisitHall, 1);
            if (!PlayTalk("hall", true)) game.Open(new HallPanel());
        }

        // Bàn, bếp và rương thì đứng cạnh là dùng được, không cần quay mặt vào. Sảnh thì đứng trước cửa.
        BuildingState NearbyBuilding()
        {
            return Session.World.Buildings.FirstOrDefault(b =>
            {
                var def = Session.Buildings.Def(b);
                if (def.kind == BuildingKind.Hall) return Session.Player.Near(b.x + def.width / 2f, b.y - 0.5f, 1.6f);
                return (def.kind == BuildingKind.Bench || def.kind == BuildingKind.Chest || def.kind == BuildingKind.Stove) && Session.Player.Near(b.x + 0.5f, b.y + 0.5f, 1.6f);
            });
        }

        // ---------- Người và mèo ----------

        // Quay mặt về ai thì nói với người đó. Quay mặt về mèo thì luôn là mèo, dù có người đứng sát bên.
        // Cạnh mèo hay Cây Mẹ thì phải quay mặt về phía họ, để không che mất cửa hàng và chỗ ngủ.
        Option Villager(int targetX, int targetY)
        {
            var region = Session.World.Region;
            if (targetX == region.catX && targetY == region.catY) return null;
            // Hai người đứng chồng lên nhau thì ai đang có chuyện muốn nói được chọn trước
            var faced = Session.Villagers.FacedAt(targetX, targetY).ToList();
            var who = faced.FirstOrDefault(v => Session.Director.TalkScene(v.id) != null) ?? faced.FirstOrDefault();
            if (who == null && !Session.Player.NearCat && !Session.Player.NearMotherTree) who = Session.Villagers.Nearby;
            if (who == null) return null;
            return Make("Nói chuyện với " + who.name, () => TalkTo(who));
        }

        public void TalkTo(VillagerDef who, bool insideHall = false)
        {
            Session.Villagers.Talk(who.id);
            if (!PlayTalk(who.id, insideHall)) game.Open(new VillagerPanel(who, insideHall));
        }

        Option Cat()
        {
            return !Session.Player.NearCat ? null : Make("Nói chuyện với mèo", TalkToCat);
        }

        public void TalkToCat()
        {
            Session.Story.Add(StoryCounters.Talk + "cat", 1);
            if (!PlayTalk("cat")) game.Open(new ShopPanel());
        }

        Option MotherTree()
        {
            return !Session.Player.NearMotherTree ? null : Make("Ngủ đến sáng mai", () => game.Open(new SleepPanel()));
        }

        // ---------- Dấu trên màn hình ----------

        // Chỗ có chuyện chưa xem: dấu chân kế tiếp, người bị kẹt, ai đó có điều muốn nói
        public IEnumerable<Vector2> StorySpots()
        {
            var props = Session.World.Props;
            var next = props.Where(p => p.kind == PropKinds.BootTrack && !p.seen).OrderBy(p => p.number).FirstOrDefault()
                ?? props.FirstOrDefault(p => p.kind == PropKinds.FinnTrap);
            if (next != null) yield return new Vector2(next.x + 0.5f, next.y + 1.3f);
            foreach (var p in props)
                if (p.kind == PropKinds.BeastTrack && !p.seen || p.kind == PropKinds.Traveler || p.kind == PropKinds.HazelCamp && Session.Director.TalkScene(p.kind) != null)
                    yield return new Vector2(p.x + 0.5f, p.y + (p.kind == PropKinds.BeastTrack ? 1.3f : 1.9f));
            var region = Session.World.Region;
            if (Session.Director.TalkScene("cat") != null) yield return new Vector2(region.catX + 0.5f, region.catY + 1.5f);
            foreach (var who in Session.Villagers.Met)
            {
                if (Session.Villagers.IsAway(who.id) || Session.Director.TalkScene(who.id) == null) continue;
                var at = Session.Villagers.WalkerOf(who.id);
                yield return new Vector2(at.X, at.Y + 1.6f);
            }
            if (Session.Villagers.HallIsOpen && Session.Director.TalkScene("hall") != null)
                yield return new Vector2(Session.Villagers.Hall.x + 2.5f, Session.Villagers.Hall.y + 5f);
        }
    }
}
