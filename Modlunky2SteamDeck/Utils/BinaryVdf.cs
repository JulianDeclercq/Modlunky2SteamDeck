using System.Text;

namespace Modlunky2SteamDeck.Utils;

// Minimal reader/writer for Steam's binary VDF. Text is kept as Latin1 so that every byte survives a round trip, and
// unknown fields are preserved, so the user's other shortcuts are written back exactly as they were.
public class VdfNode
{
    public const byte MapType = 0, StringType = 1, IntType = 2, End = 8;

    public byte Type;
    public string Name = "";
    public string Text = "";
    public byte[] Raw = [];
    public List<VdfNode> Children = [];

    public VdfNode? Find(string name) =>
        Children.Find(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public void Set(string name, string value)
    {
        var node = GetOrAdd(name);
        node.Type = StringType;
        node.Text = Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(value));
    }

    public void Set(string name, uint value)
    {
        var node = GetOrAdd(name);
        node.Type = IntType;
        node.Raw = BitConverter.GetBytes(value);
    }

    private VdfNode GetOrAdd(string name)
    {
        var node = Find(name);
        if (node == null)
            Children.Add(node = new VdfNode { Name = name });
        return node;
    }
}

public static class BinaryVdf
{
    public static VdfNode Parse(byte[] data)
    {
        var position = 0;
        var root = new VdfNode { Children = ParseChildren(data, ref position) };
        if (position != data.Length)
            throw new Exception($"Unexpected data at byte {position} of the shortcuts file.");
        return root;
    }

    public static byte[] Serialize(VdfNode root)
    {
        using var stream = new MemoryStream();
        WriteChildren(stream, root.Children);
        return stream.ToArray();
    }

    private static List<VdfNode> ParseChildren(byte[] data, ref int position)
    {
        var children = new List<VdfNode>();
        while (true)
        {
            var type = data[position++];
            if (type == VdfNode.End)
                return children;

            var node = new VdfNode { Type = type, Name = ReadString(data, ref position) };
            switch (type)
            {
                case VdfNode.MapType:
                    node.Children = ParseChildren(data, ref position);
                    break;
                case VdfNode.StringType:
                    node.Text = ReadString(data, ref position);
                    break;
                case VdfNode.IntType or 3 or 4 or 6: // int, float, pointer, color
                    node.Raw = data[position..(position + 4)];
                    position += 4;
                    break;
                case 7 or 10: // 64 bit integers
                    node.Raw = data[position..(position + 8)];
                    position += 8;
                    break;
                default:
                    throw new Exception($"Unknown type {type} in the shortcuts file.");
            }

            children.Add(node);
        }
    }

    private static string ReadString(byte[] data, ref int position)
    {
        var end = Array.IndexOf(data, (byte)0, position);
        if (end < 0)
            throw new Exception("The shortcuts file ends in the middle of a text value.");

        var text = Encoding.Latin1.GetString(data, position, end - position);
        position = end + 1;
        return text;
    }

    private static void WriteChildren(Stream stream, List<VdfNode> children)
    {
        foreach (var node in children)
        {
            stream.WriteByte(node.Type);
            WriteString(stream, node.Name);
            if (node.Type == VdfNode.MapType)
                WriteChildren(stream, node.Children);
            else if (node.Type == VdfNode.StringType)
                WriteString(stream, node.Text);
            else
                stream.Write(node.Raw);
        }

        stream.WriteByte(VdfNode.End);
    }

    private static void WriteString(Stream stream, string text)
    {
        stream.Write(Encoding.Latin1.GetBytes(text));
        stream.WriteByte(0);
    }
}
