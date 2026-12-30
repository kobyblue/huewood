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
            return Prop() ?? Ripe(targetX, targetY) ?? Building(Session.World.BuildingAt(targetX, targetY))
                ?? Villager(targetX, targetY) ?? Cat() ?? MotherTree() ?? Building(NearbyBuilding());
        }

        static Option Make(string text, Action run) { return new Option { Text = "[E] " + text, Do = run }; }

        // Diễn cảnh đang chờ của một người hay một vật. false = không có cảnh nào.
        bool PlayTalk(string who)
        {
            var scene = Session.Director.TalkScene(who);
            if (scene == null) return false;
            game.Open(new DialoguePanel(Session.Director.Play(scene.Id)));
            return true;
        }

        Option Prop()
        {
            var prop = Session.World.Props.FirstOrDefault(p => (!p.seen || p.kind == PropKinds.FinnTrap) && Session.Player.Near(p.x + 0.5f, p.y + 0.5f, PropDistance));
            if (prop == null) return null;
            if (prop.kind == PropKinds.FinnTrap) return Make("Lại gần người bị kẹt", () =>
            {
                if (!PlayTalk(PropKinds.FinnTrap)) Session.Events.Say("Cần 5 gỗ để bẩy chiếc bẫy lên.");
            });
            return Make("Xem dấu chân", () =>
            {
                Session.Director.Inspect(prop);
                if (!PlayTalk(prop.kind + "_" + prop.number)) Session.Events.Say(BeastTrackText());
            });
        }

        string BeastTrackText()
        {
            int left = Session.State.animals.nextRaidDay - Session.Clock.Day;
            return "Dấu chân thú, còn mới. " + (left > 0 ? "Đêm mai" : "Đêm nay") + " chúng sẽ tới ruộng.";
        }

        Option Ripe(int x, int y)
        {
            var t = Session.World.Tile(x, y);
            return t != null && Session.Farming.IsRipe(t) ? Make("Thu hoạch", () => Session.Farming.Harvest(x, y)) : null;
        }

        Option Building(BuildingState b)
        {
            if (b == null) return null;
            var def = Session.Buildings.Def(b);
            if (b.nightsLeft == 0 && def.kind == BuildingKind.Bench) return Make("Chế tạo", () => game.Open(new CraftPanel(b)));
            if (b.nightsLeft == 0 && def.kind == BuildingKind.Chest) return Make("Mở rương", () => game.Open(new ChestPanel(b)));
            string name = Session.Db.Item(def.id).name.ToLower();
            return Make((Session.Buildings.IsDamaged(b) ? "Sửa " : "Xem ") + name, () => game.Open(new BuildingPanel(b)));
        }

        // Bàn và rương thì đứng cạnh là dùng được, không cần quay mặt vào
        BuildingState NearbyBuilding()
        {
            return Session.World.Buildings.FirstOrDefault(b =>
            {
                var kind = Session.Buildings.Def(b).kind;
                return (kind == BuildingKind.Bench || kind == BuildingKind.Chest) && Session.Player.Near(b.x + 0.5f, b.y + 0.5f, 1.6f);
            });
        }

        // Dân làng đứng cạnh mèo hay Cây Mẹ thì phải quay mặt về phía họ, để không che mất cửa hàng và chỗ ngủ
        Option Villager(int targetX, int targetY)
        {
            var who = Session.Villagers.Nearby;
            if (who == null) return null;
            if (Session.Player.NearCat || Session.Player.NearMotherTree)
            {
                var at = Session.Villagers.WalkerOf(who.id);
                if (Mathf.Abs(at.X - targetX - 0.5f) > 0.8f || Mathf.Abs(at.Y - targetY - 0.4f) > 0.8f) return null;
            }
            return Make("Nói chuyện với " + who.name, () =>
            {
                Session.Story.Add(StoryCounters.Talk + who.id, 1);
                if (!PlayTalk(who.id)) game.Open(new VillagerPanel(who));
            });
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

        // Chỗ có chuyện chưa xem, để đánh dấu trên màn hình: dấu chân kế tiếp, người bị kẹt, mèo có điều muốn nói
        public IEnumerable<Vector2> StorySpots()
        {
            var props = Session.World.Props;
            var next = props.Where(p => p.kind == PropKinds.BootTrack && !p.seen).OrderBy(p => p.number).FirstOrDefault()
                ?? props.FirstOrDefault(p => p.kind == PropKinds.FinnTrap);
            if (next != null) yield return new Vector2(next.x + 0.5f, next.y + 1.3f);
            foreach (var p in props) if (p.kind == PropKinds.BeastTrack && !p.seen) yield return new Vector2(p.x + 0.5f, p.y + 1.3f);
            var region = Session.World.Region;
            if (Session.Director.TalkScene("cat") != null) yield return new Vector2(region.catX + 0.5f, region.catY + 1.5f);
        }
    }
}
