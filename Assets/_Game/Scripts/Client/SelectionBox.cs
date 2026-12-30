using UnityEngine;

namespace RTS.Client
{
    public sealed class SelectionBox : MonoBehaviour
    {
        public Rect? Rect { get; set; }

        void OnGUI()
        {
            if (Rect == null) return;
            var rect = Rect.Value;
            // Screen pixels count up from the bottom, GUI from the top.
            var area = new Rect(rect.x, Screen.height - rect.yMax, rect.width, rect.height);
            var previous = GUI.color;
            GUI.color = new Color(1f, 0.9f, 0.4f, 0.25f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
