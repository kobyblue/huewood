using System;
using System.Collections.Generic;

namespace Huewood.Core
{
    // Diễn một cảnh hội thoại, từng câu một. Tới câu có lựa chọn thì gọi Choose, còn lại gọi Next.
    public class DialogueRunner
    {
        static readonly List<DialogueOption> NoChoices = new List<DialogueOption>();

        class Frame { public List<DialogueNode> Nodes; public int Index; }

        readonly Stack<Frame> stack = new Stack<Frame>();
        readonly Func<string, bool> check;
        readonly Action<DialogueNode> run;
        readonly Action finished;

        public readonly DialogueScene Scene;
        public string Speaker { get; private set; }
        public string Text { get; private set; }
        public List<DialogueOption> Choices { get; private set; }
        public bool Done { get; private set; }

        public DialogueRunner(DialogueScene scene, Func<string, bool> check, Action<DialogueNode> run, Action finished)
        {
            Scene = scene;
            this.check = check;
            this.run = run;
            this.finished = finished;
            Choices = NoChoices;
            stack.Push(new Frame { Nodes = scene.Nodes });
            Advance();
        }

        public void Next() { if (!Done && Choices.Count == 0) Advance(); }

        public void Choose(int index)
        {
            if (index < 0 || index >= Choices.Count) return;
            stack.Push(new Frame { Nodes = Choices[index].Nodes });
            Choices = NoChoices;
            Advance();
        }

        void Advance()
        {
            while (true)
            {
                var node = Peek();
                if (node == null) { Done = true; finished(); return; }
                stack.Peek().Index++;
                if (node.Command != null) { run(node); continue; }
                if (node.Options.Count > 0) { Choices = node.Options; return; }
                Speaker = node.Speaker;
                Text = node.Text;
                // Lựa chọn đứng ngay sau một câu thì hiện cùng câu đó
                var next = Peek();
                if (next != null && next.Options.Count > 0) { stack.Peek().Index++; Choices = next.Options; }
                return;
            }
        }

        // Dòng kế tiếp thỏa điều kiện, null = hết cảnh
        DialogueNode Peek()
        {
            while (stack.Count > 0)
            {
                var f = stack.Peek();
                while (f.Index < f.Nodes.Count && !string.IsNullOrEmpty(f.Nodes[f.Index].If) && !check(f.Nodes[f.Index].If)) f.Index++;
                if (f.Index < f.Nodes.Count) return f.Nodes[f.Index];
                stack.Pop();
            }
            return null;
        }
    }
}
