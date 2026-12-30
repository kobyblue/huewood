using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Cờ ca rô với một dân làng. Bạn đi trước, quân X.
    public class CaroPanel : GamePanel
    {
        const float Cell = 29f, ThinkSeconds = 0.55f;

        static readonly Color Mine = new Color(0.80f, 0.30f, 0.26f), Theirs = new Color(0.24f, 0.42f, 0.66f);

        readonly VillagerDef who;
        readonly System.Random rng = new System.Random();
        CaroGame board;
        float thinking;
        bool counted, gained;

        public CaroPanel(VillagerDef who)
        {
            this.who = who;
            board = new CaroGame(rng);
        }

        public override void Cancel(GameController game) { game.Ui.Open(new HallPanel()); }

        public override void Update(GameController game, PlayerInput input, float dt)
        {
            if (!board.Over && board.Turn == CaroGame.Villager && (thinking += dt) >= ThinkSeconds)
            {
                board.VillagerMove();
                thinking = 0f;
                game.Session.Events.Play(Sound.Stone);
            }
            if (!board.Over || counted) return;
            counted = true;
            gained = game.Session.Villagers.PlayedCaro(who.id);
            if (board.Winner == CaroGame.Player) game.Session.Events.Play(Sound.Quest);
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            var s = game.Session;
            const float size = CaroGame.Size * Cell;
            var r = gui.Window(size + 232f, size + 72f, "Cờ ca rô");
            var origin = new Vector2(r.x + 20f, r.y + 54f);
            gui.Fill(new Rect(origin.x - 3f, origin.y - 3f, size + 6f, size + 6f), GuiKit.Ink);
            for (int y = 0; y < CaroGame.Size; y++)
            for (int x = 0; x < CaroGame.Size; x++) DrawCell(new Rect(origin.x + x * Cell, origin.y + y * Cell, Cell - 1f, Cell - 1f), x, y, s, gui);

            float side = origin.x + size + 16f;
            gui.Fill(new Rect(side, origin.y, 176f, 110f), GuiKit.PaperDark);
            gui.Portrait(new Rect(side + 40f, origin.y + 6f, 96f, 98f), art.Villager(who.id, s.Villagers.Wearing(who.id))[0, 0]);
            GUI.Label(new Rect(side, origin.y + 118f, 176f, 22f), who.name + " (quân O)", gui.Bold);
            GUI.Label(new Rect(side, origin.y + 144f, 176f, 80f), Status(), gui.Text);
            GUI.Label(new Rect(side, origin.y + 228f, 176f, 54f), "5 quân liền nhau, ngang, dọc hoặc chéo là thắng.", gui.Small);
            if (gui.Button(new Rect(side, origin.y + size - 78f, 176f, 34f), "Ván mới"))
            {
                board = new CaroGame(rng);
                counted = false;
                thinking = 0f;
            }
            if (gui.Button(new Rect(side, origin.y + size - 36f, 176f, 34f), "Nghỉ chơi")) Cancel(game);
        }

        string Status()
        {
            if (!board.Over) return board.Turn == CaroGame.Player ? "Tới lượt bạn." : who.name + " đang nghĩ...";
            string result = board.Winner == CaroGame.Player ? "Bạn thắng!" : board.Winner == CaroGame.Villager ? who.name + " thắng." : "Hòa, hết chỗ rồi.";
            return result + (gained ? " Hai người thân hơn một chút." : "");
        }

        void DrawCell(Rect r, int x, int y, GameSession s, GuiKit gui)
        {
            bool last = board.LastX == x && board.LastY == y;
            gui.Fill(r, board.IsWinning(x, y) ? new Color(1f, 0.86f, 0.45f) : last ? GuiKit.PaperDark : GuiKit.Paper);
            int stone = board.At(x, y);
            if (stone == CaroGame.Player)
                for (int i = 0; i < 9; i++)
                {
                    gui.Fill(new Rect(r.x + 5f + i * 2f, r.y + 5f + i * 2f, 3f, 3f), Mine);
                    gui.Fill(new Rect(r.x + 21f - i * 2f, r.y + 5f + i * 2f, 3f, 3f), Mine);
                }
            else if (stone == CaroGame.Villager)
            {
                gui.Fill(new Rect(r.x + 8f, r.y + 4f, 12f, 20f), Theirs);
                gui.Fill(new Rect(r.x + 4f, r.y + 8f, 20f, 12f), Theirs);
                gui.Fill(new Rect(r.x + 9f, r.y + 9f, 10f, 10f), GuiKit.Paper);
            }
            else if (!board.Over && board.Turn == CaroGame.Player && GUI.Button(r, GUIContent.none, GUIStyle.none) && board.Play(x, y)) s.Events.Play(Sound.Stone);
        }
    }
}
