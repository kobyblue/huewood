using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Một cảnh hội thoại, đọc từ file .txt trong Resources/Data/Dialogue. Cách viết xem README.
    public class DialogueScene
    {
        public string Id;
        public string Where;                                  // tên file và dòng, để báo lỗi
        public List<string> When = new List<string>();        // đủ các điều kiện này thì cảnh tự diễn
        public string Talk;                                   // chỉ diễn khi nói chuyện với người (hoặc vật) này
        public bool Hint;                                     // chỉ là câu nhắc, không dừng game
        public List<DialogueNode> Nodes = new List<DialogueNode>();

        public bool Automatic { get { return Talk == null && When.Count > 0; } }

        public List<string> Validate(GameDatabase db)
        {
            var errors = new List<string>();
            Check(Nodes, db, errors);
            return errors;
        }

        void Check(List<DialogueNode> nodes, GameDatabase db, List<string> errors)
        {
            foreach (var n in nodes)
            {
                foreach (var o in n.Options) Check(o.Nodes, db, errors);
                if (n.Command == null) continue;
                string arg = n.Args.Length > 0 ? n.Args[0] : null;
                bool ok = n.Command == "set" ? arg != null
                    : n.Command == "meet" ? db.Villager(arg) != null
                    : (n.Command == "give" || n.Command == "take") && db.Item(arg) != null;
                if (!ok) errors.Add(Where + ", cảnh \"" + Id + "\": lệnh \"" + n.Command + " " + string.Join(" ", n.Args) + "\" không dùng được.");
            }
        }
    }

    // Một câu thoại, một nhóm lựa chọn, hoặc một lệnh
    public class DialogueNode
    {
        public string If;                                     // rỗng = luôn có
        public string Speaker, Text;
        public string Command;
        public string[] Args = new string[0];
        public List<DialogueOption> Options = new List<DialogueOption>();
    }

    public class DialogueOption
    {
        public string Text;
        public List<DialogueNode> Nodes = new List<DialogueNode>();
    }

    public class DialogueError : Exception
    {
        public DialogueError(string message) : base(message) { }
    }
}
