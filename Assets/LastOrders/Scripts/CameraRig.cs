using UnityEngine;

namespace LastOrders
{
    /// <summary>
    /// Follows the pint up the tall pub. Fits the whole pub width on screen, plays a short
    /// fly-down intro that shows the goal first, and lets the player look up/down with the mouse wheel.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        enum Mode { Menu, Intro, Follow }

        public const float GameViewWidth = 0.75f; // the HUD panel uses the right quarter of the screen

        Camera cam;
        Mode mode = Mode.Menu;
        Transform target;
        float levelW = 16f, levelH = 16f;
        float y, peek;
        float introT, introDuration, introFrom;

        public bool IntroPlaying { get { return mode == Mode.Intro; } }

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Stout;
        }

        public void SetLevel(float width, float height, Transform follow)
        {
            levelW = width;
            levelH = height;
            target = follow;
            peek = 0f;
        }

        public void MenuMode()
        {
            mode = Mode.Menu;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
        }

        public void PlayIntro()
        {
            cam.rect = new Rect(0f, 0f, GameViewWidth, 1f);
            UpdateSize();
            mode = Mode.Intro;
            introFrom = MaxY();
            y = introFrom;
            introT = 0f;
            introDuration = Mathf.Clamp(levelH * 0.05f, 1.5f, 3f);
            peek = 0f;
        }

        public void SkipIntro()
        {
            if (mode == Mode.Intro) mode = Mode.Follow;
        }

        public void ResetPeek() { peek = 0f; }

        public void AddPeek(float amount) { peek += amount; }

        void LateUpdate()
        {
            UpdateSize();
            float targetY = target != null ? target.position.y : levelH * 0.5f;

            switch (mode)
            {
                case Mode.Menu:
                    float k = (Mathf.Sin(Time.unscaledTime * 0.12f - Mathf.PI / 2f) + 1f) * 0.5f;
                    y = Mathf.Lerp(MinY(), MaxY(), k);
                    break;

                case Mode.Intro:
                    introT += Time.deltaTime;
                    float e = Mathf.SmoothStep(0f, 1f, introT / introDuration);
                    y = Mathf.Lerp(introFrom, ClampY(targetY + 1.5f), e);
                    if (introT >= introDuration) mode = Mode.Follow;
                    break;

                case Mode.Follow:
                    float baseY = targetY + 1.5f;
                    peek = Mathf.Clamp(peek, MinY() - baseY, MaxY() - baseY);
                    float goal = ClampY(baseY + peek);
                    y = Mathf.Lerp(y, goal, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
                    break;
            }

            transform.position = new Vector3(levelW * 0.5f, y, -10f);
        }

        void UpdateSize()
        {
            float aspect = cam.pixelWidth / Mathf.Max(1f, (float)cam.pixelHeight);
            cam.orthographicSize = Mathf.Max(4f, (levelW + 0.5f) / (2f * aspect));
        }

        float MinY()
        {
            float size = cam.orthographicSize;
            return levelH < size * 2f ? levelH * 0.5f : size;
        }

        float MaxY()
        {
            float size = cam.orthographicSize;
            return levelH < size * 2f ? levelH * 0.5f : levelH - size;
        }

        float ClampY(float v) { return Mathf.Clamp(v, MinY(), MaxY()); }
    }
}
