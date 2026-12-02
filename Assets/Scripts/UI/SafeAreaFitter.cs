using UnityEngine;

namespace UI
{
    /// <summary>
    /// Растягивает RectTransform на безопасную зону экрана: интерфейс не уходит под вырез камеры и системные полосы.
    /// Вешается на дочерний объект канваса, растянутого на весь экран.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect _applied;
        private Vector2Int _screen;

        /// <summary>Создаёт под канвасом растянутую на безопасную зону область для элементов интерфейса.</summary>
        public static RectTransform CreateArea(Transform canvas)
        {
            var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            go.transform.SetParent(canvas, false);
            var rect = (RectTransform)go.transform;
            go.GetComponent<SafeAreaFitter>().Apply();
            return rect;
        }

        /// <summary>
        /// Опускает прижатую к верху панель канваса ниже выреза камеры. Фон остаётся на весь экран,
        /// поэтому сдвигаем только саму панель: верхний элемент канваса, в котором лежит element.
        /// </summary>
        public static void KeepBelowNotch(RectTransform element)
        {
            if (element == null) return;
            var canvas = element.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;

            var panel = element;
            while (panel.parent != null && panel.parent != canvas.transform) panel = (RectTransform)panel.parent;
            if (panel.parent != canvas.transform || panel.anchorMin.y < 1f) return;

            float inset = Screen.height - Screen.safeArea.yMax;
            if (inset <= 0f || canvas.scaleFactor <= 0f) return;
            panel.anchoredPosition -= new Vector2(0f, inset / canvas.scaleFactor);
        }

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != _applied || Screen.width != _screen.x || Screen.height != _screen.y) Apply();
        }

        private void Apply()
        {
            var safe = Screen.safeArea;
            _applied = safe;
            _screen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
