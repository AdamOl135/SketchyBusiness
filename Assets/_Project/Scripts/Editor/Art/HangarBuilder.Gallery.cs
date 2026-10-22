using UnityEngine;

namespace Scrubble.EditorTools
{
    internal sealed partial class HangarBuilder
    {
        // The kit's catwalk deck is 2 m wide with its rail on the +X side and a support pillar under the middle of the rail; the
        // deck runs along +Z. The gallery runs round three walls (west, south, east) with the rail on the hall side; the north
        // wall is left clear so nothing hides the screen.
        private const string CatwalkLong = "Structures/Catwalk/Catwalk Long Rails";
        private const string CatwalkCorner = "Structures/Catwalk/Catwalk Corner";
        private const string CatwalkStairs = "Structures/Catwalk/Catwalk Stairs";
        private const string CatwalkStairsWide = "Structures/Catwalk/CatWalk Stairs Wide";

        /// <summary>Where the gallery's deck starts along each long wall: just past the corner piece's six metres.</summary>
        private const float GalleryStartAlong = -InnerZ + Tile;

        /// <summary>How many long-wall catwalk pieces there are (they are stretched a hair so the run ends exactly at the north wall).</summary>
        private const int LongPieces = 8;

        /// <summary>Indices of the long-wall pieces that are staircases down to the floor.</summary>
        private static readonly int[] StairPieces = { 1, 6 };

        private void BuildGalleries()
        {
            Transform gallery = Group("Gallery");

            float longLength = (InnerZ - GalleryStartAlong) / LongPieces;
            float stretch = longLength / Tile;
            for (int i = 0; i < LongPieces; i++)
            {
                // The two stair pieces differ in width, and the sides swap which gets the wide one.
                bool stairs = System.Array.IndexOf(StairPieces, i) >= 0;
                bool first = i == StairPieces[0];
                string west = stairs ? (first ? CatwalkStairs : CatwalkStairsWide) : CatwalkLong;
                string east = stairs ? (first ? CatwalkStairsWide : CatwalkStairs) : CatwalkLong;

                float start = GalleryStartAlong + i * longLength;
                // West: deck against the wall, rail towards +X. East: turned half way round, so +Z runs towards -Z.
                Place(west, gallery, new Vector3(-InnerX, 0f, start), 0f, new Vector3(1f, 1f, stretch));
                Place(east, gallery, new Vector3(InnerX, 0f, start + longLength), 180f, new Vector3(1f, 1f, stretch));
            }

            // South run between the corners: turned so +X (the rail) faces north, +Z runs towards -X.
            float southStart = -InnerX + Tile;
            float southLength = (InnerX * 2f - Tile * 2f) / 5f;
            for (int i = 0; i < 5; i++)
                Place(CatwalkLong, gallery, new Vector3(southStart + (i + 1) * southLength, 0f, -InnerZ), 270f, new Vector3(1f, 1f, southLength / Tile));

            // Corners: the southeast one is a plain half turn; the southwest one is its mirror image (the piece is not symmetric).
            Place(CatwalkCorner, gallery, new Vector3(InnerX, 0f, -InnerZ + Tile), 180f);
            Place(CatwalkCorner, gallery, new Vector3(-InnerX, 0f, -InnerZ + Tile), 0f, new Vector3(1f, 1f, -1f));
        }
    }
}
