using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Tomato splats over the whole screen of the player who got hit. Each hit adds a few splats (more hits, less you
    /// can see, but a fresh splat is never fully opaque). They drip down and fade over about 10 s; each press of Wipe
    /// (R / Y) takes a chunk off all of them. Never blocks clicks; cleared when the turn ends.
    /// </summary>
    public sealed class SplatOverlay : MonoBehaviour
    {
        private sealed class View
        {
            public Image Image;
            public Vector2 BasePosition;
            public float Size;
        }

        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private RectTransform container;
        [Tooltip("Inactive image cloned for each splat.")]
        [SerializeField] private Image splatTemplate;
        [SerializeField] private TMP_Text wipeHint;
        [SerializeField] private InputActionReference wipeAction;
        [SerializeField] private Color tomatoColor = new(0.82f, 0.09f, 0.06f, 1f);
        [SerializeField] private Color poopColor = new(0.36f, 0.22f, 0.09f, 1f);
        [SerializeField] private int spriteVariants = 5;
        [Tooltip("How far a splat slides down as it drips away, relative to its size.")]
        [SerializeField] private float dripDistance = 0.45f;

        private const int KindTomato = 0;
        private const int KindPoop = 1;

        private readonly Dictionary<int, View> views = new();
        private readonly List<int> removed = new();
        private readonly HashSet<int> alive = new();
        private Sprite[] sprites;
        private SplatModel model;
        private float intensity = 1f;

        private void Awake()
        {
            sprites = new Sprite[Mathf.Max(1, spriteVariants)];
            for (int i = 0; i < sprites.Length; i++)
                sprites[i] = SplatSprites.CreateSplat(1000 + i * 7919);
            splatTemplate.gameObject.SetActive(false);
            wipeHint.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            wipeAction.action.Enable();
            sabotage.Impacted += HandleImpacted;
            state.Changed += HandleStateChanged;
        }

        private void OnDisable()
        {
            sabotage.Impacted -= HandleImpacted;
            state.Changed -= HandleStateChanged;
        }

        private void Start()
        {
            SabotageConfig config = sabotage.Config;
            model = new SplatModel(config.SplatDripSeconds, config.WipePerPress, config.MaxSplats);
        }

        private void HandleImpacted(ProjectileImpact impact)
        {
            if (!impact.Applied || impact.Target != sabotage.LocalPlayerId)
                return;

            if (impact.Projectile == SabotageKind.Tomato)
                AddSplats(KindTomato, sabotage.Config.SplatsPerHit, sabotage.Config.SplatSize, 0f);
            else if (impact.Projectile == SabotageKind.Poop)
                AddSplats(KindPoop, sabotage.Config.PoopSplatsPerHit, sabotage.Config.PoopSplatSize, sabotage.Config.PoopDripSeconds);
            else
                return;

            // Poop's sound is the face hit, played with the impact itself (ProjectileVisuals); only the tomato needs one here.
            if (impact.Projectile == SabotageKind.Tomato && SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(Sfx.TomatoPlop, 1f);
        }

        private void AddSplats(int kind, int count, Vector2 sizeRange, float dripSeconds)
        {
            intensity = sabotage.Intensity;
            Rect area = container.rect;
            for (int i = 0; i < count; i++)
            {
                int id = model.Add(kind, dripSeconds);
                float size = area.height * Random.Range(sizeRange.x, sizeRange.y);
                Image image = Instantiate(splatTemplate, container);
                image.sprite = sprites[Random.Range(0, sprites.Length)];
                image.rectTransform.sizeDelta = new Vector2(size, size);
                image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
                image.gameObject.SetActive(true);

                // Anywhere on screen, biased a little towards the middle where the action is.
                var position = new Vector2(
                    (Random.value + Random.value - 1f) * area.width * 0.45f,
                    (Random.value + Random.value - 1f) * area.height * 0.42f);
                views[id] = new View { Image = image, BasePosition = position, Size = size };
            }
        }

        private void HandleStateChanged()
        {
            if (state.Phase != MatchPhase.Drawing && model != null && !model.IsEmpty)
                model.Clear();
        }

        private void Update()
        {
            if (model == null)
                return;

            model.Tick(Time.deltaTime);
            if (!model.IsEmpty && !TextInputFocus.IsTyping && wipeAction.action.WasPressedThisFrame())
            {
                model.Wipe();
                if (SfxPlayer.Instance != null)
                    SfxPlayer.Instance.Play2D(Sfx.Wipe, 0.7f);
            }

            Sync();
            wipeHint.gameObject.SetActive(!model.IsEmpty);
            if (!model.IsEmpty)
                wipeHint.text = InputPrompts.Pick(MatchText.WipeHint, MatchText.WipeHintGamepad);
        }

        private void Sync()
        {
            alive.Clear();
            SabotageConfig config = sabotage.Config;
            foreach (SplatModel.Splat splat in model.Splats)
            {
                alive.Add(splat.Id);
                if (!views.TryGetValue(splat.Id, out View view))
                    continue;

                float gone = 1f - splat.Amount;
                bool poop = splat.Kind == KindPoop;
                Color color = poop ? poopColor : tomatoColor;
                color.a = (poop ? config.PoopSplatOpacity : config.SplatOpacity) * intensity * Mathf.Pow(splat.Amount, 0.6f);
                view.Image.color = color;
                view.Image.rectTransform.anchoredPosition = view.BasePosition + Vector2.down * (gone * dripDistance * view.Size);
                view.Image.rectTransform.localScale = new Vector3(1f - gone * 0.1f, 1f + gone * 0.35f, 1f);
            }

            removed.Clear();
            foreach (KeyValuePair<int, View> pair in views)
            {
                if (!alive.Contains(pair.Key))
                    removed.Add(pair.Key);
            }
            foreach (int id in removed)
            {
                Destroy(views[id].Image.gameObject);
                views.Remove(id);
            }
        }
    }
}
