using System;
using System.Collections;
using System.Collections.Generic;
using Protobuf;
using THUAI9.Unity.Core;
using THUAI9.Unity.Generated;
using UnityEngine;
using UnityEngine.UI;

namespace THUAI9.Unity.Render
{
    public class RenderManager : SingletonMono<RenderManager>
    {
        [Header("瀵瑰眬鏃堕棿")]
        public Text gameTimeText;

        [Header("闃熶紞淇℃伅")]
        public Text[] teamScoreTexts = new Text[4];

        [Header("璋冭瘯淇℃伅")]
        public Text fpsText;
        public bool autoBindSceneReferences = true;
        public bool showWorldLabels = true;

        [Header("THUAI9 Pixel Assets")]
        public THUAI9PixelAssetRegistry pixelAssets;
        public bool usePixelAssets = true;
        public bool useAnimatedUnitPrefabs = true;

        public delegate void RenderManagerCallback();
        public RenderManagerCallback onRender;
        public RenderManagerCallback onFirstFrame;

        private const int DefaultFrameIntervalMs = 25;
        private const int MaxQueueSize = 100;

        private readonly Dictionary<PlaceType, Color> _mapColors = new()
        {
            { PlaceType.Space, new Color(0.93f, 0.93f, 0.93f, 1f) },
            { PlaceType.Factory, new Color(0.55f, 0.55f, 0.55f, 1f) },
            { PlaceType.Barrier, new Color(0.20f, 0.20f, 0.20f, 1f) },
            { PlaceType.Bush, new Color(0.41f, 0.71f, 0.36f, 1f) },
            { PlaceType.Resource, new Color(0.32f, 0.66f, 0.92f, 1f) },
            { PlaceType.ComputeCenter, new Color(0.72f, 0.47f, 0.90f, 1f) },
            { PlaceType.Market, new Color(0.98f, 0.71f, 0.27f, 1f) }
        };

        private Coroutine _updateCoroutine;

        protected override void Awake()
        {
            if (autoBindSceneReferences)
            {
                AutoBindSceneReferences();
            }

            if (pixelAssets != null)
            {
                pixelAssets.ClearRuntimeCache();
            }
        }

        private void Start()
        {
            if (_updateCoroutine == null)
            {
                _updateCoroutine = StartCoroutine(UpdateFrameLoop());
            }
        }

        private IEnumerator UpdateFrameLoop()
        {
            while (true)
            {
                int waitMilliseconds = GetFrameInterval();
                UpdateFpsText(waitMilliseconds);

                MessageToClient frame = GetNextFrame();
                if (frame != null)
                {
                    bool isFirstVisualFrame = !CoreParam.initialized;
                    DealFrame(frame);
                    ShowFrame();

                    if (isFirstVisualFrame)
                    {
                        try { onFirstFrame?.Invoke(); } catch { }
                    }
                    else
                    {
                        try { onRender?.Invoke(); } catch { }
                    }
                }

                yield return new WaitForSecondsRealtime(waitMilliseconds / 1000f);
            }
        }

        private void AutoBindSceneReferences()
        {
            gameTimeText ??= FindTextByName("GameTimeText");
            fpsText ??= FindTextByName("FPSText");

            if (teamScoreTexts == null || teamScoreTexts.Length != 4)
            {
                teamScoreTexts = new Text[4];
            }
            for (int i = 0; i < teamScoreTexts.Length; i++)
            {
                teamScoreTexts[i] ??= FindTextByName($"TeamScoreText{i + 1}");
            }
        }

        private int GetFrameInterval()
        {
            int queueSize = CoreParam.frameQueue.GetSize();
            if (queueSize < 50)
            {
                return DefaultFrameIntervalMs;
            }

            while (CoreParam.frameQueue.GetSize() > MaxQueueSize)
            {
                CoreParam.frameQueue.GetValue();
            }

            return Mathf.Max(1, 1000 / Mathf.Max(CoreParam.frameQueue.GetSize(), 1));
        }

        private void UpdateFpsText(int frameIntervalMs)
        {
            if (fpsText != null)
            {
                fpsText.text = $"FPS: {1000 / Mathf.Max(frameIntervalMs, 1)}";
            }
        }

        private MessageToClient GetNextFrame()
        {
            if (!CoreParam.initialized && CoreParam.firstFrame != null)
            {
                CoreParam.currentFrame = CoreParam.firstFrame;
                CoreParam.firstFrame = null;
                return CoreParam.currentFrame;
            }

            CoreParam.currentFrame = CoreParam.frameQueue.GetValue();
            return CoreParam.currentFrame;
        }

        private void DealFrame(MessageToClient info)
        {
            CoreParam.characters.Clear();
            CoreParam.teams.Clear();
            CoreParam.factories.Clear();
            CoreParam.computeCenters.Clear();
            CoreParam.markets.Clear();
            CoreParam.resources.Clear();
            CoreParam.barriers.Clear();
            CoreParam.bushes.Clear();

            foreach (MessageOfObj obj in info.ObjMessage)
            {
                DealObj(obj);
            }

            if (info.AllMessage != null)
            {
                CoreParam.allMessage = info.AllMessage;
            }

            CoreParam.frameCount++;
        }

        private void DealObj(MessageOfObj obj)
        {
            switch (obj.MessageOfObjCase)
            {
                case MessageOfObj.MessageOfObjOneofCase.MapMessage:
                    CoreParam.map = obj.MapMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.CharacterMessage:
                    CoreParam.characters[obj.CharacterMessage.Guid] = obj.CharacterMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.TeamMessage:
                    CoreParam.teams[obj.TeamMessage.TeamId] = obj.TeamMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.FactoryMessage:
                    CoreParam.factories[MakeGridKey(obj.FactoryMessage.X, obj.FactoryMessage.Y)] = obj.FactoryMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.ComputeCenterMessage:
                    CoreParam.computeCenters[MakeGridKey(obj.ComputeCenterMessage.X, obj.ComputeCenterMessage.Y)] = obj.ComputeCenterMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.MarketMessage:
                    CoreParam.markets[MakeGridKey(obj.MarketMessage.X, obj.MarketMessage.Y)] = obj.MarketMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.ResourceMessage:
                    CoreParam.resources[MakeGridKey(obj.ResourceMessage.X, obj.ResourceMessage.Y)] = obj.ResourceMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.BarrierMessage:
                    CoreParam.barriers[MakeGridKey(obj.BarrierMessage.X, obj.BarrierMessage.Y)] = obj.BarrierMessage;
                    break;
                case MessageOfObj.MessageOfObjOneofCase.BushMessage:
                    CoreParam.bushes[MakeGridKey(obj.BushMessage.X, obj.BushMessage.Y)] = obj.BushMessage;
                    break;
            }
        }

        private static Tuple<int, int> MakeGridKey(int gameX, int gameY)
        {
            Vector2Int grid = Tool.GameToGrid(gameX, gameY);
            return new Tuple<int, int>(grid.x, grid.y);
        }

        private void ShowFrame()
        {
            UpdateUI();
            ShowMap();
            ShowCharacters();
            ShowSnapshotObjects(CoreParam.factories, CoreParam.factoriesG, CreateFactory, UpdateFactory);
            ShowSnapshotObjects(CoreParam.computeCenters, CoreParam.computeCentersG, CreateComputeCenter, UpdateComputeCenter);
            ShowSnapshotObjects(CoreParam.markets, CoreParam.marketsG, CreateMarket, UpdateMarket);
            ShowSnapshotObjects(CoreParam.resources, CoreParam.resourcesG, CreateResource, UpdateResource);
            ShowSnapshotObjects(CoreParam.barriers, CoreParam.barriersG, CreateBarrier, UpdateBarrier);
            ShowSnapshotObjects(CoreParam.bushes, CoreParam.bushesG, CreateBush, UpdateBush);

            CoreParam.initialized = true;
        }

        private void UpdateUI()
        {
            if (gameTimeText != null && CoreParam.allMessage != null)
            {
                int totalMilliseconds = Mathf.Max(CoreParam.allMessage.GameTime, 0);
                int totalSeconds = totalMilliseconds / 1000;
                gameTimeText.text = $"Time: {totalSeconds / 60:D2}:{totalSeconds % 60:D2}";
            }

            if (CoreParam.allMessage == null)
            {
                return;
            }

            for (int i = 0; i < teamScoreTexts.Length; i++)
            {
                if (teamScoreTexts[i] == null)
                {
                    continue;
                }

                if (i < CoreParam.allMessage.Teams.Count)
                {
                    var team = CoreParam.allMessage.Teams[i];
                    teamScoreTexts[i].text = $"Team {i + 1}: Score {team.Score} | Material {team.Material} | Compute {team.ComputePower}";
                }
                else
                {
                    teamScoreTexts[i].text = $"Team {i + 1}: No data";
                }
            }
        }

        private void ShowMap()
        {
            if (CoreParam.map == null || CoreParam.mapTilesG.Count > 0)
            {
                return;
            }

            for (int row = 0; row < CoreParam.map.Height; row++)
            {
                if (row >= CoreParam.map.Rows.Count)
                {
                    break;
                }

                for (int col = 0; col < CoreParam.map.Width; col++)
                {
                    if (col >= CoreParam.map.Rows[row].Cols.Count)
                    {
                        break;
                    }

                    PlaceType placeType = CoreParam.map.Rows[row].Cols[col];
                    Tuple<int, int> key = new Tuple<int, int>(row, col);
                    CoreParam.mapTilesG[key] = CreateMapTile(row, col, placeType);
                }
            }
        }

        private GameObject CreateMapTile(int row, int col, PlaceType placeType)
        {
            Vector2 unityPos = Tool.GridToUnity(row, col);
            string spriteKey = GetMapTileSpriteKey(placeType, row, col);
            if (TryCreateSpriteObject($"Tile_{row}_{col}_{placeType}", spriteKey, new Vector3(unityPos.x, unityPos.y, 1.5f), Vector3.one, -100, out GameObject spriteTile))
            {
                return spriteTile;
            }

            GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
            tile.name = $"Tile_{row}_{col}_{placeType}";
            tile.transform.position = new Vector3(unityPos.x, unityPos.y, 1.5f);
            tile.transform.localScale = Vector3.one;

            Renderer renderer = tile.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material material = new Material(Shader.Find("Unlit/Color"));
                material.color = _mapColors.TryGetValue(placeType, out Color color) ? color : Color.magenta;
                renderer.material = material;
            }

            RemoveCollider(tile);
            return tile;
        }

        private void ShowCharacters()
        {
            foreach (var kvp in CoreParam.characters)
            {
                if (!CoreParam.charactersG.ContainsKey(kvp.Key))
                {
                    CoreParam.charactersG[kvp.Key] = CreateCharacter(kvp.Key, kvp.Value);
                }

                UpdateCharacter(kvp.Key, kvp.Value);
            }

            RemoveMissing(CoreParam.characters, CoreParam.charactersG);
        }

        private GameObject CreateCharacter(long guid, MessageOfCharacter msg)
        {
            string prefabKey = GetCharacterPrefabKey(msg);
            GameObject prefab = GetPixelPrefab(prefabKey);
            GameObject go;
            if (useAnimatedUnitPrefabs && prefab != null)
            {
                go = Instantiate(prefab);
                go.name = $"{msg.CharacterType}_{guid}";
                go.transform.localScale = GetCharacterPixelScale(msg.CharacterType);
                THUAI9RuntimeVisual visual = go.GetComponent<THUAI9RuntimeVisual>() ?? go.AddComponent<THUAI9RuntimeVisual>();
                visual.assetKey = prefabKey;
            }
            else
            {
                go = msg.CharacterType switch
                {
                    CharacterType.Drone => GameObject.CreatePrimitive(PrimitiveType.Sphere),
                    CharacterType.Robot => GameObject.CreatePrimitive(PrimitiveType.Cube),
                    CharacterType.AutonomousCar => GameObject.CreatePrimitive(PrimitiveType.Cylinder),
                    _ => GameObject.CreatePrimitive(PrimitiveType.Capsule)
                };

                go.name = $"{msg.CharacterType}_{guid}";
                go.transform.localScale = msg.CharacterType switch
                {
                    CharacterType.Drone => new Vector3(0.8f, 0.8f, 0.8f),
                    CharacterType.Robot => new Vector3(1f, 1f, 1f),
                    CharacterType.AutonomousCar => new Vector3(1.1f, 0.5f, 1.1f),
                    _ => Vector3.one
                };

                SetRendererColor(go, GetTeamColor(msg.TeamId));
            }

            RemoveCollider(go);
            EnsureWorldLabel(go);
            return go;
        }

        private void UpdateCharacter(long guid, MessageOfCharacter msg)
        {
            if (!CoreParam.charactersG.TryGetValue(guid, out GameObject go) || go == null)
            {
                return;
            }

            Vector2 pos = Tool.GameToUnity(msg.X, msg.Y);
            go.transform.position = new Vector3(pos.x, pos.y, -0.5f);
            go.transform.rotation = Quaternion.AngleAxis((float)(-msg.FacingDirection * Mathf.Rad2Deg), Vector3.forward);

            Color baseColor = GetTeamColor(msg.TeamId);
            Color displayColor = msg.CharacterActiveState == CharacterState.Deceased
                ? new Color(baseColor.r * 0.35f, baseColor.g * 0.35f, baseColor.b * 0.35f, 1f)
                : baseColor;
            if (IsPixelVisual(go))
            {
                SetSpriteTint(go, msg.CharacterActiveState == CharacterState.Deceased ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white);
            }
            else
            {
                SetRendererColor(go, displayColor);
            }
            UpdateWorldLabel(go, $"P{msg.PlayerId}\n{GetCharacterTypeShortName(msg.CharacterType)}\nHP {msg.Hp}");
        }

        private void ShowSnapshotObjects<TMessage>(
            Dictionary<Tuple<int, int>, TMessage> data,
            Dictionary<Tuple<int, int>, GameObject> objects,
            Func<Tuple<int, int>, TMessage, GameObject> createFunc,
            Action<GameObject, Tuple<int, int>, TMessage> updateFunc)
        {
            foreach (var kvp in data)
            {
                if (!objects.TryGetValue(kvp.Key, out GameObject go) || go == null)
                {
                    objects[kvp.Key] = createFunc(kvp.Key, kvp.Value);
                    go = objects[kvp.Key];
                }

                updateFunc(go, kvp.Key, kvp.Value);
            }

            RemoveMissing(data, objects);
        }

        private void RemoveMissing<TDataKey, TValue>(Dictionary<TDataKey, TValue> data, Dictionary<TDataKey, GameObject> objects)
        {
            List<TDataKey> keysToRemove = new();
            foreach (var kvp in objects)
            {
                if (!data.ContainsKey(kvp.Key))
                {
                    if (kvp.Value != null)
                    {
                        Destroy(kvp.Value);
                    }
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (TDataKey key in keysToRemove)
            {
                objects.Remove(key);
            }
        }

        private GameObject CreateFactory(Tuple<int, int> pos, MessageOfFactory msg)
        {
            return CreateStaticObject($"Factory_{pos.Item1}_{pos.Item2}", PrimitiveType.Cube, pos, new Vector3(0.95f, 0.95f, 0.95f), GetTeamColor(msg.TeamId), GetFactorySpriteKey(msg));
        }

        private void UpdateFactory(GameObject go, Tuple<int, int> pos, MessageOfFactory msg)
        {
            UpdateStaticObject(go, pos, GetTeamColor(msg.TeamId), new Vector3(0.95f, 0.95f, 0.95f), $"Factory\nHP {msg.Hp}", GetFactorySpriteKey(msg));
        }

        private GameObject CreateComputeCenter(Tuple<int, int> pos, MessageOfComputeCenter msg)
        {
            return CreateStaticObject($"ComputeCenter_{pos.Item1}_{pos.Item2}", PrimitiveType.Cube, pos, new Vector3(0.8f, 0.8f, 0.8f), GetComputeCenterColor(msg), GetComputeCenterSpriteKey(msg));
        }

        private void UpdateComputeCenter(GameObject go, Tuple<int, int> pos, MessageOfComputeCenter msg)
        {
            string label = msg.OwnerTeamId > 0 ? $"Compute\nTeam {msg.OwnerTeamId}" : $"Compute\n{msg.OccupyProgress}%";
            UpdateStaticObject(go, pos, GetComputeCenterColor(msg), new Vector3(0.8f, 0.8f, 0.8f), label, GetComputeCenterSpriteKey(msg));
        }

        private GameObject CreateMarket(Tuple<int, int> pos, MessageOfMarket msg)
        {
            return CreateStaticObject($"Market_{pos.Item1}_{pos.Item2}", PrimitiveType.Cube, pos, new Vector3(0.85f, 0.85f, 0.85f), GetMarketColor(msg.MarketType), GetMarketSpriteKey(msg));
        }

        private void UpdateMarket(GameObject go, Tuple<int, int> pos, MessageOfMarket msg)
        {
            UpdateStaticObject(go, pos, GetMarketColor(msg.MarketType), new Vector3(0.85f, 0.85f, 0.85f), $"Market\n{GetMarketTypeShortName(msg.MarketType)}", GetMarketSpriteKey(msg));
        }

        private GameObject CreateResource(Tuple<int, int> pos, MessageOfResource msg)
        {
            return CreateStaticObject($"Resource_{pos.Item1}_{pos.Item2}", PrimitiveType.Capsule, pos, GetResourceScale(msg), GetResourceColor(msg.ResourceType), GetResourceSpriteKey(msg));
        }

        private void UpdateResource(GameObject go, Tuple<int, int> pos, MessageOfResource msg)
        {
            UpdateStaticObject(go, pos, GetResourceColor(msg.ResourceType), GetResourceScale(msg), $"Resource\n{CompactAmount(msg.RemainingAmount)}", GetResourceSpriteKey(msg));
        }

        private GameObject CreateBarrier(Tuple<int, int> pos, MessageOfBarrier _)
        {
            GameObject go = CreateStaticObject($"Barrier_{pos.Item1}_{pos.Item2}", PrimitiveType.Cube, pos, new Vector3(1f, 1f, 1f), new Color(0.3f, 0.3f, 0.3f, 1f), GetBarrierSpriteKey(pos));
            go.transform.position = new Vector3(go.transform.position.x, go.transform.position.y, 0.5f);
            UpdateWorldLabel(go, string.Empty);
            return go;
        }

        private void UpdateBarrier(GameObject go, Tuple<int, int> pos, MessageOfBarrier _)
        {
            Vector2 unityPos = Tool.GridToUnity(pos.Item1, pos.Item2);
            go.transform.position = new Vector3(unityPos.x, unityPos.y, 0.5f);
        }

        private GameObject CreateBush(Tuple<int, int> pos, MessageOfBush msg)
        {
            GameObject go = CreateStaticObject($"Bush_{pos.Item1}_{pos.Item2}", PrimitiveType.Sphere, pos, Vector3.one, new Color(0.2f, 0.8f, 0.2f, 0.45f), GetBushSpriteKey(pos));
            UpdateBush(go, pos, msg);
            return go;
        }

        private void UpdateBush(GameObject go, Tuple<int, int> pos, MessageOfBush msg)
        {
            Vector2 unityPos = Tool.GridToUnity(pos.Item1, pos.Item2);
            go.transform.position = new Vector3(unityPos.x, unityPos.y, 0.2f);
            float radius = Mathf.Max(0.5f, msg.Radius / Tool.CellSize);
            go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 0.2f);
            if (!TryApplySprite(go, GetBushSpriteKey(pos)))
            {
                SetRendererColor(go, new Color(0.2f, 0.8f, 0.2f, 0.45f));
            }
            UpdateWorldLabel(go, string.Empty);
        }

        private GameObject CreateStaticObject(string name, PrimitiveType primitiveType, Tuple<int, int> pos, Vector3 scale, Color color, string spriteKey = null)
        {
            Vector2 unityPos = Tool.GridToUnity(pos.Item1, pos.Item2);
            if (TryCreateSpriteObject(name, spriteKey, new Vector3(unityPos.x, unityPos.y, 0f), scale, 0, out GameObject spriteObject))
            {
                EnsureWorldLabel(spriteObject);
                return spriteObject;
            }

            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            go.transform.position = new Vector3(unityPos.x, unityPos.y, 0f);
            go.transform.localScale = scale;
            RemoveCollider(go);
            SetRendererColor(go, color);
            EnsureWorldLabel(go);
            return go;
        }

        private void UpdateStaticObject(GameObject go, Tuple<int, int> pos, Color color, Vector3 scale, string label, string spriteKey = null)
        {
            Vector2 unityPos = Tool.GridToUnity(pos.Item1, pos.Item2);
            go.transform.position = new Vector3(unityPos.x, unityPos.y, 0f);
            go.transform.localScale = scale;
            if (!TryApplySprite(go, spriteKey))
            {
                SetRendererColor(go, color);
            }
            UpdateWorldLabel(go, showWorldLabels ? label : string.Empty);
        }

        private bool TryCreateSpriteObject(string name, string spriteKey, Vector3 position, Vector3 scale, int sortingOrder, out GameObject go)
        {
            go = null;
            Sprite sprite = GetPixelSprite(spriteKey);
            if (sprite == null)
            {
                return false;
            }

            go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = scale;
            SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = sortingOrder;
            spriteRenderer.color = Color.white;
            THUAI9RuntimeVisual visual = go.AddComponent<THUAI9RuntimeVisual>();
            visual.assetKey = spriteKey;
            return true;
        }

        private bool TryApplySprite(GameObject go, string spriteKey)
        {
            if (go == null)
            {
                return false;
            }

            Sprite sprite = GetPixelSprite(spriteKey);
            SpriteRenderer spriteRenderer = go.GetComponent<SpriteRenderer>();
            if (sprite == null || spriteRenderer == null)
            {
                return false;
            }

            spriteRenderer.sprite = sprite;
            spriteRenderer.color = Color.white;
            THUAI9RuntimeVisual visual = go.GetComponent<THUAI9RuntimeVisual>() ?? go.AddComponent<THUAI9RuntimeVisual>();
            visual.assetKey = spriteKey;
            return true;
        }

        private Sprite GetPixelSprite(string key)
        {
            return usePixelAssets && pixelAssets != null ? pixelAssets.GetSprite(key) : null;
        }

        private GameObject GetPixelPrefab(string key)
        {
            return usePixelAssets && pixelAssets != null ? pixelAssets.GetPrefab(key) : null;
        }

        private static bool IsPixelVisual(GameObject go)
        {
            return go != null && go.GetComponent<THUAI9RuntimeVisual>() != null;
        }

        private static void SetSpriteTint(GameObject go, Color color)
        {
            foreach (SpriteRenderer spriteRenderer in go.GetComponentsInChildren<SpriteRenderer>())
            {
                spriteRenderer.color = color;
            }
        }

        private void SetRendererColor(GameObject go, Color color)
        {
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            if (renderer.material == null)
            {
                renderer.material = new Material(Shader.Find("Standard"));
            }
            renderer.material.color = color;
        }

        private void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
        }

        private void EnsureWorldLabel(GameObject go)
        {
            if (!showWorldLabels)
            {
                return;
            }

            if (go.transform.Find("WorldLabel") != null)
            {
                return;
            }

            GameObject labelGo = new GameObject("WorldLabel");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.55f, -0.2f);
            TextMesh textMesh = labelGo.AddComponent<TextMesh>();
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.characterSize = 0.08f;
            textMesh.fontSize = 48;
            textMesh.color = Color.black;
            textMesh.text = string.Empty;
        }

        private void UpdateWorldLabel(GameObject go, string text)
        {
            Transform label = go.transform.Find("WorldLabel");
            if (label == null)
            {
                return;
            }

            TextMesh mesh = label.GetComponent<TextMesh>();
            if (mesh != null)
            {
                mesh.text = text;
                mesh.gameObject.SetActive(!string.IsNullOrEmpty(text));
            }
        }

        private static string GetMapTileSpriteKey(PlaceType placeType, int row, int col)
        {
            int variant4 = DeterministicVariant(row, col, 4);
            int variant6 = DeterministicVariant(row, col, 6);
            int variant8 = DeterministicVariant(row, col, 8);
            return placeType switch
            {
                PlaceType.Factory => $"tile_factory_zone_{variant4:00}",
                PlaceType.Barrier => $"tile_barrier_concrete_{DeterministicVariant(row, col, 3):00}",
                PlaceType.Bush => $"tile_bush_signal_{variant6:00}",
                PlaceType.Resource => $"tile_resource_depleted_{DeterministicVariant(row, col, 3):00}",
                PlaceType.ComputeCenter => $"tile_compute_zone_{variant4:00}",
                PlaceType.Market => $"tile_market_zone_{variant4:00}",
                _ => $"tile_ground_industrial_{variant8:00}"
            };
        }

        private static string GetFactorySpriteKey(MessageOfFactory msg)
        {
            if (msg.Hp <= 0)
            {
                return "building_factory_destroyed";
            }

            int team = ClampTeamId(msg.TeamId);
            return team > 0 ? $"building_factory_team_{team}" : "building_factory_neutral";
        }

        private static string GetComputeCenterSpriteKey(MessageOfComputeCenter msg)
        {
            int team = ClampTeamId(msg.OwnerTeamId);
            return team > 0 ? $"building_compute_center_team_{team}" : "building_compute_center_neutral";
        }

        private static string GetMarketSpriteKey(MessageOfMarket msg)
        {
            return msg.MarketType == MarketType.LargeMarket ? "building_market_high" : "building_market_low";
        }

        private static string GetResourceSpriteKey(MessageOfResource msg)
        {
            if (msg.RemainingAmount <= 0)
            {
                return "building_resource_depleted";
            }

            float fillRatio = msg.MaxAmount > 0 ? Mathf.Clamp01((float)msg.RemainingAmount / msg.MaxAmount) : 1f;
            string suffix = fillRatio < 0.5f ? "_half" : string.Empty;
            return msg.ResourceType switch
            {
                ResourceType.SmallResource => $"building_resource_small{suffix}",
                ResourceType.MediumResource => $"building_resource_medium{suffix}",
                ResourceType.LargeResource => $"building_resource_large{suffix}",
                _ => $"building_resource_medium{suffix}"
            };
        }

        private static string GetBarrierSpriteKey(Tuple<int, int> pos)
        {
            return $"tile_barrier_machinery_{DeterministicVariant(pos.Item1, pos.Item2, 3):00}";
        }

        private static string GetBushSpriteKey(Tuple<int, int> pos)
        {
            return $"tile_bush_signal_{DeterministicVariant(pos.Item1, pos.Item2, 6):00}";
        }

        private static string GetCharacterPrefabKey(MessageOfCharacter msg)
        {
            int team = ClampTeamId(msg.TeamId);
            if (team == 0)
            {
                team = 1;
            }

            string unit = msg.CharacterType switch
            {
                CharacterType.Drone => "drone",
                CharacterType.Robot => "robot",
                CharacterType.AutonomousCar => "autocar",
                _ => "robot"
            };

            string state = msg.CharacterActiveState == CharacterState.Deceased
                ? "death"
                : msg.CharacterType == CharacterType.Drone ? "hover" : "idle";
            return $"unit_{unit}_team_{team}_{state}";
        }

        private static Vector3 GetCharacterPixelScale(CharacterType type)
        {
            return type switch
            {
                CharacterType.Drone => new Vector3(0.62f, 0.62f, 0.62f),
                CharacterType.Robot => new Vector3(0.58f, 0.58f, 0.58f),
                CharacterType.AutonomousCar => new Vector3(0.62f, 0.62f, 0.62f),
                _ => new Vector3(0.6f, 0.6f, 0.6f)
            };
        }

        private static int DeterministicVariant(int a, int b, int count)
        {
            return Mathf.Abs(a * 73856093 ^ b * 19349663) % Mathf.Max(count, 1) + 1;
        }

        private static int ClampTeamId(long teamId)
        {
            return teamId >= 1 && teamId <= 4 ? (int)teamId : 0;
        }

        private static Color GetTeamColor(long teamId)
        {
            return teamId switch
            {
                1 => new Color(1f, 0.27f, 0.27f, 1f),
                2 => new Color(0.27f, 0.67f, 1f, 1f),
                3 => new Color(0.27f, 0.85f, 0.35f, 1f),
                4 => new Color(1f, 0.72f, 0.20f, 1f),
                _ => Color.white
            };
        }

        private static Color GetComputeCenterColor(MessageOfComputeCenter msg)
        {
            return msg.OwnerTeamId > 0 ? GetTeamColor(msg.OwnerTeamId) : new Color(0.72f, 0.47f, 0.90f, 1f);
        }

        private static Color GetMarketColor(MarketType type)
        {
            return type switch
            {
                MarketType.SmallMarket => new Color(1f, 0.82f, 0.35f, 1f),
                MarketType.MediumMarket => new Color(1f, 0.62f, 0.22f, 1f),
                MarketType.LargeMarket => new Color(0.96f, 0.42f, 0.12f, 1f),
                _ => new Color(0.98f, 0.71f, 0.27f, 1f)
            };
        }

        private static Color GetResourceColor(ResourceType type)
        {
            return type switch
            {
                ResourceType.SmallResource => new Color(0.45f, 0.80f, 1f, 1f),
                ResourceType.MediumResource => new Color(0.20f, 0.60f, 0.95f, 1f),
                ResourceType.LargeResource => new Color(0.08f, 0.38f, 0.80f, 1f),
                _ => new Color(0.32f, 0.66f, 0.92f, 1f)
            };
        }

        private static Vector3 GetResourceScale(MessageOfResource msg)
        {
            float fillRatio = msg.MaxAmount > 0 ? Mathf.Clamp01((float)msg.RemainingAmount / msg.MaxAmount) : 1f;
            float baseScale = msg.ResourceType switch
            {
                ResourceType.SmallResource => 0.5f,
                ResourceType.MediumResource => 0.75f,
                ResourceType.LargeResource => 1.0f,
                _ => 0.75f
            };
            float scale = Mathf.Max(baseScale * (0.65f + fillRatio * 0.35f), 0.35f);
            return new Vector3(scale, scale, scale);
        }

        private static string GetCharacterTypeShortName(CharacterType type)
        {
            return type switch
            {
                CharacterType.Drone => "Drone",
                CharacterType.Robot => "Robot",
                CharacterType.AutonomousCar => "AutoCar",
                _ => "Unit"
            };
        }

        private static string GetMarketTypeShortName(MarketType type)
        {
            return type switch
            {
                MarketType.SmallMarket => "Small",
                MarketType.MediumMarket => "Medium",
                MarketType.LargeMarket => "Large",
                _ => "Unknown"
            };
        }

        private static string CompactAmount(int value)
        {
            if (value >= 10000)
            {
                return $"{value / 10000f:0.#}w";
            }
            if (value >= 1000)
            {
                return $"{value / 1000f:0.0}k";
            }
            return value.ToString();
        }

        private static Text FindTextByName(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? go.GetComponent<Text>() : null;
        }

        private void OnDestroy()
        {
            if (_updateCoroutine != null)
            {
                StopCoroutine(_updateCoroutine);
                _updateCoroutine = null;
            }
        }
    }
}

