using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Đoạn mở đầu 21 giờ: văn phòng, con đường, hai lựa chọn.
    // Người chơi đi ngang trong một căn phòng rộng 100 đơn vị và làm từng việc theo thứ tự.
    public class Prologue
    {
        public enum Place { Office, Street, White, Black }
        public enum Spot { None, Desk, Tray, Switch, Door }

        const float Width = 100f, Speed = 34f, Reach = 7f;
        const string ChoiceScene = "mo_dau_con_duong";

        class Step
        {
            public Place? Go;
            public int Day;
            public string Scene;
            public Spot Spot;
            public int Times;
            public string EachScene;     // cảnh nhỏ sau mỗi lần làm, tên thêm _1, _2...
            public Action Do;
        }

        readonly GameSession session;
        readonly Queue<Step> steps = new Queue<Step>();
        Step current;

        public Place Where { get; private set; }
        public int Day { get; private set; }        // 0 = tối đầu tiên, 1 đến 3 = ba ngày kỳ lạ
        public float X { get; private set; }
        public bool FacingLeft { get; private set; }
        public int Stamped { get; private set; }    // số tờ đã đóng dấu hôm nay
        public int Papers { get; private set; }     // số tờ còn trên bàn
        public bool Stacked { get; private set; }   // đã xếp vào khay
        public bool LightsOff { get; private set; }
        public DialogueRunner Dialogue { get; private set; }
        public bool Finished { get; private set; }

        public Prologue(GameSession session)
        {
            this.session = session;
            Go(Place.Office, 0);
            Scene("mo_dau_van_phong");
            Work(5, "mo_dau_to");
            Scene("mo_dau_tat_den");
            Go(Place.Street, 0);
            Scene(ChoiceScene);
            steps.Enqueue(new Step { Do = Branch });
            Continue();
        }

        void Go(Place place, int day) { steps.Enqueue(new Step { Go = place, Day = day }); }
        void Scene(string id) { steps.Enqueue(new Step { Scene = id }); }
        void Do(Spot spot, int times, string each = null) { steps.Enqueue(new Step { Spot = spot, Times = times, EachScene = each }); }

        void Work(int papers, string each = null)
        {
            Do(Spot.Desk, papers, each);
            Do(Spot.Tray, 1);
            Do(Spot.Switch, 1);
        }

        void Branch()
        {
            if (session.Story.Has(StoryFlags.SavedChild))
            {
                Go(Place.White, 0);
                Scene("mo_dau_cuu");
            }
            else
            {
                Go(Place.Black, 0);
                Scene("mo_dau_khong_cuu");
                Go(Place.Office, 1);
                Scene("mo_dau_ngay_1");
                Work(3);
                Go(Place.Office, 2);
                Scene("mo_dau_ngay_2");
                Work(3);
                Scene("mo_dau_dong_ho");
                Go(Place.Office, 3);
                Scene("mo_dau_ngay_3");
                Do(Spot.Door, 1);
                Go(Place.Street, 3);
                Scene("mo_dau_chiec_giay");
            }
            steps.Enqueue(new Step { Do = Finish });
        }

        void Finish()
        {
            Finished = true;
            session.Energy.Refill();
            session.Story.Set(StoryFlags.IntroSeen);
        }

        void Continue()
        {
            Dialogue = null;
            while (true)
            {
                if (steps.Count == 0) { current = null; return; }
                current = steps.Dequeue();
                if (current.Do != null) { current.Do(); continue; }
                if (current.Go != null)
                {
                    Where = current.Go.Value;
                    Day = current.Day;
                    X = Where == Place.Street ? 22f : 14f;
                    FacingLeft = false;
                    Stamped = 0;
                    Papers = Where == Place.Office && Day < 3 ? (Day == 0 ? 5 : 3) : 0;
                    Stacked = LightsOff = false;
                    continue;
                }
                if (current.Scene != null) Dialogue = session.Director.Play(current.Scene);
                return;
            }
        }

        // ---------- Điều khiển ----------

        public Spot Goal { get { return current != null && Dialogue == null ? current.Spot : Spot.None; } }

        public static float PositionOf(Spot spot) { return spot == Spot.Desk ? 40f : spot == Spot.Tray ? 56f : spot == Spot.Switch ? 80f : 92f; }

        public bool AtGoal { get { return Goal != Spot.None && Math.Abs(X - PositionOf(Goal)) <= Reach; } }

        public void Move(float direction, float dt)
        {
            if (Dialogue != null || Where != Place.Office || direction == 0f) return;
            FacingLeft = direction < 0f;
            X = Math.Max(5f, Math.Min(Width - 5f, X + Math.Sign(direction) * Speed * dt));
        }

        public void Interact()
        {
            if (!AtGoal) return;
            switch (current.Spot)
            {
                case Spot.Desk:
                    Stamped++;
                    Papers--;
                    session.Events.Play(Sound.Stamp);
                    break;
                case Spot.Tray: Stacked = true; session.Events.Play(Sound.Plant); break;
                case Spot.Switch: LightsOff = true; session.Events.Play(Sound.Stamp); break;
            }
            string each = current.EachScene == null ? null : current.EachScene + "_" + Stamped;
            if (each != null && session.Director.HasScene(each)) Dialogue = session.Director.Play(each);
            current.Times--;
            if (current.Times <= 0 && Dialogue == null) Continue();
        }

        // Gọi sau mỗi lần người chơi bấm qua một câu thoại
        public void AfterDialogueInput()
        {
            if (Dialogue == null || !Dialogue.Done) return;
            Dialogue = null;
            if (current.Scene != null || current.Times <= 0) Continue();
        }

        // Bỏ qua phần đang xem: tới thẳng đoạn chọn, hoặc tới khu rừng nếu đã chọn rồi
        public void Skip()
        {
            while (!Finished && !(current.Scene == ChoiceScene))
            {
                if (Dialogue == null) { Continue(); continue; }
                while (!Dialogue.Done)
                    if (Dialogue.Choices.Count > 0) Dialogue.Choose(0);
                    else Dialogue.Next();
                if (current.Scene != null || current.Times <= 0) Continue();
                else Dialogue = null;
            }
            while (!Finished && Dialogue != null && Dialogue.Choices.Count == 0) Dialogue.Next();
        }

        public bool CanSkip { get { return !Finished && !(current.Scene == ChoiceScene && Dialogue != null && Dialogue.Choices.Count > 0); } }
    }
}
