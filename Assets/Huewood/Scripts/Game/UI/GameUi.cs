namespace Huewood.Game
{
    // Một bảng che màn hình. Thêm bảng mới: kế thừa lớp này rồi gọi Ui.Open(new BangCuaBan()).
    public abstract class GamePanel
    {
        public virtual bool HidesHud { get { return false; } }

        // Lời nhắn đứng yên, chờ tới khi bảng đóng mới hiện
        public virtual bool HoldsMessages { get { return false; } }

        // Đọc phím khi bảng đang mở
        public virtual void Update(GameController game, PlayerInput input, float dt) { }

        public abstract void Draw(GameController game, GuiKit gui, ArtLibrary art);

        // Người chơi bấm Esc
        public virtual void Cancel(GameController game) { game.Ui.Close(); }
    }

    // Giữ bảng đang mở. Có bảng mở thì thời gian trong game đứng yên.
    public class GameUi
    {
        public readonly Hud Hud;
        public GamePanel Current { get; private set; }
        public bool IsOpen { get { return Current != null; } }

        readonly GameController game;
        readonly ArtLibrary art;
        readonly GuiKit gui;

        public GameUi(GameController game, ArtLibrary art)
        {
            this.game = game;
            this.art = art;
            gui = new GuiKit(art.White.texture);
            Hud = new Hud(game, gui, art);
        }

        public void Open(GamePanel panel) { Current = panel; }

        public void Close()
        {
            Current = null;
            game.OnPanelClosed();
        }

        public void Cancel()
        {
            if (IsOpen) Current.Cancel(game);
            else Open(new PausePanel());
        }

        public void Draw()
        {
            gui.Begin();
            var panel = Current;
            if (panel == null || !panel.HidesHud) Hud.Draw();
            if (panel != null) panel.Draw(game, gui, art);
            if (panel == null || !panel.HoldsMessages) Hud.DrawMessages(panel != null);
        }
    }
}
