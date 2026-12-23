using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SlotMachine.Editor
{
    /// <summary>
    /// One-click Unity 6 Editor tool that configures sprites, creates SymbolData assets,
    /// builds the full 2D Slot Machine UI hierarchy, and wires all Inspector references.
    /// Menu: Slot Machine -> Build Complete Scene & Assets
    /// </summary>
    public static class SlotMachineSceneBuilder
    {
        private const string SymbolsOutputFolder = "Assets/Prefabs/Symbols";

        [MenuItem("Slot Machine/Build Complete Scene & Assets")]
        public static void BuildCompleteProject()
        {
            // 1. Ensure all images in Assets/Sprites and Assets/UI are imported as 2D Sprites
            ConfigureSpritesInFolder("Assets/Sprites");
            ConfigureSpritesInFolder("Assets/UI");
            AssetDatabase.Refresh();

            // 2. Create SymbolData ScriptableObject assets
            SymbolData[] symbolPool = CreateSymbolDataAssets();

            // 3. Build active scene UI & managers
            BuildSceneHierarchy(symbolPool);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Slot Machine Builder",
                "Complete 2D Slot Machine scene and SymbolData assets have been built and wired!\n\nPress Play to test the game.",
                "Awesome!"
            );
        }

        private static void ConfigureSpritesInFolder(string folderPath)
        {
            if (!AssetDatabase.IsValidFolder(folderPath)) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.SaveAndReimport();
                }
            }
        }

        private static SymbolData[] CreateSymbolDataAssets()
        {
            if (!AssetDatabase.IsValidFolder(SymbolsOutputFolder))
            {
                Directory.CreateDirectory(SymbolsOutputFolder);
                AssetDatabase.Refresh();
            }

            var configs = new (string fileName, string displayName, string spritePath, int multiplier, float weight, bool isWild)[]
            {
                ("Symbol_Cherry", "Cherry", "Assets/Sprites/symbol_cherry.jpg", 2, 40f, false),
                ("Symbol_Bell",   "Bell",   "Assets/Sprites/symbol_bell.jpg",   5, 30f, false),
                ("Symbol_BAR",    "BAR",    "Assets/Sprites/symbol_bar.jpg",   10, 20f, false),
                ("Symbol_Seven",  "Seven",  "Assets/Sprites/symbol_seven.jpg", 25, 10f, true),
            };

            List<SymbolData> pool = new List<SymbolData>();

            foreach (var cfg in configs)
            {
                string assetPath = $"{SymbolsOutputFolder}/{cfg.fileName}.asset";
                SymbolData asset = AssetDatabase.LoadAssetAtPath<SymbolData>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<SymbolData>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }

                asset.symbolName = cfg.displayName;
                asset.symbolSprite = AssetDatabase.LoadAssetAtPath<Sprite>(cfg.spritePath);
                asset.payoutMultiplier = cfg.multiplier;
                asset.spawnWeight = cfg.weight;
                asset.isWild = cfg.isWild;

                EditorUtility.SetDirty(asset);
                pool.Add(asset);
            }

            return pool.ToArray();
        }

        private static void BuildSceneHierarchy(SymbolData[] symbolPool)
        {
            // Ensure Main Camera exists
            if (Camera.main == null)
            {
                GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camObj.tag = "MainCamera";
                Camera cam = camObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.06f, 0.16f);
                cam.orthographic = true;
            }

            // Ensure EventSystem exists with InputSystemUIInputModule (Project uses activeInputHandler: 1)
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
            else if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacy = eventSystem.GetComponent<StandaloneInputModule>();
                if (legacy != null) Object.DestroyImmediate(legacy);
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            // Remove old generated or partial placeholder objects if re-running
            DestroyIfExists("SlotCanvas");
            DestroyIfExists("Canvas");
            DestroyIfExists("GameManager");
            DestroyIfExists("UIManager");

            // Create Canvas
            GameObject canvasObj = new GameObject("SlotCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Background
            Image bgImg = CreateUIImage("Background", canvasObj.transform, "Assets/UI/bg_purple_dots.jpg");
            StretchFull(bgImg.rectTransform);

            // Cabinet Frame
            Image cabinetImg = CreateUIImage("Cabinet", canvasObj.transform, "Assets/UI/slot_cabinet_frame.jpg");
            SetRect(cabinetImg.rectTransform, new Vector2(0f, 40f), new Vector2(900f, 760f));

            // 3 Reels
            ReelController[] reels = new ReelController[3];
            float[] reelXPositions = { -210f, 0f, 210f };
            for (int i = 0; i < 3; i++)
            {
                GameObject reelObj = new GameObject($"Reel_{i + 1}", typeof(RectTransform), typeof(ReelController));
                reelObj.transform.SetParent(cabinetImg.transform, false);
                SetRect(reelObj.GetComponent<RectTransform>(), new Vector2(reelXPositions[i], -35f), new Vector2(170f, 240f));

                Image highlightImg = CreateUIImage("HighlightBorder", reelObj.transform, null);
                StretchFull(highlightImg.rectTransform);
                highlightImg.color = new Color(1f, 0.84f, 0f, 0.5f);
                highlightImg.gameObject.SetActive(false);

                Image symbolImg = CreateUIImage("SymbolImage", reelObj.transform, null);
                SetRect(symbolImg.rectTransform, Vector2.zero, new Vector2(140f, 140f));
                symbolImg.preserveAspect = true;

                ReelController reelCtrl = reelObj.GetComponent<ReelController>();
                SerializedObject reelSO = new SerializedObject(reelCtrl);
                reelSO.FindProperty("symbolImage").objectReferenceValue = symbolImg;
                reelSO.FindProperty("highlightImage").objectReferenceValue = highlightImg;
                reelSO.ApplyModifiedPropertiesWithoutUndo();

                reels[i] = reelCtrl;
            }

            // HUD Texts
            TextMeshProUGUI balanceText = CreateTMPText("BalanceText", canvasObj.transform, "Balance: 1000", new Vector2(-620f, 450f), new Vector2(360f, 70f), 36);
            TextMeshProUGUI betText     = CreateTMPText("BetText",     canvasObj.transform, "Bet: 50",       new Vector2(0f, -380f),    new Vector2(260f, 70f), 36);
            TextMeshProUGUI lastWinText = CreateTMPText("LastWinText", canvasObj.transform, "Win: 0",        new Vector2(620f, 450f),   new Vector2(360f, 70f), 36);
            TextMeshProUGUI statusText  = CreateTMPText("StatusText",  canvasObj.transform, "Press SPIN to play!", new Vector2(0f, 450f), new Vector2(650f, 70f), 32);

            // Buttons
            Button spinBtn     = CreateUIButton("SpinButton",        canvasObj.transform, "SPIN",     new Vector2(0f, -475f),    new Vector2(260f, 80f), new Color(0.18f, 0.72f, 0.32f));
            Button incBetBtn   = CreateUIButton("IncreaseBetButton", canvasObj.transform, "+",        new Vector2(180f, -380f),  new Vector2(70f, 70f),  new Color(0.25f, 0.35f, 0.75f));
            Button decBetBtn   = CreateUIButton("DecreaseBetButton", canvasObj.transform, "-",        new Vector2(-180f, -380f), new Vector2(70f, 70f),  new Color(0.25f, 0.35f, 0.75f));
            Button paytableBtn = CreateUIButton("PaytableButton",    canvasObj.transform, "PAYTABLE", new Vector2(-620f, -450f), new Vector2(240f, 70f), new Color(0.75f, 0.55f, 0.15f));

            // Paytable Panel
            Image paytablePanelImg = CreateUIImage("PaytablePanel", canvasObj.transform, "Assets/UI/panel_blue_frame.jpg");
            SetRect(paytablePanelImg.rectTransform, Vector2.zero, new Vector2(750f, 520f));
            CreateTMPText(
                "PaytableContent",
                paytablePanelImg.transform,
                "PAYTABLE (3-of-a-Kind)\n\n" +
                "Seven (WILD): 25x Bet\n" +
                "BAR: 10x Bet\n" +
                "Bell: 5x Bet\n" +
                "Cherry: 2x Bet\n\n" +
                "Note: Seven substitutes for any symbol!",
                Vector2.zero,
                new Vector2(650f, 380f),
                32
            );
            Button closePaytableBtn = CreateUIButton("ClosePaytableButton", paytablePanelImg.transform, "X", new Vector2(325f, 210f), new Vector2(60f, 60f), new Color(0.8f, 0.2f, 0.2f));
            paytablePanelImg.gameObject.SetActive(false);

            // Managers
            GameObject uiManagerObj = new GameObject("UIManager", typeof(UIManager));
            UIManager uiManager = uiManagerObj.GetComponent<UIManager>();

            GameObject gameManagerObj = new GameObject("GameManager", typeof(SlotGameManager));
            SlotGameManager gameManager = gameManagerObj.GetComponent<SlotGameManager>();

            // Wire UIManager
            SerializedObject uiSO = new SerializedObject(uiManager);
            uiSO.FindProperty("gameManager").objectReferenceValue = gameManager;
            uiSO.FindProperty("balanceText").objectReferenceValue = balanceText;
            uiSO.FindProperty("betText").objectReferenceValue = betText;
            uiSO.FindProperty("lastWinText").objectReferenceValue = lastWinText;
            uiSO.FindProperty("statusText").objectReferenceValue = statusText;
            uiSO.FindProperty("spinButton").objectReferenceValue = spinBtn;
            uiSO.FindProperty("increaseBetButton").objectReferenceValue = incBetBtn;
            uiSO.FindProperty("decreaseBetButton").objectReferenceValue = decBetBtn;
            uiSO.FindProperty("paytableToggleButton").objectReferenceValue = paytableBtn;
            uiSO.FindProperty("paytableCloseButton").objectReferenceValue = closePaytableBtn;
            uiSO.FindProperty("paytablePanel").objectReferenceValue = paytablePanelImg.gameObject;
            uiSO.ApplyModifiedPropertiesWithoutUndo();

            // Wire SlotGameManager
            SerializedObject gmSO = new SerializedObject(gameManager);
            SerializedProperty reelsProp = gmSO.FindProperty("reels");
            reelsProp.arraySize = reels.Length;
            for (int i = 0; i < reels.Length; i++)
            {
                reelsProp.GetArrayElementAtIndex(i).objectReferenceValue = reels[i];
            }

            SerializedProperty poolProp = gmSO.FindProperty("symbolPool");
            poolProp.arraySize = symbolPool.Length;
            for (int i = 0; i < symbolPool.Length; i++)
            {
                poolProp.GetArrayElementAtIndex(i).objectReferenceValue = symbolPool[i];
            }

            gmSO.FindProperty("uiManager").objectReferenceValue = uiManager;
            gmSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DestroyIfExists(string objectName)
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }
        }

        private static Image CreateUIImage(string name, Transform parent, string spritePath)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image img = obj.GetComponent<Image>();
            if (!string.IsNullOrEmpty(spritePath))
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (s != null) img.sprite = s;
            }
            return img;
        }

        private static TextMeshProUGUI CreateTMPText(string name, Transform parent, string text, Vector2 pos, Vector2 size, float fontSize)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            SetRect(obj.GetComponent<RectTransform>(), pos, size);

            TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return tmp;
        }

        private static Button CreateUIButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bgColor)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            SetRect(obj.GetComponent<RectTransform>(), pos, size);

            Image img = obj.GetComponent<Image>();
            img.color = bgColor;

            CreateTMPText("Label", obj.transform, label, Vector2.zero, size, 28);
            return obj.GetComponent<Button>();
        }

        private static void SetRect(RectTransform rect, Vector2 anchoredPos, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
