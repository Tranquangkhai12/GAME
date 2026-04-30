using UnityEngine;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class RunePillarTrap : MonoBehaviour
{
    [Header("1. THỜI GIAN ĐÁNH")]
    public float attackInterval = 10f; 
    public float attackDuration = 1.5f; 

    [Header("2. HÌNH TĨNH & TIA CHỚP")]
    public SpriteRenderer pillarSpriteRenderer;
    public Sprite idleSprite;
    public Sprite[] attackFrames;
    public float frameRate = 0.08f; 

    [Header("4. CĂN CHỈNH CAO THẤP (Sửa lỗi Bay/Lún)")]
    [Tooltip("Sửa lỗi: Nếu nó bay lên quá cao, hãm số này xuống (VD: -1, -2). Nếu bị lún, tăng nó lên!")]
    public float canChinhChongBay = -1.5f; 

    private BoxCollider2D hazardCollider;
    private float timer;
    private Coroutine animCoroutine;
    private Vector3 originalPosition;

    void Start()
    {
        if (pillarSpriteRenderer == null) pillarSpriteRenderer = GetComponent<SpriteRenderer>();
        hazardCollider = GetComponent<BoxCollider2D>();
        
        if (hazardCollider != null) hazardCollider.enabled = false;
        if (pillarSpriteRenderer != null && idleSprite != null) pillarSpriteRenderer.sprite = idleSprite;

        originalPosition = transform.position;
        timer = attackInterval;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            StartCoroutine(AttackRoutine());
            timer = attackInterval;
        }
    }

    IEnumerator AttackRoutine()
    {
        originalPosition = transform.position;

        if (hazardCollider != null) hazardCollider.enabled = true;

        if (pillarSpriteRenderer != null && attackFrames != null && attackFrames.Length > 0)
        {
            animCoroutine = StartCoroutine(PlayBeamAnimation());
        }

        yield return new WaitForSeconds(attackDuration);

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        if (hazardCollider != null) hazardCollider.enabled = false;
        
        if (pillarSpriteRenderer != null && idleSprite != null)
        {
            pillarSpriteRenderer.sprite = idleSprite;
            transform.position = originalPosition;
        }
    }

    IEnumerator PlayBeamAnimation()
    {
        int index = 0;
        while (true)
        {
            Sprite currentFrame = attackFrames[index];
            pillarSpriteRenderer.sprite = currentFrame;

            if (idleSprite != null && currentFrame != null)
            {
                transform.position = originalPosition + new Vector3(0, canChinhChongBay, 0);
            }

            index = (index + 1) % attackFrames.Length;
            yield return new WaitForSeconds(frameRate);
        }
    }

#if UNITY_EDITOR
    [Header("TỰ ĐỘNG 100% TỪ A-Z (CHỈ DÙNG TRONG EDITOR)")]
    public Sprite mienHinhMauXanh;

    [ContextMenu("!!! BẤM VÀO ĐÂY ĐỂ TỰ ĐỘNG LÀM HẾT !!!")]
    public void AutoSetupEverything()
    {
        if (mienHinhMauXanh == null)
        {
            EditorUtility.DisplayDialog("Lỗi", "Kéo 1 ảnh tia xanh vào đây ròi mới bấm nút này!", "OK");
            return;
        }

        Transform oldChild = transform.Find("GreenPart");
        if (oldChild != null) DestroyImmediate(oldChild.gameObject);

        pillarSpriteRenderer = GetComponent<SpriteRenderer>();
        if (pillarSpriteRenderer != null) idleSprite = pillarSpriteRenderer.sprite;

        string path = AssetDatabase.GetAssetPath(mienHinhMauXanh);
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        
        int[] vipIndices = new int[] { 30, 29, 26, 22, 3, 0, 1 };
        System.Collections.Generic.List<Sprite> choosenSprites = new System.Collections.Generic.List<Sprite>();

        foreach (int idx in vipIndices)
        {
            string tail = "_" + idx;
            foreach (var obj in assets)
            {
                if (obj is Sprite s && s.name.EndsWith(tail))
                {
                    choosenSprites.Add(s);
                    break; 
                }
            }
        }
        attackFrames = choosenSprites.ToArray();

        HazardZone hz = GetComponent<HazardZone>();
        if (hz == null) hz = gameObject.AddComponent<HazardZone>();
        
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null) box = gameObject.AddComponent<BoxCollider2D>();
        
        box.isTrigger = true;
        box.size = new Vector2(1.5f, 4f); 

        SerializedObject so = new SerializedObject(hz);
        so.FindProperty("hazardType").enumValueIndex = 0; 
        so.FindProperty("damage").intValue = 100;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(this);
        EditorUtility.DisplayDialog("Dọn dẹp & Ép đồ 100% Xong!", "Đã nạp đạn cho trụ thành công!", "Tuyệt vời!");
    }
#endif
}
