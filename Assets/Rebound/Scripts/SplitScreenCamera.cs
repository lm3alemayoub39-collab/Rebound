using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    /// <summary>Builds and tears down local split-screen viewports from the baked main camera.</summary>
    public static class SplitScreenCamera
    {
        static readonly List<Camera> _extra = new List<Camera>();

        public static void Setup(ReboundCamera rig, List<CoopPlayer> players)
        {
            Clear();
            if (rig == null || players == null || players.Count == 0) return;
            int n = Mathf.Clamp(players.Count, 1, 4);
            var main = rig.GetComponent<Camera>();
            rig.Group = null;

            for (int i = 1; i < n; i++)
            {
                var go = Object.Instantiate(rig.gameObject, rig.transform.parent);
                go.name = "SplitCamera_" + (i + 1);
                go.tag = "Untagged"; // only the original camera is Camera.main
                var listener = go.GetComponent<AudioListener>();
                if (listener != null) Object.Destroy(listener);
                var cam = go.GetComponent<Camera>();
                cam.rect = RectFor(i, n);
                cam.depth = main.depth - i;
                var subRig = go.GetComponent<ReboundCamera>();
                if (subRig != null && players[i].body != null)
                {
                    subRig.Follow(players[i].body.transform, true);
                    players[i].body.AimCamera = cam;
                    players[i].viewCamera = cam;
                }
                _extra.Add(cam);
            }

            if (main != null)
            {
                main.rect = RectFor(0, n);
                main.depth = 10;
            }
            if (players[0].body != null)
            {
                rig.Follow(players[0].body.transform, true);
                players[0].body.AimCamera = main;
                players[0].viewCamera = main;
            }
        }

        public static void Single(ReboundCamera rig, ReboundPlayer player)
        {
            Clear();
            if (rig == null) return;
            var main = rig.GetComponent<Camera>();
            if (main != null) main.rect = new Rect(0f, 0f, 1f, 1f);
            if (player == null) return;
            player.AimCamera = main;
            if (CoopSession.Instance != null)
                for (int i = 0; i < CoopSession.Instance.Players.Count; i++)
                {
                    CoopSession.Instance.Players[i].viewCamera = main;
                    if (CoopSession.Instance.Players[i].body != null)
                        CoopSession.Instance.Players[i].body.AimCamera = main;
                }
            var list = new List<Transform>();
            if (CoopSession.Instance != null)
                for (int i = 0; i < CoopSession.Instance.Players.Count; i++)
                    if (CoopSession.Instance.Players[i].body != null) list.Add(CoopSession.Instance.Players[i].body.transform);
            if (list.Count > 1) rig.FollowGroup(list.ToArray(), true);
            else rig.Follow(player.transform, true);
        }

        public static void Reset()
        {
            Clear();
            var cam = Camera.main;
            if (cam != null) cam.rect = new Rect(0f, 0f, 1f, 1f);
            var rig = cam != null ? cam.GetComponent<ReboundCamera>() : null;
            if (rig != null) { rig.Group = null; rig.SetMenu(); }
        }

        static void Clear()
        {
            for (int i = 0; i < _extra.Count; i++)
                if (_extra[i] != null) Object.Destroy(_extra[i].gameObject);
            _extra.Clear();
            if (CoopSession.Instance != null)
                for (int i = 0; i < CoopSession.Instance.Players.Count; i++)
                {
                    CoopSession.Instance.Players[i].viewCamera = null;
                    if (CoopSession.Instance.Players[i].body != null) CoopSession.Instance.Players[i].body.AimCamera = null;
                }
        }

        static Rect RectFor(int index, int count)
        {
            if (count <= 1) return new Rect(0f, 0f, 1f, 1f);
            if (count == 2)
                return index == 0 ? new Rect(0f, 0.5f, 1f, 0.5f) : new Rect(0f, 0f, 1f, 0.5f);
            if (count == 3)
            {
                if (index == 0) return new Rect(0f, 0.5f, 0.5f, 0.5f);
                if (index == 1) return new Rect(0.5f, 0.5f, 0.5f, 0.5f);
                return new Rect(0f, 0f, 1f, 0.5f);
            }
            if (index == 0) return new Rect(0f, 0.5f, 0.5f, 0.5f);
            if (index == 1) return new Rect(0.5f, 0.5f, 0.5f, 0.5f);
            if (index == 2) return new Rect(0f, 0f, 0.5f, 0.5f);
            return new Rect(0.5f, 0f, 0.5f, 0.5f);
        }
    }
}
