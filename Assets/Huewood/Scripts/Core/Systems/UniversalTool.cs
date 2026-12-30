namespace Huewood.Core
{
    // Nông cụ vạn năng ở mức dễ. Để tự động thì nó chọn việc hợp với ô đang nhắm, hoặc người chơi ghim nó vào một dạng.
    public class UniversalTool
    {
        const float Rest = 0.6f;

        readonly GameDatabase db;
        readonly WorldSystem world;
        readonly ToolSystem tools;
        bool clearing;      // vừa chặt cây hay đập đá
        float idle;         // số giây từ lần bấm gần nhất

        public ToolKind? Form;      // null = tự động

        public UniversalTool(GameDatabase db, WorldSystem world, ToolSystem tools)
        {
            this.db = db;
            this.world = world;
            this.tools = tools;
        }

        public void Tick(float dt) { idle += dt; }

        // Dạng sẽ dùng nếu bấm vào ô này
        public ToolDef Preview(int x, int y)
        {
            if (Form != null) return tools.Best(Form.Value);
            var t = world.Tile(x, y);
            var node = t == null ? null : db.Node(t.node);
            return tools.Best(node != null ? node.tool : t != null && t.tilled ? ToolKind.WateringCan : ToolKind.Hoe);
        }

        // Cây vừa đổ mà người chơi còn đang bấm liên tục thì chưa cuốc ngay, đợi ngừng tay một lát. null = chưa làm gì.
        internal ToolDef Choose(int x, int y)
        {
            var tool = Preview(x, y);
            bool stillClicking = idle < Rest;
            idle = 0f;
            if (Form == null && clearing && stillClicking && tool.kind == ToolKind.Hoe) return null;
            clearing = tool.kind == ToolKind.Axe || tool.kind == ToolKind.Pickaxe;
            return tool;
        }
    }
}
