using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    // Đoạn mở đầu 21 giờ, vẽ theo trạng thái của Prologue
    public class ProloguePanel : GamePanel
    {
        const float ArtWidth = 240f, ArtHeight = 135f, Floor = 118f, Cut = 20f;   // theo điểm ảnh của hình nền. Cut: phần trên bị cắt, để chừa chỗ cho khung thoại ở dưới

        static readonly Vector2 Corner = Vector2.zero;
        readonly Prologue story;
        readonly Sprite office = ArtPair.ToSprite(PixelArt.Office(true), Corner), officeByDay = ArtPair.ToSprite(PixelArt.Office(false), Corner), street = ArtPair.ToSprite(PixelArt.Street(), Corner);
        readonly Sprite clock = ArtPair.ToSprite(PixelArt.Clock(true), Corner), clockByDay = ArtPair.ToSprite(PixelArt.Clock(false), Corner), paw = ArtPair.ToSprite(PixelArt.Paw(), Corner);
        readonly Sprite truck = ArtPair.ToSprite(PixelArt.Truck(), Corner), shoe = ArtPair.ToSprite(PixelArt.ThingIcon("small_shoe"), Corner);
        bool walking;
        float entered = -1f;
        Prologue.Place shownPlace;
        int shownDay;

        public ProloguePanel(GameSession session) { story = new Prologue(session); }

        public Prologue Story { get { return story; } }

        public override bool HidesHud { get { return true; } }
        public override bool HoldsMessages { get { return true; } }
        public override void Cancel(GameController game) { }

        public override void Update(GameController game, PlayerInput input, float dt)
        {
            walking = false;
            if (story.Dialogue != null) DialogueBox.Update(story.Dialogue, input, () => Step(game));
            else
            {
                walking = input.Move.x != 0f;
                story.Move(input.Move.x, dt);
                if (input.Next) story.Interact();
            }
            if (story.Finished) game.FinishPrologue();
        }

        void Step(GameController game)
        {
            game.Session.Events.Play(Sound.Talk);
            story.AfterDialogueInput();
            if (story.Finished) game.FinishPrologue();
        }

        public override void Draw(GameController game, GuiKit gui, ArtLibrary art)
        {
            if (entered < 0f || shownPlace != story.Where || shownDay != story.Day) { entered = Time.time; shownPlace = story.Where; shownDay = story.Day; }
            gui.Fill(new Rect(0f, 0f, GuiKit.Width, GuiKit.Height), story.Where == Prologue.Place.White ? new Color(0.97f, 0.96f, 0.92f) : Color.black);

            // Hình nền giữ đúng tỉ lệ, phủ kín chiều cao
            float k = GuiKit.Height / ArtHeight, x0 = (GuiKit.Width - ArtWidth * k) / 2f;
            if (story.Where == Prologue.Place.Office) DrawOffice(gui, art, k, x0);
            else if (story.Where == Prologue.Place.Street) DrawStreet(gui, art, k, x0);
            else if (story.Where == Prologue.Place.White) Figure(gui, art.Player[0, 0], 50f, k, x0, false);

            float fade = 1f - Mathf.Clamp01((Time.time - entered) / 0.8f);
            if (fade > 0f) gui.Fill(new Rect(0f, 0f, GuiKit.Width, GuiKit.Height), new Color(0f, 0f, 0f, fade));

            // Vẽ trước khung thoại: khung thoại nhận mọi cú bấm trên màn hình, nút vẽ sau nó sẽ không bấm được
            if (story.CanSkip && gui.Button(new Rect(GuiKit.Width - 116f, 14f, 100f, 28f), "Bỏ qua"))
            {
                story.Skip();
                if (story.Finished) game.FinishPrologue();
                return;
            }
            if (story.Dialogue != null) DialogueBox.Draw(story.Dialogue, gui, art, () => Step(game));
            else DrawTask(gui);
        }

        // Cột thời gian, việc cần làm
        void DrawTask(GuiKit gui)
        {
            string text = null;
            switch (story.Goal)
            {
                case Prologue.Spot.Desk: text = "Đóng dấu giấy tờ (còn " + story.Papers + ")"; break;
                case Prologue.Spot.Tray: text = "Xếp giấy vào khay"; break;
                case Prologue.Spot.Switch: text = "Tắt đèn"; break;
                case Prologue.Spot.Door: text = "Mở cửa"; break;
            }
            if (text == null) return;
            var r = new Rect(GuiKit.Width / 2f - 170f, GuiKit.Height - 62f, 340f, 42f);
            gui.Box(r);
            GUI.Label(r, story.AtGoal ? "[E] " + text : text + "   (A, D để đi)", gui.Toast);
        }

        static Rect Place(float x, float y, float w, float h, float k, float x0) { return new Rect(x0 + x * k, (y - Cut) * k, w * k, h * k); }

        static float PixelX(float x) { return x * ArtWidth / 100f; }

        // x: 0 đến 100. Người cao 40 điểm ảnh.
        static void Figure(GuiKit gui, ArtPair art, float x, float k, float x0, bool flip)
        {
            const float w = 32f, h = 40f;
            gui.Picture(Place(PixelX(x) - w / 2f, Floor - h, w, h, k, x0), art.Color, flip);
        }

        void DrawOffice(GuiKit gui, ArtLibrary art, float k, float x0)
        {
            // Ba ngày sau: buổi sáng, tới lúc tắt đèn thì lại là 21 giờ
            bool night = story.Day == 0 || story.LightsOff;
            gui.Picture(Place(0f, 0f, ArtWidth, ArtHeight, k, x0), night ? office : officeByDay);
            gui.Picture(Place(158f, 28f, 22f, 22f, k, x0), night ? clock : clockByDay);
            for (int i = 0; i < story.Papers; i++) gui.Fill(Place(86f + i % 2, 76f - i * 1.5f, 14f, 1.2f, k, x0), new Color(0.96f, 0.95f, 0.90f));
            for (int i = 0; i < story.Stamped; i++)
            {
                float px = story.Stacked ? 129f : 145f, py = story.Stacked ? 72f : 76f;
                gui.Fill(Place(px, py - i * 1.5f, story.Stacked ? 12f : 6f, 1.2f, k, x0), new Color(0.90f, 0.78f, 0.74f));
            }
            if (story.Day == 1) gui.Picture(Place(121f, 78f, 6f, 6f, k, x0), paw);
            if (story.Day == 3) gui.Fill(Place(210f, 48f, 22f, 52f, k, x0), new Color(1f, 0.95f, 0.78f));
            if (HasColleague) Figure(gui, story.Day == 2 ? art.Faceless : art.Colleague, 80f, k, x0, false);

            int step = walking ? 1 + (int)(Time.time * 7f) % 2 : 0;
            bool working = story.AtGoal && story.Goal == Prologue.Spot.Desk;
            Figure(gui, art.Player[working ? 1 : walking ? 2 : 0, step], story.X, k, x0, walking && story.FacingLeft);
            if (story.LightsOff) gui.Fill(new Rect(0f, 0f, GuiKit.Width, GuiKit.Height), new Color(0.03f, 0.04f, 0.10f, 0.72f));
            if (story.Goal != Prologue.Spot.None && !story.AtGoal) DrawArrow(gui, PixelX(Prologue.PositionOf(story.Goal)), k, x0);
        }

        // Đồng nghiệp chỉ đứng ở cửa trong lúc nói chuyện
        bool HasColleague
        {
            get { return story.Dialogue != null && (story.Dialogue.Scene.Id == "mo_dau_van_phong" || story.Dialogue.Scene.Id == "mo_dau_ngay_1" || story.Dialogue.Scene.Id == "mo_dau_ngay_2"); }
        }

        static void DrawArrow(GuiKit gui, float x, float k, float x0)
        {
            float y = 50f + Mathf.Sin(Time.time * 5f) * 2f;
            for (int i = 0; i < 4; i++) gui.Fill(Place(x - 4f + i, y + i * 2f, 8f - i * 2f, 2f, k, x0), GuiKit.Orange);
        }

        void DrawStreet(GuiKit gui, ArtLibrary art, float k, float x0)
        {
            gui.Picture(Place(0f, 0f, ArtWidth, ArtHeight, k, x0), street);
            if (story.Day == 3)
            {
                gui.Picture(Place(118f, 90f, 24f, 24f, k, x0), art.Cat[0].Color);
                gui.Picture(Place(152f, 84f, 12f, 12f, k, x0), shoe);
            }
            else
            {
                // Xe tải tới gần dần, nhưng luôn dừng lại chờ người chơi chọn
                float near = Mathf.Clamp01((Time.time - entered) / 6f);
                gui.Fill(Place(0f, 98f, 196f - near * 26f, 26f, k, x0), new Color(1f, 0.95f, 0.65f, 0.05f + near * 0.10f));
                gui.Picture(Place(200f - near * 26f, 92f, 46f, 28f, k, x0), truck);
                gui.Picture(Place(104f, 94f, 24f, 24f, k, x0), art.Cat[0].Color);
                gui.Picture(Place(132f, 88f, 24f, 30f, k, x0), art.Child.Color);
            }
            gui.Picture(Place(PixelX(story.X) - 16f, 56f, 32f, 40f, k, x0), art.Player[2, 0].Color);
        }
    }
}
