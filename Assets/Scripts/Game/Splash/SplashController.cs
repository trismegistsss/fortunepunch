using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace com.FortunePunch.Splash
{
    // Анимированная заставка G2D: первая сцена приложения. Только анимация: появляется фон, в кольцо влетает джойстик,
    // G2D и черточки, затем затухание до чёрного. Пока она идёт, в фоне грузится Start: все проверки сервисов там
    // (см. Startup/StartController). Весь интерфейс собирается кодом, в сцене только этот объект с картинками.
    public class SplashController : MonoBehaviour
    {
        [Header("Картинки (Assets/Assets/splash)")]
        [SerializeField] Sprite background;
        [SerializeField] Sprite ringBack;    // кольцо: часть за джойстиком
        [SerializeField] Sprite ringFront;   // кольцо: часть перед джойстиком (нижняя дуга)
        [SerializeField] Sprite pad;
        [SerializeField] Sprite logoText;
        [SerializeField] Sprite[] sparks = new Sprite[3];

        [Header("Следующая сцена")]
        [SerializeField] string nextScene = "Start";

        const float MaxStep = 1f / 20f;                         // самый большой шаг анимации за кадр
        // размеры и позиции собраны по образцу логотипа (канвас 1080x1920), единицы холста
        const float ScaleK = 1.3f;
        static readonly Vector2 LogoCenter = new Vector2(0f, 40f);

        // центры спрайтов относительно центра логотипа и их ширина
        static readonly Vector2 RingPos = new Vector2(-5f, 10f) * ScaleK;
        const float RingWidth = 415f * ScaleK;
        static readonly Vector2 PadPos = new Vector2(0f, 54f) * ScaleK;
        const float PadWidth = 325f * ScaleK;
        static readonly Vector2 TextPos = new Vector2(25f, -140f) * ScaleK;
        const float TextWidth = 430f * ScaleK;
        static readonly Vector2 SparksPos = new Vector2(145f, 186f) * ScaleK;
        const float SparksWidth = 105f * ScaleK;

        // центры трёх черточек в долях картинки (x слева, y сверху): вокруг них они "выпрыгивают"
        static readonly Vector2[] SparkCenters = { new Vector2(0.169f, 0.296f), new Vector2(0.525f, 0.466f), new Vector2(0.736f, 0.822f) };

        Image blackCover;

        IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            DOTween.Init();

            buildUI();

            // Start грузим в фоне, пока идёт анимация; включится после затухания
            AsyncOperation load = SceneManager.LoadSceneAsync(nextScene);
            load.allowSceneActivation = false;

            // 1-3. анимация и затухание
            bool animationDone = false;
            buildAnimation().OnComplete(() => animationDone = true);

            // анимацию двигаем вручную с ограничением шага: подгрузка сцены в фоне может дать долгий кадр,
            // и без ограничения часть анимации просто перескочила бы
            while (!animationDone)
            {
                float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
                DOTween.ManualUpdate(step, step);
                yield return null;
            }

            load.allowSceneActivation = true;

            while (!load.isDone)
                yield return null;
        }

        // ------------------------------------------------------------------------------------
        // Интерфейс и анимация
        // ------------------------------------------------------------------------------------

        RectTransform ringBackRect, ringFrontRect, padRect, textRect, logo;
        RectTransform[] sparkRects = new RectTransform[3];
        Image backgroundImg;

        void buildUI()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("SplashCamera", typeof(Camera));
                cam = camGo.GetComponent<Camera>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;

            GameObject canvasGo = new GameObject("SplashCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Transform root = canvasGo.transform;

            // фон на весь экран
            backgroundImg = image(root, "Background", background, Vector2.zero, Vector2.zero);

            // фон 9:16 закрывает экран любой пропорции без искажения: лишнее по краям обрезается (cover)
            AspectRatioFitter fitter = backgroundImg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1080f / 1920f;
            backgroundImg.color = new Color(1f, 1f, 1f, 0f);

            logo = rect("Logo", root, LogoCenter, Vector2.zero);

            ringBackRect = place(ringBack, "RingBack", RingWidth, RingPos);
            padRect = place(pad, "Pad", PadWidth, PadPos);
            ringFrontRect = place(ringFront, "RingFront", RingWidth, RingPos);
            textRect = place(logoText, "Text", TextWidth, TextPos);

            for (int i = 0; i < sparkRects.Length; i++)
            {
                RectTransform r = place(sparks[i], "Spark" + (i + 1), SparksWidth, SparksPos);

                // масштабируется вокруг центра самой черточки
                Vector2 pivot = new Vector2(SparkCenters[i].x, 1f - SparkCenters[i].y);
                Vector2 shift = new Vector2((pivot.x - 0.5f) * r.sizeDelta.x, (pivot.y - 0.5f) * r.sizeDelta.y);
                r.pivot = pivot;
                r.anchoredPosition = SparksPos + shift;
                r.localScale = Vector3.zero;
                sparkRects[i] = r;
            }

            // чёрная пелена для затухания
            blackCover = image(root, "Black", null, Vector2.zero, Vector2.zero);
            stretch(blackCover.rectTransform);
            blackCover.color = new Color(0f, 0f, 0f, 0f);
            blackCover.raycastTarget = true;

            // в начале всё вне экрана / скрыто
            ringBackRect.anchoredPosition = RingPos + new Vector2(1100f, -1500f);
            ringFrontRect.anchoredPosition = RingPos + new Vector2(1100f, -1500f);
            ringBackRect.localRotation = ringFrontRect.localRotation = Quaternion.Euler(0f, 0f, -35f);

            padRect.anchoredPosition = PadPos + new Vector2(-1000f, 1500f);
            padRect.localRotation = Quaternion.Euler(0f, 0f, 40f);

            textRect.localScale = Vector3.zero;
        }

        Sequence buildAnimation()
        {
            Sequence seq = DOTween.Sequence().SetUpdate(UpdateType.Manual).SetLink(gameObject);

            // 1. фон
            seq.Insert(0f, backgroundImg.DOFade(1f, 0.45f));

            // 2. кольцо снизу справа, джойстик сверху слева
            seq.Insert(0.45f, ringBackRect.DOAnchorPos(RingPos, 0.8f).SetEase(Ease.OutCubic));
            seq.Insert(0.45f, ringFrontRect.DOAnchorPos(RingPos, 0.8f).SetEase(Ease.OutCubic));
            seq.Insert(0.45f, ringBackRect.DOLocalRotate(Vector3.zero, 0.8f).SetEase(Ease.OutCubic));
            seq.Insert(0.45f, ringFrontRect.DOLocalRotate(Vector3.zero, 0.8f).SetEase(Ease.OutCubic));

            seq.Insert(0.6f, padRect.DOAnchorPos(PadPos, 0.8f).SetEase(Ease.OutBack, 1.2f));
            seq.Insert(0.6f, padRect.DOLocalRotate(Vector3.zero, 0.8f).SetEase(Ease.OutCubic));

            // G2D вылетает после того, как джойстик оказался в кольце
            float textAt = 1.5f;
            textRect.anchoredPosition = TextPos + new Vector2(0f, -160f);
            seq.Insert(textAt, textRect.DOScale(1f, 0.5f).SetEase(Ease.OutBack));
            seq.Insert(textAt, textRect.DOAnchorPos(TextPos, 0.5f).SetEase(Ease.OutBack));

            // три черточки появляются по очереди, джойстик дрожит и застывает
            float sparksAt = 2.0f;
            for (int i = 0; i < sparkRects.Length; i++)
                seq.Insert(sparksAt + i * 0.1f, sparkRects[i].DOScale(1f, 0.25f).SetEase(Ease.OutBack));

            float[] angles = { 8f, -6f, 4f, -2f, 0f };
            float t = sparksAt;
            foreach (float angle in angles)
            {
                seq.Insert(t, padRect.DOLocalRotate(new Vector3(0f, 0f, angle), 0.07f).SetEase(Ease.InOutSine));
                t += 0.07f;
            }

            // 3. задержка и затухание до чёрного
            seq.Insert(3.3f, blackCover.DOFade(1f, 0.7f).SetEase(Ease.InOutSine));

            return seq;
        }

        // ------------------------------------------------------------------------------------
        // Помощники
        // ------------------------------------------------------------------------------------

        RectTransform place(Sprite sprite, string name, float width, Vector2 pos)
        {
            float height = sprite != null ? width * sprite.rect.height / sprite.rect.width : width;
            Image img = image(logo, name, sprite, pos, new Vector2(width, height));
            return img.rectTransform;
        }

        static RectTransform rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        static Image image(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            RectTransform r = rect(name, parent, pos, size);
            Image img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        static void stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }
    }
}
