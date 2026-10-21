using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>
    /// One language's shipped word list. The words live in a plain text file (one per line) so new
    /// languages or packs are added by dropping in a file and an asset, without code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrubble/Word Pack", fileName = "WordPack")]
    public sealed class WordPack : ScriptableObject
    {
        [Tooltip("IETF-style language code, e.g. \"en\", \"de\", \"pt-BR\".")]
        [SerializeField] private string languageCode = "en";
        [SerializeField] private string displayName = "English";
        [SerializeField] private TextAsset wordsFile;

        private List<string> words;

        public string LanguageCode => languageCode;
        public string DisplayName => displayName;

        public IReadOnlyList<string> Words => words ??= WordRules.ParseWordList(wordsFile != null ? wordsFile.text : string.Empty);
    }
}
