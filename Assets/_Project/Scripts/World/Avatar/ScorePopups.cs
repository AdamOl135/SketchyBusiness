using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Gameplay;
using TMPro;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Floating "+230" above an avatar whenever that player's score goes up, visible to everyone in the
    /// theater. Driven by the replicated roster, so it needs no extra network messages. The first time a
    /// player is seen (joining, or a late joiner seeing existing scores) only sets a baseline.
    /// </summary>
    public sealed class ScorePopups : MonoBehaviour
    {
        [SerializeField] private MatchRoster roster;
        [Tooltip("Inactive world-space text cloned for each popup.")]
        [SerializeField] private TextMeshPro template;
        [SerializeField] private float startHeight = 2.1f;
        [SerializeField] private float riseSpeed = 0.8f;
        [SerializeField] private float lifetimeSeconds = 1.6f;
        [SerializeField] private Color color = new(0.35f, 0.95f, 0.45f);

        private readonly Dictionary<PlayerId, int> lastScores = new();
        private readonly List<(TextMeshPro label, float age)> active = new();
        private readonly HashSet<PlayerId> present = new();

        private void OnEnable()
        {
            roster.Changed += HandleRosterChanged;
            template.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            roster.Changed -= HandleRosterChanged;
        }

        private void HandleRosterChanged()
        {
            present.Clear();
            foreach (RosterEntry entry in roster.Entries)
            {
                PlayerId player = entry.PlayerId;
                present.Add(player);
                if (lastScores.TryGetValue(player, out int last) && entry.Score > last)
                    Spawn(player, entry.Score - last);
                lastScores[player] = entry.Score;
            }

            var gone = new List<PlayerId>();
            foreach (PlayerId player in lastScores.Keys)
            {
                if (!present.Contains(player))
                    gone.Add(player);
            }
            foreach (PlayerId player in gone)
                lastScores.Remove(player);
        }

        private void Spawn(PlayerId player, int points)
        {
            PlayerAvatar avatar = FindAvatar(player);
            if (avatar == null)
                return;

            TextMeshPro label = Instantiate(template, avatar.transform.position + Vector3.up * startHeight, Quaternion.identity, transform);
            label.text = $"+{points}";
            label.color = color;
            label.gameObject.SetActive(true);
            active.Add((label, 0f));
        }

        private void Update()
        {
            Camera viewer = Camera.main;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                (TextMeshPro label, float age) = active[i];
                age += Time.deltaTime;
                if (age >= lifetimeSeconds || label == null)
                {
                    if (label != null)
                        Destroy(label.gameObject);
                    active.RemoveAt(i);
                    continue;
                }

                label.transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
                if (viewer != null)
                    label.transform.rotation = Quaternion.LookRotation(label.transform.position - viewer.transform.position, Vector3.up);
                Color faded = color;
                faded.a = 1f - age / lifetimeSeconds;
                label.color = faded;
                active[i] = (label, age);
            }
        }

        private static PlayerAvatar FindAvatar(PlayerId player)
        {
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                if (avatar.PlayerId == player)
                    return avatar;
            }
            return null;
        }
    }
}
