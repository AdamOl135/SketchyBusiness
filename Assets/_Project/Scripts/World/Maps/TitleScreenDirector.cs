using System;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Drawing;
using Scrubble.Game;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The living background of the title screen: the theater with two characters. When the screen opens, the character at the back waves once
    /// and "Welcome!" is written on the board, stroke by stroke, then left there. Closing an overlay (settings, customize...) plays both again.
    /// The propeller on the other character's hat spins all the time (the accessory itself does that).
    /// </summary>
    public sealed class TitleScreenDirector : MonoBehaviour
    {
        [Serializable]
        private struct Character
        {
            public AvatarRig Rig;
            public Color Color;
            [Tooltip("1-based index in the accessory catalog; 0 = none.")]
            public byte Accessory;
        }

        [SerializeField] private MapRoot map;
        [SerializeField] private CanvasSurface surface;
        [SerializeField] private AccessoryCatalog catalog;
        [SerializeField] private Character[] characters;
        [Tooltip("The character who waves.")]
        [SerializeField] private AvatarAnimator waver;
        [SerializeField] private EmoteKind greeting = EmoteKind.Hello;
        [SerializeField] private string message = "Welcome!";
        [SerializeField] private Color markerColor = new(0.04f, 0.04f, 0.06f);

        [Header("Timing (seconds after the screen opens)")]
        [SerializeField] private float waveDelay = 0.4f;
        [SerializeField] private float writeDelay = 1.3f;
        [SerializeField] private float writeSeconds = 4f;

        [Header("Handwriting on the board")]
        [Tooltip("Width of the text as a fraction of the canvas width.")]
        [Range(0.3f, 0.95f)]
        [SerializeField] private float textWidth = 0.76f;
        [Tooltip("Marker thickness as a fraction of the canvas width.")]
        [SerializeField] private float markerThickness = 0.02f;

        [Header("Replay")]
        [Tooltip("When all of these have closed again after one was open, the greeting plays again.")]
        [SerializeField] private GameObject[] overlays;

        private readonly List<Vector2> points = new();
        private StrokeWriter writer;
        private float elapsed;
        private bool waved;
        private bool overlayWasOpen;
        private bool writerPending;

        private void Start()
        {
            if (map != null)
            {
                map.ScreenDisplay.Bind(surface);
                map.ApplyAmbient();
            }

            foreach (Character character in characters)
                new AvatarLook(character.Rig, catalog).Apply(character.Color, character.Accessory);

            Replay();
        }

        /// <summary>Wipes the board and plays the wave and the writing from the start.</summary>
        public void Replay()
        {
            surface.ClearArtwork();
            writer = null;
            writerPending = true;
            elapsed = 0f;
            waved = false;
        }

        /// <summary>Lays out the greeting in the player's language; done when the writing starts, so a language picked at start-up is in place.</summary>
        private void PrepareWriter()
        {
            writerPending = false;
            Vector2Int size = surface.Size;
            List<List<Vector2>> strokes = StrokeFont.Layout(Loc.GetOr("TitleWelcome", message), new Vector2(size.x * 0.5f, size.y * 0.5f), size.x * textWidth);
            float brush = size.x * markerThickness;
            writer = new StrokeWriter(strokes, brush * 0.22f, brush * 2f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            if (!waved && elapsed >= waveDelay)
            {
                waved = true;
                if (waver != null)
                    waver.PlayEmote(greeting);
            }

            if (writerPending && elapsed >= writeDelay)
                PrepareWriter();

            if (writer != null && !writer.Finished && elapsed >= writeDelay)
            {
                float written = Mathf.Clamp01((elapsed - writeDelay) / Mathf.Max(0.1f, writeSeconds)) * writer.TotalLength;
                points.Clear();
                writer.Advance(written, points);
                if (points.Count > 0)
                    surface.DrawStamps(points, surface.Size.x * markerThickness, markerColor);
            }

            WatchOverlays();
        }

        private void WatchOverlays()
        {
            if (overlays == null)
                return;

            bool open = false;
            foreach (GameObject overlay in overlays)
                open |= overlay != null && overlay.activeInHierarchy;

            if (overlayWasOpen && !open)
                Replay();
            overlayWasOpen = open;
        }
    }
}
