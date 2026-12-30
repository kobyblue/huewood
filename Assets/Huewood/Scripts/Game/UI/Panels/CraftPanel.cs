using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Chế tạo và nấu ăn. Mở bằng phím ở đâu cũng xem được, nhưng đa số món phải đứng cạnh bàn hoặc bếp mới làm được.
    public class CraftPanel : GamePanel
    {
        const float RowHeight = 66f, RowWidth = 566f;

        readonly BuildingState station;   // bàn hoặc bếp đang dùng, null = mở bằng phím
        bool cooking;
        Vector2 scroll;

        public CraftPanel(BuildingState station = null, bool cooking = false)
        {
            this.station = station;
            this.cooking = cooking;
        }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact || input.Craft) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(640f, 440f, cooking ? "Nấu ăn" : "Chế tạo");
            var recipes = s.Crafting.Unlocked.Where(x => x.needsStove == cooking).ToList();
            var worn = cooking ? new List<ToolDef>() : s.Tools.InHand.Where(t => s.Tools.Condition(t) < 1f).ToList();
            if (recipes.Count == 0) GUI.Label(new Rect(r.x + 24f, r.y + 64f, 580f, 60f), "Chưa có công thức nào. Chặt cây, đập đá rồi quay lại xem nhé.", gui.Text);
            else GUI.Label(new Rect(r.x + 134f, r.y + 21f, 330f, 20f), Note(s), gui.Small);
            if (s.Crafting.Unlocked.Any(x => x.needsStove) && gui.Button(new Rect(r.x + 476f, r.y + 14f, 140f, 28f), cooking ? "Xem đồ chế tạo" : "Xem món ăn"))
            {
                cooking = !cooking;
                scroll = Vector2.zero;
                return;
            }

            scroll = GUI.BeginScrollView(new Rect(r.x + 24f, r.y + 56f, RowWidth + 24f, 318f), scroll, new Rect(0f, 0f, RowWidth, (recipes.Count + worn.Count) * RowHeight));
            float y = 0f;
            foreach (var t in worn) { DrawRepair(new Rect(0f, y, RowWidth, RowHeight - 6f), t, s, gui, art); y += RowHeight; }
            foreach (var recipe in recipes) { DrawRecipe(new Rect(0f, y, RowWidth, RowHeight - 6f), recipe, s, gui, art); y += RowHeight; }
            GUI.EndScrollView();

            if (gui.Button(new Rect(r.x + 456f, r.y + 388f, 160f, 36f), "Đóng")) game.Ui.Close();
            if (station != null) BuildingPanel.DrawMoveButtons(new Rect(r.x + 24f, r.y + 388f, 300f, 36f), station, game, gui);
        }

        string Note(GameSession s)
        {
            if (cooking) return s.Crafting.NearStove ? "Đang đứng cạnh bếp." : "Đứng cạnh bếp lửa thì nấu được.";
            return s.Crafting.NearBench ? "Đang đứng cạnh bàn chế tạo." : "Món có ghi (bàn) thì phải đứng cạnh bàn chế tạo.";
        }

        static void DrawRecipe(Rect row, RecipeDef recipe, GameSession s, GuiKit gui, ArtLibrary art)
        {
            var cost = s.Crafting.Cost(recipe);
            var made = s.Db.Item(recipe.outputItemId);
            gui.Fill(row, GuiKit.PaperDark);
            gui.Icon(new Rect(row.x + 10f, row.y + 10f, 40f, 40f), string.IsNullOrEmpty(recipe.outputToolId) ? art.Item(recipe.outputItemId) : art.Tool(recipe.outputToolId));
            string extra = recipe.needsBench ? " (bàn)" : made != null && made.energy > 0 ? ": +" + s.Meals.EnergyOf(made) + " năng lượng, có " + s.Inventory.Count(made.id) : "";
            GUI.Label(new Rect(row.x + 62f, row.y + 3f, 390f, 20f), s.Crafting.NameOf(recipe) + extra, gui.Bold);
            GUI.Label(new Rect(row.x + 62f, row.y + 22f, 390f, 18f), made != null && made.energy > 0 ? "Bán được " + made.sellPrice + " xu, mời dân làng ăn cũng được" : recipe.description, gui.Small);
            GUI.Label(new Rect(row.x + 62f, row.y + 40f, 390f, 18f), CostText(recipe, cost, s), s.Inventory.HasAll(cost) && s.Inventory.Money >= recipe.money ? gui.Small : gui.Warning);
            if (s.Crafting.IsOwned(recipe)) GUI.Label(new Rect(row.x + 456f, row.y + 14f, 100f, 32f), "Đã có", gui.Center);
            else if (gui.Button(new Rect(row.x + 456f, row.y + 14f, 100f, 32f), recipe.needsStove ? "Nấu" : "Làm", s.Crafting.WhyNot(recipe) == null)) s.Crafting.Craft(recipe);
        }

        static string CostText(RecipeDef recipe, List<ItemStack> cost, GameSession s)
        {
            var parts = new List<string>();
            foreach (var i in cost) parts.Add(s.Db.Item(i.id).name + " " + s.Inventory.Count(i.id) + "/" + i.count);
            if (recipe.money > 0) parts.Add(s.Inventory.Money.ToString("N0") + "/" + recipe.money + " xu");
            return string.Join(",  ", parts);
        }

        static void DrawRepair(Rect row, ToolDef tool, GameSession s, GuiKit gui, ArtLibrary art)
        {
            gui.Fill(row, GuiKit.PaperDark);
            gui.Icon(new Rect(row.x + 10f, row.y + 10f, 40f, 40f), art.Tool(tool.id));
            GUI.Label(new Rect(row.x + 62f, row.y + 3f, 380f, 20f), "Sửa " + tool.name.ToLower() + " (bàn)", gui.Bold);
            gui.Bar(new Rect(row.x + 62f, row.y + 26f, 160f, 14f), s.Tools.Condition(tool), GuiKit.Green, "");
            GUI.Label(new Rect(row.x + 62f, row.y + 42f, 380f, 18f), "Tốn " + string.Join(", ", ToolSystem.RepairCost.Select(c => c.count + " " + s.Db.Item(c.id).name.ToLower())), gui.Small);
            if (gui.Button(new Rect(row.x + 456f, row.y + 14f, 100f, 32f), "Sửa", s.Crafting.NearBench && s.Inventory.HasAll(ToolSystem.RepairCost))) s.Tools.Repair(tool);
        }
    }
}
