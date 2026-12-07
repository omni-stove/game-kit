using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class VoiceRoster
    {
        private readonly Dictionary<string, int> _players = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _verified = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public event Action Changed;

        public IEnumerable<string> ProductUserIds => _players.Keys;

        public int Count => _players.Count;

        public void Set(string productUserId, int playerId, bool verified)
        {
            if (string.IsNullOrEmpty(productUserId))
            {
                throw new ArgumentException("a product user id is required", nameof(productUserId));
            }

            if (playerId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId), playerId, "a player id must not be negative");
            }

            if (_players.TryGetValue(productUserId, out var current) && current == playerId && _verified.Contains(productUserId) == verified)
            {
                return;
            }

            _players[productUserId] = playerId;
            SetVerified(productUserId, verified);
            Changed?.Invoke();
        }

        public void Remove(string productUserId)
        {
            if (!string.IsNullOrEmpty(productUserId) && _players.Remove(productUserId))
            {
                _verified.Remove(productUserId);
                Changed?.Invoke();
            }
        }

        public void Clear()
        {
            if (_players.Count == 0)
            {
                return;
            }

            _players.Clear();
            _verified.Clear();
            Changed?.Invoke();
        }

        // サーバーはいつも全員分を送るので、届いた一覧で置き換え、変わったときだけ 1 度知らせる。
        // 先に全部を確かめるので、断った一覧は前の名簿を少しも書き換えない。
        public void Apply(IVoiceRosterSource message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            Validate(message);
            if (Same(message))
            {
                return;
            }

            _players.Clear();
            _verified.Clear();
            for (var i = 0; i < message.Count; i++)
            {
                _players[message.ProductUserId(i)] = message.PlayerId(i);
                SetVerified(message.ProductUserId(i), message.Verified(i));
            }

            Changed?.Invoke();
        }

        public bool TryGetPlayerId(string productUserId, out int playerId)
        {
            playerId = 0;
            return !string.IsNullOrEmpty(productUserId) && _players.TryGetValue(productUserId, out playerId);
        }

        public bool IsVerified(string productUserId)
        {
            return !string.IsNullOrEmpty(productUserId) && _verified.Contains(productUserId);
        }

        private void SetVerified(string productUserId, bool verified)
        {
            if (verified)
            {
                _verified.Add(productUserId);
            }
            else
            {
                _verified.Remove(productUserId);
            }
        }

        // 同じ Id が 2 度あると数と中身が同じでも置き換えた結果が変わり、1 人の声を 2 人に結び付けることにもなるので断る。
        private void Validate(IVoiceRosterSource message)
        {
            _seen.Clear();
            for (var i = 0; i < message.Count; i++)
            {
                var productUserId = message.ProductUserId(i);
                if (string.IsNullOrEmpty(productUserId))
                {
                    throw new ArgumentException("roster entry " + i + " has no product user id", nameof(message));
                }

                if (message.PlayerId(i) < 0)
                {
                    throw new ArgumentException("roster entry " + i + " has a negative player id", nameof(message));
                }

                if (!_seen.Add(productUserId))
                {
                    throw new ArgumentException("roster entry " + i + " repeats product user id " + productUserId, nameof(message));
                }
            }

            _seen.Clear();
        }

        private bool Same(IVoiceRosterSource message)
        {
            if (message.Count != _players.Count)
            {
                return false;
            }

            for (var i = 0; i < message.Count; i++)
            {
                if (!_players.TryGetValue(message.ProductUserId(i), out var playerId) || playerId != message.PlayerId(i)
                    || _verified.Contains(message.ProductUserId(i)) != message.Verified(i))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
