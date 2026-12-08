using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MasterSmith
{
    [DisallowMultipleComponent]
    public sealed class StationFocusFeedback : MonoBehaviour
    {
        [SerializeField, Range(1f, 1.6f)] private float brightness = 1.24f;
        [SerializeField, Tooltip("Opcional: posição do ícone no mundo. Por padrão, fica acima da arte à direita.")]
        private Transform promptAnchor;

        private static readonly int TintId = Shader.PropertyToID("_Color");
        private WorkstationBase station;
        private SpriteRenderer art;
        private RectTransform badge;
        private TextMeshProUGUI label;
        private MaterialPropertyBlock original, highlighted;
        private bool focused, usesMaterialTint;
        private Color originalColor;

        private void Start()
        {
            station = GetComponent<WorkstationBase>();
            Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void Subscribe()
        {
            if (station == null) return;
            station.FocusChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (station != null) station.FocusChanged -= Refresh;
            SetHighlight(false);
            if (badge != null) badge.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (art == null) art = station.StationRenderer;
            bool aimed = station.isActiveAndEnabled && station.Observers.Count > 0;
            SetHighlight(aimed);
            if (!aimed)
            {
                if (badge != null) badge.gameObject.SetActive(false);
                return;
            }

            // Usa Grab do próprio jogador: os dois lados do teclado têm bindings diferentes.
            var keys = station.Observers.Where(p => p != null && p.Input != null)
                .OrderBy(p => p.Input.playerIndex).Select(GrabLabel)
                .Where(s => !string.IsNullOrEmpty(s)).Distinct();
            string hint = string.Join(" / ", keys);
            if (hint.Length == 0)
            {
                if (badge != null) badge.gameObject.SetActive(false);
                return;
            }
            if (badge == null) CreateBadge();
            label.text = hint;
            badge.sizeDelta = new Vector2(Mathf.Max(27f, label.GetPreferredValues(hint).x + 12f), 24f);
            badge.gameObject.SetActive(true);
        }

        private static string GrabLabel(PlayerInteraction player)
        {
            var action = player.Input.currentActionMap?.FindAction("Grab");
            if (action == null || action.controls.Count == 0) return null;
            var control = action.controls[0];
            return string.IsNullOrEmpty(control.shortDisplayName) ? control.displayName : control.shortDisplayName;
        }

        private void SetHighlight(bool on)
        {
            if (focused == on || art == null) return;
            focused = on;
            if (on)
            {
                usesMaterialTint = art.sharedMaterial != null && art.sharedMaterial.HasProperty(TintId);
                if (usesMaterialTint)
                {
                    // Aumenta o brilho só deste renderer, preservando o material compartilhado.
                    original ??= new MaterialPropertyBlock();
                    highlighted ??= new MaterialPropertyBlock();
                    art.GetPropertyBlock(original);
                    art.GetPropertyBlock(highlighted);
                    var color = original.HasColor(TintId) ? original.GetColor(TintId) : art.sharedMaterial.GetColor(TintId);
                    highlighted.SetColor(TintId, new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a));
                    art.SetPropertyBlock(highlighted);
                }
                else
                {
                    originalColor = art.color;
                    art.color = Color.Lerp(originalColor, station.HighlightColor, .3f);
                }
            }
            else if (usesMaterialTint) art.SetPropertyBlock(original.isEmpty ? null : original);
            else art.color = originalColor;
        }

        private void CreateBadge()
        {
            var root = new GameObject("Tecla da estação", typeof(RectTransform), typeof(Canvas));
            badge = (RectTransform)root.transform;
            badge.localScale = Vector3.one * .023f;
            // Ao parentear, conserva o tamanho no mundo mesmo nas bancadas redimensionadas.
            badge.SetParent(promptAnchor != null ? promptAnchor : transform, true);
            if (promptAnchor != null) badge.localPosition = Vector3.zero;
            else if (art != null)
            {
                var bounds = art.bounds;
                badge.position = new Vector3(bounds.max.x - .12f, bounds.max.y + .34f, transform.position.z);
            }
            else badge.position = transform.position + Vector3.up;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            if (art != null) canvas.sortingLayerID = art.sortingLayerID;
            canvas.sortingOrder = 2400;
            var backing = root.AddComponent<Image>();
            backing.color = new Color32(43, 32, 30, 248);
            backing.raycastTarget = false;
            var text = new GameObject("Comando", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)text.transform;
            rect.SetParent(badge, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            label = text.GetComponent<TextMeshProUGUI>();
            label.fontSize = 18f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(255, 221, 167, 255);
            label.raycastTarget = false;
        }
    }
}
