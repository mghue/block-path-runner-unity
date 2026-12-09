using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockPathRunner
{
    public class BuildGameManager : MonoBehaviour
    {
        private const float GridBottom = -2f;
        private const int BuildLength = 13;
        private const int BuildHeight = 5;

        private readonly Dictionary<Vector2Int, PlacedBlock> _blocks = new Dictionary<Vector2Int, PlacedBlock>();
        private readonly Dictionary<BlockType, int> _inventory = new Dictionary<BlockType, int>();
        private readonly Dictionary<BlockType, Text> _inventoryLabels = new Dictionary<BlockType, Text>();
        private readonly Dictionary<BlockType, Outline> _selectionOutlines = new Dictionary<BlockType, Outline>();
        private readonly Dictionary<BlockType, TraySlot> _worldTraySlots = new Dictionary<BlockType, TraySlot>();
        private readonly List<SpriteRenderer> _gridTiles = new List<SpriteRenderer>();

        private RunnerPlayer _player;
        private Transform _blockRoot;
        private Transform _gridRoot;
        private Transform _cloudRoot;
        private Transform _worldTrayRoot;
        private Text _statusText;
        private Text _hintText;
        private Text _bannerText;
        private Text _controlsText;
        private Button _runButton;
        private Button _resetButton;
        private BlockType _selectedType = BlockType.Normal;
        private BlockType _dragType = BlockType.Normal;
        private float _buildStartX = 2f;
        private float _checkpointX = 15f;
        private int _stageIndex = 1;
        private bool _buildMode = true;
        private bool _draggingBlock;
        private GameObject _checkpoint;
        private SpriteRenderer _dragPreview;

        private void Start()
        {
            Physics2D.gravity = new Vector2(0f, -20f);
            CreateWorld();
            CreateUi();
            StartStage(1, true);
        }

        private void Update()
        {
            AnimateWorld();
            UpdateWorldTrayPosition();
            HandleHotkeys();
            HandleBlockDrag();

            if (_buildMode)
            {
                HandlePlacementInput();
                return;
            }

            if (_player.transform.position.x >= _checkpointX)
            {
                StartStage(_stageIndex + 1, false);
            }
            else if (_player.FellOut)
            {
                FailStage();
            }
        }

        private void CreateWorld()
        {
            _blockRoot = new GameObject("Placed Blocks").transform;
            _gridRoot = new GameObject("Build Grid").transform;
            _cloudRoot = new GameObject("Moving Background").transform;
            _worldTrayRoot = new GameObject("Pointer Block Tray").transform;

            var cameraObject = new GameObject("Main Camera");
            Camera.main?.gameObject.SetActive(false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.62f, 0.80f, 0.94f);
            camera.orthographic = true;
            camera.orthographicSize = 5.2f;

            var playerObject = new GameObject("Runner");
            playerObject.transform.position = new Vector3(0f, -0.85f, 0f);
            playerObject.AddComponent<Rigidbody2D>();
            playerObject.AddComponent<BoxCollider2D>();
            _player = playerObject.AddComponent<RunnerPlayer>();

            var follow = cameraObject.AddComponent<CameraFollow>();
            follow.target = playerObject.transform;
            cameraObject.transform.position = playerObject.transform.position + follow.offset;

            CreateStarterGround();
            CreateBackground();
            CreateCheckpoint();
            CreateWorldBlockTray();
        }

        private void CreateStarterGround()
        {
            for (int i = -5; i < 3; i++)
            {
                CreateBlock(new Vector2Int(i, -2), BaseShape.Flat, BlockEffect.None);
            }
        }

        private void CreateCheckpoint()
        {
            _checkpoint = new GameObject("Checkpoint");
            _checkpoint.transform.localScale = new Vector3(0.35f, 3f, 1f);
            var renderer = _checkpoint.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.Pixel;
            renderer.color = new Color(0.18f, 0.76f, 0.32f, 0.8f);
            renderer.sortingOrder = 1;
        }

        private void CreateBackground()
        {
            for (int i = 0; i < 5; i++)
            {
                var cloud = new GameObject("Cloud_" + i);
                cloud.transform.SetParent(_cloudRoot, false);
                cloud.transform.position = new Vector3(-7f + i * 5.5f, 2.4f + (i % 2) * 0.65f, 1f);
                cloud.transform.localScale = new Vector3(1.5f + i * 0.18f, 0.32f, 1f);

                var renderer = cloud.AddComponent<SpriteRenderer>();
                renderer.sprite = SpriteFactory.Pixel;
                renderer.color = new Color(1f, 1f, 1f, 0.5f);
                renderer.sortingOrder = -6;
            }
        }

        private void CreateUi()
        {
            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();

            var canvasObject = new GameObject("HUD");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            var panel = CreatePanel(canvasObject.transform, "Block Tray", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1160f, 128f));
            panel.anchoredPosition = new Vector2(0f, 58f);
            panel.GetComponent<Image>().color = new Color(0.09f, 0.10f, 0.11f, 0.18f);

            for (int i = 0; i < BlockRules.AllTypes.Length; i++)
            {
                BlockType type = BlockRules.AllTypes[i];
                var button = CreateButton(panel, type.ToString(), new Vector2(24f + i * 116f, 0f), new Vector2(104f, 84f));
                button.image.color = BlockRules.ColorFor(type);
                var outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = Color.white;
                outline.effectDistance = new Vector2(4f, -4f);
                outline.enabled = false;
                _selectionOutlines[type] = outline;

                BlockType captured = type;
                button.onClick.AddListener(() => SelectBlock(captured));
                AddPointerDown(button.gameObject, () => BeginBlockDrag(captured));

                var label = button.GetComponentInChildren<Text>();
                _inventoryLabels[type] = label;
                button.gameObject.SetActive(false);
            }

            _runButton = CreateButton(panel, "Run", new Vector2(856f, 0f), new Vector2(128f, 84f));
            _runButton.image.color = new Color(0.18f, 0.76f, 0.32f);
            _runButton.onClick.AddListener(BeginRun);

            _resetButton = CreateButton(panel, "Retry", new Vector2(998f, 0f), new Vector2(128f, 84f));
            _resetButton.image.color = new Color(0.92f, 0.45f, 0.22f);
            _resetButton.onClick.AddListener(FailStage);

            _statusText = CreateText(canvasObject.transform, "Stage 1", 28, TextAnchor.MiddleLeft);
            _statusText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _statusText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _statusText.rectTransform.pivot = new Vector2(0f, 1f);
            _statusText.rectTransform.anchoredPosition = new Vector2(24f, -20f);
            _statusText.rectTransform.sizeDelta = new Vector2(520f, 44f);

            _hintText = CreateText(canvasObject.transform, "Place blocks, stack effects, then run.", 18, TextAnchor.MiddleRight);
            _hintText.rectTransform.anchorMin = new Vector2(1f, 1f);
            _hintText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _hintText.rectTransform.pivot = new Vector2(1f, 1f);
            _hintText.rectTransform.anchoredPosition = new Vector2(-24f, -24f);
            _hintText.rectTransform.sizeDelta = new Vector2(720f, 36f);

            _bannerText = CreateText(canvasObject.transform, "BUILD MODE: choose a bottom block, then click the path grid", 24, TextAnchor.MiddleCenter);
            _bannerText.color = new Color(0.05f, 0.06f, 0.07f, 0.9f);
            _bannerText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            _bannerText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _bannerText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _bannerText.rectTransform.anchoredPosition = new Vector2(0f, -72f);
            _bannerText.rectTransform.sizeDelta = new Vector2(780f, 42f);

            var controlsPanel = CreatePanel(canvasObject.transform, "Controls", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(300f, 132f));
            controlsPanel.anchoredPosition = new Vector2(20f, 6f);

            _controlsText = CreateText(controlsPanel, "BUILD: click a colored block in the bottom tray, then click a glowing grid cell\nSTACK: place Jump/Speed/Grow/Shrink on an existing block for combos\nRUN: click Run, then steer with A/D or arrows and jump with W/Up/Space", 15, TextAnchor.MiddleLeft);
            _controlsText.color = Color.white;
            _controlsText.rectTransform.anchorMin = Vector2.zero;
            _controlsText.rectTransform.anchorMax = Vector2.one;
            _controlsText.rectTransform.offsetMin = new Vector2(14f, 8f);
            _controlsText.rectTransform.offsetMax = new Vector2(-14f, -8f);
        }

        private void HandlePlacementInput()
        {
            if (TryBeginWorldTrayDrag())
            {
                return;
            }

            if (_draggingBlock || !Input.GetMouseButtonDown(0) || EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Vector3 world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2Int cell = WorldToGrid(world);

            if (!IsCellInBuildWindow(cell))
            {
                SetHint("Place inside the highlighted build grid.");
                return;
            }

            TryPlaceBlock(cell, _selectedType);
        }

        private void HandleBlockDrag()
        {
            if (!_draggingBlock)
            {
                return;
            }

            EnsureDragPreview();
            Vector3 world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;
            _dragPreview.transform.position = world;

            if (!Input.GetMouseButton(0))
            {
                _draggingBlock = false;
                _dragPreview.enabled = false;

                Vector2Int cell = WorldToGrid(world);
                if (_buildMode && IsCellInBuildWindow(cell))
                {
                    TryPlaceBlock(cell, _dragType);
                }
                else
                {
                    SetHint("Drag blocks from the bottom tray onto a glowing grid cell.");
                }
            }
        }

        private bool TryBeginWorldTrayDrag()
        {
            if (!_buildMode || !Input.GetMouseButtonDown(0))
            {
                return false;
            }

            Vector3 world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;

            foreach (var pair in _worldTraySlots)
            {
                if (pair.Value.Contains(world))
                {
                    BeginBlockDrag(pair.Key);
                    return true;
                }
            }

            return false;
        }

        private void TryPlaceBlock(Vector2Int cell, BlockType type)
        {
            if (!_inventory.ContainsKey(type) || _inventory[type] <= 0)
            {
                SetHint("No " + type + " blocks left this stage.");
                return;
            }

            PlacedBlock existing;
            bool changed = false;

            if (_blocks.TryGetValue(cell, out existing))
            {
                if (BlockRules.IsBaseShape(type))
                {
                    changed = existing.TrySetShape(BlockRules.ToBaseShape(type));
                }
                else
                {
                    changed = existing.AddEffect(BlockRules.ToEffect(type));
                }
            }
            else
            {
                BaseShape shape = BlockRules.IsBaseShape(type) ? BlockRules.ToBaseShape(type) : BaseShape.Flat;
                BlockEffect effect = BlockRules.ToEffect(type);
                CreateBlock(cell, shape, effect);
                changed = true;
            }

            if (!changed)
            {
                SetHint("That cell already has this part. Stack a different effect or choose another space.");
                return;
            }

            _inventory[type]--;
            RefreshInventoryLabels();
            SetHint("Placed " + type + ". Stacking Jump + Speed creates a long launch.");
        }

        private PlacedBlock CreateBlock(Vector2Int cell, BaseShape shape, BlockEffect effects)
        {
            var blockObject = new GameObject("Block");
            blockObject.transform.SetParent(_blockRoot, false);
            blockObject.transform.position = GridToWorld(cell);

            var body = blockObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;

            var block = blockObject.AddComponent<PlacedBlock>();
            block.Initialize(cell, shape, effects);
            _blocks[cell] = block;
            return block;
        }

        private void BeginRun()
        {
            if (!_buildMode)
            {
                return;
            }

            _buildMode = false;
            _player.BeginRun();
            _runButton.interactable = false;
            SetGridVisible(false);
            _bannerText.text = "RUNNING";
            SetHint("Running. Reach the checkpoint.");
        }

        private void FailStage()
        {
            _buildMode = true;
            _player.ResetTo(new Vector3(_buildStartX - 2f, -0.85f, 0f));
            _runButton.interactable = true;
            SetGridVisible(true);
            _bannerText.text = "BUILD MODE: choose a bottom block, then click the path grid";
            SetHint("Try again. Your placed blocks stay, so adjust the next cells.");
        }

        private void StartStage(int stageIndex, bool firstStage)
        {
            _stageIndex = stageIndex;
            _buildMode = true;

            if (!firstStage)
            {
                _buildStartX = Mathf.Floor(_player.transform.position.x) + 1f;
            }

            _checkpointX = _buildStartX + BuildLength + 1f;
            _checkpoint.transform.position = new Vector3(_checkpointX, -0.65f, 0f);
            _player.ResetTo(new Vector3(_buildStartX - 2f, -0.85f, 0f));
            CreateBuildGrid();
            DealInventory();
            RefreshInventoryLabels();
            _runButton.interactable = true;
            _statusText.text = "Stage " + _stageIndex + "  |  Build to x " + Mathf.RoundToInt(_checkpointX);
            _bannerText.text = "BUILD MODE: choose a bottom block, then click the path grid";
            RefreshSelectionOutlines();
            SetHint("Mouse controls: click a bottom block, then click a glowing grid cell.");
        }

        private void DealInventory()
        {
            _inventory.Clear();
            _inventory[BlockType.Normal] = Mathf.Max(4, 8 - _stageIndex / 2);
            _inventory[BlockType.Uphill] = 2 + (_stageIndex % 2);
            _inventory[BlockType.Downhill] = 2;
            _inventory[BlockType.Jump] = 2 + (_stageIndex % 3 == 0 ? 1 : 0);
            _inventory[BlockType.Speed] = 2;
            _inventory[BlockType.Grow] = 1 + (_stageIndex % 4 == 0 ? 1 : 0);
            _inventory[BlockType.Shrink] = 1 + (_stageIndex % 3 == 0 ? 1 : 0);
        }

        private void SelectBlock(BlockType type)
        {
            _selectedType = type;
            RefreshSelectionOutlines();
            SetHint("Selected " + type + ". Now click a glowing grid cell to place it.");
        }

        private void BeginBlockDrag(BlockType type)
        {
            if (!_buildMode)
            {
                return;
            }

            _dragType = type;
            SelectBlock(type);
            _draggingBlock = true;
            EnsureDragPreview();
            _dragPreview.color = BlockRules.ColorFor(type);
            _dragPreview.enabled = true;
        }

        private void EnsureDragPreview()
        {
            if (_dragPreview != null)
            {
                return;
            }

            var preview = new GameObject("Dragged Block Preview");
            preview.transform.localScale = new Vector3(0.82f, 0.32f, 1f);
            _dragPreview = preview.AddComponent<SpriteRenderer>();
            _dragPreview.sprite = SpriteFactory.Pixel;
            _dragPreview.sortingOrder = 20;
            _dragPreview.enabled = false;
        }

        private void CreateWorldBlockTray()
        {
            foreach (BlockType type in BlockRules.AllTypes)
            {
                var root = new GameObject("Tray_" + type);
                root.transform.SetParent(_worldTrayRoot, false);

                var backing = root.AddComponent<SpriteRenderer>();
                backing.sprite = SpriteFactory.Pixel;
                backing.color = new Color(0.08f, 0.10f, 0.11f, 0.86f);
                backing.sortingOrder = 24;
                root.transform.localScale = new Vector3(1.12f, 0.82f, 1f);

                var swatch = new GameObject("Swatch");
                swatch.transform.SetParent(root.transform, false);
                swatch.transform.localPosition = new Vector3(0f, 0.12f, -0.02f);
                swatch.transform.localScale = new Vector3(0.82f, 0.28f, 1f);
                var swatchRenderer = swatch.AddComponent<SpriteRenderer>();
                swatchRenderer.sprite = SpriteFactory.Pixel;
                swatchRenderer.color = BlockRules.ColorFor(type);
                swatchRenderer.sortingOrder = 25;

                var labelObject = new GameObject("Label");
                labelObject.transform.SetParent(root.transform, false);
                labelObject.transform.localPosition = new Vector3(0f, -0.24f, -0.03f);
                var label = labelObject.AddComponent<TextMesh>();
                label.text = type.ToString();
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.characterSize = 0.085f;
                label.fontSize = 42;
                label.color = Color.white;
                label.GetComponent<MeshRenderer>().sortingOrder = 26;

                _worldTraySlots[type] = new TraySlot(type, root.transform, backing, label);
            }
        }

        private void UpdateWorldTrayPosition()
        {
            if (_worldTrayRoot == null || Camera.main == null)
            {
                return;
            }

            Camera camera = Camera.main;
            float trayY = camera.transform.position.y - camera.orthographicSize + 2.25f;
            float trayLeft = camera.transform.position.x - camera.orthographicSize * camera.aspect + 1.05f;
            int index = 0;

            foreach (BlockType type in BlockRules.AllTypes)
            {
                TraySlot slot = _worldTraySlots[type];
                slot.Root.position = new Vector3(trayLeft + index * 1.35f, trayY, 0f);
                slot.Root.localScale = Vector3.one * (type == _selectedType ? 1.1f : 1f);
                index++;
            }
        }

        private void HandleHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (_buildMode)
                {
                    BeginRun();
                }
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                FailStage();
            }

            for (int i = 0; i < BlockRules.AllTypes.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SelectBlock(BlockRules.AllTypes[i]);
                    return;
                }
            }
        }

        private void AnimateWorld()
        {
            float pulse = 0.14f + Mathf.Sin(Time.time * 3.5f) * 0.055f;
            foreach (var tile in _gridTiles)
            {
                if (tile != null && tile.enabled)
                {
                    tile.color = new Color(1f, 1f, 1f, pulse);
                }
            }

            if (_checkpoint != null)
            {
                float checkpointPulse = 0.8f + Mathf.Sin(Time.time * 4f) * 0.18f;
                _checkpoint.transform.localScale = new Vector3(0.35f + checkpointPulse * 0.05f, 3f, 1f);
            }

            if (_cloudRoot != null)
            {
                for (int i = 0; i < _cloudRoot.childCount; i++)
                {
                    Transform cloud = _cloudRoot.GetChild(i);
                    float drift = Mathf.Repeat(Time.time * (0.18f + i * 0.035f) + i * 5.5f, 28f) - 11f;
                    cloud.position = new Vector3(_player.transform.position.x + drift, cloud.position.y, cloud.position.z);
                }
            }
        }

        private void RefreshInventoryLabels()
        {
            foreach (BlockType type in BlockRules.AllTypes)
            {
                Text label = _inventoryLabels[type];
                int count = _inventory.ContainsKey(type) ? _inventory[type] : 0;
                label.text = type + "\n" + count + " left";

                TraySlot slot;
                if (_worldTraySlots.TryGetValue(type, out slot))
                {
                    slot.Label.text = type + "\n" + count + " left";
                    slot.Backing.color = type == _selectedType
                        ? new Color(1f, 1f, 1f, 0.96f)
                        : new Color(0.08f, 0.10f, 0.11f, 0.86f);
                    slot.Label.color = type == _selectedType ? Color.black : Color.white;
                }
            }

            RefreshSelectionOutlines();
        }

        private void RefreshSelectionOutlines()
        {
            foreach (var pair in _selectionOutlines)
            {
                pair.Value.enabled = pair.Key == _selectedType;
            }

            foreach (var pair in _worldTraySlots)
            {
                bool selected = pair.Key == _selectedType;
                pair.Value.Backing.color = selected
                    ? new Color(1f, 1f, 1f, 0.96f)
                    : new Color(0.08f, 0.10f, 0.11f, 0.86f);
                pair.Value.Label.color = selected ? Color.black : Color.white;
            }
        }

        private void CreateBuildGrid()
        {
            foreach (var tile in _gridTiles)
            {
                if (tile != null)
                {
                    Destroy(tile.gameObject);
                }
            }

            _gridTiles.Clear();

            for (int x = 0; x < BuildLength; x++)
            {
                for (int y = 0; y < BuildHeight; y++)
                {
                    var tile = new GameObject("Grid_" + x + "_" + y);
                    tile.transform.SetParent(_gridRoot, false);
                    tile.transform.position = GridToWorld(new Vector2Int(Mathf.RoundToInt(_buildStartX) + x, -2 + y));
                    tile.transform.localScale = new Vector3(0.92f, 0.28f, 1f);
                    var renderer = tile.AddComponent<SpriteRenderer>();
                    renderer.sprite = SpriteFactory.Pixel;
                    renderer.color = new Color(1f, 1f, 1f, 0.18f);
                    renderer.sortingOrder = -2;
                    _gridTiles.Add(renderer);
                }
            }
        }

        private void SetGridVisible(bool visible)
        {
            foreach (var tile in _gridTiles)
            {
                tile.enabled = visible;
            }
        }

        private bool IsCellInBuildWindow(Vector2Int cell)
        {
            int minX = Mathf.RoundToInt(_buildStartX);
            return cell.x >= minX && cell.x < minX + BuildLength && cell.y >= -2 && cell.y < -2 + BuildHeight;
        }

        private Vector2Int WorldToGrid(Vector3 world)
        {
            return new Vector2Int(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y));
        }

        private Vector3 GridToWorld(Vector2Int grid)
        {
            return new Vector3(grid.x, GridBottom + (grid.y + 2) * 0.72f, 0f);
        }

        private void SetHint(string text)
        {
            _hintText.text = text;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            var panelObject = new GameObject(name);
            panelObject.transform.SetParent(parent, false);
            var image = panelObject.AddComponent<Image>();
            image.color = new Color(0.09f, 0.10f, 0.11f, 0.82f);
            var rect = panelObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            return rect;
        }

        private static Button CreateButton(RectTransform parent, string text, Vector2 position, Vector2 size)
        {
            var buttonObject = new GameObject(text + " Button");
            buttonObject.transform.SetParent(parent, false);

            var image = buttonObject.AddComponent<Image>();
            image.color = Color.gray;

            var button = buttonObject.AddComponent<Button>();
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var label = CreateText(buttonObject.transform, text, 16, TextAnchor.MiddleCenter);
            label.color = Color.white;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private static void AddPointerDown(GameObject target, UnityEngine.Events.UnityAction action)
        {
            var trigger = target.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry
            {
                eventID = EventTriggerType.PointerDown
            };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private static Text CreateText(Transform parent, string value, int size, TextAnchor alignment)
        {
            var textObject = new GameObject("Text");
            textObject.transform.SetParent(parent, false);
            var text = textObject.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color(0.08f, 0.09f, 0.10f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private class TraySlot
        {
            public readonly BlockType Type;
            public readonly Transform Root;
            public readonly SpriteRenderer Backing;
            public readonly TextMesh Label;

            public TraySlot(BlockType type, Transform root, SpriteRenderer backing, TextMesh label)
            {
                Type = type;
                Root = root;
                Backing = backing;
                Label = label;
            }

            public bool Contains(Vector3 world)
            {
                Vector3 local = Root.InverseTransformPoint(world);
                return Mathf.Abs(local.x) <= 0.62f && Mathf.Abs(local.y) <= 0.46f;
            }
        }
    }
}
