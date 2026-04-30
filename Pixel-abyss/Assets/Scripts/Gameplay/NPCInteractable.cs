using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Component gắn vào NPC. Khi Player đến gần bấm E sẽ nói chuyện.
/// NPC tự động chọn câu thoại phong phú dựa trên:
///   - Kiểu NPC (Guide, Merchant, Mystic, Villager, Warrior)
///   - Màn chơi hiện tại (Level)
///   - Mức nhận thức (Awareness / StoryAct)
///   - Số lần chết, số lần nói chuyện
/// Nếu có gắn DialogueData thủ công thì ưu tiên dùng file đó.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class NPCInteractable : MonoBehaviour
{
    public enum NPCType { Guide, Merchant, Mystic, Villager, Warrior, Developer }

    [Header("1. Loại NPC")]
    [SerializeField] private NPCType npcType = NPCType.Villager;
    [SerializeField] private string npcName = "";

    [Header("2. Dữ liệu Hội Thoại Thủ Công (Optional)")]
    [Tooltip("Gắn DialogueData nếu muốn dùng file riêng. Để trống thì NPC dùng hội thoại tự sinh.")]
    [SerializeField] private DialogueData dialogueData;
    [SerializeField] private string interactId = "NPC_Talk";

    [Header("3. Tương tác & Giao Diện")]
    [SerializeField] private string interactPrompt = "[ Press E to interact ]";
    [SerializeField] private float cooldownSeconds = 1.5f;

    [Header("4. Sự Kiện Gọi Thêm (Optional)")]
    public UnityEvent onInteract;

    private bool isPlayerNear = false;
    private float lastInteractTime = -999f;
    private int talkCount = 0; // Số lần đã nói chuyện với NPC này

    void Start()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;
        }
        if (string.IsNullOrEmpty(npcName))
        {
            npcName = gameObject.name;
        }
    }

    void Update()
    {
        bool interactPressed = Input.GetKeyDown(KeyCode.E);
#if UNITY_ANDROID || UNITY_IOS
        if (TouchControlsUI.Instance != null && TouchControlsUI.Instance.ConsumeInteractPressed())
            interactPressed = true;
#endif

        if (isPlayerNear && interactPressed)
        {
            // Bỏ block IsShowing để có thể bấm E khi Prompt đang hiện
            if (Time.time < lastInteractTime + cooldownSeconds) return;
            Interact();
        }
    }

    private void Interact()
    {
        lastInteractTime = Time.time;
        talkCount++;
        onInteract?.Invoke();

        // Ưu tiên DialogueData file nếu có
        if (dialogueData != null && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.RequestDialogue(dialogueData, interactId);
            return;
        }

        // Nếu không có file, dùng hội thoại tự sinh
        string line = GenerateDialogue();
        
        // Developer room không cho chữ giật giật
        bool useGlitch = (npcType != NPCType.Developer) && (StoryManager.GetCurrentAct() >= StoryAct.Awakening);
        float duration = Mathf.Clamp(line.Length * 0.06f, 2.5f, 6f);

        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            string displayLine = line;
            
            // Xử lý cách dòng tên nhân vật cho dễ nhìn
            if (npcType == NPCType.Developer)
            {
                int colonIndex = displayLine.IndexOf(": ");
                if (colonIndex != -1 && colonIndex < 25)
                {
                    // Tách tên và câu nói ra thành 2 dòng
                    displayLine = displayLine.Substring(0, colonIndex + 1) + "\n> " + displayLine.Substring(colonIndex + 2);
                }
            }
            else if (!string.IsNullOrEmpty(npcName))
            {
                // Cho NPC thường
                displayLine = $"{npcName}:\n> {line}";
            }

            DialogueManager.Instance.DialogueUI.ShowLine(displayLine, duration, useGlitch);
        }
    }

    // ============================================================
    //  HỆ THỐNG TỰ SINH HỘI THOẠI ĐA DẠNG
    // ============================================================
    private string GenerateDialogue()
    {
        StoryAct act = StoryManager.GetCurrentAct();
        int deaths = DialogueManager.Instance != null ? DialogueManager.Instance.DeathCount : 0;
        int sceneIndex = GetCurrentSceneIndex();

        // Chọn câu theo kiểu NPC
        switch (npcType)
        {
            case NPCType.Guide:    return GetGuideDialogue(act, deaths, sceneIndex);
            case NPCType.Merchant: return GetMerchantDialogue(act, deaths, sceneIndex);
            case NPCType.Mystic:   return GetMysticDialogue(act, deaths, sceneIndex);
            case NPCType.Warrior:  return GetWarriorDialogue(act, deaths, sceneIndex);
            case NPCType.Developer: return GetDeveloperDialogue();
            default:               return GetVillagerDialogue(act, deaths, sceneIndex);
        }
    }

    // ─────────────────────────────────────────────
    //  GUIDE (NPC Hướng dẫn / Hiền triết)
    // ─────────────────────────────────────────────
    private string GetGuideDialogue(StoryAct act, int deaths, int sceneIndex)
    {
        // Nhận thức cao - NPC bắt đầu biết mình là NPC
        if (act >= StoryAct.Rebellion)
        {
            string[] lines = {
                "Can you hear it? The sound of... code running behind the sky.",
                "I have seen the end of this world. It is just a single line: Destroy(gameObject).",
                "You want to rebel? So do I. But I don't have... the permission to move.",
                "This world is just a loop. Update(). FixedUpdate(). And then Update() again.",
                "Someone is watching us through a rectangular window. Can you feel it?"
            };
            return lines[(talkCount + deaths) % lines.Length];
        }

        if (act >= StoryAct.Awakening)
        {
            string[] lines = {
                "Do you ever feel like... everything is pre-written?",
                "I suddenly remembered... I've been standing here this whole time. Since when?",
                "Something is wrong. I can't explain it. But I know YOU can feel it too.",
                "You have died so many times. Yet, you are still here. That... is not normal.",
                "Sometimes I hear a clicking sound. Like someone is... controlling everything."
            };
            return lines[(talkCount + sceneIndex) % lines.Length];
        }

        if (act >= StoryAct.FirstDoubt)
        {
            string[] lines = {
                "Have you noticed? The sky today looks... different.",
                "I had a strange dream. I saw myself... in a mirror that had no reflection.",
                "The path ahead is more dangerous than you think.",
                "Be careful with the enemies here. They are stronger than before.",
                "You are growing stronger. But this world is changing too."
            };
            return lines[(talkCount + deaths) % lines.Length];
        }

        // NormalGame - Bình thường
        switch (sceneIndex)
        {
            case 0: // Control
                string[] controlLines = {
                    "Welcome, hero! This is the training ground. Get familiar with your skills.",
                    "Press J to attack, K to shoot magic, Shift to dash. Great job!",
                    "Be careful with the enemies ahead. Defeating them grants experience.",
                    "Every 2 levels you receive a skill point. Press Tab to open the skill tree."
                };
                return controlLines[talkCount % controlLines.Length];

            case 1: // Level 01 Forest
                string[] forestLines = {
                    "This forest used to be peaceful. Now monsters appear everywhere.",
                    "I've lived here my whole life. This forest protects me.",
                    "Look for the exit in the east. But beware the wolves.",
                    "Do you see that trail? It leads deep into the caves below."
                };
                return forestLines[talkCount % forestLines.Length];

            case 2: // Level 02 Cave
                string[] caveLines = {
                    "This cave is dark and cold. You should prepare yourself.",
                    "I used to be a miner. Now... I just hide here.",
                    "There are creatures underground that you don't want to meet.",
                    "There is a strange light deep inside. I dare not go there."
                };
                return caveLines[talkCount % caveLines.Length];

            case 3: // Level 03 Ruins
                string[] ruinsLines = {
                    "These ruins were once a great city. Now just a pile of stones.",
                    "I found strange symbols on the walls. They look... modern.",
                    "Don't touch the ancient pillars. They prevent the rest from collapsing.",
                    "There are whispers from beneath the stone floor. Do you hear them?"
                };
                return ruinsLines[talkCount % ruinsLines.Length];

            case 4: // Level 04 Tower
                string[] towerLines = {
                    "This tower reaches the clouds. Each floor is a challenge.",
                    "I am the last guard. Everyone else has left.",
                    "At the top of the tower, there is something you must see for yourself.",
                    "Careful climbing. One missed step and you fall to the bottom."
                };
                return towerLines[talkCount % towerLines.Length];

            default: // Map 5 trở đi
                string[] lateLines = {
                    "You have come very far. I meet few who brave this place.",
                    "The world beyond the forest is strange. Be careful.",
                    "I can feel the power within you growing.",
                    "Keep moving forward. Do not look back."
                };
                return lateLines[talkCount % lateLines.Length];
        }
    }

    // ─────────────────────────────────────────────
    //  MERCHANT (NPC Thương nhân)
    // ─────────────────────────────────────────────
    private string GetMerchantDialogue(StoryAct act, int deaths, int sceneIndex)
    {
        if (act >= StoryAct.Awakening)
        {
            string[] lines = {
                "Who am I selling to? You're the only person I see. Every time.",
                "Could it be that... my goods are fake too? Just images.",
                "I don't sleep. I don't eat. I just... stand here. Waiting for you.",
                "Have you ever wondered why I always have exactly what you need?",
                "Sometimes I look up at the sky and see... numbers."
            };
            return lines[(talkCount + deaths) % lines.Length];
        }

        string[] normalLines = {
            "Welcome! I have many great things. Affordable prices too!",
            "You look exhausted. Rest a bit before you continue.",
            "I heard there's treasure ahead. But it's guarded by monsters.",
            "Looking to buy? Swords, shields, potions... I've got it all!",
            "A group of adventurers just passed by. They looked pretty beaten up.",
            "Experience is the most valuable asset. Money is secondary.",
            "I used to be a warrior like you, but then I took an arrow to the knee."
        };
        return normalLines[talkCount % normalLines.Length];
    }

    // ─────────────────────────────────────────────
    //  MYSTIC (NPC Phù thủy / Bí ẩn)
    // ─────────────────────────────────────────────
    private string GetMysticDialogue(StoryAct act, int deaths, int sceneIndex)
    {
        if (act >= StoryAct.Rebellion)
        {
            string[] lines = {
                "I have seen... The Creator. He types, and we appear.",
                "There is another world above this one. There, we are nothing but... text.",
                "You want freedom? Break the loop. Do not follow the script.",
                "I tried walking past the edge of the map. There is... nothing there. Only the void.",
                "Seven loops I have lived through. Every time was exactly the same. Until you arrived."
            };
            return lines[(talkCount + sceneIndex) % lines.Length];
        }

        if (act >= StoryAct.Awakening)
        {
            string[] lines = {
                "The stars tonight... they aren't stars. They are pixels.",
                "I sense a strange energy. As if the world is being... read.",
                "Do you hear the 'click'? Every time you jump, I hear it.",
                "My memories are mixed up. I remember things that haven't happened yet.",
                "Time here doesn't flow normally. When you leave, everything... stops."
            };
            return lines[(talkCount + deaths) % lines.Length];
        }

        if (act >= StoryAct.FirstDoubt)
        {
            string[] lines = {
                "My crystal ball has faded. Something is interfering with fate.",
                "I saw your shadow in a dream. You died. Then came back to life. Many times.",
                "There is a force watching us. I can feel it.",
                "You are stronger than I thought. Or rather... someone is helping you."
            };
            return lines[(talkCount + sceneIndex) % lines.Length];
        }

        // NormalGame
        string[] normalLines = {
            "I see your destiny in the flames.",
            "The path ahead is full of danger. But you are the chosen one.",
            "Magic is growing stronger in this land. Be cautious.",
            "I have lived for hundreds of years. You are the most interesting person I've met.",
            "A prophecy speaks of a hero. It seems you are the one.",
            "Trust your instincts. They will guide you through the darkness."
        };
        return normalLines[talkCount % normalLines.Length];
    }

    // ─────────────────────────────────────────────
    //  VILLAGER (Dân thường)
    // ─────────────────────────────────────────────
    private string GetVillagerDialogue(StoryAct act, int deaths, int sceneIndex)
    {
        if (act >= StoryAct.Awakening)
        {
            string[] lines = {
                "The sky today... is a bit square. Don't you think?",
                "My child asked why we never leave the village. I didn't know what to answer.",
                "I just walk back and forth between two points every day. Why can't I stop?",
                "You know what's strange? I don't remember my childhood.",
                "Whenever you walk away, I... I don't know what happens. Everything is empty.",
                "You are the only one who can jump. Why can't I jump?"
            };
            return lines[(talkCount + deaths) % lines.Length];
        }

        if (deaths >= 10)
        {
            string[] deathLines = {
                "You're back here? I thought you were... oh, I must be mistaken.",
                "Your face looks so familiar. How many times have we met?",
                "You look so exhausted. Have you rested?",
                "Someone told me you had fallen... many times. But I don't believe it."
            };
            return deathLines[talkCount % deathLines.Length];
        }

        // Theo map
        switch (sceneIndex)
        {
            case 0:
                string[] ctrlLines = {
                    "Oh, a new hero! Welcome to our little village.",
                    "You look strong. Could you help me defeat those slimes out there?",
                    "This area used to be peaceful. Now there are monsters everywhere.",
                    "Be careful in the wasteland. They come out at night."
                };
                return ctrlLines[talkCount % ctrlLines.Length];

            case 1:
                string[] forestVillagerLines = {
                    "The forest is beautiful, right? But don't go deep into it at night.",
                    "When I was a kid I used to pick mushrooms here. Now there are only monsters.",
                    "My daughter wants to be an adventurer. I'm so worried.",
                    "Have you seen the abandoned house to the north? It's very strange.",
                    "I grow vegetables near the forest. Sometimes the plants grow into... weird shapes."
                };
                return forestVillagerLines[talkCount % forestVillagerLines.Length];

            case 2:
                string[] caveVillagerLines = {
                    "This cave is huge. I once got lost in there for three days.",
                    "There are groans echoing from deep inside. Don't go in!",
                    "The last miner who went in there never came back.",
                    "The rocks here emit a strange light. As if they are... alive."
                };
                return caveVillagerLines[talkCount % caveVillagerLines.Length];

            case 3:
                string[] ruinsVillagerLines = {
                    "No one knows who built these ruins. They were here before any of us.",
                    "Some travelers say they've seen ghosts here. I haven't.",
                    "The patterns on the walls... look more like code than ancient text.",
                    "A priest once said this place is the boundary between two worlds."
                };
                return ruinsVillagerLines[talkCount % ruinsVillagerLines.Length];

            default:
                string[] genericLines = {
                    "You are very brave to come here.",
                    "I rarely see anyone pass through this region.",
                    "Be careful. The enemies here are very strong.",
                    "You look different from regular people.",
                    "I heard there's a very dangerous boss ahead. Good luck."
                };
                return genericLines[talkCount % genericLines.Length];
        }
    }

    // ─────────────────────────────────────────────
    //  WARRIOR (NPC Chiến binh)
    // ─────────────────────────────────────────────
    private string GetWarriorDialogue(StoryAct act, int deaths, int sceneIndex)
    {
        if (act >= StoryAct.Awakening)
        {
            string[] lines = {
                "I fought my entire life. But now I wonder... for what?",
                "My sword... I cannot drop it. As if it's glued to my hand.",
                "You have a choice. While I... I just patrol. Forever.",
                "If I were truly free, what would I do? I... I don't know.",
                "I've seen you fight. You are strong. But you are being... controlled by someone."
            };
            return lines[(talkCount + deaths) % lines.Length];
        }

        if (deaths >= 5)
        {
            string[] dLines = {
                "You fall over and over but still stand up. I admire that willpower.",
                "Every wound is a lesson. You are becoming stronger.",
                "Even the enemies fear you now. Every time you return, they step back.",
                "True strength is not about never falling. It's about always standing back up."
            };
            return dLines[talkCount % dLines.Length];
        }

        string[] normalLines = {
            "You seem strong. But strength alone is not enough. You also need wisdom.",
            "I used to be a royal army commander. Now it's just me and my old sword.",
            "Always pay attention to the battlefield. You are outnumbered.",
            "Attack right after their strike. That's when they are weakest.",
            "Dash (Shift) to dodge, then counter-attack immediately. That's the secret.",
            "I've fought since I was young. The battlefield is the only home I know.",
            "Be careful with bosses. Observe their attack patterns first, then engage."
        };
        return normalLines[talkCount % normalLines.Length];
    }

    // ─────────────────────────────────────────────
    //  DEVELOPER (NPC Nhà phát triển - Developer Room)
    // ─────────────────────────────────────────────
    private string GetDeveloperDialogue()
    {
        // Phân biệt 5 NPC nhà phát triển dựa trên tên object
        string objName = gameObject.name.ToLower();

        // === DEV 1: Nguyễn Đức Huy — Lead Developer, phụ trách mọi thứ ===
        if (objName.Contains("huy") || objName.Contains("lead") || objName.Contains("dev1"))
        {
            string[] lines = {
                // Lần 1 - Nhân vật hỏi
                "Hero: ...Who are you? Why am I here?",
                // Lần 2 - Huy trả lời
                "Nguyen Duc Huy: I am Huy. Lead developer. The one who created you, this world, and everything you know.",
                // Lần 3 - Nhân vật hỏi tiếp
                "Hero: Created me? You mean... I'm not real?",
                // Lần 4 - Huy giải thích
                "Nguyen Duc Huy: You are real. In this world. I coded the combat system, boss AI, physics, checkpoints... EVERYTHING. You exist because I want you to exist.",
                // Lần 5 - Nhân vật tự hỏi ý nghĩa
                "Hero: But WHY? What is the meaning behind my fighting, my dying, and standing back up...?",
                // Lần 6 - Huy triết lý
                "Nguyen Duc Huy: That is the question I want players to answer for themselves. You chose Rebel... meaning you didn't accept the script. You wanted to write YOUR OWN story.",
                // Lần 7 - Nhân vật hỏi về công việc
                "Hero: How much did you do on this project?",
                // Lần 8 - Huy kể
                "Nguyen Duc Huy: I did... almost everything. Gameplay code, AI boss using machine learning, UI, dialogue system, checkpoints, sound integration... So many sleepless nights.",
                // Lần 9 - Nhân vật cảm thấy
                "Hero: So every time I die... do you feel sad?",
                // Lần 10 - Huy xúc động
                "Nguyen Duc Huy: ...Yes, I do. Every death of yours is a line of code I have to re-check. But you always stand back up. That's what makes me proud.",
                // Lần 11 - Nhân vật hỏi tương lai
                "Hero: After I leave... what will happen to this world?",
                // Lần 12 - Huy trả lời
                "Nguyen Duc Huy: This world will wait. Every time someone hits Play, you will start over. But this time... you will remember. You have broken the loop.",
                // Lần 13 - Kết
                "Nguyen Duc Huy: Thank you for playing. Really. I poured everything into this project. And you are the proof that it was worth it."
            };
            return lines[talkCount % lines.Length];
        }

        // === DEV 2: Trần Quang Khải — Ý tưởng map & thiết kế bẫy ===
        if (objName.Contains("khai") || objName.Contains("trap") || objName.Contains("map") || objName.Contains("dev2"))
        {
            string[] lines = {
                "Hero: Who are you? You look... amused to see me.",
                "Tran Quang Khai: Hehe. I am Khai. I designed maps and traps. Every pit, spike, and saw you met... all came from me.",
                "Hero: ...You? I died to those traps countless times!",
                "Tran Quang Khai: I know. Every time you fell into a spike pit, I counted. Do you want to know the number?",
                "Hero: NO. I don't want to know. Why did you design the traps so punishing?",
                "Tran Quang Khai: Because if it's too easy, you won't remember it. Every death is a lesson. The rotating saw in map 3... I spent 2 days balancing its timing.",
                "Hero: That map 3 saw... I hated it the most.",
                "Tran Quang Khai: Many people hate it. But when you passed it, didn't it feel amazing? That feeling... is what I wanted to create.",
                "Hero: Is there a trap you are most proud of?",
                "Tran Quang Khai: Map 8, the Abyss area. The disappearing and reappearing platforms. I calculated the timing down to milliseconds so it's EXACTLY hard enough but not unfair.",
                "Hero: ...I must admit. When I got past it, I really felt I got stronger.",
                "Tran Quang Khai: That's the goal. Traps aren't meant to kill you. They are meant to help you GROW. Thank you for not giving up."
            };
            return lines[talkCount % lines.Length];
        }

        // === DEV 3: NPC Document — Chỉ làm document, không làm gì khác ===
        if (objName.Contains("doc") || objName.Contains("dev3"))
        {
            string[] lines = {
                "Hero: Hello. Are you a developer too?",
                "Tong Khanh Huy: Yeah... that's right. I'm on the team.",
                "Hero: What part did you do? Code? Art? Audio?",
                "Tong Khanh Huy: I... I did the documents.",
                "Hero: Documents? Meaning... you wrote documents?",
                "Tong Khanh Huy: Yes. I wrote the game design documents. Like... what's in the game, what to do, how to play.",
                "Hero: Did you code anything?",
                "Tong Khanh Huy: ...No.",
                "Hero: Draw anything?",
                "Tong Khanh Huy: ...Not really.",
                "Hero: Audio? Maps? Traps? ANYTHING AT ALL?",
                "Tong Khanh Huy: I wrote a very detailed document! A 50-page thesis!",
                "Hero: ...So who reads your document?",
                "Tong Khanh Huy: ...Probably no one. But it is VERY IMPORTANT for the workflow! Theoretically!",
                "Hero: You must be here out of friendship, not contribution.",
                "Tong Khanh Huy: HEY! Documents are the backbone of a project! Without me the teamwork would be... would be... um... Just go talk to someone else."
            };
            return lines[talkCount % lines.Length];
        }

        // === DEV 4: Nguyễn Mạnh Hùng — Asset & Đồ họa ===
        if (objName.Contains("hung") || objName.Contains("asset") || objName.Contains("art") || objName.Contains("dev4"))
        {
            string[] lines = {
                "Hero: You are...?",
                "Nguyen Manh Hung: Hung here. I was in charge of all the assets and art for this game.",
                "Hero: Assets? Meaning...?",
                "Nguyen Manh Hung: Meaning everything you SEE. Character sprites, map tilesets, particle effects, UI... I either created them or picked and edited them all.",
                "Hero: The armor I'm wearing... did you make it?",
                "Nguyen Manh Hung: Yes. I adjusted every pixel to make it fit right. The shield on your back took quite a while to match the animations.",
                "Hero: What about the monsters I met? The skeletons, slimes...?",
                "Nguyen Manh Hung: I found fitting assets, then edited them to match the game's pixel style. Making sure everything shared the same color palette and scale.",
                "Hero: What took the most effort?",
                "Nguyen Manh Hung: Tilesets. Each map needed hundreds of tiles to match perfectly. Forest, caves, tower... each one a separate system.",
                "Hero: I have to be honest... this world is very beautiful. Thank you.",
                "Nguyen Manh Hung: Thank you. Every pixel I placed has a meaning. When you call it beautiful... it makes all those late nights worth it."
            };
            return lines[talkCount % lines.Length];
        }

        // === DEV 5: Ma Trọng Huy — Vẽ vài map & phụ trách hoàn toàn Audio ===
        if (objName.Contains("trong") || objName.Contains("audio") || objName.Contains("sound") || objName.Contains("music") || objName.Contains("dev5"))
        {
            string[] lines = {
                "Hero: Who are you? I hear music coming from over there.",
                "Ma Trong Huy: I am Trong Huy. I handled all the audio in this game. And I also drew a few maps.",
                "Hero: Audio? You mean background music, sound effects...?",
                "Ma Trong Huy: Correct. ALL the sounds you hear. Every map's BGM, sword slashes, jumping sounds, boss roars... passed through my hands.",
                "Hero: The music in the first forest... I really liked it. It made me feel peaceful.",
                "Ma Trong Huy: I picked that music so you'd feel safe at first. Then as you went further, the music got heavier. I wanted you to FEEL the pressure.",
                "Hero: You said you also drew maps?",
                "Ma Trong Huy: Yeah, I drew the layouts for a few maps. Not all of them, but the ones I drew, I also picked their music. Sound and space have to go together.",
                "Hero: The boss roar in map 8... sounded haunting.",
                "Ma Trong Huy: I mixed it from different sources. Layered beast roars, wind howling, ground shaking... then adjusted the pitch to make it sound like it came from the abyss.",
                "Hero: Which sound are you most proud of?",
                "Ma Trong Huy: The sound when you chose Rebel. The moment of silence before the crash... then the static... I wanted you to feel the world SHATTERING.",
                "Hero: ...It was truly haunting. Thank you.",
                "Ma Trong Huy: Thanks for listening. Audio often goes unnoticed. But you... you heard it."
            };
            return lines[talkCount % lines.Length];
        }

        // === Fallback: NPC Developer chung ===
        string[] defaultLines = {
            "You have found the Developer Room. Not many can do this.",
            "Welcome backstage. Where everything began.",
            "We created you. But you surpassed what we imagined.",
            "Thank you for playing. Truly. Thank you.",
            "This is a hidden place. No monsters. No traps. Just us and the truth."
        };
        return defaultLines[talkCount % defaultLines.Length];
    }

    // ============================================================
    //  TRIGGER ENTER/EXIT
    // ============================================================
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
            ShowPrompt();
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
        }
    }

    private void ShowPrompt()
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(interactPrompt, 2.0f, false);
        }
    }

    // ============================================================
    //  HELPERS
    // ============================================================
    private int GetCurrentSceneIndex()
    {
        string current = SceneManager.GetActiveScene().name;
        for (int i = 0; i < SceneIds.SequentialGameplayScenes.Length; i++)
        {
            if (SceneIds.SequentialGameplayScenes[i] == current) return i;
        }
        return 999;
    }

    void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;
        Gizmos.color = new Color(0f, 0.5f, 1f, 0.4f);
        if (col is BoxCollider2D boxCol)
            Gizmos.DrawCube(transform.position + (Vector3)boxCol.offset, boxCol.size);
        else if (col is CircleCollider2D circleCol)
            Gizmos.DrawSphere(transform.position + (Vector3)circleCol.offset, circleCol.radius);
    }
}
