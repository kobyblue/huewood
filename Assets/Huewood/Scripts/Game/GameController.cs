using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    public enum Facing { Down, Up, Right, Left }

    // Vòng lặp chính: đọc điều khiển, gọi luật chơi, cập nhật hình và giao diện
    public class GameController : MonoBehaviour
    {
        const float RepeatDelay = 0.24f;

        public GameSession Session { get; private set; }
        public GameUi Ui { get; private set; }
        public int SelectedSlot { get; set; }

        GameDatabase db;
        ArtLibrary art;
        SaveService saves;
        SoundPlayer sounds;
        PlayerInput input;
        CameraRig cameraRig;
        WorldView world;

        Facing facing;
        int targetX, targetY;
        float nextUse;
        bool needRelease;        // sau khi bị báo lỗi phải thả nút ra rồi bấm lại
        Vector3 lastMouse;
        float mouseActiveUntil;

        public void Init(ContentCatalog content)
        {
            db = content.Database;
            art = new ArtLibrary(content);
            saves = new SaveService(Application.persistentDataPath);
            sounds = new SoundPlayer(gameObject);
            input = new PlayerInput();
            cameraRig = new CameraRig(art.White);
            Ui = new GameUi(this, art);

            Begin(saves.Load(db) ?? NewState());
            Ui.Open(new TitlePanel());
        }

        GameState NewState() { return GameSession.NewGame(db, System.Environment.TickCount); }

        void Begin(GameState state)
        {
            if (world != null) world.Destroy();
            Session = new GameSession(db, state);
            world = new WorldView(Session, art);

            Session.Events.Subscribe<MessageShown>(e => Ui.Hud.ShowMessage(e.Text));
            Session.Events.Subscribe<SoundPlayed>(e =>
            {
                sounds.Play(e.Sound);
                if (e.Sound == Sound.Error) needRelease = true;
            });
            // Đăng ký sau cùng, nên lúc lưu thì mọi hệ thống đã sang ngày mới xong
            Session.Events.Subscribe<DayStarted>(e =>
            {
                Ui.Hud.ShowMessage(e.Message);
                needRelease = true;
                facing = Facing.Down;
                Save();
            });

            facing = Facing.Down;
            SelectedSlot = 0;
            cameraRig.Follow(Session, true);
        }

        void Update()
        {
            if (Session == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool walking = false;

            if (input.Cancel) Ui.Cancel();
            else if (!Ui.IsOpen)
            {
                walking = Walk(dt);
                SelectedSlot = input.ChooseSlot(SelectedSlot, Session.Toolbar.Count);
                UpdateTarget();
                UseTarget();
                if (input.Interact) Interact();
                Session.Clock.Tick(dt);
            }
            else if (input.Interact && Ui.Current is ShopPanel) Ui.Close();

            world.SetTarget(targetX, targetY, !Ui.IsOpen);
            world.Update(dt, facing, walking);
            cameraRig.Follow(Session, false);
            cameraRig.UpdateDaylight(Session.Clock.Hour);
            ShowEndingWhenReady();
        }

        void OnGUI() { if (Ui != null) Ui.Draw(); }

        void OnApplicationQuit() { Save(); }

        // ---------- Điều khiển ----------

        bool Walk(float dt)
        {
            var move = input.Move;
            if (move == Vector2.zero) return false;
            facing = move.x > 0f ? Facing.Right : move.x < 0f ? Facing.Left : move.y > 0f ? Facing.Up : Facing.Down;
            Session.Player.Move(move.x, move.y, dt);
            return true;
        }

        // Ô được khoanh: ô dưới con trỏ nếu trong tầm với, nếu không thì ô trước mặt
        void UpdateTarget()
        {
            var mouse = input.MousePosition;
            if ((mouse - lastMouse).sqrMagnitude > 4f || input.UseMouse) mouseActiveUntil = Time.time + 2.5f;
            lastMouse = mouse;

            targetX = Session.Player.TileX + (facing == Facing.Right ? 1 : facing == Facing.Left ? -1 : 0);
            targetY = Session.Player.TileY + (facing == Facing.Up ? 1 : facing == Facing.Down ? -1 : 0);
            if (Time.time >= mouseActiveUntil) return;

            var point = cameraRig.Camera.ScreenToWorldPoint(mouse);
            int mx = Mathf.FloorToInt(point.x), my = Mathf.FloorToInt(point.y);
            if (Session.Player.InReach(mx, my)) { targetX = mx; targetY = my; }
        }

        void UseTarget()
        {
            bool mouse = input.UseMouse && !Ui.Hud.IsOverToolbar(input.MousePosition);
            if (!mouse && !input.UseKey) { needRelease = false; nextUse = 0f; return; }
            if (needRelease || Time.time < nextUse) return;

            var tile = Session.World.Tile(targetX, targetY);
            if (tile != null && tile.node == Landmarks.Cat) Open(new ShopPanel());
            else if (tile != null && tile.node == Landmarks.MotherTree) Open(new SleepPanel());
            else if (Session.Use(Session.Toolbar[SelectedSlot], targetX, targetY)) nextUse = Time.time + RepeatDelay;
        }

        void Interact()
        {
            if (Session.Player.NearCat) Open(new ShopPanel());
            else if (Session.Player.NearMotherTree) Open(new SleepPanel());
            else Session.Farming.Harvest(targetX, targetY);
        }

        void Open(GamePanel panel)
        {
            needRelease = true;
            Ui.Open(panel);
        }

        // Đợi màu lan hết ra rồi mới hiện lời kết
        void ShowEndingWhenReady()
        {
            if (Ui.IsOpen || Session.Color.Progress < 1f || !world.ColorSettled || Session.Story.Has(StoryFlags.FirstForestEndingSeen)) return;
            Session.Story.Set(StoryFlags.FirstForestEndingSeen);
            Open(new EndingPanel());
        }

        // ---------- Các bảng gọi tới đây ----------

        // Bảng vừa đóng: phải thả nút chuột ra rồi mới dùng nông cụ tiếp
        public void OnPanelClosed() { needRelease = true; }

        public void LeaveTitle()
        {
            if (Session.Story.Has(StoryFlags.IntroSeen)) Ui.Close();
            else Ui.Open(new IntroPanel());
        }

        public void FinishIntro()
        {
            Session.Story.Set(StoryFlags.IntroSeen);
            Ui.Close();
            cameraRig.PanFromTree(Session.World.Region);
        }

        public void Sleep()
        {
            Ui.Close();
            Session.Clock.Sleep();
        }

        public void StartNewGame()
        {
            Begin(NewState());
            Save();
            Ui.Open(new IntroPanel());
        }

        public void SaveAndQuit()
        {
            Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Save() { if (Session != null) saves.Save(Session.State); }
    }
}
