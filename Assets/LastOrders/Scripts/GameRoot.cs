using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace LastOrders
{
    public enum GameState { Menu, Playing, Paused, Result }

    /// <summary>
    /// Runs the whole game: menus, How to Play, order select, gameplay panel, pause and result screens,
    /// scoring and saving. The screen is kept deliberately quiet: only what the player needs right now.
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public GameState State { get; private set; }
        public GameAssets Assets { get; private set; }
        public AudioManager Audio { get; private set; }
        public bool InputLocked { get { return (rig != null && rig.IntroPlaying) || Time.frameCount <= lockFrame; } }

        List<LevelData> orders;
        int orderIndex;
        Level level;
        Pint pint;
        CameraRig rig;
        int attempts;
        float orderTime;
        int lockFrame;
        int zoneShown = -1;

        // World-space speech bubble above the next customer to serve.
        Transform bubble;
        SpriteRenderer bubbleBack;

        // UI
        Canvas canvas;
        GameObject mainMenu, howTo, orderSelect, creditsScreen, hud, pauseScreen, resultScreen;
        Text hudName, hudAttempts, hudPar, hint, toastText, soundLabel;
        readonly Image[] hudStars = new Image[3];
        RectTransform customerRow;
        readonly List<Image> customerIcons = new List<Image>();
        CanvasGroup toastGroup;
        Coroutine toastRoutine;
        RectTransform orderList;
        Text resultTitle, resultLine, resultNextText;
        readonly Image[] resultStars = new Image[3];
        Action howToBack;

        static readonly Color Dim = new Color(0.08f, 0.04f, 0.03f, 0.82f);
        static readonly Color StarOff = new Color(0.12f, 0.07f, 0.05f, 1f);

        // ======================================================================
        // Setup
        // ======================================================================

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;

            Assets = GameAssets.Load();
            UIFactory.TitleFont = Assets.TitleFont;
            UIFactory.BodyFont = Assets.BodyFont;

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            rig = cam.GetComponent<CameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<CameraRig>();

            Audio = gameObject.AddComponent<AudioManager>();
            Audio.Init(Assets);
            UIFactory.ClickSound = Audio.Click;

            EnsureEventSystem();
            BuildBubble();

            orders = LevelData.LoadAll();
            if (orders.Count == 0)
            {
                Debug.LogError("[Last Orders] No level files found in Assets/LastOrders/Resources/Levels.");
                enabled = false;
                return;
            }

            BuildUI();
            ShowMainMenu();
        }

        void Start()
        {
            if (Audio != null) Audio.PlayMusic();
        }

        static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            if (FindAnyObjectByType<EventSystem>() != null) return;
#else
            if (FindObjectOfType<EventSystem>() != null) return;
#endif
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public bool PointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        void SetState(GameState s)
        {
            State = s;
            lockFrame = Time.frameCount + 1; // ignore the click that changed the screen
        }

        void BuildBubble()
        {
            var go = new GameObject("Speech Bubble");
            bubble = go.transform;
            bubbleBack = go.AddComponent<SpriteRenderer>();
            if (Assets.Bubble != null) GameAssets.FitTo(bubbleBack, Assets.Bubble, 0.7f, 0.6f);
            else GameAssets.FitTo(bubbleBack, Assets.Dot, 0.62f, 0.5f);
            bubbleBack.sortingOrder = 8;

            if (Assets.Bubble == null)
            {
                var icon = new GameObject("Pint Icon");
                icon.transform.SetParent(go.transform, false);
                var sr = icon.AddComponent<SpriteRenderer>();
                sr.sprite = Assets.Pint;
                icon.transform.localScale = Vector3.one; // set properly below
                Vector3 b = Assets.Pint.bounds.size;
                // Keep the icon 0.45 tiles tall in world space even though the parent is scaled.
                Vector3 parent = go.transform.localScale;
                icon.transform.localScale = new Vector3(0.45f / b.x / parent.x, 0.45f / b.y / parent.y, 1f);
                sr.sortingOrder = 9;
            }
            go.SetActive(false);
        }

        // ======================================================================
        // Main loop
        // ======================================================================

        void Update()
        {
            if (PlayerInput.Mute) ToggleSound();
            UpdateBubble();

            switch (State)
            {
                case GameState.Playing:
                    if (rig.IntroPlaying)
                    {
                        if (PlayerInput.Pressed && !PointerOverUI())
                        {
                            rig.SkipIntro();
                            lockFrame = Time.frameCount;
                        }
                    }
                    else
                    {
                        orderTime += Time.deltaTime;
                        int zone = level.Data.Zone(pint.Position.y);
                        if (zone != zoneShown)
                        {
                            if (zoneShown >= 0) Toast(LevelData.ZoneNames[zone]);
                            zoneShown = zone;
                        }
                    }

                    if (PlayerInput.Pause) { Pause(); break; }
                    if (PlayerInput.Restart) { StartOrder(orderIndex); break; }

                    float scroll = PlayerInput.Scroll;
                    if (!rig.IntroPlaying && pint.State == Pint.PintState.Resting && Mathf.Abs(scroll) > 0.01f)
                        rig.AddPeek(scroll * 1.2f);

                    bool showHint = !rig.IntroPlaying && attempts == 0;
                    hint.gameObject.SetActive(showHint);
                    if (showHint)
                    {
                        Color c = Palette.Cream;
                        c.a = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);
                        hint.color = c;
                    }
                    break;

                case GameState.Paused:
                    if (PlayerInput.Pause)
                    {
                        if (howTo.activeSelf && howToBack != null) howToBack();
                        else Resume();
                    }
                    break;

                case GameState.Menu:
                    if (PlayerInput.Pause && !mainMenu.activeSelf)
                    {
                        if (howTo.activeSelf && howToBack != null) howToBack();
                        else ShowMainMenu();
                    }
                    break;
            }
        }

        /// <summary>Only the next customer to serve shows a speech bubble (gold for the goal).</summary>
        void UpdateBubble()
        {
            Customer next = null;
            if (level != null && State != GameState.Menu)
                foreach (Customer c in level.Customers)
                    if (!c.Served && (next == null || c.Number < next.Number)) next = c;

            bubble.gameObject.SetActive(next != null);
            if (next == null) return;
            float bob = Mathf.Sin(Time.time * 3f + next.Number) * 0.08f;
            bubble.position = new Vector3(next.StandPoint.x, next.StandPoint.y + 1.4f + bob, 0f);
            bubbleBack.color = next.IsGoal ? Palette.Gold : Palette.Cream;
        }

        // ======================================================================
        // Flow
        // ======================================================================

        void LoadLevel(int i)
        {
            if (level != null) Destroy(level.Root);
            if (pint != null) Destroy(pint.gameObject);
            level = LevelBuilder.Build(orders[i], Assets);
            pint = Pint.Create(this, level);
            rig.SetLevel(level.Width, level.Height, pint.transform);
        }

        void HideOverlays()
        {
            mainMenu.SetActive(false);
            howTo.SetActive(false);
            orderSelect.SetActive(false);
            creditsScreen.SetActive(false);
            pauseScreen.SetActive(false);
            resultScreen.SetActive(false);
        }

        void ShowMainMenu()
        {
            StopAllCoroutines();
            toastRoutine = null;
            Time.timeScale = 1f;
            SetState(GameState.Menu);
            HideOverlays();
            hud.SetActive(false);
            hint.gameObject.SetActive(false);
            toastGroup.alpha = 0f;

            LoadLevel(Mathf.Clamp(SaveData.Unlocked - 1, 0, orders.Count - 1)); // the pub, slowly panning, behind the menu
            rig.MenuMode();
            mainMenu.SetActive(true);
        }

        void PlayPressed()
        {
            if (!SaveData.SeenTutorial)
            {
                SaveData.SeenTutorial = true;
                ShowHowTo(ShowOrders, "GOT IT");
            }
            else ShowOrders();
        }

        void ShowOrders()
        {
            SetState(GameState.Menu);
            HideOverlays();
            RebuildOrderList();
            orderSelect.SetActive(true);
        }

        void ShowHowTo(Action back, string backLabel)
        {
            howToBack = back;
            howTo.GetComponentInChildren<Button>(true).GetComponentInChildren<Text>().text = backLabel;
            HideOverlays();
            howTo.SetActive(true);
            lockFrame = Time.frameCount + 1;
        }

        void ShowCredits()
        {
            HideOverlays();
            creditsScreen.SetActive(true);
        }

        void StartOrder(int i)
        {
            StopAllCoroutines();
            toastRoutine = null;
            Time.timeScale = 1f;
            orderIndex = i;
            LoadLevel(i);
            attempts = 0;
            orderTime = 0f;
            zoneShown = -1;

            HideOverlays();
            hud.SetActive(true);
            RebuildCustomerIcons();
            SetState(GameState.Playing);
            rig.PlayIntro();
            UpdateHud();
        }

        void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            Time.timeScale = 0f;
            HideOverlays();
            pauseScreen.SetActive(true);
            soundLabel.text = SaveData.Muted ? "SOUND: OFF" : "SOUND: ON";
        }

        void Resume()
        {
            Time.timeScale = 1f;
            HideOverlays();
            SetState(GameState.Playing);
        }

        void ShowPauseFromHowTo()
        {
            HideOverlays();
            pauseScreen.SetActive(true);
            lockFrame = Time.frameCount + 1;
        }

        void ToggleSound()
        {
            Audio.ToggleMute();
            if (soundLabel != null) soundLabel.text = SaveData.Muted ? "SOUND: OFF" : "SOUND: ON";
        }

        // ======================================================================
        // Gameplay events (called by the Pint)
        // ======================================================================

        public void OnLaunch()
        {
            attempts++;
            Audio.Play(Assets.Launch, 0.8f, 0.08f);
            rig.ResetPeek();
            UpdateHud();
        }

        public void OnCustomerServed(Customer c)
        {
            Audio.Play(Assets.Serve);
            if (!c.IsGoal) Toast("Checkpoint saved");
            UpdateHud();
        }

        public void OnSpill(int checkpoint)
        {
            Audio.Play(Assets.Splash);
            Toast(checkpoint > 0 ? "Spilled! Back to customer " + checkpoint : "Spilled! Back to the start");
        }

        public void OnRespawned()
        {
            rig.ResetPeek();
        }

        public void CompleteOrder()
        {
            SetState(GameState.Result);
            hint.gameObject.SetActive(false);
            StartCoroutine(ShowResultLater());
        }

        IEnumerator ShowResultLater()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            Audio.Play(Assets.Win);

            LevelData d = orders[orderIndex];
            int stars = SaveData.Stars(attempts, d.Par);
            SaveData.Record(orderIndex, attempts, orderTime, stars);
            bool lastOrder = orderIndex >= orders.Count - 1;

            resultTitle.text = lastOrder ? "LAST ORDERS!" : "SLÁINTE!";
            resultLine.text = attempts + " attempts  ·  par " + d.Par;
            resultNextText.text = lastOrder ? "MENU" : "NEXT";
            HideOverlays();
            resultScreen.SetActive(true);
            StartCoroutine(PopStars(stars));
        }

        IEnumerator PopStars(int stars)
        {
            for (int i = 0; i < 3; i++) { resultStars[i].color = StarOff; resultStars[i].transform.localScale = Vector3.one; }
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < stars; i++)
            {
                resultStars[i].color = Palette.Gold;
                float t = 0f;
                while (t < 0.25f)
                {
                    t += Time.unscaledDeltaTime;
                    float s = t < 0.15f ? Mathf.Lerp(0.2f, 1.3f, t / 0.15f) : Mathf.Lerp(1.3f, 1f, (t - 0.15f) / 0.1f);
                    resultStars[i].transform.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                resultStars[i].transform.localScale = Vector3.one;
            }
        }

        void NextPressed()
        {
            if (orderIndex < orders.Count - 1) StartOrder(orderIndex + 1);
            else ShowMainMenu();
        }

        void UpdateHud()
        {
            if (level == null) return;
            LevelData d = orders[orderIndex];
            hudName.text = d.Name;
            hudAttempts.text = attempts.ToString();
            hudAttempts.color = attempts > d.Par ? new Color(0.88f, 0.42f, 0.35f) : Palette.Cream;
            hudPar.text = "attempts  ·  par " + d.Par;
            int stars = SaveData.Stars(attempts, d.Par);
            for (int i = 0; i < 3; i++) hudStars[i].color = i < stars ? Palette.Gold : StarOff;
            for (int i = 0; i < customerIcons.Count && i < level.Customers.Count; i++)
                customerIcons[i].color = level.Customers[i].Served ? Color.white : new Color(1f, 1f, 1f, 0.3f);
        }

        void Toast(string message)
        {
            toastText.text = message;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            toastGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.8f);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                toastGroup.alpha = 1f - t / 0.4f;
                yield return null;
            }
            toastGroup.alpha = 0f;
            toastRoutine = null;
        }

        // ======================================================================
        // UI construction
        // ======================================================================

        void BuildUI()
        {
            var cgo = new GameObject("UI");
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            BuildHud();
            BuildToastAndHint();
            BuildMainMenu();
            BuildHowTo();
            BuildOrderSelect();
            BuildCredits();
            BuildPause();
            BuildResult();
        }

        Image Star(Transform parent, float size)
        {
            return UIFactory.Icon(parent, Assets.Star, size, StarOff);
        }

        void BuildHud()
        {
            Image panel = UIFactory.Panel("HUD", canvas.transform, Palette.PanelColor);
            UIFactory.Stretch(panel.rectTransform, new Vector2(CameraRig.GameViewWidth, 0f), Vector2.one);
            UIFactory.VList(panel, 8f, new RectOffset(28, 24, 34, 26));
            hud = panel.gameObject;

            Image edge = UIFactory.Panel("Edge", panel.transform, Palette.Gold);
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UIFactory.Stretch(edge.rectTransform, Vector2.zero, new Vector2(0f, 1f));
            edge.rectTransform.offsetMax = new Vector2(5f, 0f);

            hudName = UIFactory.Label(panel.transform, "", 26, Palette.Gold);

            RectTransform stars = UIFactory.Rect("Stars", panel.transform);
            stars.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            UIFactory.HList(stars, 14f);
            for (int i = 0; i < 3; i++) hudStars[i] = Star(stars, 38f);

            UIFactory.Space(panel.transform, 30f);
            hudAttempts = UIFactory.Label(panel.transform, "0", 52, Palette.Cream, TextAnchor.MiddleCenter, true);
            hudPar = UIFactory.Label(panel.transform, "", 19, new Color(0.8f, 0.71f, 0.56f));

            UIFactory.Space(panel.transform, 34f);
            customerRow = UIFactory.Rect("Customers", panel.transform);
            customerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            UIFactory.HList(customerRow, 16f);

            UIFactory.Space(panel.transform, 4f, 1f);
            UIFactory.Button(panel.transform, "RESTART", () => StartOrder(orderIndex), 15, 50f);
            UIFactory.Space(panel.transform, 6f);
            UIFactory.Button(panel.transform, "MENU", Pause, 15, 50f, Palette.Wood, Palette.Cream);
        }

        void RebuildCustomerIcons()
        {
            foreach (Image img in customerIcons) { img.gameObject.SetActive(false); Destroy(img.gameObject); }
            customerIcons.Clear();
            for (int i = 0; i < level.Customers.Count; i++)
            {
                bool goal = level.Customers[i].IsGoal;
                int look = goal ? 2 : i % 2;
                customerIcons.Add(UIFactory.Icon(customerRow, Assets.ServedCustomers[look], 54f, new Color(1f, 1f, 1f, 0.3f)));
            }
        }

        void BuildToastAndHint()
        {
            Image strip = UIFactory.Panel("Toast", canvas.transform, Palette.WithAlpha(Palette.Stout, 0.85f));
            strip.raycastTarget = false;
            RectTransform r = strip.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(CameraRig.GameViewWidth * 0.5f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(480f, 52f);
            r.anchoredPosition = new Vector2(0f, -22f);
            toastText = UIFactory.Label(strip.transform, "", 24, Palette.Cream);
            UIFactory.Stretch(toastText.rectTransform, Vector2.zero, Vector2.one);
            toastGroup = strip.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;

            hint = UIFactory.Label(canvas.transform, "Drag back and let go", 24, Palette.Cream);
            RectTransform h = hint.rectTransform;
            h.anchorMin = new Vector2(0f, 0f);
            h.anchorMax = new Vector2(CameraRig.GameViewWidth, 0f);
            h.pivot = new Vector2(0.5f, 0f);
            h.sizeDelta = new Vector2(0f, 40f);
            h.anchoredPosition = new Vector2(0f, 26f);
            var shadow = hint.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Palette.Stout;
            shadow.effectDistance = new Vector2(2f, -2f);
            hint.gameObject.SetActive(false);
        }

        void BuildMainMenu()
        {
            mainMenu = UIFactory.FullScreen("Main Menu", canvas.transform).gameObject;
            if (Assets.MenuBackground != null)
            {
                // Your shopfront drawing fills the screen; otherwise the pub interior pans behind the menu.
                var bg = UIFactory.Rect("Shopfront", mainMenu.transform);
                UIFactory.Stretch(bg, Vector2.zero, Vector2.one);
                var img = bg.gameObject.AddComponent<Image>();
                img.sprite = Assets.MenuBackground;
                img.raycastTarget = false;
            }
            var dim = UIFactory.FullScreen("Dim", mainMenu.transform, Palette.WithAlpha(Palette.Stout, 0.45f));
            dim.GetComponent<Image>().raycastTarget = true;

            RectTransform col = UIFactory.Rect("Column", mainMenu.transform);
            col.anchorMin = col.anchorMax = new Vector2(0.5f, 0.5f);
            col.sizeDelta = new Vector2(440f, 520f);
            UIFactory.VList(col, 14f);

            Text title = UIFactory.Label(col, "LAST ORDERS", 48, Palette.Gold, TextAnchor.MiddleCenter, true);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var s = title.gameObject.AddComponent<Shadow>();
            s.effectColor = Palette.Stout;
            s.effectDistance = new Vector2(4f, -4f);
            UIFactory.Label(col, "Fáilte", 24, Palette.Cream);
            UIFactory.Space(col, 24f);
            UIFactory.Button(col, "PLAY", PlayPressed, 22, 62f);
            UIFactory.Button(col, "HOW TO PLAY", () => ShowHowTo(ShowMainMenu, "BACK"), 17, 54f, Palette.Green, Palette.Cream);
            UIFactory.Button(col, "CREDITS", ShowCredits, 15, 46f, Palette.Wood, Palette.Cream);
#if !UNITY_WEBGL
            UIFactory.Button(col, "QUIT", Application.Quit, 15, 46f, Palette.Wood, Palette.Cream);
#endif
        }

        void BuildHowTo()
        {
            howTo = UIFactory.FullScreen("How To Play", canvas.transform, Dim).gameObject;
            RectTransform card = UIFactory.Card(howTo.transform, new Vector2(0.5f, 0.5f), new Vector2(760f, 560f), 16f);
            UIFactory.Label(card, "HOW TO PLAY", 28, Palette.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.Space(card, 6f);
            Row(card, Assets.Pint, "Drag back, let go to launch");
            Row(card, Assets.BarTop, "Land on the counters");
            Row(card, Assets.Customers[0], "Customers are checkpoints");
            Row(card, Assets.Customers[2], "Serve the gold customer to win");
            UIFactory.Space(card, 4f, 1f);
            UIFactory.Button(card, "BACK", () => { if (howToBack != null) howToBack(); }, 18, 54f);
        }

        void Row(Transform parent, Sprite icon, string text)
        {
            RectTransform row = UIFactory.Rect("Row", parent);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 64f;
            HorizontalLayoutGroup h = UIFactory.HList(row, 24f);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.padding = new RectOffset(60, 20, 0, 0);
            UIFactory.Icon(row, icon, 56f);
            Text t = UIFactory.Label(row, text, 26, Palette.Cream, TextAnchor.MiddleLeft);
            var tle = t.gameObject.AddComponent<LayoutElement>();
            tle.flexibleWidth = 1f;
            tle.preferredWidth = 10f;
        }

        void BuildOrderSelect()
        {
            orderSelect = UIFactory.FullScreen("Order Select", canvas.transform, Dim).gameObject;
            RectTransform card = UIFactory.Card(orderSelect.transform, new Vector2(0.5f, 0.5f), new Vector2(640f, 520f), 16f);
            UIFactory.Label(card, "CHOOSE AN ORDER", 26, Palette.Gold, TextAnchor.MiddleCenter, true);
            orderList = UIFactory.Rect("Orders", card);
            UIFactory.VList(orderList, 14f);
            orderList.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            UIFactory.Button(card, "BACK", ShowMainMenu, 16, 50f, Palette.Wood, Palette.Cream);
        }

        void RebuildOrderList()
        {
            for (int i = orderList.childCount - 1; i >= 0; i--)
            {
                GameObject child = orderList.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            int unlocked = SaveData.Unlocked;
            for (int i = 0; i < orders.Count; i++)
            {
                bool open = i < unlocked;
                Image bg = UIFactory.Panel("Order " + (i + 1), orderList, open ? Palette.Wood : Palette.WallHighlight);
                var le = bg.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 84f;

                var button = bg.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                button.interactable = open;
                ColorBlock cb = button.colors;
                cb.highlightedColor = new Color(1.25f, 1.2f, 1.1f, 1f);
                cb.colorMultiplier = 1.3f;
                button.colors = cb;
                int index = i;
                button.onClick.AddListener(Audio.Click);
                button.onClick.AddListener(() => StartOrder(index));

                HorizontalLayoutGroup h = UIFactory.HList(bg, 10f);
                h.padding = new RectOffset(28, 28, 8, 8);
                h.childAlignment = TextAnchor.MiddleLeft;

                Text t = UIFactory.Label(bg.transform, open ? orders[i].Name : "Locked", 28,
                    open ? Palette.Cream : new Color(0.61f, 0.54f, 0.44f), TextAnchor.MiddleLeft);
                var tle = t.gameObject.AddComponent<LayoutElement>();
                tle.flexibleWidth = 1f;
                tle.preferredWidth = 10f;

                int stars = SaveData.BestStars(i);
                for (int s = 0; s < 3; s++)
                    UIFactory.Icon(bg.transform, Assets.Star, 34f, s < stars ? Palette.Gold : StarOff);
            }
        }

        void BuildCredits()
        {
            creditsScreen = UIFactory.FullScreen("Credits", canvas.transform, Dim).gameObject;
            RectTransform card = UIFactory.Card(creditsScreen.transform, new Vector2(0.5f, 0.5f), new Vector2(920f, 620f), 12f);
            UIFactory.Label(card, "CREDITS", 28, Palette.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.Label(card, Assets.Credits, 17, Palette.Cream, TextAnchor.UpperLeft);
            UIFactory.Space(card, 4f, 1f);
            UIFactory.Button(card, "BACK", ShowMainMenu, 18, 54f);
        }

        void BuildPause()
        {
            pauseScreen = UIFactory.FullScreen("Pause", canvas.transform, Dim).gameObject;
            RectTransform card = UIFactory.Card(pauseScreen.transform, new Vector2(0.5f, 0.5f), new Vector2(460f, 470f), 14f);
            UIFactory.Label(card, "PAUSED", 28, Palette.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.Space(card, 4f);
            UIFactory.Button(card, "RESUME", Resume);
            UIFactory.Button(card, "HOW TO PLAY", () => ShowHowTo(ShowPauseFromHowTo, "BACK"), 16, 52f, Palette.Green, Palette.Cream);
            Button sound = UIFactory.Button(card, "SOUND: ON", ToggleSound, 15, 46f, Palette.Wood, Palette.Cream);
            soundLabel = sound.GetComponentInChildren<Text>();
            UIFactory.Button(card, "MAIN MENU", ShowMainMenu, 15, 46f, Palette.Wood, Palette.Cream);
        }

        void BuildResult()
        {
            resultScreen = UIFactory.FullScreen("Result", canvas.transform, Palette.WithAlpha(Palette.Stout, 0.55f)).gameObject;
            RectTransform card = UIFactory.Card(resultScreen.transform, new Vector2(CameraRig.GameViewWidth * 0.5f, 0.5f),
                new Vector2(560f, 420f), 16f);

            resultTitle = UIFactory.Label(card, "SLÁINTE!", 30, Palette.Gold, TextAnchor.MiddleCenter, true);
            RectTransform starRow = UIFactory.Rect("Stars", card);
            starRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 90f;
            UIFactory.HList(starRow, 22f);
            for (int i = 0; i < 3; i++) resultStars[i] = Star(starRow, 76f);
            resultLine = UIFactory.Label(card, "", 26, Palette.Cream);
            UIFactory.Space(card, 4f, 1f);

            RectTransform buttons = UIFactory.Rect("Buttons", card);
            buttons.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
            HorizontalLayoutGroup h = UIFactory.HList(buttons, 14f);
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            Button next = UIFactory.Button(buttons, "NEXT", NextPressed, 16, 58f);
            resultNextText = next.GetComponentInChildren<Text>();
            UIFactory.Button(buttons, "RETRY", () => StartOrder(orderIndex), 16, 58f);
            UIFactory.Button(buttons, "MENU", ShowMainMenu, 16, 58f, Palette.Wood, Palette.Cream);
        }
    }
}
