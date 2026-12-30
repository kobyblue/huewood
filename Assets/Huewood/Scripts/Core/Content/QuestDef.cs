using System;

namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    // Counter: số lần đã làm việc `target` (xem StoryCounters). Flag: đã qua mốc `target`.
    // Home: dân làng `target` đã có nhà. Color: phần trăm màu của vùng. Fence, Gate: số đoạn đang dựng.
    public enum ObjectiveKind { Counter, Flag, Home, Color, Fence, Gate }

    [Serializable]
    public class ObjectiveDef
    {
        public ObjectiveKind kind;
        public string target;
        public int count = 1;
        public string text;
    }

    // Nhiệm vụ không có hạn chót và không thể thất bại.
    // Mở nhiệm vụ thì đặt mốc open_<id>, xong thì đặt mốc done_<id>.
    [Serializable]
    public class QuestDef
    {
        public string id;
        public string code;
        public string name;
        public int order;
        public bool side;
        public bool needsRaids;            // ẩn khi độ khó không có thú phá ruộng
        public bool lastObjectiveIsEnough; // xong mục tiêu cuối là xong cả nhiệm vụ
        public string[] requires = new string[0];
        public ObjectiveDef[] objectives = new ObjectiveDef[0];
        public ItemStack[] rewards = new ItemStack[0];
        public int rewardSeasonSeeds; // số hạt giống của mùa hiện tại
        public int rewardTickets;     // vé may mắn
        public string rewardText;
    }
}
