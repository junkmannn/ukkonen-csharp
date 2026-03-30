namespace Ukkonen;

internal class Ukkonen {
    public interface IReadOnlyEdgeDictionary : IEnumerable<KeyValuePair<char, IReadOnlyEdge>> {
        IReadOnlyEdge this[char c] { get; }
        IEnumerable<char> Chars { get; }
        IEnumerable<IReadOnlyEdge> Edges { get; }
        bool ContainsChar(char c);
        bool TryGetEdge(char c, out IReadOnlyEdge edge);
    }

    public interface IReadOnlyNode {
        IReadOnlyEdgeDictionary Edges { get; }
        IReadOnlyNode SuffixLink { get; }
    }

    public interface IReadOnlyEdge {
        int Begin { get; }
        int End { get; }
        int Length { get; }
        IReadOnlyNode Node { get; }
    }

    private class EdgeDictionary : Dictionary<char, Edge>, IReadOnlyEdgeDictionary {
        IReadOnlyEdge IReadOnlyEdgeDictionary.this[char c] => this[c];
        public IEnumerable<char> Chars => Keys;
        public IEnumerable<IReadOnlyEdge> Edges => Values;

        IEnumerator<KeyValuePair<char, IReadOnlyEdge>> IEnumerable<KeyValuePair<char, IReadOnlyEdge>>.GetEnumerator() {
            foreach (var kv in this) {
                yield return KeyValuePair.Create(kv.Key, (IReadOnlyEdge)kv.Value);
            }
        }

        public bool ContainsChar(char c) {
            return ContainsKey(c);
        }

        public bool TryGetEdge(char c, out IReadOnlyEdge edge) {
            var found = TryGetValue(c, out var edgeTmp);
            edge = edgeTmp;
            return found;
        }
    }

    private class Node : IReadOnlyNode {
        public EdgeDictionary Edges { get; set; }
        public Node SuffixLink { get; set; }

        IReadOnlyEdgeDictionary IReadOnlyNode.Edges => Edges;
        IReadOnlyNode IReadOnlyNode.SuffixLink => SuffixLink;
    }

    private class Edge : IReadOnlyEdge {
        public int Begin { get; set; }
        public int End { get; set; }
        public int Length => End - Begin;
        public Node Node { get; set; }

        IReadOnlyNode IReadOnlyEdge.Node => Node;
    }

    public class Searcher {
        private readonly Ukkonen _tree;
        private readonly List<char> _text;
        private int _textBegin;
        private readonly Edge _emptyEdge;
        private Node _node;
        private int _length;

        public Searcher(Ukkonen tree) {
            _tree = tree;
            _text = new();
            _emptyEdge = new();
            _node = tree._rootNode;
        }

        public bool Append(char c) {
            var edge = _emptyEdge;
            edge.Node = _node;

            while (_length > edge.Length) {
                _length -= edge.Length;
                _node = edge.Node;
                edge = _node.Edges[_text[_text.Count - _length]];
            }

            if (_length == edge.Length) {
                if (!edge.Node.Edges.ContainsKey(c)) {
                    return false;
                }

                _node = edge.Node;
                _length = 1;
            } else if (edge.Begin + _length < _tree._text.Count && c == _tree._text[edge.Begin + _length]) {
                ++_length;
            } else {
                return false;
            }

            _text.Add(c);

            return true;
        }

        public bool Truncate() {
            if (_textBegin == _text.Count) {
                return false;
            }

            _node = _node.SuffixLink;
            ++_textBegin;

            if (_node == _tree._rootNode) {
                _length = _text.Count - _textBegin;
            }

            return true;
        }
    }

    private readonly List<char> _text;
    private readonly Node _rootNode;
    private readonly Edge _rootEdge;
    private readonly Edge _emptyEdge;
    private Node _activeNode;
    private Edge _activeEdge;
    private int _activeLength;
    private int _remainder;

    public Ukkonen() {
        _text = new();
        _rootNode = new() {
            Edges = new()
        };
        _rootNode.SuffixLink = _rootNode; // itself
        _rootEdge = new() {
            Node = _rootNode
        };
        _emptyEdge = new() {
            Node = _rootNode
        };
        _activeNode = _rootNode;
        _activeEdge = _emptyEdge;
    }

    public IReadOnlyList<char> Text => _text;

    public bool IsRootNode(IReadOnlyNode node) {
        return node == _rootNode;
    }

    public void Append(string s) {
        foreach (var c in s) {
            Append(c);
        }
    }

    public void Append(char c) {
        _text.Add(c);
        ++_remainder;

        if (_activeLength == _activeEdge.Length) {
            _activeNode = _activeEdge.Node;
            _activeLength = 0;

            if (_activeNode.Edges.TryGetValue(c, out var activeEdge)) {
                _activeEdge = activeEdge;
                _activeLength = 1;
            } else {
                _activeNode.Edges.Add(c, new() {
                    Begin = _text.Count - 1,
                    End = int.MaxValue
                });
                CreateSuffixes(_activeNode);
            }
        } else if (c == _text[_activeEdge.Begin + _activeLength]) {
            ++_activeLength;
        } else {
            CreateSuffixes(CreateInternalNode());
        }
    }

    public Searcher Search() {
        return new Searcher(this);
    }

    public IReadOnlyEdge Navigate() {
        return _rootEdge;
    }

    private void CreateSuffixes(Node nodeAwaitingSuffixLinkUpdate) {
        for (--_remainder; _remainder > 0; --_remainder) {
            if (_activeNode.SuffixLink == _rootNode) {
                _activeLength = _remainder - 1;
            }

            _activeEdge = _emptyEdge;
            _activeEdge.Node = _activeNode.SuffixLink;

            while (_activeLength > _activeEdge.Length) {
                _activeLength -= _activeEdge.Length;
                _activeNode = _activeEdge.Node;
                _activeEdge = _activeNode.Edges[_text[_text.Count - _activeLength - 1]];
            }

            if (_activeLength == _activeEdge.Length) {
                _activeNode = _activeEdge.Node;
                _activeLength = 0;
                nodeAwaitingSuffixLinkUpdate = nodeAwaitingSuffixLinkUpdate.SuffixLink = _activeNode;

                if (_activeNode.Edges.TryGetValue(_text[^1], out var activeEdge)) {
                    _activeEdge = activeEdge;
                    _activeLength = 1;
                    return;
                }

                _activeNode.Edges.Add(_text[^1], new() {
                    Begin = _text.Count - 1,
                    End = int.MaxValue
                });
            } else {
                nodeAwaitingSuffixLinkUpdate = nodeAwaitingSuffixLinkUpdate.SuffixLink = CreateInternalNode();
            }
        }
    }

    private Node CreateInternalNode() {
        var nextActivePosition = _activeEdge.Begin + _activeLength;

        _activeEdge.Node = new() {
            Edges = new() {
                [_text[^1]] = new() {
                    Begin = _text.Count - 1,
                    End = int.MaxValue
                },
                [_text[nextActivePosition]] = new() {
                    Begin = nextActivePosition,
                    End = _activeEdge.End,
                    Node = _activeEdge.Node
                }
            },
            SuffixLink = _rootNode
        };
        _activeEdge.End = nextActivePosition;

        return _activeEdge.Node;
    }
}
