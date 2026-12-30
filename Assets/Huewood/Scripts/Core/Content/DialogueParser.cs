using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Đọc file hội thoại:
    //   === ten_canh          bắt đầu một cảnh
    //   when: moc_a, !moc_b   tự diễn khi đủ điều kiện
    //   talk: cat             chỉ diễn khi nói chuyện với mèo
    //   hint: yes             câu nhắc, không dừng game
    //   Mèo: Câu thoại.
    //   [moc_a] Mèo: Câu chỉ nói khi đã qua mốc moc_a.
    //   ? Câu người chơi chọn
    //       Mèo: Lời đáp, lùi vào 4 dấu cách.
    //   > set moc_a           lệnh: set, give, take, meet
    //   # ghi chú
    public static class DialogueParser
    {
        public static List<DialogueScene> Parse(string file, string text)
        {
            var scenes = new List<DialogueScene>();
            DialogueScene scene = null;
            DialogueOption option = null;
            var lines = text.Replace("\r", "").Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i].Replace("\t", "    ");
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string where = file + ", dòng " + (i + 1);

                if (line.StartsWith("==="))
                {
                    string id = line.Substring(3).Trim();
                    if (id.Length == 0) throw new DialogueError(where + ": cảnh chưa có tên.");
                    scenes.Add(scene = new DialogueScene { Id = id, Where = where });
                    option = null;
                    continue;
                }
                if (scene == null) throw new DialogueError(where + ": phải có dòng \"=== ten_canh\" ở trước.");
                if (scene.Nodes.Count == 0 && Header(scene, line)) continue;

                if (line[0] == '?')
                {
                    var last = scene.Nodes.Count == 0 ? null : scene.Nodes[scene.Nodes.Count - 1];
                    if (last == null || last.Options.Count == 0) scene.Nodes.Add(last = new DialogueNode());
                    last.Options.Add(option = new DialogueOption { Text = line.Substring(1).Trim() });
                    continue;
                }
                bool indented = raw.StartsWith("    ");
                if (indented && option == null) throw new DialogueError(where + ": dòng lùi vào phải nằm dưới một lựa chọn \"?\".");
                if (!indented) option = null;
                (indented ? option.Nodes : scene.Nodes).Add(Node(line, where));
            }
            return scenes;
        }

        static bool Header(DialogueScene scene, string line)
        {
            string value;
            if (Starts(line, "when:", out value))
                foreach (var part in value.Split(',')) scene.When.Add(part.Trim());
            else if (Starts(line, "talk:", out value)) scene.Talk = value;
            else if (Starts(line, "hint:", out value)) scene.Hint = value == "yes";
            else return false;
            return true;
        }

        static bool Starts(string line, string key, out string value)
        {
            bool ok = line.StartsWith(key, StringComparison.Ordinal);
            value = ok ? line.Substring(key.Length).Trim() : null;
            return ok;
        }

        static DialogueNode Node(string line, string where)
        {
            var node = new DialogueNode();
            if (line[0] == '[')
            {
                int end = line.IndexOf(']');
                if (end < 0) throw new DialogueError(where + ": thiếu dấu ].");
                node.If = line.Substring(1, end - 1).Trim();
                line = line.Substring(end + 1).Trim();
            }
            if (line.StartsWith(">"))
            {
                var words = line.Substring(1).Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) throw new DialogueError(where + ": lệnh trống.");
                node.Command = words[0];
                node.Args = new string[words.Length - 1];
                Array.Copy(words, 1, node.Args, 0, node.Args.Length);
                return node;
            }
            int colon = line.IndexOf(": ", StringComparison.Ordinal);
            if (colon <= 0) throw new DialogueError(where + ": câu thoại phải viết dạng \"Người nói: câu nói\".");
            node.Speaker = line.Substring(0, colon);
            node.Text = line.Substring(colon + 2).Trim();
            return node;
        }
    }
}
