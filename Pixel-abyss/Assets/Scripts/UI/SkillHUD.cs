using UnityEngine;
using UnityEngine.UI;

public class SkillHUD : MonoBehaviour
{
    private SkillIconUI dashIcon;
    private SkillIconUI attackIcon;
    private SkillIconUI specialIcon;

    private PlayerController player;

    void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        SetupIcons();
    }

    void Update()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerController>();
            return;
        }

        dashIcon.UpdateCooldown(player.DashCooldownRemaining, player.DashCooldownMax);
        attackIcon.UpdateCooldown(player.AttackCooldownRemaining, player.AttackCooldownMax);
        specialIcon.UpdateCooldown(player.CastCooldownRemaining, player.CastCooldownMax);
    }

    private void SetupIcons()
    {
        // 3 Icons horizontal layout
        dashIcon = SkillIconUI.Create(transform, "DashIcon");
        attackIcon = SkillIconUI.Create(transform, "AttackIcon");
        specialIcon = SkillIconUI.Create(transform, "SpecialIcon");

        RectTransform dashRect = dashIcon.GetComponent<RectTransform>();
        RectTransform attackRect = attackIcon.GetComponent<RectTransform>();
        RectTransform specialRect = specialIcon.GetComponent<RectTransform>();

        float spacing = 100f;
        dashRect.anchoredPosition = new Vector2(0, 0);
        attackRect.anchoredPosition = new Vector2(spacing, 0);
        specialRect.anchoredPosition = new Vector2(spacing * 2, 0);

        dashIcon.Setup(UIAssetLoader.LoadSprite("skill_dash"), "Shift");
        attackIcon.Setup(UIAssetLoader.LoadSprite("skill_attack"), "J");
        specialIcon.Setup(UIAssetLoader.LoadSprite("skill_special"), "K");
    }

    public static SkillHUD CreateAttachedToCanvas(Transform canvasTransform)
    {
        GameObject go = new GameObject("SkillHUD");
        go.transform.SetParent(canvasTransform, false);
        
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 0);
        rect.anchorMax = new Vector2(0, 0);
        rect.pivot = new Vector2(0, 0);
        rect.anchoredPosition = new Vector2(50, 50);
        rect.sizeDelta = new Vector2(300, 100);

        return go.AddComponent<SkillHUD>();
    }
}
