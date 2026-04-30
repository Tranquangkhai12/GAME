using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SkillIconUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Image cooldownOverlay;
    [SerializeField] private TextMeshProUGUI cooldownText;
    [SerializeField] private TextMeshProUGUI keyHintText;

    private float cooldownMax;
    private float currentCooldown;

    public void Setup(Sprite icon, string keyHint)
    {
        if (iconImage != null) iconImage.sprite = icon;
        if (keyHintText != null) keyHintText.text = keyHint;
        if (cooldownOverlay != null)
        {
            cooldownOverlay.type = Image.Type.Filled;
            cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
            cooldownOverlay.fillAmount = 0;
        }
        if (cooldownText != null) cooldownText.text = "";
    }

    public void UpdateCooldown(float remaining, float max)
    {
        if (max <= 0) return;
        
        float fill = remaining / max;
        if (cooldownOverlay != null) cooldownOverlay.fillAmount = fill;
        
        if (cooldownText != null)
        {
            if (remaining > 0)
            {
                cooldownText.text = remaining.ToString("F1") + "s";
            }
            else
            {
                cooldownText.text = "";
            }
        }
    }

    public static SkillIconUI Create(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(80, 80);

        // Icon Image
        GameObject iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(go.transform, false);
        Image iconImg = iconGo.AddComponent<Image>();
        RectTransform iconRect = iconGo.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        // Cooldown Overlay (Darkened)
        GameObject overlayGo = new GameObject("CooldownOverlay");
        overlayGo.transform.SetParent(go.transform, false);
        Image overlayImg = overlayGo.AddComponent<Image>();
        overlayImg.color = new Color(0, 0, 0, 0.7f);
        RectTransform overlayRect = overlayGo.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        // Cooldown Text
        GameObject textGo = new GameObject("CooldownText");
        textGo.transform.SetParent(go.transform, false);
        TextMeshProUGUI cdText = textGo.AddComponent<TextMeshProUGUI>();
        cdText.alignment = TextAlignmentOptions.Center;
        cdText.fontSize = 20;
        cdText.color = Color.white;
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        // Key Hint Text (Corner)
        GameObject keyGo = new GameObject("KeyHint");
        keyGo.transform.SetParent(go.transform, false);
        TextMeshProUGUI kText = keyGo.AddComponent<TextMeshProUGUI>();
        kText.alignment = TextAlignmentOptions.BottomRight;
        kText.fontSize = 16;
        kText.color = Color.yellow;
        RectTransform keyRect = keyGo.GetComponent<RectTransform>();
        keyRect.anchorMin = new Vector2(0.5f, 0);
        keyRect.anchorMax = Vector2.one;
        keyRect.offsetMin = new Vector2(0, 5);
        keyRect.offsetMax = new Vector2(-5, 0);

        SkillIconUI script = go.AddComponent<SkillIconUI>();
        script.iconImage = iconImg;
        script.cooldownOverlay = overlayImg;
        script.cooldownText = cdText;
        script.keyHintText = kText;

        return script;
    }
}
