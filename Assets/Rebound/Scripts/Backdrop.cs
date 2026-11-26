using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    /// <summary>
    /// The RE:BOUND backdrop: a pure black void with a curved blue globe grid.
    /// The grid is built from line renderers and follows the active camera so it
    /// always fills the screen.
    /// </summary>
    public static class Backdrop
    {
        const float HalfWidth = 26f;
        const float HalfHeight = 9f;

        public static GameObject BuildMenu(Transform parent)
        {
            return BuildSpace(parent, "MenuBackdrop");
        }

        public static GameObject BuildGame(Transform parent, LevelSpec spec)
        {
            return BuildSpace(parent, "Backdrop");
        }

        static GameObject BuildSpace(Transform parent, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.AddComponent<SpaceGridBackdrop>();

            Color line = Art.PlatformBlue;

            // Longitude-style curves: they pinch toward the top and bottom.
            const float lonStep = 4.8f;
            for (float x0 = -HalfWidth; x0 <= HalfWidth + 0.01f; x0 += lonStep)
            {
                var pts = new List<Vector2>(33);
                for (int i = 0; i <= 32; i++)
                {
                    float t = i / 32f;
                    float y = Mathf.Lerp(-HalfHeight, HalfHeight, t);
                    float k = 1f - 0.42f * (y / HalfHeight) * (y / HalfHeight);
                    pts.Add(new Vector2(x0 * k, y));
                }
                Art.AddNeonLine(root.transform, pts, line.A(0.60f), 0.016f, -900, false, 3.2f, 0.12f);
            }

            // Latitude-style arcs: they bow down toward the centre.
            const float latStep = 2.3f;
            for (float y0 = -HalfHeight; y0 <= HalfHeight + 0.01f; y0 += latStep)
            {
                var pts = new List<Vector2>(33);
                for (int i = 0; i <= 32; i++)
                {
                    float t = i / 32f;
                    float x = Mathf.Lerp(-HalfWidth, HalfWidth, t);
                    float bow = 1.05f * ((x / HalfWidth) * (x / HalfWidth) - 0.5f);
                    pts.Add(new Vector2(x, y0 + bow));
                }
                Art.AddNeonLine(root.transform, pts, line.A(0.50f), 0.016f, -901, false, 3.2f, 0.10f);
            }

            // Faint blue bloom behind the globe.
            Art.AddSprite(root.transform, Art.Glow, line.A(0.045f), new Vector3(0f, -1f, 0f),
                new Vector2(52f, 34f), -950, true, "Haze");

            return root;
        }
    }
}
