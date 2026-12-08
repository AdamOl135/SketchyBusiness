using System.Collections.Generic;
using Scrubble.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The "what do I press" list at the bottom of the Controls page: grouped rows with the keyboard and mouse keys and the gamepad buttons
    /// side by side, drawn as key caps. The key names come from the project's input actions (so they are always what the game uses) and the
    /// list is drawn again when the language changes.
    /// </summary>
    public sealed class ControlsListView : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private SettingsStyle style;
        [Tooltip("Inactive templates; the list adds its copies after them.")]
        [SerializeField] private TMP_Text groupTemplate;
        [SerializeField] private GameObject columnsTemplate;
        [SerializeField] private GameObject rowTemplate;
        [SerializeField] private GameObject capTemplate;

        private readonly List<GameObject> built = new();
        private bool dirty;

        private void Awake() => Loc.LanguageChanged += HandleLanguageChanged;

        private void Start()
        {
            groupTemplate.gameObject.SetActive(false);
            columnsTemplate.SetActive(false);
            rowTemplate.SetActive(false);
            capTemplate.SetActive(false);
            Build();
        }

        private void OnEnable()
        {
            if (dirty && built.Count > 0)
            {
                dirty = false;
                Build();
            }
        }

        private void OnDestroy() => Loc.LanguageChanged -= HandleLanguageChanged;

        private void HandleLanguageChanged()
        {
            if (built.Count == 0)
                return;
            if (isActiveAndEnabled)
                Build();
            else
                dirty = true;
        }

        private void Build()
        {
            foreach (GameObject old in built)
                Destroy(old);
            built.Clear();

            Transform parent = rowTemplate.transform.parent;
            GameObject columns = Instantiate(columnsTemplate, parent);
            columns.SetActive(true);
            columns.transform.Find("Keyboard Header").GetComponent<TMP_Text>().text = Loc.Get("ControlsColumnKeyboard");
            columns.transform.Find("Gamepad Header").GetComponent<TMP_Text>().text = Loc.Get("ControlsColumnGamepad");
            built.Add(columns);

            string group = null;
            int index = 0;
            foreach (ControlSpec spec in ControlsGuide.Rows)
            {
                if (spec.GroupKey != group)
                {
                    group = spec.GroupKey;
                    TMP_Text heading = Instantiate(groupTemplate, parent);
                    heading.gameObject.SetActive(true);
                    heading.text = Loc.Get(group);
                    built.Add(heading.gameObject);
                    index = 0;
                }

                GameObject row = Instantiate(rowTemplate, parent);
                row.SetActive(true);
                row.GetComponent<Image>().color = index++ % 2 == 0 ? style.rowA : style.rowB;
                row.transform.Find("Label").GetComponent<TMP_Text>().text = Loc.Get(spec.LabelKey);
                Fill(row.transform.Find("Keyboard"), Names(spec, gamepad: false), gamepad: false);
                Fill(row.transform.Find("Gamepad"), Names(spec, gamepad: true), gamepad: true);
                built.Add(row);
            }
        }

        /// <summary>The key names of one column of a row: written by hand, or read from the bindings of the row's input actions.</summary>
        private List<string> Names(ControlSpec spec, bool gamepad)
        {
            var names = new List<string>();
            string[] fixedNames = gamepad ? spec.Gamepad : spec.Keyboard;
            if (fixedNames != null)
            {
                foreach (string name in fixedNames)
                    names.Add(ControlsGuide.Fixed(name));
                return names;
            }

            foreach (string actionName in spec.Actions)
            {
                InputAction action = actions.FindAction(actionName);
                if (action == null)
                    continue;
                foreach (InputBinding binding in action.bindings)
                {
                    if (binding.isComposite || ControlsGuide.IsGamepad(binding.path) != gamepad)
                        continue;
                    string name = ControlsGuide.KeyName(binding.path);
                    if (name != null && !names.Contains(name))
                        names.Add(name);
                }
            }
            return names;
        }

        private void Fill(Transform cell, List<string> names, bool gamepad)
        {
            if (names.Count == 0)
                names.Add("-");
            foreach (string name in names)
            {
                GameObject cap = Instantiate(capTemplate, cell);
                cap.SetActive(true);
                var image = cap.GetComponent<Image>();
                var text = cap.GetComponentInChildren<TMP_Text>();
                text.text = name;
                bool none = name == "-";
                image.color = none ? Color.clear : gamepad ? style.accent : style.controlBack;
                text.color = none ? style.mutedText : gamepad ? style.onAccent : style.text;
            }
        }
    }
}
