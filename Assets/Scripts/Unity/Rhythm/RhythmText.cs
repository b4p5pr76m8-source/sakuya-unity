#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public sealed class RhythmText
    {
        [Serializable] private sealed class Table { public Entry[] entries = Array.Empty<Entry>(); }
        [Serializable] private sealed class Entry { public string key = "", value = ""; }
        private readonly Dictionary<string,string> values = new Dictionary<string,string>();
        public RhythmText(TextAsset json)
        { foreach (var entry in JsonUtility.FromJson<Table>(json.text).entries) values.Add(entry.key,entry.value); }
        public string Get(string key) => values.TryGetValue(key,out var value) ? value : key;
        public string Stat(string key, object value) => string.Format(Get("stat"),Get(key),value);
    }
}
