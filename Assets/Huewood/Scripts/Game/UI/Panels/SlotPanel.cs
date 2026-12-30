using System.Linq;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Ba ô lưu. Chơi mới thì chọn chỗ để lưu, còn không thì chọn lượt chơi để mở.
    public class SlotPanel : GamePanel
    {
        readonly GamePanel back;
        readonly bool startNew;
        readonly GameState[] saves = new GameState[SaveService.Slots];
        bool loaded;
        int overwriting = -1;   // ô đang hỏi có ghi đè không

        public SlotPanel(GamePanel back, bool startNew)
        {
            this.back = back;
            this.startNew = startNew;
        }

        public override bool HidesHud { get { return true; } }
        public override bool HoldsMessages { get { return true; } }

        public override void Cancel(GameController game)
        {
            if (overwriting >= 0) overwriting = -1;
            else game.Ui.Open(back);
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            if (!loaded) for (int i = 0; i < saves.Length; i++) saves[i] = game.PeekSlot(i);
            loaded = true;
            TitlePanel.Background(gui);
            var r = gui.Window(560f, 370f, startNew ? "Chơi mới: chọn ô lưu" : "Mở ô lưu");
            for (int i = 0; i < saves.Length; i++)
            {
                var row = new Rect(r.x + 24f, r.y + 60f + i * 82f, 512f, 74f);
                gui.Fill(row, i == game.SaveSlot && saves[i] != null && overwriting != i ? GuiKit.Orange : GuiKit.PaperDark);
                GUI.Label(new Rect(row.x + 14f, row.y + 8f, 340f, 20f), "Ô " + (i + 1) + (saves[i] == null ? ": trống" : ": ngày " + saves[i].clock.day + ", " + SeasonOf(saves[i], game)), gui.Bold);
                if (overwriting == i) { DrawOverwrite(row, i, game, gui); continue; }
                if (saves[i] != null) GUI.Label(new Rect(row.x + 14f, row.y + 31f, 340f, 36f), About(saves[i], game), gui.Small);
                if (!gui.Button(new Rect(row.x + 372f, row.y + 19f, 126f, 36f), (startNew ? "Lưu vào ô " : "Mở ô ") + (i + 1), startNew || saves[i] != null)) continue;
                if (!startNew) game.LoadSlot(i);
                else if (saves[i] != null) overwriting = i;
                else ChooseDifficulty(game, i);
                return;
            }
            if (gui.Button(new Rect(r.x + 200f, r.y + 316f, 160f, 36f), "Quay lại")) { overwriting = -1; game.Ui.Open(back); }
        }

        void DrawOverwrite(Rect row, int slot, GameController game, GuiKit gui)
        {
            GUI.Label(new Rect(row.x + 14f, row.y + 31f, 280f, 36f), "Lượt chơi trong ô này sẽ mất, không lấy lại được.", gui.Warning);
            if (gui.Button(new Rect(row.x + 304f, row.y + 19f, 98f, 36f), "Ghi đè")) ChooseDifficulty(game, slot);
            else if (gui.Button(new Rect(row.x + 408f, row.y + 19f, 90f, 36f), "Thôi")) overwriting = -1;
        }

        void ChooseDifficulty(GameController game, int slot)
        {
            overwriting = -1;
            game.Ui.Open(new DifficultyPanel(this, GameDatabase.DefaultDifficulty, id => game.StartNewGame(id, slot)));
        }

        static string SeasonOf(GameState save, GameController game)
        {
            return "mùa " + Seasons.Name((Season)((save.clock.day - 1) / game.Session.Db.Balance.seasonDays % Seasons.Count));
        }

        static string About(GameState save, GameController game)
        {
            var level = game.Session.Db.Difficulties.FirstOrDefault(d => d.id == save.difficulty);
            string chapter = save.story.flags.Contains(StoryFlags.ChapterTwoDone) ? "Xong chương 2" : save.story.flags.Contains(StoryFlags.ChapterTwoStart) ? "Chương 2" : "Chương 1";
            return chapter + ", mức " + (level == null ? "thường" : level.name.ToLower()) + "\n" + save.inventory.money.ToString("N0") + " xu, " + save.villagers.Count + " dân làng";
        }
    }
}
