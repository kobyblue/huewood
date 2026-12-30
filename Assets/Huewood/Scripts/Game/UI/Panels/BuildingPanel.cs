using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Xem, sửa, dời hoặc cất một công trình đã đặt
    public class BuildingPanel : GamePanel
    {
        readonly BuildingState building;

        public BuildingPanel(BuildingState building) { this.building = building; }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var def = s.Buildings.Def(building);
            var r = gui.Window(420f, 216f, s.Db.Item(def.id).name);
            gui.Portrait(new Rect(r.x + 24f, r.y + 58f, 84f, 84f), building.nightsLeft > 0 ? art.Scaffold(def.width) : art.Building(def.id, s.Buildings.IsDamaged(building)));
            if (def.durability > 0)
            {
                gui.Bar(new Rect(r.x + 126f, r.y + 62f, 270f, 18f), building.hp / (float)def.durability, GuiKit.Green, "Độ bền " + building.hp + "/" + def.durability);
                if (s.Buildings.IsDamaged(building))
                {
                    string cost = def.repairAmount + " " + s.Db.Item(def.repairItemId).name.ToLower();
                    if (gui.Button(new Rect(r.x + 126f, r.y + 94f, 270f, 32f), "Sửa (" + cost + ")", s.Inventory.Count(def.repairItemId) >= def.repairAmount)) s.Buildings.Repair(building);
                }
                else GUI.Label(new Rect(r.x + 126f, r.y + 92f, 270f, 40f), "Còn nguyên vẹn.", gui.Text);
            }
            else if (def.kind == BuildingKind.House)
            {
                var owner = s.Villagers.Owner(building);
                GUI.Label(new Rect(r.x + 126f, r.y + 62f, 270f, 70f),
                    building.nightsLeft > 0 ? "Đang dựng. Ngủ một đêm là xong." : owner != null ? "Nhà của " + owner.name + "." : "Nhà trống, đang đợi người dọn vào.", gui.Text);
            }
            else GUI.Label(new Rect(r.x + 126f, r.y + 58f, 270f, 96f), About(def, s), gui.Text);
            DrawMoveButtons(new Rect(r.x + 24f, r.y + 160f, 260f, 36f), building, game, gui);
            if (gui.Button(new Rect(r.x + 296f, r.y + 160f, 100f, 36f), "Đóng")) game.Ui.Close();
        }

        string About(BuildingDef def, GameSession s)
        {
            if (building.nightsLeft > 0) return "Đang dựng. Còn " + building.nightsLeft + " đêm nữa là xong.";
            if (def.kind == BuildingKind.Foundation)
                return s.Story.Has("met_oliver") ? "Móng đã sẵn sàng. Làm sảnh chung ở bàn chế tạo, rồi cầm nó đứng cạnh đây để dựng." : "Móng đã sẵn sàng.";
            if (def.kind == BuildingKind.Hall) return "Từ " + s.Db.Balance.eveningHour + " giờ, mọi người tụ về đây. Lúc này sảnh còn vắng.";
            return s.Db.Item(def.id).description;
        }

        // Hai nút dời và cất, dùng chung với bảng chế tạo và bảng rương
        public static void DrawMoveButtons(Rect r, BuildingState b, GameController game, GuiKit gui)
        {
            float w = (r.width - 8f) / 2f;
            if (gui.Button(new Rect(r.x, r.y, w, r.height), "Dời chỗ")) game.StartMoving(b);
            if (gui.Button(new Rect(r.x + w + 8f, r.y, w, r.height), "Cất vào túi", game.Session.Buildings.WhyNotPickUp(b) == null) && game.Session.Buildings.PickUp(b)) game.Ui.Close();
        }
    }
}
