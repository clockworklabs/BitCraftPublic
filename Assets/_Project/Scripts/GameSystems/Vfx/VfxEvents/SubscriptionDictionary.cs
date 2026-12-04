using System;
using System.Collections.Generic;

namespace BitCraft.VFX
{
    public class SubscriptionDictionary<TKey, TCallbackArgs>
    {
        public struct SubscriptionToken
        {
            public TKey Key;
            public Guid Guid;
            public Action<TCallbackArgs> Callback;
        }

        private Dictionary<TKey, List<SubscriptionToken>> _subscribers = new();
        private List<SubscriptionToken> _tempCallbackList = new();

        public SubscriptionToken Subscribe(TKey key, Action<TCallbackArgs> callback)
        {
            if (!_subscribers.TryGetValue(key, out var tokenList))
            {
                tokenList = new();
                _subscribers.Add(key, tokenList);
            }

            var token = new SubscriptionToken { Key = key, Guid = Guid.NewGuid(), Callback = callback };
            tokenList.Add(token);

            return token;
        }

        public void Unsubscribe(SubscriptionToken token)
        {
            var key = token.Key;

            if (!_subscribers.TryGetValue(key, out var tokens))
                return;

            for (int i = tokens.Count - 1; i >= 0; i--)
            {
                if (tokens[i].Guid == token.Guid)
                    tokens.RemoveAt(i);
            }
        }

        public bool HasSubscribers(TKey key) => _subscribers.TryGetValue(key, out var tokens) && tokens.Count > 0;

        public void RaiseEvent(TKey key, TCallbackArgs args)
        {
            if (!_subscribers.TryGetValue(key, out var tokens))
                return;

            // Iterate over a copy, because a callback sometimes results in that token being removed from the dictionary.
            _tempCallbackList.Clear();
            _tempCallbackList.AddRange(tokens);

            foreach (var token in _tempCallbackList)
                token.Callback?.Invoke(args);

            _tempCallbackList.Clear();
        }
    }

    public class SubscriptionDictionary<TKey>
    {
        public struct SubscriptionToken
        {
            public TKey Key;
            public Guid Guid;
            public Action Callback;
        }

        private Dictionary<TKey, List<SubscriptionToken>> _subscribers = new();

        public SubscriptionToken Subscribe(TKey key, Action callback)
        {
            if (!_subscribers.TryGetValue(key, out var tokenList))
            {
                tokenList = new();
                _subscribers.Add(key, tokenList);
            }

            var token = new SubscriptionToken { Key = key, Guid = Guid.NewGuid(), Callback = callback };
            tokenList.Add(token);

            return token;
        }

        public void Unsubscribe(SubscriptionToken token)
        {
            var key = token.Key;

            if (!_subscribers.TryGetValue(key, out var tokens))
                return;

            for (int i = tokens.Count - 1; i >= 0; i--)
            {
                if (tokens[i].Guid == token.Guid)
                    tokens.RemoveAt(i);
            }
        }

        public void RaiseEvent(TKey key)
        {
            if (!_subscribers.TryGetValue(key, out var tokens))
                return;

            foreach (var token in tokens)
                token.Callback?.Invoke();
        }
    }
}