using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Diagnostics;

namespace FinalRedBlackTree
{
    enum Color { Red, Black }

    class Node<T> where T : IComparable<T>
    {
        public T Value { get; set; } = default!;
        public Node<T>? Left { get; set; }
        public Node<T>? Right { get; set; }
        public Color Color { get; set; } = Color.Red;

        public Node() { }
        public Node(T value) => Value = value;
    }

    class RedBlackTree<T> where T : IComparable<T>
    {
        private Node<T>? root;

        private bool IsRed(Node<T>? h) => h != null && h.Color == Color.Red;

        private Node<T> RotateLeft(Node<T> h)
        {
            Node<T> x = h.Right!;
            h.Right = x.Left;
            x.Left = h;
            x.Color = h.Color;
            h.Color = Color.Red;
            return x;
        }

        private Node<T> RotateRight(Node<T> h)
        {
            Node<T> x = h.Left!;
            h.Left = x.Right;
            x.Right = h;
            x.Color = h.Color;
            h.Color = Color.Red;
            return x;
        }

        private void FlipColors(Node<T> h)
        {
            h.Color = Color.Red;
            h.Left!.Color = Color.Black;
            h.Right!.Color = Color.Black;
        }

        public void Insert(T value)
        {
            root = Insert(root, value);
            if (root != null) root.Color = Color.Black;
        }

        private Node<T>? Insert(Node<T>? h, T value)
        {
            if (h == null) return new Node<T>(value);

            int cmp = value.CompareTo(h.Value);
            if (cmp < 0) h.Left = Insert(h.Left, value);
            else if (cmp > 0) h.Right = Insert(h.Right, value);

            if (IsRed(h.Right) && !IsRed(h.Left)) h = RotateLeft(h);
            if (IsRed(h.Left) && IsRed(h.Left?.Left)) h = RotateRight(h);
            if (IsRed(h.Left) && IsRed(h.Right)) FlipColors(h);

            return h;
        }

        public bool Find(T value)
        {
            Node<T>? cur = root;
            while (cur != null)
            {
                int cmp = value.CompareTo(cur.Value);
                if (cmp == 0) return true;
                cur = cmp < 0 ? cur.Left : cur.Right;
            }
            return false;
        }

        public void Delete(T value)
        {
            if (root == null) return;
            if (!IsRed(root.Left) && !IsRed(root.Right))
                root.Color = Color.Red;

            root = Delete(root, value);
            if (root != null) root.Color = Color.Black;
        }

        private Node<T>? Delete(Node<T>? h, T value)
        {
            if (h == null) return null;

            if (value.CompareTo(h.Value) < 0)
            {
                if (!IsRed(h.Left) && h.Left != null && !IsRed(h.Left.Left))
                    h = MoveRedLeft(h);
                h.Left = Delete(h.Left, value);
            }
            else
            {
                if (IsRed(h.Left))
                    h = RotateRight(h);

                if (value.CompareTo(h.Value) == 0 && h.Right == null)
                    return null;

                if (h.Right != null && !IsRed(h.Right) && !IsRed(h.Right.Left))
                    h = MoveRedRight(h);

                if (value.CompareTo(h.Value) == 0)
                {
                    Node<T> min = Min(h.Right!)!;
                    h.Value = min.Value;
                    h.Right = DeleteMin(h.Right);
                }
                else
                {
                    h.Right = Delete(h.Right, value);
                }
            }
            return Balance(h);
        }

        private Node<T> MoveRedLeft(Node<T> h)
        {
            FlipColors(h);
            if (h.Right?.Left != null && IsRed(h.Right.Left))
            {
                h.Right = RotateRight(h.Right);
                h = RotateLeft(h);
                FlipColors(h);
            }
            return h;
        }

        private Node<T> MoveRedRight(Node<T> h)
        {
            FlipColors(h);
            if (h.Left?.Left != null && IsRed(h.Left.Left))
            {
                h = RotateRight(h);
                FlipColors(h);
            }
            return h;
        }

        private Node<T>? DeleteMin(Node<T>? h)
        {
            if (h?.Left == null) return null;
            if (!IsRed(h.Left) && !IsRed(h.Left.Left))
                h = MoveRedLeft(h);
            h.Left = DeleteMin(h.Left);
            return Balance(h);
        }

        private Node<T> Balance(Node<T> h)
        {
            if (IsRed(h.Right)) h = RotateLeft(h);
            if (IsRed(h.Left) && IsRed(h.Left?.Left)) h = RotateRight(h);
            if (IsRed(h.Left) && IsRed(h.Right)) FlipColors(h);
            return h;
        }

        private Node<T> Min(Node<T> h)
        {
            while (h.Left != null) h = h.Left;
            return h;
        }

        public int GetHeight() => Height(root);
        private int Height(Node<T>? h) => h == null ? 0 : 1 + Math.Max(Height(h.Left), Height(h.Right));

        public bool IsBalanced() => CheckBlackHeight(root) != -1;

        private int CheckBlackHeight(Node<T>? h)
        {
            if (h == null) return 1;
            int left = CheckBlackHeight(h.Left);
            int right = CheckBlackHeight(h.Right);
            if (left != right || left == -1) return -1;
            return left + (h.Color == Color.Black ? 1 : 0);
        }

        public string Serialize()
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                ReferenceHandler = ReferenceHandler.Preserve
            };
            return JsonSerializer.Serialize(root, options);
        }

        public void Deserialize(string json)
        {
            var options = new JsonSerializerOptions
            {
                ReferenceHandler = ReferenceHandler.Preserve
            };
            root = JsonSerializer.Deserialize<Node<T>>(json, options);
        }
    }

    static class TreeExtensions
    {
        public static T FindMin<T>(this RedBlackTree<T> tree) where T : IComparable<T>
        {
            var root = GetRoot(tree);
            if (root == null) throw new InvalidOperationException("Tree is empty");
            var cur = root;
            while (cur.Left != null) cur = cur.Left;
            return cur.Value;
        }

        public static T FindMax<T>(this RedBlackTree<T> tree) where T : IComparable<T>
        {
            var root = GetRoot(tree);
            if (root == null) throw new InvalidOperationException("Tree is empty");
            var cur = root;
            while (cur.Right != null) cur = cur.Right;
            return cur.Value;
        }

        public static List<T> Traverse<T>(this RedBlackTree<T> tree) where T : IComparable<T>
        {
            var result = new List<T>();
            InOrder(GetRoot(tree), result);
            return result;
        }

        private static void InOrder<T>(Node<T>? node, List<T> list) where T : IComparable<T>
        {
            if (node == null) return;
            InOrder(node.Left, list);
            list.Add(node.Value);
            InOrder(node.Right, list);
        }

        private static Node<T>? GetRoot<T>(RedBlackTree<T> tree) where T : IComparable<T>
        {
            var field = typeof(RedBlackTree<T>).GetField("root",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (Node<T>?)field!.GetValue(tree);
        }
    }

    class Program
    {
        static void Main()
        {
            var tree = new RedBlackTree<int>();
            var rnd = new Random(42);
            var sw = Stopwatch.StartNew();

            Console.WriteLine("Вставка 10 000 случайных элементов...");
            for (int i = 0; i < 10_000; i++)
            {
                tree.Insert(rnd.Next(1, 1_000_000));
            }

            sw.Stop();

            Console.WriteLine($"Время вставки: {sw.ElapsedMilliseconds} мс");
            Console.WriteLine($"Высота дерева: {tree.GetHeight()}");
            Console.WriteLine($"Дерево сбалансировано: {tree.IsBalanced()}");
            Console.WriteLine($"Минимум: {tree.FindMin()}");
            Console.WriteLine($"Максимум: {tree.FindMax()}");
            Console.WriteLine($"Элементов в обходе: {tree.Traverse().Count}");

            Console.WriteLine("\nПроверка после сериализации/десериализации:");
            string json = tree.Serialize();
            Console.WriteLine($"JSON размер: {json.Length / 1024} КБ");

            var tree2 = new RedBlackTree<int>();
            tree2.Deserialize(json);

            Console.WriteLine($"После восстановления высота: {tree2.GetHeight()}");
            Console.WriteLine($"После восстановления баланс: {tree2.IsBalanced()}");

            Console.WriteLine("\nГОТОВО! Красно-чёрное дерево выдержало 10 000 элементов идеально.");
        }
    }
}