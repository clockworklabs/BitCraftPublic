using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BitCraft
{
    /// <summary>
    /// An Aho-Corasick node for word-level matching.
    /// </summary>
    internal class AcNode
    {
        public readonly Dictionary<string, AcNode> Children =
            new Dictionary<string, AcNode>(StringComparer.OrdinalIgnoreCase);

        public AcNode Failure;                 // failure link
        public List<int> OutputPhraseLengths;  // if this node corresponds to ends of X-word phrases

        public AcNode()
        {
            OutputPhraseLengths = new List<int>();
        }
    }

    public static class ProfanityFilter
    {
        // Root of the Aho-Corasick automaton
        private static readonly AcNode _root = new AcNode();

        // We’ll build the automaton once, in the static constructor.
        static ProfanityFilter()
        {
            BuildAutomaton(ProfanityWords.All);
        }

        /// <summary>
        /// Builds the Aho-Corasick trie + failure links from a list of profanity phrases.
        /// Each phrase may be multiple words (separated by spaces). We split on whitespace,
        /// insert into the trie, then do a BFS to create failure links.
        /// </summary>
        private static void BuildAutomaton(IEnumerable<string> profanityPhrases)
        {
            // 1) Insert each phrase (split into words) into the trie
            foreach (var phrase in profanityPhrases)
            {
                var words = phrase
                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;

                var node = _root;
                foreach (var w in words)
                {
                    if (!node.Children.TryGetValue(w, out var child))
                    {
                        child = new AcNode();
                        node.Children[w] = child;
                    }
                    node = child;
                }
                // Mark the end of a phrase. We store the phrase length so that when we match,
                // we know how many tokens to censor.
                node.OutputPhraseLengths.Add(words.Length);
            }

            // 2) Build failure links (classic BFS)
            var queue = new Queue<AcNode>();

            // For all direct children of root, failure → root
            foreach (var kv in _root.Children)
            {
                kv.Value.Failure = _root;
                queue.Enqueue(kv.Value);
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                // For each edge “wordToken → childNode”
                foreach (var kv in current.Children)
                {
                    var wordToken = kv.Key;
                    var childNode = kv.Value;

                    // Find failure state for childNode
                    var f = current.Failure;
                    while (f != null && !f.Children.ContainsKey(wordToken))
                    {
                        f = f.Failure;
                    }
                    childNode.Failure = (f != null && f.Children.TryGetValue(wordToken, out var failTo))
                                         ? failTo
                                         : _root;

                    // Propagate any outputs (if failure state is itself an end) 
                    childNode.OutputPhraseLengths
                        .AddRange(childNode.Failure.OutputPhraseLengths);

                    queue.Enqueue(childNode);
                }
            }
        }

        /// <summary>
        /// Replaces each profane word/phrase (word-level) with replacementChar runs.
        /// </summary>
        public static string Censor(string input, char replacementChar = '*')
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            // 1) Tokenize the entire input into (word | punctuation | whitespace).
            //    We’ll keep punctuation & whitespace intact so that we can rebuild exactly.
            //    Each “\w+” counts as a “word token” that could match a profanity dictionary entry.
            var allTokens = Regex.Matches(input, @"\w+|[^\w\s]+|\s+")
                                 .Cast<Match>()
                                 .Select(m => m.Value)
                                 .ToList();

            // 2) Build a separate list of only the word-tokens, and track their indices.
            var wordTokens = new List<string>();
            var wordTokenIndices = new List<int>();
            for (var t = 0; t < allTokens.Count; t++)
            {
                if (Regex.IsMatch(allTokens[t], @"^\w+$"))
                {
                    wordTokens.Add(allTokens[t]);
                    wordTokenIndices.Add(t);
                }
            }

            // 3) Run Aho-Corasick on wordTokens[] in a single pass.
            //    Whenever we land in a node whose OutputPhraseLengths is nonempty,
            //    we mark that ending index as a match for each phrase length.
            var W = wordTokens.Count;
            var toCensor = new bool[W]; // toCensor[i]→ wordTokens[i] should be censored.

            var state = _root;
            for (var i = 0; i < W; i++)
            {
                var w = wordTokens[i];

                // Follow trie edges / failure links
                while (state != _root && !state.Children.ContainsKey(w))
                {
                    state = state.Failure;
                }
                if (state.Children.TryGetValue(w, out var next))
                {
                    state = next;
                }

                // If this state has any output phrase lengths, mark those spans
                if (state.OutputPhraseLengths.Count > 0)
                {
                    foreach (var phraseLen in state.OutputPhraseLengths)
                    {
                        // Last phraseLen words end at index i, so start = i - phraseLen + 1
                        var startWordIndex = i - phraseLen + 1;
                        if (startWordIndex < 0)
                            continue; // sanity check

                        for (var k = startWordIndex; k <= i; k++)
                        {
                            toCensor[k] = true;
                        }
                    }
                }
            }

            // 4) Reconstruct the output tokens. Whenever a wordToken[i] is marked,
            //    replace it with replacementChar repeated length of that token.
            foreach (var pair in wordTokenIndices.Select((tokIdx, wordIdx) => new { tokIdx, wordIdx }))
            {
                if (toCensor[pair.wordIdx])
                {
                    var orig = allTokens[pair.tokIdx];
                    allTokens[pair.tokIdx] = new string(replacementChar, 3); // always replace censored word with ***
                }
            }

            return string.Concat(allTokens);
        }
    }
}