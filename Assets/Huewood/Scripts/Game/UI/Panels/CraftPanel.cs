using System.Collections.Generic;
using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Chế tạo. Mở bằng phím C ở đâu cũng xem được, nhưng đa số món phải đứng cạnh bàn mới làm được.
    public class CraftPanel : GamePanel
    {
        const float RowHeight = 66f, RowWidth = 566f;

        readonly BuildingState bench;   // null = mở bằng phím C
        Vector2 scroll;

        public CraftPanel(BuildingState bench = null) { this.bench = bench; }

        public override void Update(GameController game, PlayerInput input, float dt) { if (input.Interact || input.Craft) game.Ui.Close(); }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            var r = gui.Window(640f, 440f, "Chế tạo");
            var recipes = s.Crafting.Unlocked.ToList();
            var worn = s.Tools.InHand.Where(t => s.Tools.Condition(t) < 1f).ToList();

            if (recipes.Count == 0) GUI.Label(new Rect(r.x + 24f, r.y + 64f, 580f, 60f), "Chưa có công thức nào. Chặt cây, đập đá rồi quay lại xem nhé.", gui.Text);
            else GUI.Label(new Rect(r.x + 150f, r.y + 20f, 466f, 20f), s.Crafting.NearBench ? "Đang đứng cạnh bàn chế tạo." : "Món có ghi (bàn) thì phải đứng cạnh bàn chế tạo.", gui.Small);

            scroll = GUI.BeginScrollView(new Rect(r.x + 24f, r.y + 56f, RowWidth + 24f, 318f), scroll, new Rect(0f, 0f, RowWidth, (recipes.Count + worn.Count) * RowHeight));
            float y = 0f;
            foreach (var t in worn) { DrawRepair(new Rect(0f, y, RowWidth, RowHeight - 6f), t, s, gui, art); y += RowHeight; }
            foreach (var recipe in recipes) { DrawRecipe(new Rect(0f, y, RowWidth, RowHeight - 6f), recipe, s, gui, art); y += RowHeight; }
            GUI.EndScrollView();

            if (gui.Button(new Rect(r.x + 456f, r.y + 388f, 160f, 36f), "Đóng")) game.Ui.Close();
            if (bench != null) BuildingPanel.DrawMoveButtons(new Rect(r.x + 24f, r.y + 388f, 300f, 36f), bench, game, gui);
        }

        static void DrawRecipe(Rect row, RecipeDef recipe, GameSession s, GuiKit gui, ArtLibrary art)
        {
            gui.Fill(row, GuiKit.PaperDark);
            gui.Icon(new Rect(row.x + 10f, row.y + 10f, 40f, 40f), string.IsNullOrEmpty(recipe.outputToolId) ? art.Item(recipe.outputItemId) : art.Tool(recipe.outputToolId));
            GUI.Label(new Rect(row.x + 62f, row.y + 3f, 380f, 20f), s.Crafting.NameOf(recipe) + (recipe.needsBench ? " (bàn)" : ""), gui.Bold);
            GUI.Label(new Rect(row.x + 62f, row.y + 22f, 390f, 18f), recipe.description, gui.Small);
            GUI.Label(new Rect(row.x + 62f, row.y + 40f, 390f, 18f), CostText(recipe, s), s.Inventory.HasAll(recipe.ingredients) && s.Inventory.Money >= recipe.money ? gui.Small : gui.Warning);
            if (s.Crafting.IsOwned(recipe)) GUI.Label(new Rect(row.x + 456f, row.y + 14f, 100f, 32f), "Đã có", gui.Center);
            else if (gui.Button(new Rect(row.x + 456f, row.y + 14f, 100f, 32f), "Làm", s.Crafting.WhyNot(recipe) == null)) s.Crafting.Craft(recipe);
        }

        static string CostText(RecipeDef recipe, GameSession s)
        {
            var parts = new List<string>();
            foreach (var i in recipe.ingredients) parts.Add(s.Db.Item(i.id).name + " " + s.Inventory.Count(i.id) + "/" + i.count);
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
