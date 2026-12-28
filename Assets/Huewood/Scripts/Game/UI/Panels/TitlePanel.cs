using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    public class TitlePanel : GamePanel
    {
        readonly Texture2D logo = Resources.Load<Texture2D>("huewood-logo");

        public override bool HidesHud { get { return true; } }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            gui.Fill(new Rect(0f, 0f, GuiKit.Width, GuiKit.Height), new Color(0.08f, 0.094f, 0.122f));
            if (logo != null)
            {
                const float w = 460f;
                GUI.DrawTexture(new Rect((GuiKit.Width - w) / 2f, 62f, w, w * logo.height / logo.width), logo);
            }
            else GUI.Label(new Rect(0f, 200f, GuiKit.Width, 40f), "HUEWOOD: KHU RỪNG VÔ SẮC", gui.Hint);

            string label = game.Session.Story.Has(StoryFlags.IntroSeen) ? "Chơi tiếp ngày " + game.Session.Clock.Day : "Bắt đầu";
            if (gui.Button(new Rect(GuiKit.Width / 2f - 110f, 420f, 220f, 42f), label)) game.LeaveTitle();
        }

        public override void Cancel(GameController game) { game.LeaveTitle(); }
    }
}
