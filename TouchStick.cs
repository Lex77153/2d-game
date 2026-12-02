using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Экранный стик движения (слева). Платформер ходит только по X, поэтому берём горизонталь.
///
/// Что исправлено (раньше левая сторона стика "иногда не реагировала", а движение было рваным):
///  1. НУЛЕВАЯ ТОЧКА. ScreenPointToLocalPointInRectangle считает от pivot прямоугольника, а у MoveStick pivot стоял в левом
///     нижнем углу. Нейтраль оказывалась в углу квадрата 360x360, а не под шариком: любое касание в квадрате читалось как
///     "вправо", а чтобы пойти влево, палец нужно было утянуть за левый край квадрата. Теперь нейтраль - там, где поставили палец.
///  2. ЗОНА КАСАНИЯ. Стик ловил касания только внутри маленького квадрата: палец, севший чуть мимо, игнорировался.
///     Теперь MoveStick - невидимая зона на всю левую половину экрана (нижние 3/4), а видимая подложка с шариком "плавает"
///     и появляется под пальцем; в покое она стоит на прежнем месте, чуть прозрачнее.
///  3. УСТОЙЧИВОСТЬ. Положение пальца опрашивается каждый кадр (а не только в событиях перетаскивания, которые приходят
///     после порога сдвига); мёртвая зона с гистерезисом (включается на 0.2, выключается на ~0.12) - дрожь пальца у порога
///     не превращается в "вкл-выкл-вкл"; небольшое сглаживание; если отпускание потерялось (палец ушёл за край экрана,
///     системный жест) - стик отпускается сам.
///
/// Публичные поля (knob, radius, deadZone) сохранены - запечённые в сцены стики продолжают работать.
/// </summary>
[DefaultExecutionOrder(-50)]
public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform knob;
    public float radius = 105f;     // максимальный сдвиг шарика в единицах Canvas
    public float deadZone = 0.2f;   // порог включения (доля радиуса), чтобы герой не дрейфовал

    const float ZoneWidth = 0.5f;    // зона касания: левая половина безопасной области экрана
    const float ZoneHeight = 0.75f;  // и нижние три четверти по высоте (сверху HUD)
    const float FullTilt = 0.75f;    // наклон, при котором скорость максимальна
    const float Response = 18f;      // сглаживание: от 0 до 1 примерно за 0.055 с
    const float IdleAlpha = 0.65f;   // прозрачность подложки в покое

    RectTransform zone;              // сам объект MoveStick: теперь невидимая зона касания
    RectTransform baseRt;            // видимая подложка (плавающая)
    Image baseImage;
    Image knobImage;
    Color baseColor = Color.white;
    Color knobColor = Color.white;
    Vector2 restPos;                 // где подложка стоит в покое (от левого нижнего угла зоны)
    Vector2 origin;                  // центр стика на время нажатия (от левого нижнего угла зоны)
    bool built;

    PointerEventData active;
    int activeId = int.MinValue;
    bool engaged;
    float smoothed;

    // Start, а не Awake: при создании стика кодом поле knob присваивается уже ПОСЛЕ AddComponent
    void Start() { Build(); }

    void Build()
    {
        if (built) return;
        built = true;
        zone = (RectTransform)transform;

        Vector2 size = zone.rect.size;
        if (size.x < 1f || size.y < 1f) size = new Vector2(360f, 360f);

        // центр исходной подложки в координатах родителя от его левого нижнего угла
        // (MoveStick привязан к левому нижнему углу: anchor = (0,0), pivot = (0,0), позиция = отступ)
        restPos = zone.anchoredPosition + (new Vector2(0.5f, 0.5f) - zone.pivot) * size;

        // 1) картинка подложки уезжает в дочерний объект; MoveStick остаётся невидимой, но "ловящей" касания зоной
        Image zoneImage = GetComponent<Image>();
        GameObject baseGo = new GameObject("StickBase", typeof(RectTransform));
        baseGo.layer = gameObject.layer;
        baseRt = (RectTransform)baseGo.transform;
        baseRt.SetParent(zone, false);
        baseRt.anchorMin = Vector2.zero;
        baseRt.anchorMax = Vector2.zero;
        baseRt.pivot = new Vector2(0.5f, 0.5f);
        baseRt.sizeDelta = size;
        baseRt.anchoredPosition = restPos;

        baseImage = baseGo.AddComponent<Image>();
        if (zoneImage != null)
        {
            baseImage.sprite = zoneImage.sprite;
            baseImage.color = zoneImage.color;
            baseImage.type = zoneImage.type;
            baseImage.preserveAspect = zoneImage.preserveAspect;
        }
        baseImage.raycastTarget = false;
        baseColor = baseImage.color;

        if (zoneImage == null) zoneImage = gameObject.AddComponent<Image>();
        zoneImage.sprite = null;
        zoneImage.color = new Color(1f, 1f, 1f, 0f);
        zoneImage.raycastTarget = true;

        // 2) зона: левая половина, нижние 3/4 родителя
        zone.anchorMin = new Vector2(0f, 0f);
        zone.anchorMax = new Vector2(ZoneWidth, ZoneHeight);
        zone.pivot = new Vector2(0.5f, 0.5f);
        zone.offsetMin = Vector2.zero;
        zone.offsetMax = Vector2.zero;

        // 3) шарик переезжает на плавающую подложку
        if (knob != null)
        {
            knob.SetParent(baseRt, false);
            knob.anchorMin = new Vector2(0.5f, 0.5f);
            knob.anchorMax = new Vector2(0.5f, 0.5f);
            knob.pivot = new Vector2(0.5f, 0.5f);
            knob.anchoredPosition = Vector2.zero;
            knobImage = knob.GetComponent<Image>();
            if (knobImage != null)
            {
                knobImage.raycastTarget = false;
                knobColor = knobImage.color;
            }
        }
        SetVisual(false);
    }

    // ------------------------------------------------------------------ события

    public void OnPointerDown(PointerEventData e)
    {
        if (active != null) return;                  // один палец уже ведёт стик, второй игнорируем
        Build();
        Vector2 p;
        if (!ToZone(e, out p)) return;

        active = e;
        activeId = e.pointerId;
        origin = p;                                  // нейтральная точка = куда поставили палец
        engaged = false;
        smoothed = 0f;
        baseRt.anchoredPosition = origin;
        SetVisual(true);
        Apply(p);
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId == activeId) active = e;     // берём самый свежий объект события
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId == activeId) Release();
    }

    void OnDisable() { Release(); }
    void OnApplicationFocus(bool focus) { if (!focus) Release(); }
    void OnApplicationPause(bool paused) { if (paused) Release(); }

    // ------------------------------------------------------------------ каждый кадр

    void Update()
    {
        if (active == null) return;

        if (GameFlow.IsPaused)                       // на паузе стик не должен "держаться"
        {
            Release();
            return;
        }

        // потерянное отпускание: палец ушёл за край экрана или его перехватил системный жест
        ExtendedPointerEventData ext = active as ExtendedPointerEventData;
        if (ext != null && ext.pointerType == UIPointerType.Touch && !TouchStillDown(ext.touchId))
        {
            Release();
            return;
        }

        Vector2 p;
        if (ToZone(active, out p)) Apply(p);
    }

    static bool TouchStillDown(int touchId)
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null) return true;             // тачскрина нет (мышь в редакторе) - проверять нечего
        for (int i = 0; i < screen.touches.Count; i++)
        {
            TouchControl t = screen.touches[i];
            if (t.isInProgress && t.touchId.ReadValue() == touchId) return true;
        }
        return false;
    }

    // экранная точка -> координаты зоны от её левого нижнего угла
    bool ToZone(PointerEventData e, out Vector2 p)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, e.position, e.pressEventCamera, out local))
        {
            p = Vector2.zero;
            return false;
        }
        p = local - zone.rect.min;
        return true;
    }

    void Apply(Vector2 p)
    {
        Vector2 d = p - origin;
        float len = d.magnitude;
        if (len > radius)
        {
            // плавающий стик: если палец ушёл дальше радиуса, подложка тянется за ним -
            // смена направления не требует проходить весь путь обратно
            origin += d / len * (len - radius);
            d = p - origin;
        }

        baseRt.anchoredPosition = origin;
        if (knob != null) knob.anchoredPosition = d;

        float enter = deadZone;
        float exit = Mathf.Min(0.12f, deadZone * 0.6f);   // гистерезис: выключается ниже, чем включается
        float v = d.x / radius;
        float ax = Mathf.Abs(v);

        if (engaged) { if (ax < exit) engaged = false; }
        else if (ax > enter) engaged = true;

        float target = 0f;
        if (engaged) target = Mathf.Sign(v) * Mathf.Clamp01((ax - exit) / (FullTilt - exit));

        smoothed = Mathf.MoveTowards(smoothed, target, Response * Time.unscaledDeltaTime);
        TouchInput.Move = new Vector2(smoothed, 0f);
    }

    void Release()
    {
        active = null;
        activeId = int.MinValue;
        engaged = false;
        smoothed = 0f;
        TouchInput.Move = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
        if (baseRt != null)
        {
            baseRt.anchoredPosition = restPos;
            SetVisual(false);
        }
    }

    void SetVisual(bool pressed)
    {
        float a = pressed ? 1f : IdleAlpha;
        if (baseImage != null)
        {
            Color c = baseColor;
            c.a = baseColor.a * a;
            baseImage.color = c;
        }
        if (knobImage != null)
        {
            Color c = knobColor;
            c.a = knobColor.a * a;
            knobImage.color = c;
        }
    }
}
