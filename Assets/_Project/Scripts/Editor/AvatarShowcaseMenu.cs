using Scrubble.World;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>Tools > Scrubble > Add Avatar Showcase: puts the posing helper on the selected character.</summary>
    internal static class AvatarShowcaseMenu
    {
        [MenuItem("Tools/Scrubble/Add Avatar Showcase to Selected Character")]
        private static void Add()
        {
            GameObject selected = Selection.activeGameObject;
            var avatar = selected != null ? selected.GetComponentInParent<PlayerAvatar>() : null;
            if (avatar == null)
            {
                EditorUtility.DisplayDialog("Avatar Showcase", "Select a PlayerAvatar (the character) in the Hierarchy first.", "OK");
                return;
            }

            AvatarShowcase showcase = Undo.AddComponent<AvatarShowcase>(avatar.gameObject);
            Selection.activeGameObject = avatar.gameObject;
            EditorGUIUtility.PingObject(showcase);
        }
    }
}
