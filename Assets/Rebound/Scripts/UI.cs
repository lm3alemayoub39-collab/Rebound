using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Rebound
{
    public class ReboundUI : MonoBehaviour
    {
        public Canvas Canvas;
        public RectTransform MenuRoot, HudRoot, LevelSelectRoot, CustomizeRoot, AchievementsRoot, SettingsRoot, PauseRoot, CompleteRoot;
        public RectTransform MultiplayerRoot, CoopSelectRoot, RankingRoot, LobbyPanel, LocalSetupRoot;
        public RectTransform ToastRoot, IntroRoot, FlashRect, FadeRect;
        public Text OrbCounter, HudLevelName, HudOrbText, HudProgressText, ComboText, PerfectText, DeathText;
        public Text ToastText, IntroKicker, IntroTitle, IntroHint;
        public Text CompleteTitle, CompleteName, CompleteStats, CompleteRank;
        public Text LevelSelectEnergy, CustomizeName, LevelSelectPage;
        public Text NetStatus, RoomCodeText, LobbyHostText, LobbyLevelText;
        public Text[] LobbyPlayerTexts = new Text[4];
        public Text[] RankingRows = new Text[10];
        public Text CoopRoomText, CoopEnergyText;
        public Image CoopEnergyFill;
        public Text[] CoopPlayerTexts = new Text[4];
        public InputField NameField, ServerField, CodeField;
        public Text[] LocalDeviceLabels = new Text[4];
        public Text[] LocalColorLabels = new Text[4];
        public Text LocalSetupHint;
        public Image HudProgressFill, HudProgressDot, FlashImage, FadeImage;
        public RectTransform HudProgressFillRect;
        public float HudProgressWidth = 672f;
        public CanvasGroup IntroGroup, PerfectGroup, DeathGroup, ToastGroup, CompleteGroup;
        public Button PauseButton, CompleteNextButton;
        public Text CompleteNextLabel;
        public RectTransform LevelSelectContent, CustomizeContent, AchievementsContent, SettingsContent;
        public RectTransform PausePanel, CompletePanel;

        ReboundGame _game;
        Coroutine _introCo, _perfectCo, _comboCo, _toastCo, _deathCo, _flashCo, _fadeCo;
        bool _settingsFromPause;
        bool _resetConfirm;
        Text _resetLabel;
        Text _shakeLabel;
        int _customTab;   // 0 skin, 1 trails, 2 particles, 3 colors
        int _skinPage;
        const int SkinsPerPage = 6;
        int SkinPageCount { get { return (Cosmetics.SkinCount + SkinsPerPage - 1) / SkinsPerPage; } }
        int _achieveFilter; // 0 all, 1 completed, 2 locked
        int _coopSelected;
        bool _lobbyReady;
        bool _showingMultiplayer;

        // Level select — a 5 × 3 grid of level cards, paged for the 20 levels.
        const int LsCols = 5;
        const int LsRows = 3;
        const int LsPerPage = LsCols * LsRows;
        RectTransform[] _lsCards;
        int _lsPage;
        int _lsSelected;

        static readonly Vector2 C = new Vector2(0.5f, 0.5f);
        static readonly Vector2 TL = new Vector2(0f, 1f);
        static readonly Vector2 TR = new Vector2(1f, 1f);
        static readonly Vector2 BL = new Vector2(0f, 0f);
        static readonly Vector2 BR = new Vector2(1f, 0f);
        static readonly Vector2 TC = new Vector2(0.5f, 1f);
        static readonly Vector2 BC = new Vector2(0.5f, 0f);

        static readonly Color Ink = Art.Hex("#000000");
        static readonly Color PanelInk = Art.Hex("#040812");

        // =================================================================== build

        /// <summary>
        /// Runtime entry point. The UI is authored as a prefab and is only
        /// instantiated here — never generated at runtime.
        /// </summary>
        public void Build(ReboundGame game)
        {
            _game = game;

            var prefab = Resources.Load<GameObject>("ReboundUI");
            if (prefab == null)
            {
                Debug.LogError("RE:BOUND · Missing Assets/Resources/ReboundUI.prefab.");
                return;
            }

            var instance = UnityEngine.Object.Instantiate(prefab, transform);
            instance.name = "Canvas";
            Canvas = instance.GetComponent<Canvas>();
            if (Canvas == null) Canvas = instance.GetComponentInChildren<Canvas>(true);
            if (Canvas == null)
            {
                Debug.LogError("RE:BOUND · ReboundUI prefab has no Canvas.");
                return;
            }

            BindRoots(instance.transform);

            // Font references are safe-guarded so a baked prefab always renders.
            foreach (var txt in instance.GetComponentsInChildren<Text>(true))
                if (txt.font == null) txt.font = Art.UIFont;

            WireButtons(instance.transform);
            if (NetClient.Instance != null) SubscribeNet(NetClient.Instance);
            ShowMenu();
            RefreshEnergy();
        }

        void SubscribeNet(NetClient client)
        {
            client.RoomChanged -= RefreshLobby;
            client.Failed -= OnNetFailed;
            client.StatusChanged -= OnNetStatus;
            client.LeaderboardReceived -= OnLeaderboard;
            client.StartedLevel -= OnServerStartedLevel;
            client.RoomChanged += RefreshLobby;
            client.Failed += OnNetFailed;
            client.StatusChanged += OnNetStatus;
            client.LeaderboardReceived += OnLeaderboard;
            client.StartedLevel += OnServerStartedLevel;
        }

        // =================================================================== menu

        // =================================================================== hud

        // =================================================================== overlays / transitions

        // =================================================================== level select

        int PageCount { get { return Mathf.Max(1, Mathf.CeilToInt(Save.LevelCount / (float)LsPerPage)); } }

        void RebuildLevelSelect()
        {
            if (_lsCards == null) return;
            int pages = PageCount;
            _lsPage = Mathf.Clamp(_lsPage, 0, pages - 1);
            _lsSelected = Mathf.Clamp(_lsSelected, 0, Save.LevelCount - 1);
            if (LevelSelectPage != null) LevelSelectPage.text = (_lsPage + 1) + " / " + pages;

            for (int slot = 0; slot < _lsCards.Length; slot++)
            {
                int idx = _lsPage * LsPerPage + slot;
                var card = _lsCards[slot];
                if (card == null) continue;

                bool exists = idx < Save.LevelCount;
                card.gameObject.SetActive(exists);
                if (!exists) continue;

                bool unlocked = Save.IsUnlocked(idx);
                bool completed = Save.Completed[idx];
                bool selected = idx == _lsSelected;
                var spec = Levels.Get(idx);

                var edge = card.Find("Edge").GetComponent<Image>();
                var selectEdge = card.Find("SelectEdge")?.GetComponent<Image>();
                var num = card.Find("Num").GetComponent<Text>();
                edge.color = Color.white.A(unlocked ? 0.55f : 0.36f);
                if (selectEdge != null) selectEdge.color = Color.white.A(selected ? 0.85f : 0f);
                num.text = (idx + 1).ToString("00");
                num.color = Color.white.A(unlocked ? 1f : 0.68f);

                // Completed levels show the earned star rating; playable levels show
                // the same three stars dimmed; locked levels show a padlock.
                int stars = completed ? StarsFor(idx, spec) : 0;
                for (int s = 0; s < 3; s++)
                {
                    var star = card.Find("Star" + s);
                    star.gameObject.SetActive(unlocked);
                    star.GetComponent<Image>().color = Color.white.A(!completed || s < stars ? 0.92f : 0.18f);
                }
                card.Find("Lock").gameObject.SetActive(!unlocked);
            }
        }

        static int StarsFor(int index, LevelSpec spec)
        {
            int total = spec.TotalOrbs;
            if (total <= 0) return 3;
            float ratio = Save.BestOrbs[index] / (float)total;
            if (ratio >= 0.999f) return 3;
            if (ratio >= 0.66f) return 2;
            return 1;
        }

        void LevelCardClicked(int slot)
        {
            int idx = _lsPage * LsPerPage + slot;
            if (idx < 0 || idx >= Save.LevelCount) return;
            _lsSelected = idx;
            Audio.Click();
            TryStartSelected();
        }

        void ChangePage(int dir)
        {
            int next = Mathf.Clamp(_lsPage + dir, 0, PageCount - 1);
            if (next == _lsPage) return;
            _lsPage = next;
            _lsSelected = _lsPage * LsPerPage;
            RebuildLevelSelect();
        }

        void TryStartSelected()
        {
            if (_lsSelected < 0 || _lsSelected >= Save.LevelCount) return;
            if (Save.IsUnlocked(_lsSelected)) _game.StartLevel(_lsSelected);
            else ShowToast("Clear the previous level first");
        }

        void Update()
        {
            // Esc closes whichever overlay is open.
            if (In.PausePressed)
            {
                bool overlay = (LevelSelectRoot != null && LevelSelectRoot.gameObject.activeSelf) ||
                               (CustomizeRoot != null && CustomizeRoot.gameObject.activeSelf) ||
                               (AchievementsRoot != null && AchievementsRoot.gameObject.activeSelf) ||
                               (SettingsRoot != null && SettingsRoot.gameObject.activeSelf) ||
                               (LocalSetupRoot != null && LocalSetupRoot.gameObject.activeSelf) ||
                               (MultiplayerRoot != null && MultiplayerRoot.gameObject.activeSelf) ||
                               (CoopSelectRoot != null && CoopSelectRoot.gameObject.activeSelf) ||
                               (RankingRoot != null && RankingRoot.gameObject.activeSelf);
                if (overlay) { Audio.Click(); CloseOverlay(); return; }
            }

            if (LevelSelectRoot == null || !LevelSelectRoot.gameObject.activeSelf) return;
            if (In.EnterPressed) { Audio.Click(); TryStartSelected(); return; }

            int inPage = _lsSelected - _lsPage * LsPerPage;
            int col = inPage % LsCols;
            int row = inPage / LsCols;
            bool moved = false;

            if (In.LeftPressed)
            {
                if (col > 0) { col--; moved = true; }
                else if (_lsPage > 0) { ChangePage(-1); col = LsCols - 1; moved = true; }
            }
            else if (In.RightPressed)
            {
                if (col < LsCols - 1) { col++; moved = true; }
                else if (_lsPage < PageCount - 1) { ChangePage(1); col = 0; moved = true; }
            }
            else if (In.UpPressed && row > 0) { row--; moved = true; }
            else if (In.DownPressed && row < LsRows - 1) { row++; moved = true; }

            if (!moved) return;
            int candidate = _lsPage * LsPerPage + row * LsCols + col;
            _lsSelected = Mathf.Clamp(candidate, 0, Save.LevelCount - 1);
            Audio.Click();
            RebuildLevelSelect();
        }

        // =================================================================== customize

        // =================================================================== achievements

        // =================================================================== settings

        // Runtime screens only refresh the baked prefab — no objects are created.
        void RebuildCustomize()
        {
            if (CustomizeRoot == null) return;
            var tabs = CustomizeRoot.Find("Tabs");
            for (int i = 0; i < 4; i++)
            {
                var tab = tabs != null ? tabs.Find("Tab" + i) : null;
                if (tab == null) continue;
                var edge = tab.Find("Edge")?.GetComponent<Image>();
                if (edge != null) edge.color = Color.white.A(i == _customTab ? 0.95f : 0.20f);
            }

            var preview = CustomizeRoot.Find("Preview");
            var ball = preview?.Find("Ball")?.GetComponent<Image>();
            if (ball != null)
            {
                ball.sprite = Cosmetics.SkinSprite(Save.BallSkin);
                // Glossy skins are authored in full colour — never tint the ball itself.
                ball.color = Color.white;
                // Show the real project shader on the preview ball.
                var skinMat = Resources.Load<Material>("ReboundFX/Skin_0");
                if (skinMat != null) ball.material = skinMat;
            }
            var haze = preview?.Find("Haze")?.GetComponent<Image>();
            if (haze != null) haze.color = Cosmetics.PaletteColor(Save.BallPalette).A(0.16f);

            // Tabs filter the baked sections: only the active category's row is shown.
            ShowSection("Skin", _customTab == 0);
            ShowSection("Trail", _customTab == 1);
            ShowSection("Particle", _customTab == 2);
            ShowSection("Color", _customTab == 3);
            SetActive(preview, "SkinPrev", _customTab == 0);
            SetActive(preview, "SkinPage", _customTab == 0);
            SetActive(preview, "SkinNext", _customTab == 0);

            // Preview the selected particle shape using its baked shader material.
            if (preview != null)
            {
                var pmat = Resources.Load<Material>("ReboundFX/Particle_" + Save.BallParticle);
                for (int i = 0; i < 14; i++)
                {
                    var fly = preview.Find("Fly" + i)?.GetComponent<Image>();
                    if (fly == null) continue;
                    fly.sprite = Cosmetics.ParticleSprite(Save.BallParticle);
                    if (pmat != null) fly.material = pmat;
                }
            }

            // All four option rows are visible at once; skins page through the 48-skin sheet.
            RebuildSkinRow();
            OptionRow("Trail", Cosmetics.TrailCount, Save.BallTrail, i => Cosmetics.TrailUnlocked(i), i => Cosmetics.TrailSprite(i));
            OptionRow("Particle", Cosmetics.ParticleCount, Save.BallParticle, i => Cosmetics.ParticleUnlocked(i), i => Cosmetics.ParticleSprite(i));
            OptionRow("Color", Cosmetics.PaletteCount, Save.BallPalette, i => Cosmetics.PaletteUnlocked(i), i => Cosmetics.PaletteSprite(i));
        }

        void RebuildSkinRow()
        {
            var row = CustomizeRoot.Find("RowSkin");
            for (int i = 0; i < SkinsPerPage; i++)
            {
                var o = row != null ? row.Find("Skin" + i) : null;
                if (o == null) continue;
                int index = _skinPage * SkinsPerPage + i;
                bool exists = index < Cosmetics.SkinCount;
                o.gameObject.SetActive(exists);
                if (!exists) continue;

                bool selected = Save.BallSkin == index;
                var frame = o.Find("Frame")?.GetComponent<Image>();
                if (frame != null) frame.color = Color.white.A(selected ? 0.95f : 0.28f);
                var icon = o.Find("Icon")?.GetComponent<Image>();
                if (icon != null)
                {
                    icon.sprite = Cosmetics.SkinSprite(index);
                    icon.color = Color.white;
                }
                o.Find("Lock")?.gameObject.SetActive(false);
            }

            var page = FindText(CustomizeRoot, "SkinPage");
            if (page != null) page.text = (_skinPage + 1) + " / " + SkinPageCount;
        }

        void ChangeSkinPage(int delta)
        {
            _skinPage = Mathf.Clamp(_skinPage + delta, 0, SkinPageCount - 1);
            RebuildCustomize();
        }

        void ShowSection(string prefix, bool on)
        {
            SetActive(CustomizeRoot, "Label" + prefix, on);
            SetActive(CustomizeRoot, "Rule" + prefix, on);
            SetActive(CustomizeRoot, "Row" + prefix, on);
        }

        static void SetActive(Transform parent, string child, bool on)
        {
            var t = parent != null ? parent.Find(child) : null;
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        }

        void OptionRow(string prefix, int count, int selected, System.Func<int, bool> unlocked, System.Func<int, Sprite> sprite)
        {
            var row = CustomizeRoot.Find("Row" + prefix);
            for (int i = 0; i < count; i++)
            {
                var o = row != null ? row.Find(prefix + i) : null;
                if (o == null) continue;
                bool open = unlocked(i);
                var frame = o.Find("Frame")?.GetComponent<Image>();
                if (frame != null) frame.color = Color.white.A(open ? (selected == i ? 0.95f : 0.28f) : 0.12f);
                var icon = o.Find("Icon")?.GetComponent<Image>();
                if (icon != null)
                {
                    icon.sprite = sprite(i);
                    icon.color = prefix == "Color" && i != 9 ? Cosmetics.PaletteColor(i) : (open ? Color.white : Color.white.A(0.22f));
                }
                o.Find("Lock")?.gameObject.SetActive(!open);
            }
        }

        bool IsCustomUnlocked(int tab, int i)
        {
            switch (tab)
            {
                case 0: return Cosmetics.SkinUnlocked(i);
                case 1: return Cosmetics.TrailUnlocked(i);
                case 2: return Cosmetics.ParticleUnlocked(i);
                default: return Cosmetics.PaletteUnlocked(i);
            }
        }

        int CustomSelected(int tab)
        {
            switch (tab)
            {
                case 0: return Save.BallSkin;
                case 1: return Save.BallTrail;
                case 2: return Save.BallParticle;
                default: return Save.BallPalette;
            }
        }

        Sprite CustomIcon(int tab, int i)
        {
            switch (tab)
            {
                case 0: return Cosmetics.SkinSprite(i);
                case 1: return Art.TrailIcon;
                case 2: return Art.ParticleIcon;
                default: return Art.Circle;
            }
        }

        void RebuildAchievements()
        {
            if (AchievementsRoot == null) return;
            var count = AchievementsRoot.Find("Count")?.GetComponent<Text>();
            if (count != null) count.text = Cosmetics.UnlockedCount() + " / " + Cosmetics.AchievementCount + " UNLOCKED";

            var filters = AchievementsRoot.Find("Filters");
            for (int i = 0; i < 3; i++)
            {
                var f = filters != null ? filters.Find("Filter" + i) : null;
                if (f == null) continue;
                var edge = f.Find("Edge")?.GetComponent<Image>();
                if (edge != null) edge.color = Color.white.A(i == _achieveFilter ? 0.95f : 0.20f);
            }

            var cards = AchievementsRoot.Find("Cards");
            for (int i = 0; i < Cosmetics.AchievementCount; i++)
            {
                var card = cards != null ? cards.Find("Card" + i) : null;
                if (card == null) continue;
                bool done = Cosmetics.AchievementUnlocked(i);
                bool visible = _achieveFilter == 0 || (_achieveFilter == 1 && done) || (_achieveFilter == 2 && !done);
                card.gameObject.SetActive(visible);
                if (!visible) continue;

                var edge = card.Find("Edge")?.GetComponent<Image>();
                if (edge != null) edge.color = Color.white.A(done ? 0.9f : 0.35f);
                var icon = card.Find("Icon")?.GetComponent<Image>();
                if (icon != null)
                {
                    icon.sprite = Cosmetics.AchievementIcon(i);
                    icon.color = done ? Color.white : Color.white.A(0.45f);
                }
                var title = FindText(card, "Title");
                if (title != null) { title.text = Cosmetics.AchievementNames[i]; title.color = done ? Color.white : Color.white.A(0.55f); }
                var desc = FindText(card, "Desc");
                if (desc != null) desc.text = Cosmetics.AchievementDescs[i];
                card.Find("Check")?.gameObject.SetActive(done);
                card.Find("Lock")?.gameObject.SetActive(!done);
            }
        }

        void RebuildSettings()
        {
            if (SettingsContent == null) return;
            SetSlider("RowMASTER VOLUME", Save.MasterVolume);
            SetSlider("RowMUSIC VOLUME", Save.MusicVolume);
            SetSlider("RowSFX VOLUME", Save.SfxVolume);
            var shake = SettingsContent.Find("ShakeRow")?.Find("Toggle")?.Find("Text")?.GetComponent<Text>();
            if (shake != null)
            {
                shake.text = Save.ScreenShake ? "ON" : "OFF";
                shake.color = Save.ScreenShake ? Art.Green : Art.Dim;
            }
        }

        void SetSlider(string rowName, float value)
        {
            var slider = SettingsContent.Find(rowName)?.Find("Slider")?.GetComponent<Slider>();
            if (slider != null) slider.SetValueWithoutNotify(value);
            var label = SettingsContent.Find(rowName)?.Find("Value")?.GetComponent<Text>();
            if (label != null) label.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        void SliderRow(RectTransform parent, float y, string label, float value, Action<float> onChange)
        {
            var row = MakeRect(parent, "Row" + label, C, C, new Vector2(0f, y), new Vector2(1000f, 80f));
            Img(row, "Fill", Art.FrameFill, PanelInk.A(0.85f), Vector2.zero, new Vector2(1000f, 80f));
            Img(row, "Edge", Art.FrameOutline, Art.Cyan.A(0.25f), Vector2.zero, new Vector2(1000f, 80f));
            Label(row, "Label", label, 20, Color.white,
                new Vector2(-350f, 0f), new Vector2(400f, 40f), TextAnchor.MiddleLeft, FontStyle.Bold);

            var sliderGo = MakeRect(row, "Slider", C, C, new Vector2(130f, 0f), new Vector2(430f, 26f));
            var slider = sliderGo.gameObject.AddComponent<Slider>();
            var bg = Img(sliderGo, "Bg", Art.BarFill, new Color(0.10f, 0.13f, 0.26f, 0.95f), Vector2.zero, new Vector2(430f, 10f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(0f, 10f);

            var fillArea = MakeRect(sliderGo, "FillArea", C, C, Vector2.zero, new Vector2(430f, 10f));
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-8f, 10f);
            var fill = Img(fillArea, "Fill", Art.BarFill, Art.Cyan, Vector2.zero, new Vector2(0f, 10f));
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(1f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = MakeRect(sliderGo, "HandleArea", C, C, Vector2.zero, new Vector2(430f, 40f));
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.sizeDelta = new Vector2(-26f, 40f);
            var handle = Img(handleArea, "Handle", Art.Circle, Color.white, Vector2.zero, new Vector2(24f, 24f));
            handle.raycastTarget = true;
            handle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(24f, 24f);
            Img(handleArea, "HandleGlow", Art.Glow, Art.Cyan.A(0.35f), Vector2.zero, new Vector2(60f, 60f))
                .transform.SetSiblingIndex(0);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange(v));

            var valueLabel = Label(row, "Value", Mathf.RoundToInt(value * 100f) + "%", 18, Art.Cyan,
                new Vector2(380f, 0f), new Vector2(100f, 40f), TextAnchor.MiddleRight, FontStyle.Bold);
            slider.onValueChanged.AddListener(v => valueLabel.text = Mathf.RoundToInt(v * 100f) + "%");
        }

        // =================================================================== pause / complete

        // =================================================================== wiring

        void WireButtons(Transform root)
        {
            WireButton(root, "Play", () => { Audio.Click(); _game.OpenLevelSelect(); });
            WireButton(root, "Customize", () => { Audio.Click(); _game.OpenCustomize(); });
            WireButton(root, "Achievements", () => { Audio.Click(); _game.OpenAchievements(); });
            WireButton(root, "Settings", () => { Audio.Click(); _game.OpenSettings(false); });
            WireButton(root, "Quit", () => { Audio.Click(); _game.QuitGame(); });
            WireButton(root, "MULTIPLAYER", () => { Audio.Click(); _game.OpenMultiplayer(); });
            WireButton(root, "Local2", () => { Audio.Click(); OpenLocalSetup(2); });
            WireButton(root, "Local3", () => { Audio.Click(); OpenLocalSetup(3); });
            WireButton(root, "Local4", () => { Audio.Click(); OpenLocalSetup(4); });
            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                WireButton(root, "LocalDevice" + i, () => { Audio.Click(); CycleLocalDevice(slot); });
            }
            WireButton(root, "LocalStart", () => { Audio.Click(); StartLocalFromSetup(); });
            WireButton(root, "LocalBack", () => { Audio.Click(); ShowMultiplayer(); });
            WireButton(root, "CreateRoom", () => { Audio.Click(); TryCreateRoom(); });
            WireButton(root, "JoinRandom", () => { Audio.Click(); TryJoinRandom(); });
            WireButton(root, "JoinCode", () => { Audio.Click(); TryJoinCode(); });
            WireButton(root, "Rankings", () => { Audio.Click(); OpenRankings(); });
            WireButton(root, "CoopLevels", () => { Audio.Click(); OpenCoopSelect(); });
            WireButton(root, "LobbyReady", () => { Audio.Click(); ToggleReady(); });
            WireButton(root, "LobbyStart", () => { Audio.Click(); OnLobbyStart(); });
            WireButton(root, "LobbyLeave", () => { Audio.Click(); LeaveRoom(); });
            WireButton(root, "RankRefresh", () => { Audio.Click(); RefreshRankings(); });
            WireButton(root, "MPBack", () => { Audio.Click(); CloseOverlay(); });
            WireButton(root, "CoopBack", () => { Audio.Click(); CloseOverlay(); });
            WireButton(root, "RankBack", () => { Audio.Click(); CloseOverlay(); });
            WireButton(root, "PSKIP", () => { Audio.Click(); _game.SkipCoopLevel(); });

            for (int i = 0; i < Save.CoopLevelCount; i++)
            {
                int slot = i;
                WireButton(root, "CoopCard" + i, () => CoopCardClicked(slot));
            }

            var pause = FindButton(root, "Pause");
            if (pause != null) pause.onClick.AddListener(() => { Audio.Click(); _game.TogglePause(); });

            WireButton(root, "PRESUME", () => { Audio.Click(); _game.TogglePause(); });
            WireButton(root, "PRESTART", () => { Audio.Click(); _game.TogglePause(); _game.RestartLevel(); });
            WireButton(root, "PLEVEL SELECT", () => { Audio.Click(); _game.OpenLevelSelect(); });
            WireButton(root, "PSETTINGS", () => { Audio.Click(); _game.OpenSettings(true); });
            WireButton(root, "PQUIT TO MENU", () => { Audio.Click(); _game.ReturnToMenu(); });

            var nextBtn = FindButton(root, "Next");
            if (nextBtn != null) nextBtn.onClick.AddListener(() => { Audio.Click(); _game.NextLevel(); });
            var retryBtn = FindButton(root, "Retry");
            if (retryBtn != null) retryBtn.onClick.AddListener(() => { Audio.Click(); _game.RestartLevel(); });
            var levelsBtn = FindButton(root, "Levels");
            if (levelsBtn != null) levelsBtn.onClick.AddListener(() => { Audio.Click(); _game.OpenLevelSelect(); });

            // Level select lives in the prefab, so its listeners must be rebound at
            // runtime (Unity does not serialise onClick.AddListener into prefabs).
            for (int i = 0; i < LsPerPage; i++)
            {
                int slot = i;
                WireButton(root, "Card" + i, () => LevelCardClicked(slot));
            }
            WireButton(root, "PageLeft", () => { Audio.Click(); ChangePage(-1); });
            WireButton(root, "PageRight", () => { Audio.Click(); ChangePage(1); });
            WireButton(root, "EscChip", () => { Audio.Click(); CloseOverlay(); });
            WireButton(root, "EnterChip", () => { Audio.Click(); TryStartSelected(); });
            WireButton(root, "Apply", () => { Audio.Click(); Save.Store(); CloseOverlay(); });

            // Baked customize screen: sidebar tabs + all four option rows.
            var customTabs = CustomizeRoot != null ? CustomizeRoot.Find("Tabs") : null;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var tab = customTabs != null ? customTabs.Find("Tab" + i) : null;
                var btn = tab != null ? tab.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => { Audio.Click(); _customTab = idx; RebuildCustomize(); });
            }
            WireOptionRow("Trail", Cosmetics.TrailCount, i => Cosmetics.TrailUnlocked(i), i => Save.BallTrail = i);
            WireOptionRow("Particle", Cosmetics.ParticleCount, i => Cosmetics.ParticleUnlocked(i), i => Save.BallParticle = i);
            WireOptionRow("Color", Cosmetics.PaletteCount, i => Cosmetics.PaletteUnlocked(i), i => Save.BallPalette = i);
            WireSkinRow();
            WireButton(root, "SkinPrev", () => { Audio.Click(); ChangeSkinPage(-1); });
            WireButton(root, "SkinNext", () => { Audio.Click(); ChangeSkinPage(1); });

        void WireSkinRow()
        {
            var row = CustomizeRoot != null ? CustomizeRoot.Find("RowSkin") : null;
            for (int i = 0; i < SkinsPerPage; i++)
            {
                int slot = i;
                var o = row != null ? row.Find("Skin" + slot) : null;
                var btn = o != null ? o.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    Audio.Click();
                    int index = _skinPage * SkinsPerPage + slot;
                    if (index >= Cosmetics.SkinCount) return;
                    Save.BallSkin = index;
                    Save.Store();
                    RebuildCustomize();
                });
            }
        }

        void WireOptionRow(string prefix, int count, System.Func<int, bool> unlocked, System.Action<int> apply)
        {
            var row = CustomizeRoot != null ? CustomizeRoot.Find("Row" + prefix) : null;
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var o = row != null ? row.Find(prefix + i) : null;
                var btn = o != null ? o.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    Audio.Click();
                    if (!unlocked(idx)) { ShowToast("Locked — keep playing to unlock"); return; }
                    apply(idx);
                    Save.Store();
                    RebuildCustomize();
                });
            }
        }

        // Baked achievements screen: filter tabs.
            var filters = AchievementsRoot != null ? AchievementsRoot.Find("Filters") : null;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var f = filters != null ? filters.Find("Filter" + i) : null;
                var btn = f != null ? f.GetComponent<Button>() : null;
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => { Audio.Click(); _achieveFilter = idx; RebuildAchievements(); });
            }
            WireSettingsSlider("RowMASTER VOLUME", v => { Save.MasterVolume = v; Audio.ApplyVolumes(); Save.Store(); });
            WireSettingsSlider("RowMUSIC VOLUME", v => { Save.MusicVolume = v; Audio.ApplyVolumes(); Save.Store(); });
            WireSettingsSlider("RowSFX VOLUME", v => { Save.SfxVolume = v; Audio.ApplyVolumes(); Save.Store(); });

            var shakeToggle = SettingsContent != null ? SettingsContent.Find("ShakeRow")?.Find("Toggle")?.GetComponent<Button>() : null;
            if (shakeToggle != null)
            {
                shakeToggle.onClick.RemoveAllListeners();
                shakeToggle.onClick.AddListener(() =>
                {
                    Audio.Click();
                    Save.ScreenShake = !Save.ScreenShake;
                    Save.Store();
                    RebuildSettings();
                });
            }
            var resetBtn = SettingsContent != null ? SettingsContent.Find("Reset")?.GetComponent<Button>() : null;
            if (resetBtn != null)
            {
                resetBtn.onClick.RemoveAllListeners();
                resetBtn.onClick.AddListener(() =>
                {
                    Audio.Click();
                    if (!_resetConfirm)
                    {
                        _resetConfirm = true;
                        if (_resetLabel != null) _resetLabel.text = "CLICK AGAIN TO CONFIRM";
                    }
                    else
                    {
                        _resetConfirm = false;
                        if (_resetLabel != null) _resetLabel.text = "RESET PROGRESS";
                        Save.ResetAll();
                        RefreshEnergy();
                        RebuildSettings();
                        ShowToast("Progress reset");
                    }
                });
            }

            // Back buttons are built by SmallIconButton and need runtime listeners.
            foreach (var b in root.GetComponentsInChildren<Button>(true))
            {
                if (b.name != "Back") continue;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => { Audio.Click(); CloseOverlay(); });
            }
        }

        void WireSettingsSlider(string rowName, Action<float> onChange)
        {
            var slider = SettingsContent != null ? SettingsContent.Find(rowName)?.Find("Slider")?.GetComponent<Slider>() : null;
            if (slider == null) return;
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(new UnityEngine.Events.UnityAction<float>(onChange));
            var label = SettingsContent.Find(rowName)?.Find("Value")?.GetComponent<Text>();
            if (label != null) slider.onValueChanged.AddListener(v => label.text = Mathf.RoundToInt(v * 100f) + "%");
        }

        static Button FindButton(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var b in root.GetComponentsInChildren<Button>(true))
                if (b.name == name) return b;
            return null;
        }

        static void WireButton(Transform root, string name, Action onClick)
        {
            var btn = FindButton(root, name);
            if (btn != null) btn.onClick.AddListener(() => onClick());
        }

        void BindRoots(Transform root)
        {
            // Overlay roots are direct children of the canvas. Several menu buttons
            // share their names (Settings, Pause, …), so bind by direct child only.
            MenuRoot = DirectChild(root, "Menu");
            HudRoot = DirectChild(root, "HUD");
            LevelSelectRoot = DirectChild(root, "LevelSelect");
            CustomizeRoot = DirectChild(root, "Customize");
            AchievementsRoot = DirectChild(root, "Achievements");
            SettingsRoot = DirectChild(root, "Settings");
            PauseRoot = DirectChild(root, "Pause");
            CompleteRoot = DirectChild(root, "Complete");
            MultiplayerRoot = DirectChild(root, "Multiplayer");
            CoopSelectRoot = DirectChild(root, "CoopSelect");
            RankingRoot = DirectChild(root, "Rankings");
            LocalSetupRoot = DirectChild(root, "LocalSetup");
            ToastRoot = DirectChild(root, "Toast");
            IntroRoot = DirectChild(root, "Intro");
            FlashRect = DirectChild(root, "Flash");
            FadeRect = DirectChild(root, "Fade");

            OrbCounter = FindText(FindRect(root, "OrbCounter"), "Count");

            if (HudRoot != null)
            {
                HudLevelName = FindText(HudRoot, "LevelName");
                HudOrbText = FindText(FindRect(HudRoot, "Orbs"), "Count");
                HudProgressText = FindText(HudRoot, "ProgressText");
                ComboText = FindText(HudRoot, "Combo");

                var perfect = FindRect(HudRoot, "Perfect");
                PerfectGroup = perfect != null ? perfect.GetComponent<CanvasGroup>() : null;
                PerfectText = FindText(perfect, "Text");

                var death = FindRect(HudRoot, "Death");
                DeathGroup = death != null ? death.GetComponent<CanvasGroup>() : null;
                DeathText = FindText(death, "Text");

                var bar = FindRect(HudRoot, "Progress");
                if (bar != null)
                {
                    var fill = bar.Find("Fill");
                    if (fill != null)
                    {
                        HudProgressFillRect = fill as RectTransform;
                        HudProgressFill = fill.GetComponent<Image>();
                    }
                    var dot = bar.Find("Dot");
                    if (dot != null) HudProgressDot = dot.GetComponent<Image>();
                    HudProgressWidth = Mathf.Max(1f, bar.sizeDelta.x - 8f);
                }

                PauseButton = FindButton(HudRoot, "Pause");
            }

            if (ToastRoot != null)
            {
                ToastText = FindText(ToastRoot, "Text");
                ToastGroup = ToastRoot.GetComponent<CanvasGroup>();
            }

            if (IntroRoot != null)
            {
                IntroKicker = FindText(IntroRoot, "Kicker");
                IntroTitle = FindText(IntroRoot, "Title");
                IntroHint = FindText(IntroRoot, "Hint");
                IntroGroup = IntroRoot.GetComponent<CanvasGroup>();
            }

            if (CompleteRoot != null)
            {
                var panel = FindRect(CompleteRoot, "Panel");
                if (panel != null)
                {
                    CompletePanel = panel;
                    CompleteTitle = FindText(panel, "Title");
                    CompleteName = FindText(panel, "Name");
                    CompleteStats = FindText(panel, "Stats");
                    CompleteRank = FindText(panel, "Rank");
                    CompleteNextButton = FindButton(panel, "Next");
                    CompleteNextLabel = CompleteNextButton != null ? FindText(CompleteNextButton.transform, "Text") : null;
                    CompleteGroup = panel.GetComponent<CanvasGroup>();
                }
            }

            if (MultiplayerRoot != null)
            {
                NetStatus = FindText(MultiplayerRoot, "NetStatus");
                RoomCodeText = FindText(MultiplayerRoot, "RoomCode");
                LobbyHostText = FindText(MultiplayerRoot, "LobbyHost");
                LobbyLevelText = FindText(MultiplayerRoot, "LobbyLevel");
                LobbyPanel = FindRect(MultiplayerRoot, "LobbyPanel");
                for (int i = 0; i < 4; i++) LobbyPlayerTexts[i] = FindText(MultiplayerRoot, "LobbyP" + i);
                NameField = FindInput(MultiplayerRoot, "NameField");
                ServerField = FindInput(MultiplayerRoot, "ServerField");
                CodeField = FindInput(MultiplayerRoot, "CodeField");
            }

            if (RankingRoot != null)
                for (int i = 0; i < RankingRows.Length; i++) RankingRows[i] = FindText(RankingRoot, "Rank" + i);

            if (LocalSetupRoot != null)
            {
                LocalSetupHint = FindText(LocalSetupRoot, "Hint");
                for (int i = 0; i < 4; i++)
                {
                    LocalDeviceLabels[i] = FindText(LocalSetupRoot, "Device" + i);
                    LocalColorLabels[i] = FindText(LocalSetupRoot, "Color" + i);
                }
            }

            if (HudRoot != null)
            {
                CoopRoomText = FindText(HudRoot, "CoopRoom");
                CoopEnergyText = FindText(HudRoot, "CoopEnergy");
                CoopEnergyFill = FindRect(HudRoot, "CoopEnergyBar")?.Find("Fill")?.GetComponent<Image>();
                for (int i = 0; i < 4; i++) CoopPlayerTexts[i] = FindText(HudRoot, "CoopP" + i);
            }

            if (PauseRoot != null) PausePanel = FindRect(PauseRoot, "Panel");

            if (LevelSelectRoot != null)
            {
                LevelSelectContent = FindRect(LevelSelectRoot, "Content");
                LevelSelectPage = FindText(LevelSelectRoot, "PageLabel");
                _lsCards = new RectTransform[LsPerPage];
                for (int i = 0; i < LsPerPage; i++) _lsCards[i] = FindRect(LevelSelectRoot, "Card" + i);
            }
            if (CustomizeRoot != null)
            {
                CustomizeContent = FindRect(CustomizeRoot, "Content");
                CustomizeName = FindText(CustomizeRoot, "PreviewName");
            }
            if (AchievementsRoot != null) AchievementsContent = FindRect(AchievementsRoot, "Content");
            if (SettingsRoot != null)
            {
                SettingsContent = FindRect(SettingsRoot, "Content");
                _resetLabel = FindText(SettingsRoot, "Text");
                if (_resetLabel == null && SettingsContent != null)
                    _resetLabel = FindText(SettingsContent.Find("Reset"), "Text");
            }

            if (FlashRect != null) FlashImage = FlashRect.GetComponent<Image>();
            if (FadeRect != null) FadeImage = FadeRect.GetComponent<Image>();
        }

        static RectTransform FindRect(Transform parent, string name)
        {
            if (parent == null) return null;
            foreach (var rt in parent.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == name) return rt;
            return null;
        }

        static RectTransform DirectChild(Transform root, string name)
        {
            if (root == null) return null;
            var child = root.Find(name);
            return child as RectTransform;
        }

        static Text FindText(Transform parent, string name)
        {
            var rt = FindRect(parent, name);
            return rt != null ? rt.GetComponent<Text>() : null;
        }

        static InputField FindInput(Transform parent, string name)
        {
            var rt = FindRect(parent, name);
            return rt != null ? rt.GetComponent<InputField>() : null;
        }

        // =================================================================== visibility

        public void ShowHud(bool on)
        {
            if (HudRoot != null) HudRoot.gameObject.SetActive(on);
        }

        public void RefreshEnergy()
        {
            if (OrbCounter != null) OrbCounter.text = Save.Energy + " / " + Save.TotalPossibleOrbs;
        }

        public void OpenLevelSelect()
        {
            if (MenuRoot != null) MenuRoot.gameObject.SetActive(false);
            if (HudRoot != null) HudRoot.gameObject.SetActive(false);
            if (PauseRoot != null) PauseRoot.gameObject.SetActive(false);
            if (CompleteRoot != null) CompleteRoot.gameObject.SetActive(false);
            if (CustomizeRoot != null) CustomizeRoot.gameObject.SetActive(false);
            if (AchievementsRoot != null) AchievementsRoot.gameObject.SetActive(false);
            if (SettingsRoot != null) SettingsRoot.gameObject.SetActive(false);
            if (LevelSelectRoot != null) LevelSelectRoot.gameObject.SetActive(true);

            _lsSelected = Mathf.Clamp(Save.FirstPlayableLevel(), 0, Save.LevelCount - 1);
            _lsPage = Mathf.Clamp(_lsSelected / LsPerPage, 0, PageCount - 1);
            RebuildLevelSelect();
        }

        public void OpenCustomize()
        {
            if (MenuRoot != null) MenuRoot.gameObject.SetActive(false);
            if (HudRoot != null) HudRoot.gameObject.SetActive(false);
            if (PauseRoot != null) PauseRoot.gameObject.SetActive(false);
            if (CompleteRoot != null) CompleteRoot.gameObject.SetActive(false);
            if (LevelSelectRoot != null) LevelSelectRoot.gameObject.SetActive(false);
            if (AchievementsRoot != null) AchievementsRoot.gameObject.SetActive(false);
            if (SettingsRoot != null) SettingsRoot.gameObject.SetActive(false);
            if (CustomizeRoot != null) CustomizeRoot.gameObject.SetActive(true);
            _customTab = 0;
            _skinPage = Mathf.Clamp(Save.BallSkin / SkinsPerPage, 0, SkinPageCount - 1);
            RebuildCustomize();
        }

        public void OpenAchievements()
        {
            if (MenuRoot != null) MenuRoot.gameObject.SetActive(false);
            if (HudRoot != null) HudRoot.gameObject.SetActive(false);
            if (PauseRoot != null) PauseRoot.gameObject.SetActive(false);
            if (CompleteRoot != null) CompleteRoot.gameObject.SetActive(false);
            if (LevelSelectRoot != null) LevelSelectRoot.gameObject.SetActive(false);
            if (CustomizeRoot != null) CustomizeRoot.gameObject.SetActive(false);
            if (SettingsRoot != null) SettingsRoot.gameObject.SetActive(false);
            if (AchievementsRoot != null) AchievementsRoot.gameObject.SetActive(true);
            _achieveFilter = 0;
            RebuildAchievements();
        }

        public void OpenSettings(bool fromPause)
        {
            _settingsFromPause = fromPause;
            if (MenuRoot != null) MenuRoot.gameObject.SetActive(false);
            if (HudRoot != null) HudRoot.gameObject.SetActive(false);
            if (PauseRoot != null) PauseRoot.gameObject.SetActive(false);
            if (CompleteRoot != null) CompleteRoot.gameObject.SetActive(false);
            if (LevelSelectRoot != null) LevelSelectRoot.gameObject.SetActive(false);
            if (CustomizeRoot != null) CustomizeRoot.gameObject.SetActive(false);
            if (AchievementsRoot != null) AchievementsRoot.gameObject.SetActive(false);
            if (SettingsRoot != null) SettingsRoot.gameObject.SetActive(true);
            RebuildSettings();
        }

        public void CloseOverlay()
        {
            if (SettingsRoot != null && SettingsRoot.gameObject.activeSelf && _settingsFromPause)
            {
                SettingsRoot.gameObject.SetActive(false);
                if (PauseRoot != null) PauseRoot.gameObject.SetActive(true);
                return;
            }
            if (SettingsRoot != null) SettingsRoot.gameObject.SetActive(false);
            _game.CloseOverlay();
        }

        public void ShowPause(bool on)
        {
            if (PauseRoot != null) PauseRoot.gameObject.SetActive(on);
            if (on && HudRoot != null) HudRoot.gameObject.SetActive(true);
            var skip = FindButton(PauseRoot, "PSKIP");
            if (skip != null)
                skip.gameObject.SetActive(on && _game != null && _game.Coop != null && _game.Coop.IsCoop && _game.Coop.IsSolo);
        }

        public void ShowComplete(string levelName, int orbs, int totalOrbs, int perfects, float time, int deaths, bool hasNext, bool boss)
        {
            if (CompleteRoot == null) return;
            CompleteRoot.gameObject.SetActive(true);
            CompleteName.text = levelName.ToUpper();
            CompleteStats.text =
                "ORBS COLLECTED     " + orbs + " / " + totalOrbs + "\n" +
                "PERFECT BOUNCES    " + perfects + "\n" +
                "TIME               " + FormatTime(time) + "\n" +
                "SIGNAL LOST        " + deaths;
            float ratio = totalOrbs > 0 ? orbs / (float)totalOrbs : 1f;
            string rank = ratio >= 1f ? "S" : (ratio >= 0.7f ? "A" : (ratio >= 0.4f ? "B" : "C"));
            CompleteRank.text = rank;
            CompleteRank.color = rank == "S" ? Art.Gold : (rank == "A" ? Art.Green : (rank == "B" ? Art.Cyan : Art.Dim));

            CompleteNextButton.gameObject.SetActive(hasNext);
            CompleteNextLabel.text = hasNext ? "NEXT LEVEL" : "FINISH";
            CompleteTitle.text = boss ? "BOSS DEFEATED" : (hasNext ? "LEVEL COMPLETE" : "ALL CLEARED");

            StartCoroutine(CompleteIntro());
        }

        IEnumerator CompleteIntro()
        {
            if (CompletePanel == null) yield break;
            CompleteGroup = CompletePanel.gameObject.GetComponent<CanvasGroup>();
            if (CompleteGroup == null) CompleteGroup = CompletePanel.gameObject.AddComponent<CanvasGroup>();
            CompleteGroup.alpha = 0f;
            CompletePanel.localScale = Vector3.one * 0.90f;
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.3f);
                CompleteGroup.alpha = k;
                CompletePanel.localScale = Vector3.one * Mathf.Lerp(0.90f, 1f, 1f - Mathf.Pow(1f - k, 3f));
                yield return null;
            }
            CompleteGroup.alpha = 1f;
            CompletePanel.localScale = Vector3.one;
        }

        public void HideComplete()
        {
            if (CompleteRoot != null) CompleteRoot.gameObject.SetActive(false);
        }

        // =================================================================== hud values

        public void SetLevel(int index, string name)
        {
            if (HudLevelName != null)
                HudLevelName.text = "LEVEL " + (index + 1).ToString("00") + " - " + name.ToUpper();
            SetProgress(0f);
        }

        public void SetProgress(float p)
        {
            p = Mathf.Clamp01(p);
            if (HudProgressFillRect != null)
                HudProgressFillRect.sizeDelta = new Vector2(Mathf.Max(0f, p * HudProgressWidth), HudProgressFillRect.sizeDelta.y);
            if (HudProgressDot != null)
            {
                HudProgressDot.color = HudProgressDot.color.A(p > 0.004f ? 0.95f : 0f);
                float dotHalf = HudProgressDot.rectTransform.sizeDelta.x * 0.5f;
                HudProgressDot.rectTransform.anchoredPosition = new Vector2(4f + p * HudProgressWidth + dotHalf, 0f);
            }
            if (HudProgressText != null) HudProgressText.text = Mathf.RoundToInt(p * 100f) + "%";
        }

        public void SetOrbs(int collected, int total)
        {
            if (HudOrbText != null) HudOrbText.text = collected + " / " + total;
        }

        public void ShowIntro(LevelSpec spec)
        {
            if (IntroRoot == null) return;
            IntroRoot.gameObject.SetActive(true);
            IntroKicker.text = "LEVEL " + (spec.index + 1).ToString("00");
            IntroTitle.text = spec.name.ToUpper();
            IntroHint.text = string.IsNullOrEmpty(spec.hint) ? "A / D to steer · SPACE to bounce" : spec.hint;
            if (_introCo != null) StopCoroutine(_introCo);
            _introCo = StartCoroutine(IntroRoutine());
        }

        IEnumerator IntroRoutine()
        {
            IntroGroup.alpha = 1f;
            float t = 0f;
            while (t < 1.4f)
            {
                t += Time.unscaledDeltaTime;
                IntroGroup.alpha = t < 0.9f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.9f) / 0.5f);
                yield return null;
            }
            IntroGroup.alpha = 0f;
            IntroRoot.gameObject.SetActive(false);
        }

        public void ShowPerfect(int combo)
        {
            PerfectText.text = combo >= 5 ? "PERFECT CHAIN!" : "PERFECT BOUNCE!";
            ComboText.text = "PERFECT ×" + combo;
            ComboText.color = Art.Cyan.A(1f);
            if (_perfectCo != null) StopCoroutine(_perfectCo);
            if (_comboCo != null) StopCoroutine(_comboCo);
            _perfectCo = StartCoroutine(PerfectRoutine());
            _comboCo = StartCoroutine(ComboRoutine());
        }

        IEnumerator PerfectRoutine()
        {
            var rt = PerfectText.rectTransform;
            PerfectGroup.alpha = 1f;
            rt.localScale = Vector3.one * 0.70f;
            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(0.70f, 1.12f, t / 0.18f);
                yield return null;
            }
            t = 0f;
            while (t < 0.16f)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, t / 0.16f);
                yield return null;
            }
            rt.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(0.45f);
            t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                PerfectGroup.alpha = 1f - t / 0.35f;
                yield return null;
            }
            PerfectGroup.alpha = 0f;
        }

        IEnumerator ComboRoutine()
        {
            yield return new WaitForSecondsRealtime(1.6f);
            float t = 0f;
            Color c = ComboText.color;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                ComboText.color = c.A(1f - t / 0.5f);
                yield return null;
            }
            ComboText.color = c.A(0f);
        }

        public void ShowDeath(string reason)
        {
            DeathText.text = string.IsNullOrEmpty(reason) ? "SIGNAL LOST" : reason;
            if (_deathCo != null) StopCoroutine(_deathCo);
            _deathCo = StartCoroutine(DeathRoutine());
        }

        IEnumerator DeathRoutine()
        {
            DeathGroup.alpha = 1f;
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                DeathGroup.alpha = 0.55f + Mathf.Abs(Mathf.Sin(t * 18f)) * 0.45f;
                yield return null;
            }
            DeathGroup.alpha = 1f;
        }

        public void ClearDeath()
        {
            if (DeathGroup != null) DeathGroup.alpha = 0f;
        }

        public void ShowToast(string message)
        {
            if (ToastText == null) return;
            ToastText.text = message;
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastCo = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            ToastGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.8f);
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                ToastGroup.alpha = 1f - t / 0.35f;
                yield return null;
            }
            ToastGroup.alpha = 0f;
        }

        public void Flash(Color color, float alpha, float duration = 0.35f)
        {
            if (FlashImage == null) return;
            if (_flashCo != null) StopCoroutine(_flashCo);
            _flashCo = StartCoroutine(FlashRoutine(color, alpha, duration));
        }

        IEnumerator FlashRoutine(Color color, float alpha, float duration)
        {
            FlashImage.color = color.A(alpha);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                FlashImage.color = color.A(Mathf.Lerp(alpha, 0f, t / duration));
                yield return null;
            }
            FlashImage.color = Color.clear;
        }

        public void FadeTo(float alpha, float duration, Action done = null)
        {
            if (FadeImage == null) return;
            if (_fadeCo != null) StopCoroutine(_fadeCo);
            _fadeCo = StartCoroutine(FadeRoutine(alpha, duration, done));
        }

        IEnumerator FadeRoutine(float alpha, float duration, Action done)
        {
            float start = FadeImage.color.a;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                FadeImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(start, alpha, t / duration));
                yield return null;
            }
            FadeImage.color = new Color(0f, 0f, 0f, alpha);
            done?.Invoke();
        }

        public static string FormatTime(float seconds)
        {
            int m = Mathf.FloorToInt(seconds / 60f);
            float s = seconds - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.0");
        }

        // =================================================================== multiplayer / co-op

        int _localCount = 2;
        int _localSetupCount = 2;
        bool _coopOnline;

        void HideAllScreens()
        {
            if (MenuRoot != null) MenuRoot.gameObject.SetActive(false);
            if (HudRoot != null) HudRoot.gameObject.SetActive(false);
            if (LevelSelectRoot != null) LevelSelectRoot.gameObject.SetActive(false);
            if (CustomizeRoot != null) CustomizeRoot.gameObject.SetActive(false);
            if (AchievementsRoot != null) AchievementsRoot.gameObject.SetActive(false);
            if (SettingsRoot != null) SettingsRoot.gameObject.SetActive(false);
            if (PauseRoot != null) PauseRoot.gameObject.SetActive(false);
            if (CompleteRoot != null) CompleteRoot.gameObject.SetActive(false);
            if (MultiplayerRoot != null) MultiplayerRoot.gameObject.SetActive(false);
            if (CoopSelectRoot != null) CoopSelectRoot.gameObject.SetActive(false);
            if (RankingRoot != null) RankingRoot.gameObject.SetActive(false);
            if (LocalSetupRoot != null) LocalSetupRoot.gameObject.SetActive(false);
            if (IntroRoot != null) IntroRoot.gameObject.SetActive(false);
        }

        public void ShowMenu()
        {
            HideAllScreens();
            if (MenuRoot != null) MenuRoot.gameObject.SetActive(true);
            _showingMultiplayer = false;
            RefreshEnergy();
        }

        public void ShowGame()
        {
            HideAllScreens();
            if (HudRoot != null) HudRoot.gameObject.SetActive(true);
            if (ComboText != null) ComboText.color = Art.Cyan.A(0f);
            if (PerfectGroup != null) PerfectGroup.alpha = 0f;
            if (DeathGroup != null) DeathGroup.alpha = 0f;
        }

        public void OpenMultiplayer()
        {
            HideAllScreens();
            if (MultiplayerRoot != null) MultiplayerRoot.gameObject.SetActive(true);
            _showingMultiplayer = true;
            EnsureNet();
            RefreshLobby();
        }

        void EnsureNet(Action after = null)
        {
            if (NetClient.Instance == null)
            {
                var go = new GameObject("NetClient");
                go.AddComponent<NetClient>();
            }
            var net = NetClient.Instance;
            SubscribeNet(net);
            if (ServerField != null && !string.IsNullOrEmpty(ServerField.text)) net.ServerAddress = ServerField.text;
            if (NameField != null) net.PlayerName = NetClient.SanitizeName(NameField.text);
            ApplyIdentity();
            after?.Invoke();
        }

        void ApplyIdentity()
        {
            var net = NetClient.Instance;
            if (net == null) return;
            if (ServerField != null && !string.IsNullOrEmpty(ServerField.text)) net.ServerAddress = ServerField.text;
            if (NameField != null) net.PlayerName = NetClient.SanitizeName(NameField.text);
        }

        void OnNetFailed(string error) { SetNetStatus("OFFLINE · " + error); }
        void OnNetStatus(string status) { SetNetStatus(status); }

        void SetNetStatus(string status)
        {
            if (NetStatus != null) NetStatus.text = status;
        }

        void TryCreateRoom() { EnsureNet(() => { ApplyIdentity(); SetNetStatus("CREATING ROOM …"); NetClient.Instance.CreateRoom(4); }); }
        void TryJoinRandom() { EnsureNet(() => { ApplyIdentity(); SetNetStatus("SEARCHING FOR OPEN ROOM …"); NetClient.Instance.JoinRandom(); }); }
        void TryJoinCode()
        {
            string code = CodeField != null ? CodeField.text : "";
            EnsureNet(() => { ApplyIdentity(); SetNetStatus("JOINING " + code.ToUpperInvariant() + " …"); NetClient.Instance.JoinRoom(code); });
        }

        public void RefreshLobby()
        {
            var net = NetClient.Instance;
            if (LobbyPanel != null) LobbyPanel.gameObject.SetActive(net != null && net.InRoom);
            if (RoomCodeText != null) RoomCodeText.text = net != null && net.InRoom ? "ROOM  " + net.Room.code : "NO ROOM";
            if (LobbyHostText != null) LobbyHostText.text = net != null && net.InRoom && net.IsHost ? "YOU ARE HOST" : "GUEST";
            if (LobbyLevelText != null)
            {
                int lv = net != null && net.InRoom ? net.Room.level : Save.FirstPlayableCoopLevel();
                LobbyLevelText.text = "CHAMBER " + (lv + 1).ToString("00") + " · " + CoopLevels.Get(lv).name;
            }
            if (net != null && net.InRoom && net.Room.players != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (LobbyPlayerTexts[i] == null) continue;
                    if (i < net.Room.players.Length)
                    {
                        var p = net.Room.players[i];
                        LobbyPlayerTexts[i].text =
                            NetClient.TeamColorName(i) + "  " + (p.name ?? "PLAYER") +
                            (p.host ? "  [HOST]" : "") + (p.ready ? "  READY" : "");
                        LobbyPlayerTexts[i].color = NetClient.TeamColor(i);
                    }
                    else LobbyPlayerTexts[i].text = "— OPEN SLOT —";
                }
            }
            else
            {
                for (int i = 0; i < 4; i++)
                    if (LobbyPlayerTexts[i] != null) LobbyPlayerTexts[i].text = "— OPEN SLOT —";
            }
            var ready = FindButton(MultiplayerRoot, "LobbyReady");
            if (ready != null)
            {
                var txt = ready.GetComponentInChildren<Text>();
                if (txt != null) txt.text = _lobbyReady ? "CANCEL READY" : "READY";
            }
        }

        void ToggleReady()
        {
            var net = NetClient.Instance;
            if (net == null || !net.InRoom) { ShowToast("Join a room first"); return; }
            _lobbyReady = !_lobbyReady;
            net.SetReady(_lobbyReady);
            RefreshLobby();
        }

        void OnLobbyStart()
        {
            var net = NetClient.Instance;
            if (net == null || !net.InRoom) { ShowToast("Join a room first"); return; }
            if (!net.IsHost) { ShowToast("Only the host can start a chamber"); return; }
            OpenCoopSelect();
        }

        void LeaveRoom()
        {
            if (NetClient.Instance != null) NetClient.Instance.LeaveRoom();
            _lobbyReady = false;
            ShowMultiplayer();
        }

        void ShowMultiplayer() { HideAllScreens(); if (MultiplayerRoot != null) MultiplayerRoot.gameObject.SetActive(true); RefreshLobby(); }

        void OnServerStartedLevel(int level)
        {
            if (_game != null) _game.StartOnlineCoop(level);
        }

        void OpenLocalSetup(int count)
        {
            _localSetupCount = Mathf.Clamp(count, 2, 4);
            ReboundInput.LoadFromSave();
            HideAllScreens();
            if (LocalSetupRoot != null) LocalSetupRoot.gameObject.SetActive(true);
            RebuildLocalSetup();
        }

        void RebuildLocalSetup()
        {
            if (LocalSetupRoot == null) return;
            if (LocalSetupHint != null)
                LocalSetupHint.text = "CLAIM A DEVICE FOR EACH PLAYER · " + _localSetupCount + " LOCAL PLAYERS · BUTTONS CYCLE INPUT";
            for (int i = 0; i < 4; i++)
            {
                var panel = FindRect(LocalSetupRoot, "Panel" + i);
                if (panel != null) panel.gameObject.SetActive(i < _localSetupCount);
                if (LocalDeviceLabels[i] != null)
                    LocalDeviceLabels[i].text = ReboundInput.DeviceName(ReboundInput.Bindings[i]);
                if (LocalColorLabels[i] != null)
                {
                    LocalColorLabels[i].text = "PLAYER " + (i + 1) + "  ·  " + NetClient.TeamColorName(i);
                    LocalColorLabels[i].color = NetClient.TeamColor(i);
                }
            }
        }

        void CycleLocalDevice(int slot)
        {
            ReboundInput.Cycle(slot);
            RebuildLocalSetup();
        }

        void StartLocalFromSetup()
        {
            ReboundInput.EnsureUnique();
            ReboundInput.StoreToSave();
            _localCount = _localSetupCount;
            _coopOnline = false;
            _game.StartLocalCoop(Save.FirstPlayableCoopLevel(), _localCount);
        }

        void StartLocal(int count)
        {
            ReboundInput.LoadFromSave();
            _localCount = Mathf.Clamp(count, 1, 4);
            _coopOnline = false;
            _game.StartLocalCoop(Save.FirstPlayableCoopLevel(), _localCount);
        }

        public void OpenCoopSelect()
        {
            HideAllScreens();
            if (CoopSelectRoot != null) CoopSelectRoot.gameObject.SetActive(true);
            var net = NetClient.Instance;
            _coopOnline = net != null && net.InRoom;
            _coopSelected = Mathf.Clamp(Save.FirstPlayableCoopLevel(), 0, Save.CoopLevelCount - 1);
            RebuildCoopSelect();
        }

        void RebuildCoopSelect()
        {
            if (CoopSelectRoot == null) return;
            for (int i = 0; i < Save.CoopLevelCount; i++)
            {
                var card = FindRect(CoopSelectRoot, "CoopCard" + i);
                if (card == null) continue;
                bool unlocked = Save.IsCoopUnlocked(i);
                bool done = Save.CoopCompleted[i];
                bool selected = i == _coopSelected;
                var edge = card.Find("Edge")?.GetComponent<Image>();
                if (edge != null) edge.color = CoopLevels.WorldColors[CoopLevels.WorldOf(i)].A(selected ? 1f : (unlocked ? 0.7f : 0.25f));
                var num = FindText(card, "Num");
                if (num != null) { num.text = (i + 1).ToString("00"); num.color = Color.white.A(unlocked ? 1f : 0.5f); }
                var title = FindText(card, "Title");
                if (title != null) title.text = unlocked ? CoopLevels.Get(i).name : "LOCKED";
                card.Find("Lock")?.gameObject.SetActive(!unlocked);
                card.Find("Check")?.gameObject.SetActive(done);
            }
        }

        void CoopCardClicked(int slot)
        {
            if (slot < 0 || slot >= Save.CoopLevelCount) return;
            if (!Save.IsCoopUnlocked(slot)) { ShowToast("Clear the previous chamber first"); return; }
            Audio.Click();
            _coopSelected = slot;
            if (_coopOnline && NetClient.Instance != null && NetClient.Instance.IsHost)
            {
                NetClient.Instance.StartLevel(slot);
                return;
            }
            if (_coopOnline)
            {
                ShowToast("Waiting for the host to start this chamber");
                return;
            }
            _game.StartLocalCoop(slot, _localCount);
        }

        public void OpenRankings()
        {
            HideAllScreens();
            if (RankingRoot != null) RankingRoot.gameObject.SetActive(true);
            RefreshRankings();
            EnsureNet(() => NetClient.Instance.RequestLeaderboard());
        }

        void RefreshRankings()
        {
            for (int i = 0; i < RankingRows.Length; i++)
            {
                if (RankingRows[i] == null) continue;
                RankingRows[i].text = (i + 1).ToString("00") + "   —                 0";
            }
            var net = NetClient.Instance;
            if (net != null && net.Connected) net.RequestLeaderboard();
            else ShowToast("Start ReboundServer for global rankings");
        }

        void OnLeaderboard(NetScore[] board)
        {
            if (RankingRoot == null) return;
            for (int i = 0; i < RankingRows.Length; i++)
            {
                if (RankingRows[i] == null) continue;
                if (board != null && i < board.Length)
                {
                    var s = board[i];
                    RankingRows[i].text = s.rank.ToString("00") + "   " + (s.name ?? "PLAYER").PadRight(16).Substring(0, 16) +
                        "  " + s.score.ToString().PadLeft(6) + "  " + s.clears.ToString("00");
                    RankingRows[i].color = i == 0 ? Art.Gold : Color.white;
                }
                else RankingRows[i].text = (i + 1).ToString("00") + "   —";
            }
        }

        // ------------------------------------------------------------------ co-op HUD

        public void SetCoopLevel(int index, CoopLevelInfo info)
        {
            if (HudLevelName != null)
                HudLevelName.text = "CHAMBER " + (index + 1).ToString("00") + " - " + info.name.ToUpper();
        }

        public void ShowCoopIntro(CoopLevelInfo info, int index)
        {
            if (IntroRoot == null) return;
            IntroRoot.gameObject.SetActive(true);
            if (IntroKicker != null) IntroKicker.text = "CO-OP CHAMBER " + (index + 1).ToString("00") + " · WORLD " + (CoopLevels.WorldOf(index) + 1);
            if (IntroTitle != null) IntroTitle.text = info.name.ToUpper();
            if (IntroHint != null) IntroHint.text = info.hint;
            if (_introCo != null) StopCoroutine(_introCo);
            _introCo = StartCoroutine(IntroRoutine());
        }

        public void SetCoopRoom(string code)
        {
            if (CoopRoomText != null) CoopRoomText.text = string.IsNullOrEmpty(code) ? "LOCAL PLAY" : "ROOM " + code;
        }

        public void SetCoopEnergy(float energy)
        {
            if (CoopEnergyText != null) CoopEnergyText.text = "TEAM ENERGY  " + Mathf.RoundToInt(energy) + "%";
            if (CoopEnergyFill != null)
            {
                CoopEnergyFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, energy / 100f * 240f), CoopEnergyFill.rectTransform.sizeDelta.y);
                CoopEnergyFill.color = energy < 25f ? Art.Red : Art.Cyan;
            }
        }

        public void SetCoopPlayers(List<CoopPlayer> players)
        {
            for (int i = 0; i < 4; i++)
            {
                var t = CoopPlayerTexts[i];
                if (t == null) continue;
                if (players != null && i < players.Count)
                {
                    var p = players[i];
                    t.text = p.name.ToUpper() + (p.alive ? "" : "  [DOWN]");
                    t.color = p.alive ? p.color : Art.Dim;
                }
                else t.text = "";
            }
        }

        public void SetCoopProgress(float p) { SetProgress(p); }

        public void ShowCoopComplete(CoopLevelInfo info, int index, int orbs, int total, float time, int deaths, bool hasNext, bool skipped)
        {
            if (CompleteRoot == null) return;
            CompleteRoot.gameObject.SetActive(true);
            CompleteTitle.text = skipped ? "CHAMBER SKIPPED" : (hasNext ? "CHAMBER CLEARED" : "ALL CHAMBERS CLEARED");
            CompleteName.text = info.name.ToUpper();
            CompleteStats.text =
                "TEAM ORBS         " + orbs + " / " + total + "\n" +
                "TIME               " + FormatTime(time) + "\n" +
                "SIGNAL LOST        " + deaths + "\n" +
                "PLAYERS            " + (_game != null && _game.Coop != null ? _game.Coop.Players.Count : 0);
            string rank = skipped ? "—" : (orbs >= total ? "S" : (orbs >= total * 0.6f ? "A" : "B"));
            CompleteRank.text = rank;
            CompleteRank.color = rank == "S" ? Art.Gold : Art.Cyan;
            CompleteNextButton.gameObject.SetActive(hasNext);
            CompleteNextLabel.text = hasNext ? "NEXT CHAMBER" : "FINISH";
            StartCoroutine(CompleteIntro());
        }

        // =================================================================== helpers

        static RectTransform MakeRect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var rt = MakeRect(parent, name, C, C, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        static Text Label(Transform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 rectSize,
            TextAnchor anchor, FontStyle style = FontStyle.Normal, Vector2? customAnchor = null)
        {
            var rectAnchor = customAnchor ?? C;
            var rt = MakeRect(parent, name, rectAnchor, rectAnchor, pos, rectSize);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = Art.UIFont;
            txt.text = text;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = anchor;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;
            txt.raycastTarget = false;
            return txt;
        }

    }
}
