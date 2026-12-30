using System.Collections.Generic;
using Huewood.Core;
using UnityEngine;

namespace Huewood.Game
{
    public enum Facing { Down, Up, Right, Left }

    // Vòng lặp chính: đọc điều khiển, gọi luật chơi, cập nhật hình và giao diện
    public class GameController : MonoBehaviour
    {
        const float RepeatDelay = 0.24f, BowDelay = 0.55f, SceneGap = 0.5f;
        const string HelpSeen = "help_seen", LastSlot = "last_slot";

        public GameSession Session { get; private set; }
        public GameUi Ui { get; private set; }
        public int SelectedSlot { get; set; }

        GameDatabase db;
        ArtLibrary art;
        SaveService saves;
        SoundPlayer sounds;
        Music music;
        PlayerInput input;
        CameraRig cameraRig;
        WorldView world;
        Interactions interactions;

        Facing facing;
        int targetX, targetY;
        float nextUse, nextScene;
        bool needRelease;        // sau khi bị báo lỗi phải thả nút ra rồi bấm lại
        Vector3 lastMouse;
        float mouseActiveUntil;
        string heldId;           // món đang cầm, để giữ đúng ô khi thanh công cụ thay đổi
        int heldCount;

        // Các dạng của nông cụ vạn năng, theo thứ tự phím 1 đến 5. null = tự động.
        public static readonly ToolKind?[] Forms = { null, ToolKind.Hoe, ToolKind.WateringCan, ToolKind.Axe, ToolKind.Pickaxe };
        public bool ChoosingForm { get; private set; }

        // Hai việc cần chọn một ô trên bản đồ, mỗi lúc chỉ có một. null = không làm.
        BuildingState moving;
        VillagerDef asking;

        public void Init(ContentCatalog content)
        {
            db = content.Database;
            art = new ArtLibrary(content);
            KeyMap.Load();
            saves = new SaveService(Application.persistentDataPath, PlayerPrefs.GetInt(LastSlot, 0));
            sounds = new SoundPlayer(gameObject);
            music = new Music(gameObject);
            input = new PlayerInput();
            cameraRig = new CameraRig(art.White);
            interactions = new Interactions(this);
            Ui = new GameUi(this, art);
            GameSettings.Apply();

            Begin(saves.Load(db) ?? NewState(GameDatabase.DefaultDifficulty));
            Ui.Open(new TitlePanel());
        }

        // Đã qua đoạn mở đầu. Trước đó thì chưa có gì để lưu.
        public bool HasStarted { get { return Session.Story.Has(StoryFlags.IntroSeen); } }

        GameState NewState(string difficulty) { return GameSession.NewGame(db, System.Environment.TickCount, difficulty); }

        void Begin(GameState state)
        {
            if (world != null) world.Destroy();
            Session = new GameSession(db, state);
            world = new WorldView(Session, art);
            Ui.Hud.Clear();
            StopChoosing();
            ChoosingForm = false;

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
                StopChoosing();
                Save();
            });

            facing = Facing.Down;
            SelectedSlot = 0;
            heldId = null;
            cameraRig.Follow(Session, true);
        }

        void Update()
        {
            if (Session == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            bool walking = false;

            if (Ui.IsOpen)
            {
                if (input.Cancel) Ui.Cancel();
                else Ui.Current.Update(this, input, dt);
            }
            else if (input.Cancel && ChoosingForm) ChoosingForm = false;
            else if (input.Cancel && IsChoosing) StopChoosing();
            else if (input.Cancel) Ui.Cancel();
            else if (input.Bag) Open(new BagPanel());
            else if (input.Craft) Open(new CraftPanel());
            else if (input.Quests) Open(new QuestPanel());
            else if (input.Village && Session.Work.IsOpen) Open(new VillagePanel());
            else if (input.God && GodPanel.Available) Open(new GodPanel());
            else walking = Play(dt);

            KeepSlot();
            ShowTarget();
            world.Update(dt, facing, walking);
            cameraRig.Follow(Session, false);
            cameraRig.UpdateDaylight(Session.Clock.Hour);
            music.Update(Session.Clock.Season, dt);
            if (!Ui.IsOpen || !Ui.Current.HoldsMessages) Ui.Hud.Tick(dt);
        }

        // Một khung hình khi không có bảng nào mở. Trả về true nếu đang đi.
        bool Play(float dt)
        {
            bool walking = Walk(dt);
            if (input.Form) ToggleForms();
            if (ChoosingForm) PickForm(input.ChooseSlot(FormIndex, Forms.Length), input.Number < 0);
            else SelectedSlot = input.ChooseSlot(SelectedSlot, Session.Toolbar.Count, HasUniversal ? 1 : 0);
            UpdateTarget();
            UseTarget();
            if (input.Interact && !IsChoosing && !Ui.IsOpen)
            {
                var option = interactions.Find(targetX, targetY);
                if (option != null) option.Do();
            }
            Session.Tick(dt);
            PlayStory();
            return walking;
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

        bool AimingWithMouse { get { return Time.time < mouseActiveUntil; } }

        Vector3 MouseOnMap { get { return cameraRig.Camera.ScreenToWorldPoint(input.MousePosition); } }

        // Ô được khoanh: ô dưới con trỏ nếu trong tầm với, nếu không thì ô trước mặt
        void UpdateTarget()
        {
            var mouse = input.MousePosition;
            if ((mouse - lastMouse).sqrMagnitude > 4f || input.UseMouse) mouseActiveUntil = Time.time + 2.5f;
            lastMouse = mouse;

            targetX = Session.Player.TileX + (facing == Facing.Right ? 1 : facing == Facing.Left ? -1 : 0);
            targetY = Session.Player.TileY + (facing == Facing.Up ? 1 : facing == Facing.Down ? -1 : 0);
            if (!AimingWithMouse) return;

            var point = MouseOnMap;
            int mx = Mathf.FloorToInt(point.x), my = Mathf.FloorToInt(point.y);
            if (Session.Player.InReach(mx, my)) { targetX = mx; targetY = my; }
        }

        ToolbarSlot Held { get { return Session.Toolbar[Mathf.Clamp(SelectedSlot, 0, Session.Toolbar.Count - 1)]; } }

        // ---------- Nông cụ vạn năng ----------

        // Có thì nó luôn là món đầu tiên, nằm ở ô riêng nên không chiếm phím số nào
        public bool HasUniversal { get { return Session.Toolbar[0].Universal; } }

        public int FormIndex { get { return System.Array.IndexOf(Forms, Session.Universal.Form); } }

        // Cầm nông cụ vạn năng lên và hiện các dạng của nó. Gọi lần nữa thì đóng.
        public void ToggleForms()
        {
            if (!HasUniversal || IsChoosing) return;
            SelectedSlot = 0;
            ChoosingForm = !ChoosingForm;
        }

        public void PickForm(int index, bool keepOpen = false)
        {
            Session.Universal.Form = Forms[index];
            ChoosingForm = keepOpen;
        }

        // Nông cụ mà nó sẽ biến thành nếu dùng lên ô đang nhắm
        public ToolDef UniversalNow { get { return Session.Universal.Preview(targetX, targetY); } }

        BuildingDef HeldBuilding { get { return Held.Item == null ? null : db.Building(Held.Item.id); } }

        void UseTarget()
        {
            bool mouse = input.UseMouse && !Ui.Hud.IsOverHud(input.MousePosition);
            if (!mouse && !input.UseKey) { needRelease = false; nextUse = 0f; return; }
            if (needRelease || Time.time < nextUse) return;
            ChoosingForm = false;
            if (IsChoosing) { Choose(); return; }
            if (Held.Item != null && Held.Item.isBow) { Shoot(mouse); return; }

            var tile = Session.World.Tile(targetX, targetY);
            var building = Session.World.BuildingAt(targetX, targetY);
            if (tile != null && tile.node == Landmarks.Cat) interactions.TalkToCat();
            else if (tile != null && tile.node == Landmarks.MotherTree) Open(new SleepPanel());
            else if (building != null && HeldBuilding != null && HeldBuilding.replaces == building.id)
            {
                Session.Use(Held, targetX, targetY);   // dựng sảnh lên trên móng
                needRelease = true;
            }
            else if (building != null)
            {
                // Đang giữ chuột để đặt cả dãy hàng rào thì đi qua ô đã đặt, không mở bảng
                if (HeldBuilding == null) interactions.Find(targetX, targetY).Do();
            }
            else if (interactions.PickAt(targetX, targetY)) nextUse = Time.time + RepeatDelay;
            else if (Session.Use(Held, targetX, targetY)) nextUse = Time.time + RepeatDelay;
        }

        void Shoot(bool mouse)
        {
            float dx = facing == Facing.Right ? 1f : facing == Facing.Left ? -1f : 0f, dy = facing == Facing.Up ? 1f : facing == Facing.Down ? -1f : 0f;
            if (mouse || AimingWithMouse)
            {
                dx = MouseOnMap.x - Session.Player.X;
                dy = MouseOnMap.y - Session.Player.Y - 0.3f;
            }
            if (Session.Animals.Shoot(dx, dy)) nextUse = Time.time + BowDelay;
        }

        // Làm ra hay dùng hết một món thì các ô dồn lại, nên tìm lại đúng món đang cầm
        void KeepSlot()
        {
            var bar = Session.Toolbar;
            if (bar.Count != heldCount || SelectedSlot >= bar.Count)
            {
                int found = -1;
                for (int i = 0; i < bar.Count; i++) if (bar[i].Id == heldId) found = i;
                if (heldId != null && found != SelectedSlot)
                {
                    SelectedSlot = Mathf.Max(0, found);
                    if (found < 0) needRelease = true;
                }
                heldCount = bar.Count;
            }
            heldId = bar[SelectedSlot].Id;
        }

        // ---------- Chọn ô để dời công trình hoặc dùng kỹ năng ----------

        bool IsChoosing { get { return moving != null || asking != null; } }

        void StopChoosing() { moving = null; asking = null; }

        public void StartMoving(BuildingState building)
        {
            StopChoosing();
            moving = building;
            Ui.Close();
        }

        public void AskForSkill(VillagerDef who)
        {
            StopChoosing();
            if (who.active == ActiveSkill.Transmute) { Ui.Open(new TransmutePanel(who)); return; }
            if (who.active == ActiveSkill.GrowCrops) asking = who;
            else Session.Villagers.UseSkill(who.id, targetX, targetY);
            Ui.Close();
        }

        void Choose()
        {
            needRelease = true;
            int x = targetX, y = targetY;
            if (moving != null) Session.Buildings.Origin(Session.Buildings.Def(moving), targetX, targetY, out x, out y);
            if (moving != null ? Session.Buildings.Move(moving, x, y) : Session.Villagers.UseSkill(asking.id, x, y)) StopChoosing();
        }

        void ShowTarget()
        {
            var ghost = moving != null ? Session.Buildings.Def(moving) : HeldBuilding;
            if (Ui.IsOpen || ghost == null) world.HideGhost();
            else
            {
                int x, y;
                Session.Buildings.Origin(ghost, targetX, targetY, out x, out y);
                world.ShowGhost(ghost, x, y, Session.Buildings.WhyNot(ghost, x, y, moving) == null);
            }
            world.SetTarget(targetX, targetY, !Ui.IsOpen && ghost == null, asking != null ? 3 : 1);
        }

        // ---------- Cốt truyện ----------

        // Tự diễn cảnh tới lượt. Đợi màu lan hết ra đã, để người chơi thấy được khu rừng đổi màu.
        void PlayStory()
        {
            if (Ui.IsOpen || IsChoosing || Time.time < nextScene || !world.ColorSettled) return;
            var scene = Session.Director.NextScene();
            if (scene != null) { Open(new DialoguePanel(Session.Director.Play(scene.Id))); return; }
            if (!Session.Story.Has(HelpSeen))
            {
                Session.Story.Set(HelpSeen);
                Open(new HelpPanel());
                return;
            }
            var hint = Ui.Hud.HasHint ? null : Session.Director.NextHint();
            if (hint != null) Ui.Hud.ShowHint(ReadAll(Session.Director.Play(hint.Id)));
        }

        static string ReadAll(DialogueRunner run)
        {
            var lines = new List<string>();
            for (; !run.Done; run.Next()) lines.Add(run.Text);
            return string.Join(" ", lines);
        }

        // ---------- Giao diện gọi tới đây ----------

        // Dòng chữ phía trên thanh công cụ
        public string ActionText
        {
            get
            {
                if (moving != null) return "Chọn chỗ mới rồi bấm chuột hoặc phím cách. Esc để thôi.";
                if (asking != null) return "Chọn khoảng ruộng cần giúp. Esc để thôi.";
                var option = interactions.Find(targetX, targetY);
                if (option != null) return option.Text;
                if (Held.Universal) return (Session.Universal.Form == null ? "Tự động: " : "") + UniversalNow.name + " (" + KeyMap.Name(GameKey.Form) + " để đổi)";
                return Held.Tool != null ? Held.Tool.name : Held.Crop != null ? db.Item(Held.Crop.seedItemId).name : Held.Item.name;
            }
        }

        public void TalkTo(VillagerDef who, bool insideHall) { interactions.TalkTo(who, insideHall); }

        public IEnumerable<Vector2> StorySpots() { return interactions.StorySpots(); }

        public Vector2 ToScreen(float x, float y) { return cameraRig.Camera.WorldToScreenPoint(new Vector3(x, y, 0f)); }

        public void Open(GamePanel panel)
        {
            needRelease = true;
            ChoosingForm = false;
            Ui.Open(panel);
        }

        // Bảng vừa đóng: phải thả nút chuột ra rồi mới dùng nông cụ tiếp
        public void OnPanelClosed()
        {
            needRelease = true;
            nextScene = Time.time + SceneGap;
        }

        public void FinishPrologue()
        {
            Ui.Close();
            cameraRig.PanFromTree(Session.World.Region);
            Save();
        }

        public void Sleep()
        {
            Ui.Close();
            Session.Clock.Sleep();
        }

        // ---------- Ô lưu ----------

        public int SaveSlot { get { return saves.Slot; } }

        // Bản lưu trong một ô, null = trống. Ô đang chơi thì lấy luôn lượt chơi hiện tại.
        public GameState PeekSlot(int slot) { return slot == saves.Slot && HasStarted ? Session.State : saves.Read(slot, db); }

        public void LoadSlot(int slot)
        {
            if (slot != saves.Slot)
            {
                Save();
                saves.Slot = slot;
                Begin(saves.Load(db) ?? NewState(GameDatabase.DefaultDifficulty));
                PlayerPrefs.SetInt(LastSlot, slot);
            }
            Ui.Close();
        }

        public void StartNewGame(string difficulty, int slot)
        {
            Save();
            saves.Slot = slot;
            Begin(NewState(difficulty));
            Ui.Open(new ProloguePanel(Session));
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

        // Chưa qua đoạn mở đầu thì không lưu, để bản lưu cũ còn nguyên tới lúc lượt chơi mới thật sự bắt đầu
        public void Save()
        {
            if (Session == null || !HasStarted) return;
            saves.Save(Session.State);
            PlayerPrefs.SetInt(LastSlot, saves.Slot);
        }
    }
}
