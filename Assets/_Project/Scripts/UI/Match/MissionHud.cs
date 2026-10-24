using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>The words for missions.</summary>
    public static class MissionText
    {
        public static string Title => Loc.Get("MissionTitle");

        public static string Describe(MissionKind kind, int target) => kind switch
        {
            MissionKind.CollectCoins => Loc.Format("MissionCollectCoins", target),
            MissionKind.PoopHits => Loc.Format("MissionPoopHits", target),
            MissionKind.TomatoHits => Loc.Format("MissionTomatoHits", target),
            MissionKind.BatHits => Loc.Format("MissionBatHits", target),
            MissionKind.Overboard => target == 1 ? Loc.Get("MissionOverboardOne") : Loc.Format("MissionOverboardMany", target),
            _ => string.Empty
        };

        public static string Reward(int points) => Loc.Format("MissionReward", points);

        public static string Complete(int points) => Loc.Format("MissionComplete", points);
    }

    /// <summary>
    /// The local player's mission: a small panel with what to do, the progress and the reward; a blip when it advances and a
    /// banner when it is finished.
    /// </summary>
    public sealed class MissionHud : MonoBehaviour
    {
        [SerializeField] private MissionController missions;
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text banner;
        [SerializeField] private Color working = new(0.98f, 0.8f, 0.3f);
        [SerializeField] private Color done = new(0.4f, 0.9f, 0.5f);
        [SerializeField] private float bannerSeconds = 2.8f;
        [SerializeField] private float fadeSpeed = 6f;

        private int lastProgress = -1;
        private float bannerRemaining;

        private void OnEnable()
        {
            missions.Completed += HandleCompleted;
            banner.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            missions.Completed -= HandleCompleted;
        }

        private void Update()
        {
            MissionState current = default;
            bool has = missions.IsSpawned && missions.TryGetMission(sabotage.LocalPlayerId, out current);

            panel.alpha = Mathf.MoveTowards(panel.alpha, has ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
            if (has)
            {
                bool finished = current.Done;
                Color colour = finished ? done : working;
                title.text = MissionText.Title;
                description.text = MissionText.Describe(current.Kind, current.Target);
                progressText.text = finished ? Loc.Get("MissionDone") : $"{current.Progress}/{current.Target}  {MissionText.Reward(current.Reward)}";
                progressText.color = Color.white;
                fill.fillAmount = current.Target > 0 ? Mathf.Clamp01((float)current.Progress / current.Target) : 0f;
                fill.color = colour;

                if (lastProgress >= 0 && current.Progress > lastProgress && !finished && SfxPlayer.Instance != null)
                    SfxPlayer.Instance.Play2D(Sfx.PickUp, 0.8f);
                lastProgress = current.Progress;
            }
            else
            {
                lastProgress = -1;
            }

            if (bannerRemaining > 0f)
            {
                bannerRemaining -= Time.unscaledDeltaTime;
                banner.gameObject.SetActive(bannerRemaining > 0f);
            }
        }

        private void HandleCompleted(PlayerId player, MissionKind kind, int reward)
        {
            if (player != sabotage.LocalPlayerId)
                return;

            banner.text = MissionText.Complete(reward);
            banner.gameObject.SetActive(true);
            bannerRemaining = bannerSeconds;
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(Sfx.CorrectGuess, 0.9f);
        }
    }
}
