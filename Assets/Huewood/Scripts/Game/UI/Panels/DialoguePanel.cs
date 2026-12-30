using Huewood.Core;

namespace Huewood.Game
{
    // Một cảnh hội thoại trong rừng
    public class DialoguePanel : GamePanel
    {
        readonly DialogueRunner run;
        readonly bool insideHall;

        public DialoguePanel(DialogueRunner run, bool insideHall = false)
        {
            this.run = run;
            this.insideHall = insideHall;
        }

        public override bool HidesHud { get { return true; } }
        public override bool HoldsMessages { get { return true; } }

        public override void Update(GameController game, PlayerInput input, float dt)
        {
            if (run.Done) game.Ui.Close();   // cảnh chỉ có lệnh, không có câu nào
            else DialogueBox.Update(run, input, () => Step(game));
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            if (insideHall) HallPanel.DrawRoom(game, gui, art);
            DialogueBox.Draw(run, gui, art, () => Step(game));
        }

        public override void Cancel(GameController game)
        {
            if (run.Choices.Count > 0) return;
            run.Next();
            Step(game);
        }

        void Step(GameController game)
        {
            game.Session.Events.Play(Sound.Talk);
            if (run.Done) game.Ui.Close();
        }
    }
}
