using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>All shipped word packs and chat-filter lists, looked up by language code.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Word Library", fileName = "WordLibrary")]
    public sealed class WordLibrary : ScriptableObject
    {
        [System.Serializable]
        public struct FilterList
        {
            public string LanguageCode;
            [Tooltip("One banned word per line; '#' starts a comment.")]
            public TextAsset Words;
        }

        [SerializeField] private WordPack[] packs;
        [SerializeField] private FilterList[] filterLists;

        /// <summary>The pack for the language, or the first pack if that language is not shipped.</summary>
        public WordPack GetPack(string languageCode)
        {
            foreach (WordPack pack in packs)
            {
                if (pack != null && pack.LanguageCode == languageCode)
                    return pack;
            }
            return packs.Length > 0 ? packs[0] : null;
        }

        /// <summary>Filter words for every shipped language: chat in any language gets masked.</summary>
        public string GetAllFilterText()
        {
            var builder = new System.Text.StringBuilder();
            foreach (FilterList list in filterLists)
            {
                if (list.Words != null)
                    builder.AppendLine(list.Words.text);
            }
            return builder.ToString();
        }
    }
}
